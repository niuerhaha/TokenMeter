import tempfile, pathlib, json, subprocess, time, zstandard
with tempfile.TemporaryDirectory() as temp:
    root = pathlib.Path(temp)
    def write(name, data):
        target=root/name
        target.parent.mkdir(parents=True,exist_ok=True)
        target.write_text(json.dumps(data),encoding='utf8')
    (root/'.tokenmeter').mkdir()
    (root/'.tokenmeter/sources-v1.txt').write_text("TokenMeter-v1\nDeepSeek Harness\nWorkBuddy\nGemini CLI\nOpenClaw\nCline\nRoo Code\nOpenAI Compatible\n")
    ts=1797419433357
    write('.workbuddy/projects/demo.jsonl',dict(id='b', timestamp=ts,message=dict(usage=dict(input_tokens=9,output_tokens=1,cache_read_input_tokens=2))))
    write('.openclaw/agents/a/sessions/demo.jsonl',dict(id='c',timestamp=ts,message=dict(role='assistant',usage=dict(input=6,cacheRead=2,output=2))))
    write('.gemini/tmp/a/chats/session-a.json',dict(messages=[dict(type='gemini',timestamp=ts,id='g',tokens=dict(input=8,cached=2,output=2,total=10))]))
    write('.tokenmeter/responses/demo.jsonl',dict(id='r',created=ts,model='demo',usage=dict(prompt_tokens=8,completion_tokens=2,prompt_cache_hit_tokens=2)))
    for path in ['.cline/data/tasks','AppData/Roaming/Code/User/globalStorage/rooveterinaryinc.roo-cline/tasks']:
        write(path+'/a/ui_messages.json',[dict(ts=ts,say='api_req_started',text=json.dumps(dict(tokensIn=6,tokensOut=2,cacheReads=2)))])
    p=root/'.dsh/sessions/demo/session.v4.jsonl.zstd'
    p.parent.mkdir(parents=True)
    def append(o):
        with p.open('ab') as f:
            f.write(zstandard.ZstdCompressor().compress((json.dumps(o)+'\n').encode()))
    append(dict(type='request/header',data=dict(header=dict(config=dict(model='deepseek-test')))))
    v=dict(totalTokens=10,inputTokens=6,cacheReadTokens=2,outputTokens=2)
    def request(n):
        append(dict(type='assistant/message',time=ts+n,seq=n,data=dict(usage=v,stream=[dict(chunk=dict(usage=v))])))
    request(1)
    result=root/'out'
    proc=subprocess.Popen([str(pathlib.Path(__file__).with_name('TokenMeter.exe')),str(result),temp,'--refresh-test'])
    for _ in range(150):
        if result.exists():break
        time.sleep(.1)
    request(2)
    (root/'out.ready').touch()
    proc.wait(timeout=20)
    assert result.read_text()=='7|8|80|16',result.read_text()
    print('PASS: 7 sources, appended DSH frame, repeated refresh, cache accounting')
