"""One fingerprint per category and strength of what the app would send to Claude. Nothing is sent.
Usage: python tools/requests.py <PromptUntangler or PromptUntangler.exe>   Run it on both systems and compare."""
import hashlib, subprocess, sys

for category in ("auto", "general", "gaming", "autopilot", "reels", "development", "copywriting"):
    for strength in ("fix", "boost", "invent", "blueprint"):
        out = subprocess.run([sys.argv[1], "--fix", "--dry", "--language", "same", "--category", category, "--strength", strength],
                             input="oyunçu tullanır, düşür".encode(), capture_output=True, check=True).stdout
        text = out.decode().replace("\r\n", "\n").strip()
        print(category, strength, len(text), hashlib.sha256(text.encode()).hexdigest()[:16], flush=True)
