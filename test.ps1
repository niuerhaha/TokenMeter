$ErrorActionPreference="Stop"
$root=Join-Path ([IO.Path]::GetTempPath()) ([guid]::NewGuid().ToString())
foreach($dir in '.codex/sessions','.claude/projects','.tokenmeter/events'){New-Item -ItemType Directory -Path (Join-Path $root $dir) -Force | Out-Null}
$codex='{"timestamp":"2026-01-01T00:00:00Z","type":"event_msg","payload":{"type":"token_count","info":{"total_token_usage":{"input_tokens":100,"output_tokens":10,"cached_input_tokens":50}},"rate_limits":{"limit_id":"codex","primary":{"used_percent":30,"window_minutes":300,"resets_at":100}}}}'
$claude='{"timestamp":"2026-01-02T00:00:00Z","type":"assistant","message":{"id":"m","model":"demo","usage":{"input_tokens":10,"output_tokens":3,"cache_creation_input_tokens":2,"cache_read_input_tokens":5}}}'
$custom='{"timestamp":"2026-01-03T00:00:00Z","id":"abc","model":"test-model","agent":"Demo","input_tokens":8,"cached_input_tokens":4,"output_tokens":2}'
@($codex,$codex) | Set-Content "$root/.codex/sessions/rollout-test.jsonl" -Encoding utf8
@($claude,$claude) | Set-Content "$root/.claude/projects/test.jsonl" -Encoding utf8
@($custom,$custom) | Set-Content "$root/.tokenmeter/events/test.jsonl" -Encoding utf8
Start-Process "$PSScriptRoot\TokenMeter.exe" -ArgumentList ('"'+$root+'\result.txt" "'+$root+'" --test') -WindowStyle Hidden -Wait
$result=[IO.File]::ReadAllText("$root\result.txt")
if($result -ne '3|140|59|待更新|test-model'){throw $result}
"PASS $result"
