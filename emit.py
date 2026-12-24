"""Call after a completed request. No prompts, responses or keys are logged."""
from pathlib import Path
from datetime import datetime, timezone
import json
import os

def record(agent, model, request_id, input_tokens, output_tokens, cached_input_tokens=0):
    folder = Path.home() / ".tokenmeter" / "events"
    folder.mkdir(parents=True, exist_ok=True)
    event = dict(timestamp=datetime.now(timezone.utc).isoformat(), agent=agent,
                 model=model, id=request_id, input_tokens=input_tokens,
                 output_tokens=output_tokens, cached_input_tokens=cached_input_tokens)
    with (folder / f"usage-{os.getpid()}.jsonl").open("a", encoding="utf-8") as stream:
        stream.write(json.dumps(event) + "\n")

def record_deepseek(response, agent="DeepSeek API"):
    """Pass a response dict or SDK completion with usage, once per request."""
    if hasattr(response, "model_dump"):
        response = response.model_dump()
    usage = response.get("usage")
    if not usage or not response.get("id") or not response.get("model"):
        raise ValueError("Expected a completion with usage, id and model")
    record(agent, response["model"], response["id"], usage["prompt_tokens"],
           usage["completion_tokens"], usage.get("prompt_cache_hit_tokens") or 0)
