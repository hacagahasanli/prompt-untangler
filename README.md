<div align="center">

<img src="docs/icon.png" width="96" alt="Prompt Untangler icon: a ball of tangled thread with two eyes">

# Prompt Untangler

### Copy a messy prompt, press ⌃⌥D, paste a clear one.

Prompt Untangler is a tiny Mac menu bar app that turns your rough notes into a prompt an AI assistant can act on.<br>
It works with any app you can copy from, and runs on the Claude Code login you already have.

<a href="https://hacagahasanli.github.io/prompt-untangler/"><img src="docs/demo.gif" width="100%" alt="A misspelled one-line request for a coffee shop page is copied. Prompt Untangler drops down from the top of the screen, untangles it, and a clear, structured prompt is pasted in its place."></a>

<sub>The Prompt Untangler window is a real run at real speed; the text box around it is an illustration. Click for the full-quality video.</sub>

**English** · [Azərbaycanca](README.az.md)

</div>

## Before and after

You copy this:

> make me landing pgae for my coffe shop, menu n table booking, shud look sick not like a template, fast on phone

You paste this (shortened, from the run in the video):

> Build a landing page for my coffee shop that looks striking and unmistakably its own, not like a template. Within the first few seconds on a phone, a visitor should feel what the place is like, and from there reach the menu or book a table without hunting for either.
>
> **Table booking:** A short form: date, time, party size, name and contact. Show a clear confirmation after sending and say exactly what to fix when something is wrong. […]
>
> Go through the page at phone size as a customer would, including a full booking, fix what feels weak, then tell me how to open it and what you couldn't test.

## What it does

- **Finds the goal behind the draft.** It writes down what a good result looks like, how it should arrive and how to check it. Big ideas get a full prompt; a short question stays a short question.
- **Stays out of your way.** A thin strip hangs from the top centre of the screen and never takes focus, so you can keep typing underneath.
- **Shows its work.** A small ball of thread untangles as your prompt takes shape. Click the text to read all of it, or press stop at any time; your original stays on the clipboard.
- **Writes in your language, or in English.** Write the draft in whatever language you think in, and choose the output in the menu.
- **Keeps the exact bits exact.** Code blocks and pasted blocks go back untouched. If a link or an @mention gets lost, it tries once more, then leaves your text alone.
- **Can paste for you.** Optional and off by default. It skips pasting if you typed or clicked in the meantime.

## Install

You need:

- macOS 13 or later
- [Claude Code](https://code.claude.com/docs/en/setup), installed and signed in, with access to Claude Opus 5.6
- Apple's Command Line Tools (`xcode-select --install`)

Then:

```bash
git clone https://github.com/hacagahasanli/prompt-untangler.git
cd prompt-untangler
./build.sh
open ~/Applications/PromptUntangler.app
```

A ball of thread appears in your menu bar. The app is compiled on your own Mac and copied to `~/Applications`.

## Use

1. Copy your rough prompt with **⌘C**.
2. Press **⌃⌥D** (Control + Option + D).
3. When the thread smiles, paste with **⌘V**.

| To | Do this |
| --- | --- |
| Stop | Press ⌃⌥D again, or the ■ button |
| Read the whole prompt | Click the text or ⌄ |
| Start again after stopping | Press ↻ |
| Get your original text back | Menu bar icon → *Copy my original text* |
| Change the output language, turn on pasting, open at login | Menu bar icon |

It also works from a terminal:

```bash
echo "make me a todo app but nice" | ~/Applications/PromptUntangler.app/Contents/MacOS/PromptUntangler --fix
```

## Videos

**[▶ Watch the demo (13 seconds)](https://hacagahasanli.github.io/prompt-untangler/)** · [Download it](https://github.com/hacagahasanli/prompt-untangler/raw/main/docs/demo.mp4)

<!-- VIDEOS: add new ones here, one line each:
**[▶ Title (length)](https://youtu.be/...)**
-->

Know someone who types prompts in a hurry? Send them the video, or share it on [X](https://twitter.com/intent/tweet?text=Copy%20a%20messy%20prompt%2C%20press%20a%20shortcut%2C%20paste%20a%20clear%20one.&url=https%3A%2F%2Fhacagahasanli.github.io%2Fprompt-untangler%2F) or [LinkedIn](https://www.linkedin.com/sharing/share-offsite/?url=https%3A%2F%2Fhacagahasanli.github.io%2Fprompt-untangler%2F).

## Privacy

- It reads the clipboard only when you call it, and keeps no history on disk.
- Your draft goes to Claude through your own Claude Code login and counts towards your usage. Nothing goes to me.
- Passwords, tokens and keys it recognises are swapped for placeholders before sending and put back afterwards. The detection is pattern-based, so don't rely on it for everything.
- Text that a password manager marks as concealed is not read.
- Claude runs with no tools, so it can't open files or run commands.

## Good to know

- It is Mac only for now, and drafts are limited to 20,000 characters.
- Automatic pasting needs the macOS Accessibility permission. This part is new and has had little testing. In a terminal it pastes only into a Claude Code window. After a rebuild, macOS may ask for the permission again.
- If another app already uses ⌃⌥D, call Prompt Untangler from the menu bar icon.
- **To update:** quit Prompt Untangler from its menu, then run `git pull && ./build.sh` and open it again.
- **To uninstall:** quit it and move `~/Applications/PromptUntangler.app` to the Trash.

## Make it better

The writing rules live in one file, [`Sources/Rules.swift`](Sources/Rules.swift). To see where they fall short, let a second Claude pick a result apart:

```bash
python3 tools/critic.py "your rough prompt"
```

Got a draft that came out badly? [Open an issue](https://github.com/hacagahasanli/prompt-untangler/issues/new) with the draft and the result. Those are the most useful reports.

If Prompt Untangler saves you a rewrite, a star helps other people find it.

## License

[MIT](LICENSE)
