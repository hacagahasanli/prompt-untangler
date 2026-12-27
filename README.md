<div align="center">

<img src="docs/icon.png" width="96" alt="Prompt Untangler icon: a ball of tangled thread with two eyes">

# Prompt Untangler

### Copy a messy prompt, press a shortcut, paste a clear one.

A tiny app for Mac and Windows that turns rough notes into a prompt an AI assistant can act on.<br>
It works with any app you can copy from, and runs on the Claude Code login you already have. No API key.

[![Latest release](https://img.shields.io/github/v/release/hacagahasanli/prompt-untangler?label=release&color=d9822b)](https://github.com/hacagahasanli/prompt-untangler/releases/latest)
[![Build](https://github.com/hacagahasanli/prompt-untangler/actions/workflows/build.yml/badge.svg?branch=main)](https://github.com/hacagahasanli/prompt-untangler/actions/workflows/build.yml)
[![MIT license](https://img.shields.io/github/license/hacagahasanli/prompt-untangler?color=555)](LICENSE)

**[Download for Mac](https://github.com/hacagahasanli/prompt-untangler/releases/latest/download/PromptUntangler-mac.zip)** · **[Download for Windows](https://github.com/hacagahasanli/prompt-untangler/releases/latest/download/PromptUntangler.exe)** · **[Use it inside Claude Code](#claude-code-plugin)** · **[Examples](docs/examples.md)**

<a href="https://hacagahasanli.github.io/prompt-untangler/"><img src="docs/demo.gif" width="100%" alt="A misspelled one-line request for a funny game video is copied. In the strip at the top of the screen, Reels and Boost are picked. The prompt is untangled and pasted, and the clip Claude made from it plays beside it."></a>

<sub>The strip is a real run at real speed, and the clip is what Claude made from exactly that prompt, with the game to hand. The text box is an illustration, and making the clip took Claude about 12 minutes. Click for the full-quality video.</sub>

**English** · [Azərbaycanca](README.az.md)

</div>

## Before and after

You copy this:

> make me landing pgae for my coffe shop, menu n table booking, shud look sick not like a template, fast on phone

You paste this (*Development*, *Boost*, shortened; [the full run](docs/examples.md#development-boost)):

> Build a landing page for my coffee shop where someone standing on the street with a phone can read the menu and book a table in under a minute.
>
> The look: the page is the shop's order slip. On a phone, the first screen is a pale oat-coloured slip with the shop name in huge condensed letters running edge to edge, today's opening hours under it, the first menu lines already visible, and one cobalt "Book a table" button within thumb reach. […]
>
> It must not become a full-screen latte photo with a centred slogan, three equal cards, or fake paper texture. […]
>
> Choose the stack, tell me how to open it, and go through a full booking at phone size before handing it over. Say plainly where bookings go and what still needs connecting.

[More examples](docs/examples.md): a trip, an apology email, a game, and a game clip with the video that came out of it.

## What it does

- **Finds the goal behind the draft.** It writes down what a good result looks like, how it should arrive and how to check it. Big ideas get a full prompt; a short question stays a short question.
- **Speaks your field.** Tell it you work in gaming, game videos, development or copywriting, and the prompt uses the words of that trade: "the enemy hits out of nowhere" becomes a missing *telegraph*, "two clicks send two orders" becomes a *double submit*. Drafts about something else are written as usual.
- **Goes as far as you want.** A slider decides how much it adds: *Fix* only makes your words clear, *Boost* writes your own idea at full power, *Invent* brings ideas of its own.
- **Stays out of your way.** A thin strip hangs from the top centre of the screen and never takes focus, so you can keep typing underneath.
- **Always there, as small as you like.** It stays at the top on every Mac Space, Windows desktop and full-screen app. Shrink it and only a tiny ball of thread is left at the top edge: in the menu bar on a Mac, hugging the camera notch if you have one.
- **Shows its work.** A small ball of thread untangles as your prompt takes shape. Click the text to read all of it, or press stop at any time; your original stays on the clipboard.
- **Writes in your language, or in English.** Write the draft in whatever language you think in, and choose the output in the menu.
- **Keeps the exact bits exact.** Code blocks and pasted blocks go back untouched. If a link or an @mention gets lost, it tries once more, then leaves your text alone.
- **Can paste for you.** Optional and off by default. It skips pasting if you typed or clicked in the meantime.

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

The same rules without the app, on any system that runs Claude Code, Linux included:

```bash
claude plugin marketplace add hacagahasanli/prompt-untangler && claude plugin install prompt-untangler@prompt-untangler
```

Then type `/untangle` and your draft. A category and a strength may come first:

```text
/untangle gaming boost a zombie game for 2 people on one phone
```

It shows you the prompt and waits; say "go" to have it carried out. The app is faster and works outside Claude Code too.

## Use

| | Mac | Windows |
| --- | --- | --- |
| 1. Copy your rough prompt | **⌘C** | **Ctrl+C** |
| 2. Call Prompt Untangler | **⌃⌥D** (Control + Option + D) | **Ctrl+Alt+D** |
| 3. When the thread smiles, paste | **⌘V** | **Ctrl+V** |

### Pick your category

*General* suits any topic. To change it:

| | Mac | Windows |
| --- | --- | --- |
| Set the one you use most | App icon → *My category* | App icon → *My category* |
| Gaming, for one prompt | **⌃⌥G** | **Ctrl+Alt+G** |
| Reels, for one prompt | **⌃⌥R** | **Ctrl+Alt+R** |
| Development ("build"), for one prompt | **⌃⌥B** | **Ctrl+Alt+B** |
| Copywriting ("write"), for one prompt | **⌃⌥W** | **Ctrl+Alt+W** |

You can also click the category in the strip and pick another. That one stays, and a prompt you haven't replaced on the clipboard is written again for it. If a prompt came out in the wrong category, pressing another category's shortcut rewrites it too.

### Set the strength

Click the category in the strip and drag the slider. *Fix* is the default.

| | What you get |
| --- | --- |
| **Fix** | Your words, made clear. It adds nothing you didn't ask for. |
| **Boost** | Your own idea, written at full power: vague words become exact pictures, and gaps in the idea get filled. |
| **Invent** | All of that, plus one central idea and a few smaller ones of its own. The smaller ones sit in a separate list, so you can strike any of them. |

It stays where you leave it, for every category, and a prompt you haven't replaced on the clipboard is written again. You'll also find it in the menu under *Strength*. At any strength, short questions stay short and bug reports get no ideas.

In **Gaming**, *Boost* and *Invent* also direct the picture. "Make it look real" gives an AI nothing to do, so the prompt describes one key frame and names the techniques that build it, each with what you should see: "a *normal map* presses the tyre tracks into the snow", "*planar reflection* turns the lake into a mirror". It covers shapes, surfaces, light, water, effects, camera, animation, impact, sound and interface.

**Reels** is for game videos. A plot written by someone who has never seen your game makes a dull clip, so the prompt has Claude play it first, find what is tense or funny in its own rules, and build the clip on that: what the first frame shows, what is held back, how it ends. It also covers cuts from footage you have, shots for an AI video generator, shot lists and store pictures.

In **Development**, a draft about a page or a screen gets a designer's eye: the finished first screen in one sentence, then the type, colour, layout and motion that build it. Backend work and bugs are left alone.

What *Invent* made of "a small cat pushes everything off the shelves before its owner gets home, the more the better, make it funny" (translated from an Azerbaijani run):

> The cat is small and can't reach the top shelves, so it climbs on what it has already knocked down to push off what is higher up. The more the house falls apart, the higher the cat gets.

### Everything else

| To | Do this |
| --- | --- |
| Stop | Press the shortcut again, or the ■ button |
| Read the whole prompt | Click the text or ⌄ |
| Make it small, or bring it back | Press –, or click the small ball. It remembers the size |
| Start again after stopping | Press ↻ |
| Get your original text back | App icon → *Copy my original text* |
| Show it only while it works | App icon → turn off *Always keep at the top* |
| Change the output language, turn on pasting, open at login | App icon |

The app icon is in the menu bar on a Mac and next to the clock on Windows.

On a Mac it also works from a terminal:

```bash
echo "make me a todo app but nice" | ~/Applications/PromptUntangler.app/Contents/MacOS/PromptUntangler --fix --category development --strength boost
```

## Videos

**[▶ Watch the demo (31 seconds)](https://hacagahasanli.github.io/prompt-untangler/)** · [Download it](https://github.com/hacagahasanli/prompt-untangler/raw/main/docs/demo.mp4)

**[▶ The game clip from the demo, with sound (16 seconds)](https://hacagahasanli.github.io/prompt-untangler/reel.mp4)** · [The prompt behind it](docs/examples.md#reels-boost)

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

- Drafts are limited to 20,000 characters.
- The Windows version is new. It is tested automatically on a Windows server, with a stand-in for Claude, and has had little use on everyday PCs. If something is off, please open an issue.
- Automatic pasting is new too. In a terminal it pastes only into a Claude Code window. On a Mac it needs the Accessibility permission, and macOS may ask again after an update.
- If another app already uses a shortcut, use the app icon instead. On Windows, a category shortcut is left out when your keyboard types a character with it (AltGr); the menu shows which ones are on.
- **To update on a Mac:** quit Prompt Untangler from its menu, then replace the app with the new one, or run `git pull && ./build.sh` if you built it.
- **To update on Windows:** quit it, then replace the exe with the new one.
- **To uninstall:** turn off *Open at login*, quit it, and delete the app or the exe. On Windows, also delete `%LOCALAPPDATA%\PromptUntangler`.

## Make it better

Got a draft that came out badly? [Show it to me](https://github.com/hacagahasanli/prompt-untangler/issues/new/choose) with the result. Those are the most useful reports.

The writing rules, the categories and the strengths live in one file, [`Sources/Rules.swift`](Sources/Rules.swift), shared by both apps and the plugin. Adding a category for your own trade is a good first change: [CONTRIBUTING.md](CONTRIBUTING.md) shows how. What changed in each version is in the [changelog](CHANGELOG.md).

If Prompt Untangler saves you a rewrite, a star helps other people find it.

## License

[MIT](LICENSE)
