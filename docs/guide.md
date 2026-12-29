# Guide

Everything the app can do. For a quick start, see the [README](../README.md).

## The three steps

| | Mac | Windows |
| --- | --- | --- |
| 1. Copy your rough prompt | **⌘C** | **Ctrl+C** |
| 2. Call Prompt Untangler | **⌃⌥D** (Control + Option + D) | **Ctrl+Alt+D** |
| 3. When the thread smiles, paste | **⌘V** | **Ctrl+V** |

### Pick your category

You don't have to. *Auto* reads the draft, picks one of the categories below, and the strip shows which one it took. That costs about a second. If you always do the same kind of work, or Auto gets one wrong, choose yourself:

| | Mac | Windows |
| --- | --- | --- |
| Set the one you use most | App icon → *My category* | App icon → *My category* |
| Gaming, for one prompt | **⌃⌥G** | **Ctrl+Alt+G** |
| Autopilot, for one prompt | **⌃⌥A** | **Ctrl+Alt+A** |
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
| **Blueprint** | For "a game like CS:GO" or "an app like Notion". It works out what makes the model you named work, and asks for it part by part, in the order to build them, each with what you should see when it is right. It adds no twist of its own. |

It stays where you leave it, for every category, and a prompt you haven't replaced on the clipboard is written again. You'll also find it in the menu under *Strength*. At any strength, short questions stay short and bug reports get no ideas.

In **Gaming**, everything above *Fix* also directs the picture. "Make it look real" gives an AI nothing to do, so the prompt describes one key frame and names the techniques that build it, each with what you should see: "a *normal map* presses the tyre tracks into the snow", "*planar reflection* turns the lake into a mirror". It covers shapes, surfaces, light, water, effects, camera, animation, impact, sound and interface.

**Autopilot** is for handing a game over. The prompt gives the AI the decisions (rules, balance, controls, look), a bar it can see in play, and a loop: play it as a stranger would, fix what hurts most, play again, take back what got worse. For the decision the game stands on it has two or three rough versions built and keeps the best. Publishing, spending and permanent deletion stay with you. Bugs and questions stay short. It asks for much more work, so the AI takes longer and uses more of your limits.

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

## Good to know

- Drafts are limited to 20,000 characters.
- The Windows version is new. It is tested automatically on a Windows server, with a stand-in for Claude, and has had little use on everyday PCs. If something is off, please open an issue.
- Automatic pasting is new too. In a terminal it pastes only into a Claude Code window. On a Mac it needs the Accessibility permission, and macOS may ask again after an update.
- If another app already uses a shortcut, use the app icon instead. On Windows, a category shortcut is left out when your keyboard types a character with it (AltGr); the menu shows which ones are on.
- **To update on a Mac:** quit Prompt Untangler from its menu, then replace the app with the new one, or run `git pull && ./build.sh` if you built it.
- **To update on Windows:** quit it, then replace the exe with the new one.
- **To uninstall:** turn off *Open at login*, quit it, and delete the app or the exe. On Windows, also delete `%LOCALAPPDATA%\PromptUntangler`.
