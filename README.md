<div align="center">

<img src="docs/icon.png" width="96" alt="Prompt Untangler icon: a ball of tangled thread with two eyes">

# Prompt Untangler

### Copy a messy prompt, press a shortcut, paste a clear one.

A free, open-source prompt improver for Mac and Windows, and a plugin for Claude Code.<br>
Use it with Claude, ChatGPT, Cursor or any app you can copy from. It runs on your Claude Code login, with no API key.

[![Latest release](https://img.shields.io/github/v/release/hacagahasanli/prompt-untangler?label=release&color=d9822b)](https://github.com/hacagahasanli/prompt-untangler/releases/latest)
[![Build](https://github.com/hacagahasanli/prompt-untangler/actions/workflows/build.yml/badge.svg?branch=main)](https://github.com/hacagahasanli/prompt-untangler/actions/workflows/build.yml)
[![MIT license](https://img.shields.io/github/license/hacagahasanli/prompt-untangler?color=555)](LICENSE)

**[Download for Mac](https://github.com/hacagahasanli/prompt-untangler/releases/latest/download/PromptUntangler-mac.zip)** · **[Download for Windows](https://github.com/hacagahasanli/prompt-untangler/releases/latest/download/PromptUntangler.exe)** · **[Claude Code plugin](#claude-code-plugin)** · **[Examples](docs/examples.md)**

<a href="https://hacagahasanli.github.io/prompt-untangler/"><img src="docs/demo.gif" width="100%" alt="A misspelled one-line request for a funny game video is copied. In the strip at the top of the screen, Reels and Boost are picked. The prompt is untangled and pasted, and the clip Claude made from it plays beside it."></a>

<sub>The strip is a real run at real speed, and the clip is what Claude made from exactly that prompt, with the game to hand. The text box is an illustration, and making the clip took Claude about 12 minutes. Click for the full-quality video.</sub>

**English** · [Azərbaycanca](README.az.md)

</div>

## Try it in a minute

Already in Claude Code? Two commands, on Mac, Windows or Linux:

```bash
claude plugin marketplace add hacagahasanli/prompt-untangler
```

```bash
claude plugin install prompt-untangler@prompt-untangler
```

Then type `/untangle` and your messy draft. If you like what comes back, [get the app](#install): it is faster and works outside Claude Code too.

## Before and after

<img src="docs/before-after.jpg" width="100%" alt="Two browser shooters built by Claude from the same request, each with a rifle in hand and one soldier about six metres ahead. Left, from the plain prompt: painted-looking houses, a plastic-looking gun, clay-like hands. Right, from the untangled prompt: a narrow street of stained plaster and cobbles with ivy, a dark steel rifle, and a large soldier with helmet, vest and knee pads aiming back.">

<img src="docs/battle.webp" width="100%" alt="The untangled game in motion: the rifle drops and swings while running, two soldiers are shot and fall to the ground, then the player is hit and sees the street from the ground.">

<sub>Real screenshots and play from two games Claude Opus 5.6 built from these two prompts, one build each, working alone; I set up the moments. I had tuned the rules on this very request, through several earlier builds, so take it as a good case, not an average. The plain game took about 75 minutes and has grenades; the untangled one took about an hour and three quarters and has none. [What is weak, and who made the models](docs/examples.md#gaming-blueprint-with-both-games).</sub>

You copy this:

> make me a game like cs go in the browser, realistic graphics like the real one, guns too, bots r fine

11 seconds later you paste this (*Gaming*, *Blueprint*; shortened, here is [the full run](docs/examples.md#gaming-blueprint-with-both-games)):

> Build me an original tactical first-person shooter that runs in the browser, with the tension of CS:GO and graphics that look real. […]
>
> 1. **Movement and gunplay:** […] The first bullet is exact, then the spray climbs in a learnable pattern. […]
> 2. **Gun and hands:** a freely licensed real model with dark grey metal, bevelled edges and wear only where hands rub. […]
> 4. **People and light:** […] about 1.85 m tall, with helmet, plate carrier and pouches. With a 75-degree horizontal view, they fill a fifth of the screen height at 10 m. […]
> 5. **Motion and death:** running swings the lowered gun several centimetres while the horizon stays steady. Bodies fall along the shot as ragdolls and the weapon drops beside them. […]
>
> […] Compare screenshots from the player's eye with real photos, fix the biggest difference first, and do at least three rounds. […]

"Realistic graphics" gives an AI nothing to build, so it draws everything itself. The untangled prompt says where the real thing comes from, how big it is on the screen and how it moves.

[More unedited runs](docs/examples.md): a trip, an apology email, a coffee shop page, and a game clip with the video that came out of it.

## Why it is different

- **It works everywhere, not in one chat box.** Copy, shortcut, paste. A thin strip at the top of the screen shows the prompt taking shape and never takes focus from what you are typing in.
- **It finds the category itself.** *Auto* reads your draft and decides whether it is about a game, a video, software or text, so you don't have to set anything.
- **It speaks your trade.** In *Gaming*, "the enemy hits out of nowhere" becomes a missing *telegraph*. In *Development*, "two clicks send two orders" becomes a *double submit*. There are categories for game videos (*Reels*) and *Copywriting* too.
- **It can hand the whole game over.** *Autopilot* writes a prompt that gives the AI the decisions, a bar it can see in play, and a loop of playing and fixing until the game gets there.
- **You decide how far it goes.** *Fix* only makes your words clear. *Boost* writes your own idea at full power. *Invent* brings ideas of its own. *Blueprint* takes "a game like CS:GO" apart and asks for each part by name: how you stop, how the spray climbs, what the bots may know.
- **It knows when to stay small.** A big idea gets a full prompt; a short question stays a short question.
- **Any language in.** Write the draft in the language you think in, and get the prompt in that language or in English.
- **Your exact bits stay exact.** Code blocks go back untouched, and passwords and keys it recognises are hidden before anything is sent.

All shortcuts, categories and settings are in the [guide](docs/guide.md).

## Does it really help?

Sometimes a lot, and not always. While writing the rules I gave Claude the raw draft and the untangled prompt for the same job, let it build both, and had a second Claude pick the better result without knowing which was which:

| The job | Untangled prompt preferred |
| --- | --- |
| Two web pages (a barber, a habit app) | 4 of 4 |
| A clip from a rally game | 2 of 2 |
| A clip from a zombie game | 2 of 2 |
| A funny clip from a cat game, five versions of the rules | **0 of 10** |

These are small tests: one result per prompt, shown to the judge in both orders, with Claude as the judge and no real audience. Some rules changed slightly afterwards. For the cat clip, the raw draft simply left Claude to find a better joke. The [examples page](docs/examples.md) has unedited runs, so you can judge for yourself.

## Install

On both systems you need [Claude Code](https://code.claude.com/docs/en/setup), installed and signed in, with access to Claude Opus 5.6.

### Mac

For macOS 13 or later, on Apple silicon or Intel:

1. Download [PromptUntangler-mac.zip](https://github.com/hacagahasanli/prompt-untangler/releases/latest/download/PromptUntangler-mac.zip), unzip it and move the app to *Applications*.
2. Open it. It is not notarized by Apple, so macOS blocks it the first time. Go to **System Settings → Privacy & Security**, scroll down and choose **Open Anyway**.
3. A ball of thread appears at the top of your screen, and a second one among your menu bar icons opens the menu.

Would you rather not trust a download? Build it on your own Mac, with Apple's Command Line Tools (`xcode-select --install`):

```bash
git clone https://github.com/hacagahasanli/prompt-untangler.git && cd prompt-untangler && ./build.sh && open ~/Applications/PromptUntangler.app
```

### Windows

For 64-bit Windows 10 or 11:

1. Download [PromptUntangler.exe](https://github.com/hacagahasanli/prompt-untangler/releases/latest/download/PromptUntangler.exe) and put it where you want to keep it.
2. Open it. The file is not code-signed, so Windows may warn you: choose **More info**, then **Run anyway**.
3. Look for the ball of thread next to the clock. It may be behind the **^** arrow; drag it out to keep it in sight.

Rather build it yourself? With the [.NET 10 SDK](https://dotnet.microsoft.com/download), run `dotnet publish windows -c Release -o dist`.

### Claude Code plugin

The two commands are [above](#try-it-in-a-minute). A category and a strength may come before the draft:

```text
/untangle gaming boost a zombie game for 2 people on one phone
```

It shows you the prompt and waits; say "go" to have it carried out.

## Use

| | Mac | Windows |
| --- | --- | --- |
| 1. Copy your rough prompt | **⌘C** | **Ctrl+C** |
| 2. Call Prompt Untangler | **⌃⌥D** (Control + Option + D) | **Ctrl+Alt+D** |
| 3. When the thread smiles, paste | **⌘V** | **Ctrl+V** |

## Questions

**Can't I just ask Claude to improve my prompt?** Yes. This saves you the detour: no second chat, no copying back and forth, and the same careful rules every time.

**Does it work with ChatGPT, Gemini or Cursor?** Yes. The result is plain text that you paste wherever you like. Claude writes it, so you do need Claude Code.

**What does it cost?** The app is free. Each prompt counts towards your own Claude usage.

**How long does it take?** The runs on the [examples page](docs/examples.md) show their times. Long drafts and busy hours take longer.

**Why does my computer warn me?** The downloads are not signed with a paid Apple or Microsoft certificate. The code is all here, and you can [build it yourself](#install).

## Privacy

- It reads the clipboard only when you call it, and keeps no history on disk.
- Your draft goes to Claude through your own Claude Code login and counts towards your usage. Nothing goes to me.
- Passwords, tokens and keys it recognises are swapped for placeholders before sending and put back afterwards. The detection is pattern-based, so don't rely on it for everything.
- Text that a password manager marks as concealed is not read.
- Claude runs with no tools, so it can't open files or run commands.

## Make it better

- Got a draft that came out badly? [Show it to me](https://github.com/hacagahasanli/prompt-untangler/issues/new/choose) with the result. Those are the most useful reports.
- Is your trade missing? The rules live in one file, [`Sources/Rules.swift`](Sources/Rules.swift), shared by both apps and the plugin. [CONTRIBUTING.md](CONTRIBUTING.md) shows how to add a category.
- The Windows version has had little use on everyday PCs, so a short "it works" or "it doesn't" helps.

If it saves you a rewrite, **a star helps other people find it**. What changed in each version is in the [changelog](CHANGELOG.md).

## License

[MIT](LICENSE)
