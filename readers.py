"""Local readers. Only normalized usage data goes to stdout."""
import sys, json, io, pathlib, datetime, base64
from contextlib import ExitStack

def varint(buf, pos):
    value = 0
    for shift in range(0, 70, 7):
        byte = buf[pos]
        pos += 1
        value |= (byte & 127) << shift
        if byte < 128:
            return value, pos
    raise ValueError("Invalid varint")


def fields(buf, wanted):
    """Read selected protobuf fields, skipping unneeded payloads without copying."""
    result = {}
    pos = 0
    while pos < len(buf):
        tag, pos = varint(buf, pos)
        number, wire = tag >> 3, tag & 7
        if wire == 0:
            value, pos = varint(buf, pos)
            if number in wanted:
                result[number] = value
        elif wire == 2:
            size, pos = varint(buf, pos)
            if number in wanted:
                result[number] = memoryview(buf)[pos:pos+size]
            pos += size
        elif wire in (1, 5):
            pos += 8 if wire == 1 else 4
        else:
            raise ValueError("Unsupported wire type")
        if pos > len(buf):
            raise ValueError("Truncated field")
    return result


def antigravity(path):
    """One record per generation. Steps supply timestamps, never extra usage."""
    import sqlite3
    from contextlib import closing
    source = pathlib.Path(path).resolve()
    with closing(sqlite3.connect(source.as_uri() + "?mode=ro", uri=True, timeout=1)) as db:
        db.execute("PRAGMA query_only=ON")
        db.execute("PRAGMA trusted_schema=OFF")
        db.execute("BEGIN")
        for idx, blob in db.execute("SELECT idx, data FROM gen_metadata WHERE data IS NOT NULL"):
            try:
                gen = fields(blob, {1, 2})
                chat = fields(gen.get(1, b""), {3, 4, 9, 19, 21, 22})
                usage = fields(chat.get(4, b""), {1, 2, 3, 4, 5})
                cached = usage.get(5, 0)
                inputs = usage.get(2, 0) + usage.get(4, 0) + cached
                outputs = usage.get(3, 0)
                if not inputs + outputs:
                    continue
                start = fields(chat.get(9, b""), {4})
                timestamp = fields(start.get(4, b""), {1}).get(1)
                if not timestamp and 2 in gen:
                    packed = gen[2]
                    step = packed if isinstance(packed, int) else varint(packed, 0)[0]
                    row = db.execute("SELECT metadata FROM steps WHERE idx=?", (step,)).fetchone()
                    if row and row[0]:
                        timestamp = fields(fields(row[0], {1}).get(1, b""), {1}).get(1)
                if not timestamp or not 0 < timestamp < 253402300799:
                    continue
                name = next((bytes(chat[k]).decode("utf8") for k in (19, 21, 22)
                             if k in chat and isinstance(chat[k], memoryview) and chat[k]), None)
                model = name or "Model " + str(usage.get(1, chat.get(3, "?")))
                yield [timestamp, model, source.stem + ":" + str(idx), inputs, outputs, cached]
            except (IndexError, ValueError, TypeError, OverflowError):
                continue


def records(path, agent):
    if agent == "Antigravity":
        yield from antigravity(path)
        return
    model = "?"
    with ExitStack() as stack:
        f = stack.enter_context(open(path, 'rb'))
        if path.endswith('.zstd'):
            import zstandard
            f = stack.enter_context(io.BufferedReader(zstandard.ZstdDecompressor().stream_reader(f, read_across_frames=True)))
        if agent == "Gemini CLI":
            for m in json.load(f).get("messages", []):
                v = m.get("tokens")
                if v and m.get("type") == "gemini":
                    i = v.get("input", 0)
                    yield [m["timestamp"], m.get("model","?"), m["id"], i, v.get("total",i+v.get("output",0))-i, v.get("cached",0)]
            return
        if agent in ("Cline", "Roo Code"):
            for m in json.load(f):
                if m.get("say") != "api_req_started":
                    continue
                v = json.loads(m.get("text") or "{}")
                c = v.get("cacheReads") or 0
                i = (v.get("tokensIn") or 0) + c + (v.get("cacheWrites") or 0)
                yield [m["ts"],v.get("model") or "?",pathlib.Path(path).parent.name+":"+str(m["ts"]),i,v.get("tokensOut") or 0,c]
            return

        for raw in f:
            if agent != "DeepSeek Harness" and b'"usage"' not in raw:
                continue
            try:
                o = json.loads(raw)
            except ValueError:
                if not raw.endswith(b'\n'):
                    break
                raise
            if agent == "DeepSeek Harness":
                d = o.get("data") or {}
                if o["type"] == "request/header":
                    model = d["header"]["config"].get("model","?")
                if o["type"] not in ("assistant/message","assistant/attempt"):
                    continue
                v = d.get("usage")
                if not v:
                    v = next((x["chunk"]["usage"] for x in reversed(d.get("stream",[])) if (x.get("chunk") or {}).get("usage")),None)
                if not v or not v.get("totalTokens"):
                    continue
                i = v["totalTokens"]-v["outputTokens"]
                yield [o["time"],model,pathlib.Path(path).parent.name+":"+str(o["seq"]),i,v["outputTokens"],v.get("cacheReadTokens",0)]
            elif agent == "OpenClaw":
                m = o.get("message") or {}
                if m.get("role") != "assistant" or not m.get("usage"):
                    continue
                v = m["usage"]
                c = v.get("cacheRead") or 0
                out = v.get("output") or 0
                i = (v.get("totalTokens") or (v.get("input",0)+c+v.get("cacheWrite",0)+out))-out
                yield [o["timestamp"],m.get("model","?"),o["id"],i,out,c]
            elif agent == "WorkBuddy":
                m = o.get("message")
                if not isinstance(m,dict) or not m.get("usage"):
                    continue
                v = m["usage"]
                pd = o.get("providerData") or {}
                yield [o["timestamp"],pd.get("model") or pd.get("requestModelId") or "?",pd.get("messageId") or o["id"],v["input_tokens"],v["output_tokens"],v.get("cache_read_input_tokens",0)]
            else:
                v = o.get("usage") or {}
                if "prompt_tokens" in v and "completion_tokens" in v:
                    yield [o.get("created") or o["timestamp"],o["model"],o["id"],v["prompt_tokens"],v["completion_tokens"],v.get("prompt_cache_hit_tokens") or (v.get("prompt_tokens_details") or {}).get("cached_tokens",0)]

def collect(encoded):
    for idx,(path,agent) in enumerate(json.loads(base64.b64decode(encoded))):
        try:
            for t,m,key,i,o,c in records(path,agent):
                if isinstance(t,(int,float)):
                    t=datetime.datetime.fromtimestamp(t/(1000 if t>1e11 else 1),datetime.timezone.utc).isoformat()
                if i+o>0 and min(i,o,c)>=0:
                    print(json.dumps(dict(index=idx,time=t,model=m,id=key,i=i,o=o,c=c)))
            print(json.dumps(dict(index=idx,done=True)))
        except Exception as error:
            print(json.dumps(dict(index=idx,error=type(error).__name__)))
