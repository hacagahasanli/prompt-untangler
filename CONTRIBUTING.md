# Contributing

The most useful contribution is a draft that came out badly. [Open an issue](https://github.com/hacagahasanli/prompt-untangler/issues/new/choose) with the draft and the result; no code needed.

## Where things are

| | |
| --- | --- |
| `Sources/Rules.swift` | Everything Claude is told: the rules, the categories, the strengths. Both apps and the plugin use it. |
| `Sources/` | The Mac app (Swift, no dependencies) |
| `windows/` | The Windows app (C#, .NET 10, no packages) and its tests |
| `plugin/` | The Claude Code plugin. Generated: change `Rules.swift`, then run `python3 tools/plugin.py` |
| `tools/critic.py` | A second Claude that picks a result apart |

## Changing the rules

1. Build the Mac app (`./build.sh`) and run your draft through it: `echo "your draft" | ~/Applications/PromptUntangler.app/Contents/MacOS/PromptUntangler --fix --category gaming --strength boost`
2. Change the rule, build again, compare. One lucky result proves little: try a few drafts, among them a short question and a bug report, which should stay short.
3. Run `python3 tools/plugin.py`.

The Windows app reads `Rules.swift` with regular expressions, so keep the shape of the entries (`Category(id: …, name: …)`). The build checks that both apps send Claude the same text.

## Adding a category

Copy an existing `Category(...)`, give it a one-word name and a free letter as `key`. On the Mac, add the letter to `codes` in `Sources/Delegate.swift`. A good guide translates what people type into the trade's own words and says what that trade looks at. It doesn't add demands of its own.

## Pull requests

Small ones are easiest to say yes to. Say what changes for the person using it and how you tried it.
