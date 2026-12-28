#!/usr/bin/env python3
import os
import sys
import json
import urllib.request
from pathlib import Path

API_URL = "https://api.deepseek.com/chat/completions"

def read_file(path: str) -> str:
    p = Path(path)
    if not p.exists():
        return f"[FILE NOT FOUND: {path}]"
    return p.read_text(encoding="utf-8", errors="replace")

def main():
    if len(sys.argv) < 2:
        print("Usage: python tools/deepseek_plan.py <task_file> [file1 file2 ...]")
        sys.exit(1)

    task_file = sys.argv[1]
    files = sys.argv[2:]

    task = read_file(task_file)

    source_parts = []
    for file_path in files:
        source_parts.append(
            f"\n===== FILE: {file_path} =====\n"
            f"{read_file(file_path)}"
        )

    prompt = f"""
You are the planning and error-diagnosis agent for a Unity 6 C# project.

The execution agent is a local qwen3-coder:14b model running in Cline.
It has limited context and may produce Unity configuration errors.
Your output must be conservative, minimal, and executable.

Rules:
1. Do not redesign the architecture unless the current task requires it.
2. Do not propose broad refactoring.
3. Split the fix into small steps.
4. Each step must identify:
   - exact file
   - exact change
   - why it is needed
   - verification command or Unity operation
   - expected result
   - rollback if it fails
5. If information is missing, list the missing information instead of inventing it.
6. Do not claim a fix works without compilation or test evidence.
7. If the error is likely caused by asmdef, namespace, missing using,
   Unity API version, test assembly reference, or missing .meta,
   explicitly say so.
8. Output Markdown only.

Current task:
{task}

Relevant files and logs:
{''.join(source_parts)}
"""

    api_key = os.environ.get("DEEPSEEK_API_KEY")
    if not api_key:
        print("DEEPSEEK_API_KEY is not set.")
        sys.exit(1)

    payload = {
        "model": "deepseek-chat",
        "messages": [
            {
                "role": "system",
                "content": "You are a senior Unity test architect. Prefer minimal, verifiable changes and explicit failure handling."
            },
            {
                "role": "user",
                "content": prompt
            }
        ],
        "temperature": 0.15,
        "max_tokens": 5000
    }

    req = urllib.request.Request(
        API_URL,
        data=json.dumps(payload).encode("utf-8"),
        headers={
            "Content-Type": "application/json",
            "Authorization": f"Bearer {api_key}"
        },
        method="POST"
    )

    try:
        with urllib.request.urlopen(req, timeout=120) as response:
            result = json.loads(response.read().decode("utf-8"))
    except urllib.error.HTTPError as e:
        print(f"HTTP {e.code}")
        print(e.read().decode("utf-8", errors="replace"))
        sys.exit(2)

    print(result["choices"][0]["message"]["content"])

if __name__ == "__main__":
    main()

