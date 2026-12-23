#!/usr/bin/env python3
"""The critic: a separate Opus that attacks what Prompt Untangler writes, so Sources/Rules.swift can be improved.
Not part of the app. Usage: python3 tools/critic.py            (built-in drafts)
                            python3 tools/critic.py "my draft"  (one or more of your own)"""
import concurrent.futures as cf, json, os, subprocess, sys, time

APP = os.path.join(os.path.dirname(os.path.abspath(__file__)), "../build/PromptUntangler.app/Contents/MacOS/PromptUntangler")
DRAFTS = sys.argv[1:] or [
    "mene bir oyun duzelt cox maraqli olsun telefonda oynanilsin",
    "mene bir mobil app lazimdi musteriler ucun usta tapmaq olsun santexnik elektrik filan bolt kimi tez cagirilsin birde ustalarin reytinqi olsun",
    "excel faylim var satislar aylar uzre mene analiz ele hansi mehsul satilmir niye bosa gedir pul rehbere gosterecem",
    "eminsen her yerde isleyir ? kohne endpointler nece",
]
RULE = """You are a harsh critic of prompts. You get a user's rough draft and the prompt a tool wrote from it for a top AI assistant.
Imagine the assistant follows it literally. Report what would make the result mediocre or wrong: lost or changed requests, invented requirements or facts,
vague lines, padding, unnatural language. Judge as a specialist in that field. Do not praise. "rule_fix": one general instruction that would have prevented
the worst problem, or empty if nothing serious. Write in the language of the draft."""
SCHEMA = {"type": "object", "required": ["score", "problems", "rule_fix"], "properties": {
    "score": {"type": "integer", "minimum": 1, "maximum": 10}, "problems": {"type": "array", "maxItems": 4, "items": {"type": "string"}}, "rule_fix": {"type": "string"}}}

def review(draft):
    t = time.time()
    prompt = subprocess.run([APP, "--fix"], input=draft, capture_output=True, text=True).stdout.strip()
    took = time.time() - t
    r = subprocess.run(["claude", "-p", f"<draft>{draft}</draft>\n<prompt>{prompt}</prompt>", "--model", "claude-opus-5-6", "--effort", "medium", "--system-prompt", RULE,
                        "--tools", "", "--strict-mcp-config", "--setting-sources", "", "--no-session-persistence", "--output-format", "json", "--json-schema", json.dumps(SCHEMA)],
                       capture_output=True, text=True, stdin=subprocess.DEVNULL)
    return draft, prompt, took, json.loads(r.stdout)["structured_output"]

with cf.ThreadPoolExecutor(2) as pool:  # more at once slows every request down
    for draft, prompt, took, c in pool.map(review, DRAFTS):
        print(f"\n=== {draft}\n{prompt}\n\n[{took:.1f} s, {len(prompt.split())} words] score {c['score']}/10")
        for p in c["problems"]: print("  -", p)
        if c["rule_fix"]: print("  rule:", c["rule_fix"])
