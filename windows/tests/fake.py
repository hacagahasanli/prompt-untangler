"""Stands in for Claude Code in the window test: same protocol, fixed answer, no account needed."""
import json, os, re, sys, time

sys.stdin.reconfigure(encoding="utf-8"); sys.stdout.reconfigure(encoding="utf-8", newline="\n")
line = sys.stdin.readline()
if not line: sys.exit()
draft = json.loads(line)["message"]["content"]
if draft.startswith("Before anything is written"): # Auto asks for the category first, then sends the draft for it
    time.sleep(0.5); word = os.environ.get("FAKE_SORT", "development")
    print(json.dumps({"type": "stream_event", "event": {"type": "content_block_delta", "delta": {"type": "text_delta", "text": word}}}), flush=True)
    print(json.dumps({"type": "result", "is_error": False, "result": word}), flush=True)
    line = sys.stdin.readline()
    if not line: sys.exit()
    draft = json.loads(line)["message"]["content"]
with open(os.path.join(os.environ["TEMP"], "fake-claude.json"), "w", encoding="utf-8") as f: json.dump({"args": sys.argv[1:], "draft": draft}, f)
answer = ("Build a landing page for my coffee shop that looks striking and unmistakably its own. ə ı ş ğ ✓\n\n"
          "Design:\n- Pick one clear visual idea and carry it through type, color, spacing and motion.\n- Design for the phone first.\n\n"
          "Menu:\n- Real page content, grouped by category, with names, short descriptions and prices.\n\n"
          "Table booking:\n- A short form: date, time, party size, name and contact. Show a clear confirmation after sending.\n\n"
          "Speed:\n- Opens quickly on mobile data, with no layout jumps.\n\n"
          "Choose the technology yourself, try it the way a customer would, and tell me what you couldn't test. " + " ".join(re.findall("⟦\\d+⟧", draft.split("<draft>")[1])))
def say(o): print(json.dumps(o, ensure_ascii=False), flush=True)
time.sleep(1)
for i in range(0, len(answer), 6):
    say({"type": "stream_event", "event": {"type": "content_block_delta", "delta": {"type": "text_delta", "text": answer[i:i + 6]}}}); time.sleep(0.03)
say({"type": "result", "is_error": False, "result": answer})
