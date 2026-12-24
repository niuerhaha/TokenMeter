"""Local readers. Only normalized usage data goes to stdout."""
import sys, json, io, pathlib, datetime, base64
from contextlib import ExitStack

def records(path, agent):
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

