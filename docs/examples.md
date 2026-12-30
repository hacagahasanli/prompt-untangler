# Examples

Real runs of the app (1.5.0, 1.7.0 for the first Blueprint one, and a test build of 1.8.0 for the last): the draft as it was typed, and the first result exactly as the app gave it. Nothing was picked from several tries or edited. Yours will differ, because Claude writes each one anew.

- [General, Fix](#general-fix): a trip with parents
- [Copywriting, Fix](#copywriting-fix): an apology to customers
- [Reels, Boost](#reels-boost): a funny clip from a game, and the clip
- [Development, Boost](#development-boost): a coffee shop page
- [Gaming, Boost](#gaming-boost): a snowball game
- [Gaming, Blueprint](#gaming-blueprint): a game like CS:GO

## General, Fix

```text
plan 3 days in tbilisi w my parents they cant walk much, budget small
```

4.9 seconds later:

> Plan a 3-day trip to Tbilisi for me and my parents. They can't walk much and our budget is small, so the days should feel relaxed and still show us the best of the city.
>
> Pace and walking:
> - Two or three main stops a day, grouped by area, with a proper sit-down break between them.
> - For each stop, say roughly how much walking is involved and warn about stairs, steep hills or cobblestones. Where a famous place is hard to reach, give the easiest way up or a similar place that is easier.
> - Say how we get from door to door each time, choosing a taxi over public transport when it saves my parents real effort.
>
> Budget:
> - Put free and cheap sights first, and suggest affordable places to eat close to each stop.
> - Give approximate costs in lari per day for the three of us, plus a 3-day total without flights and hotel.
> - Recommend which area to stay in so that we walk less and spend less on taxis.
>
> Format:
> - A simple morning, afternoon and evening schedule for each day that I can follow on my phone.
> - One easy swap per day in case of bad weather or tired legs.
>
> Mark any prices or opening hours I should check before going.
>
> Before you start, ask me: what month are we going, and what is our total budget?

## Copywriting, Fix

```text
email to customers our app was down 2 hrs yesterday, say sorry, not too corporate
```

4.5 seconds later:

> Write an email to our customers apologizing for yesterday's outage: our app was down for 2 hours. After reading it, they should know what happened, feel that we take it seriously, and not feel they've been handed a PR statement.
>
> How it should read:
> - Open with the apology and the fact itself: the app was down for 2 hours yesterday. No warm-up before it.
> - Conversational voice, like one person at the company writing to one customer. Plain words, short sentences, no stock phrases such as "we apologize for any inconvenience" or "we value your business".
> - Own it: say what it meant for someone trying to use the app, without excuses, downplaying or drama.
> - Keep it short enough to read in under a minute, and don't turn it into a sales message.
>
> Facts:
> - Don't invent the cause, the fix, compensation or promises about the future. Where one of these would belong, leave a marked gap such as [cause in one plain sentence], and make sure the email still reads well if I delete it.
>
> Give me one finished email with a clear, honest subject line, ready to paste.

## Reels, Boost

```text
make a short vid of my cat game for reels, shud be funny so ppl share it
```

6 seconds later:

> Make a short vertical video of my cat game for Reels, funny enough that someone sends it to a friend with "this is literally your cat".
>
> Find the joke in the game first:
> - Play it to the end. Note what the player does every second, which rule makes it tense or silly, and the most ridiculous thing the cat can really do or suffer in it.
> - From that, write three clips in one sentence each and build the one a stranger would forward. The laugh has to come from this game's own rules, not from a meme pasted on top.
>
> Shape:
> - First second: the cat is already mid-trouble, big in frame, with one short line that tells a stranger what is at stake.
> - One joke for the whole clip, but every two seconds a new place, shot size or worse result, each one the same act grown bigger.
> - One running device that keeps score of the disaster, readable on mute, and whose last use is the punchline.
> - Hold the biggest disaster until the last third. Go still and silent for a beat just before it, let the cat's reaction sit for a moment after, then cut so the last frame loops into the first.
>
> Capture:
> - Stage it in the real game with scripted input: HUD and cursor hidden, camera close and low at cat height, the coming danger visible in the same shot.
> - Use the game's own sounds, close and dry, with the hits on the beat. Any music must be free to use.
> - Keep text and the cat's face clear of the top 15%, bottom 35% and right 18%.
>
> Give me one finished MP4: 1080x1920, H.264 with sound, 60 fps if the game runs that fast. Before handing it over, check the first frame at phone size, then watch it all muted. If the joke doesn't land without sound, change the opening or the staging, not the effects.

Claude got exactly this prompt, the game (a small three.js game made for this test) and tools to film it. About 12 minutes later:

<a href="https://hacagahasanli.github.io/prompt-untangler/reel.mp4"><img src="reel.png" width="100%" alt="Four moments of the clip: owner home in 12 seconds; the cat knocks things over while a counter reads Blamed on the dog; Grandma's vase; the owner in the door saying: We don't have a dog."></a>

[Watch it with sound (16 seconds)](https://hacagahasanli.github.io/prompt-untangler/reel.mp4). It is not perfect: the vase bounces instead of breaking, and the dog is Claude's joke, not a rule of the game.

## Development, Boost

```text
make me landing pgae for my coffe shop, menu n table booking, shud look sick not like a template, fast on phone
```

6.9 seconds later:

> Build a landing page for my coffee shop where someone standing on the street with a phone can read the menu and book a table in under a minute.
>
> The look: the page is the shop's order slip. On a phone, the first screen is a pale oat-coloured slip with the shop name in huge condensed letters running edge to edge, today's opening hours under it, the first menu lines already visible, and one cobalt "Book a table" button within thumb reach.
>
> - Type: a condensed display face against a quiet text face, at least 5:1 in size; prices in tabular figures, aligned right like a till receipt.
> - Colour: oat ground, dark roast brown text, cobalt only for things you can tap.
> - Menu: real text, grouped by drink and food, one signature drink breaking the grid at triple size with a code-drawn SVG of its layers (espresso, milk, foam) in true proportion.
> - Booking: date, time, party size, name and phone fill in as lines on the slip. On confirm, the slip tears along its perforation and the stub stays as the confirmation. Errors say what to fix, beside the field.
> - Wide screen: menu on the left, the booking slip fixed on the right.
> - Motion: only the tear and small press responses, 150 to 300 ms, off with reduced motion.
>
> It must not become a full-screen latte photo with a centred slogan, three equal cards, or fake paper texture.
>
> Fast on mobile data: main content visible within 2 seconds on a mid-range phone, minimal JavaScript, no layout shift.
>
> Mark the name, menu, prices and hours as samples, easy to replace in one place. Choose the stack, tell me how to open it, and go through a full booking at phone size before handing it over. Say plainly where bookings go and what still needs connecting.

## Gaming, Boost

```text
3d game where u push snowballs down a hill, i want it more fun n satisfying
```

9.3 seconds later:

> I want my 3D game about pushing snowballs down a hill to be much more fun and satisfying. If a version already exists, play it first and build on it; otherwise make it from scratch.
>
> How it plays:
> - I start with a ball I can nudge with my hands, and by the bottom it is a house-sized monster shaking the hill.
> - The ball grows only from the snow it rolls over and leaves a bare strip behind it. Fresh snow is food, so the line I pick matters.
> - The core decision is when to let go. While I push, I can steer, but every metre makes the ball heavier and more stubborn. One last shove sends it off alone, and I watch what my aim was worth. Let go too early and it arrives small; hold on too long and it drags me along.
> - Whatever it hits sticks: fences, small trees, me. Lumps make it roll lopsided, so a greedy line is harder to control.
> - The peak is the crash at the bottom: a breath of silence, then a burst as big as the ball I grew.
>
> Look and feel:
> - The frame: a small pusher behind a huge ball, low orange sun, long blue shadows, the valley far below.
> - Vertex displacement carves a real groove behind the ball, with crumbled edges.
> - Subsurface scattering makes the ball's thin rim glow against the sun; a normal map keeps its surface packed and lumpy.
> - Snow particles spray from the contact point, thicker with speed and weight.
> - The pusher leans in with foot IK, boots slipping as the ball gets heavier.
> - The camera pulls back as the ball grows, and field of view widens slightly with speed.
> - Rolling sound drops from a soft crunch to a deep rumble. The final hit gets brief hit-stop, a low thud and a sharp crack.
>
> Get the push and release fun with plain shapes first, then add these layers one at a time, keeping it smooth and the slope readable. Choose the tools yourself, play full runs from top to bottom, fix what feels weak, and tell me how to start it and what you couldn't test.

## Gaming, Blueprint

The category was left on *Auto*, which chose *Gaming*.

```text
make me a game like cs go but in the browser, bots r fine, needs to feel right when u shoot
```

11.1 seconds later:

> Make me a round-based tactical FPS like CS:GO that runs in the browser, me and bot teammates against a bot team. The shooting has to feel right above all. You die once per round and then watch, so every corner is a decision; the bomb forces one side to move while the other waits; money makes a lost round hurt in the next one.
>
> Build in this order (numbers are starting values, tune them by playing):
>
> 1. Movement: quick acceleration, hard stops. Tapping the opposite key (counter-strafe) kills your speed almost instantly, and only then is the shot accurate. Walking is silent, running is heard.
> 2. Gunplay: hitscan rifle, exact first bullet when standing still, then a fixed spray pattern that climbs and swings sideways, so it can be learned. Running sprays wide. A rifle headshot kills or nearly kills.
> 3. Shot feedback: view punch, muzzle flash, tracers, bullet-hole decals that show the spray on the wall, and a sharp crack over a low thump. Headshots get their own unmistakable sound.
> 4. Map: one compact map, two bomb sites, a mid that connects them. Both teams reach the chokepoints at nearly the same moment; angles and cover make peeking a choice.
> 5. Bots: they know only what they see or hear, with reaction time and aim error. They hold angles, trade kills, plant, defuse and rotate on sound.
> 6. Rounds and economy: about 2 minutes a round, 40-second bomb with quickening beeps, buy time at spawn, kill rewards, a loss bonus. Pistol, SMG, rifle, sniper, armour, smoke and flash.
> 7. Look and sound: low sun with long shadows, baked ambient occlusion in corners, roughness and normal maps on worn plaster and concrete, dust in the light, players standing out clearly from walls. Footsteps change by surface and are placed in 3D.
>
> Use original names, map, models and sounds. Leave online multiplayer for later.
>
> Choose the tech yourself and give me the easiest way to open it. Finish and play each part before starting the next, checking screenshots from the player's view and keeping the frame rate steady. At the end, tell me what you couldn't test.

## Gaming, Blueprint, with both games

```text
make me a game like cs go in the browser, realistic graphics like the real one, guns too, bots r fine
```

10 seconds later:

> Make me a round-based tactical first-person shooter that runs in the browser: the tension of CS:GO, realistic graphics, me and bots against bots. You die once per round and then watch, so every corner is a decision; the bomb forces one side to move and the other to wait. It must be an original game with its own name, map, characters, sounds and art; nothing is taken from CS:GO.
>
> Build in this order; numbers are starting values, tune them by playing:
>
> 1. Gunplay: hitscan rifle, first bullet exact, then recoil climbs in a learnable pattern. Standing still is accurate, running is not; counter-strafing stops you almost at once. Test it on plain walls.
> 2. Rifle and hands: a free-licensed real model with thin barrel, stepped receiver, curved magazine and worn bevelled edges. Dark grey metal, gloves and sleeves in clearly different tones, never one brown lump. Own narrower camera, lower right, pointing at the crosshair; the hand really moves the magazine.
> 3. Place: one compact map, two bomb sites, a mid that links them, corners where teams meet seconds after the start. Scanned CC0 materials (Poly Haven, ambientCG), recessed doors, sills, cables, crates. Damage only at bases and corners, no empty streets.
> 4. People and light: Microsoft Rocketbox bodies in tactical gear, rifle shouldered, feet matching speed. Hazy HDRI sky with one matching sun, ambient occlusion, neutral tone mapping, readable shade; no orange grade or deep blue sky.
> 5. Bots: they know only what they see or hear, react with a human delay, hold angles, plant, defuse and trade kills.
> 6. Rounds: buy time, about two minutes, 40-second bomb; money carries over, so a loss hurts the next round.
> 7. Sound: positional footsteps by surface, silent when walking; gunshots muffled behind walls.
>
> Leave online play for later. Check and note every asset licence.
>
> Run and play each part before starting the next. Put screenshots from the player's eye beside real photos and fix the biggest difference first, at least three rounds, rifle first. Keep it smooth on an ordinary laptop. Finish with a link or one command that opens it, and tell me what you couldn't test.

<img src="before-after.jpg" width="100%" alt="Two browser shooters built by Claude from the same request, each with a rifle in hand and one enemy ahead. Left, from the plain prompt: painted-looking houses, a plastic-looking gun, clay-like hands. Right, from the untangled prompt: a street of scanned plaster, brick and asphalt, and a worn steel rifle held in fabric gloves.">

Claude Opus 5.6 built a game from the draft and another from this prompt. Each worked alone in an empty folder, once, with the same tools. I set up the same moment in both games for the pictures: a rifle in hand, one enemy ahead.

- **From the draft** (about 75 minutes): everything is drawn by code, with no scanned material or real model. It has seven guns, grenades and rounds that work, and it looks like a cartoon.
- **From the untangled prompt** (about two hours): scanned surfaces and a sky from Poly Haven, a real rifle model, Microsoft Rocketbox soldiers. It has only two guns and no grenades.

What is weak:

- One build each, on a request I had been tuning the rules with.
- In an earlier try, a note outside the prompt told Claude it may use free assets. With that hint, the plain draft gave a good-looking game too. Knowing where to look is most of the difference.
- The sky in the picture is blank white. The rules were changed afterwards to ask for a pale blue one; that change has not been built and compared.
- Nobody has judged how either game plays.

Assets in the right-hand game: AKM by LonesomeDucky (OpenGameArt, CC0), surfaces, props and sky from [Poly Haven](https://polyhaven.com) (CC0), hands from [WebXR Input Profiles](https://github.com/immersive-web/webxr-input-profiles) (MIT), people from [Microsoft Rocketbox](https://github.com/microsoft/Microsoft-Rocketbox) (MIT).
