# Pizza Hustle: overnight report (2026-12-28)

The kitchen prototype is now a career game you can play from busboy to franchise owner.

## Play it

Double-click `C:\GameDev\PizzaHustle\Builds\Windows\PizzaHustle.exe` (the normal game, new career), or run:

```powershell
Start-Process 'C:\GameDev\PizzaHustle\Builds\Windows\PizzaHustle.exe' -ArgumentList '-screen-width 1688 -screen-height 780 -screen-fullscreen 0'
```

**Developer test mode** (later stages, money, equipment, ownership) is only in the second build. Open it, then pick "Developer test mode" at the bottom of the main menu:

```powershell
Start-Process 'C:\GameDev\PizzaHustle\Builds\WindowsDev\PizzaHustle.exe' -ArgumentList '-screen-width 1688 -screen-height 780 -screen-fullscreen 0'
```

It uses its own save (`career-dev.json`), so your real career is not touched. The release build does not contain the developer code at all (checked in the compiled file).

## What to try first (about 15 minutes)

1. Start the campaign: meet Sal, wipe the table, fold boxes, learn the station, make your first cheese pizza.
2. Cut it (drag across, four times for eight slices), box it, stick the ticket on, hand it over.
3. Buy the second oven space ($35) and run two pizzas at once.
4. In the developer build: grant all equipment, or a restaurant, and look at the double-deck oven.

Controls are the same everywhere: tap and drag (mouse here, finger on a phone). `II` or Esc pauses.

## Fully working (exercised by the automated play-through or rule tests)

* **Whole order:** ticket, dough choice, stretching (hands or rolling pin, tearing), sauce (tomato, BBQ, buffalo), cheese, 11 toppings, half-and-half, oven, resting rack for pizzas that finish while the board is busy, slicing (wedges or squares), box or serving tray, sauce cup, ticket slip, hand over.
* **Scoring:** dough size and shape, crust, sauce, cheese, toppings and their spread (including the correct half), bake, slice count and evenness, box, time, special instructions.
* **Customers:** Delighted, Satisfied, Disappointed, Angry, Refused, with their own lines and drawn faces; tips; patience clocks and walkouts; beginners (chapters 1-2) are never refused.
* **Oven:** 1, 2 or 4 spaces with independent timers, heat dial, moving cooking meter (raw, baking, perfect, burnt), "PULL NOW" chime, overcook and burn warnings, browning, melting, steam turning to smoke, cooking continues while you prep.
* **Career:** 10 ranks from Busboy to Franchise owner, XP, wages, tips, promotion bonuses, stats.
* **Campaign:** 57 missions in 10 chapters: 50 pizza shifts and 7 jobs (talk, wipe, fold, learn the station, buy equipment, sign the lease). Missions are plain data in `Scripts/Core/Missions.cs`.
* **Recipes:** 12 plus half-and-half, unlocking by rank.
* **Equipment shop:** 19 items (ovens, preparation, tools, storage) with price, rank requirement and benefit.
* **Restaurant:** buy it, name it, 12 decor items, 6 staff roles with training, menu on/off for open shifts, daily profit and costs.
* **Extras:** 14 achievements, 3 repeating challenges, 12 shift events, open shifts, pause, settings, sound cues and kitchen hum, versioned save with backup.

## Partly done

* **Visible customisation:** the sign, neon, wall finish, box printing, mixer and oven changes show in the kitchen. Flooring, lighting, booths, tables, uniforms and arcade change only seats and charm; there is no dining room to look at yet.
* **Employees:** the kitchen assistant can stretch dough for you; the others change tips, patience, sales and costs. Nobody walks around.
* **Equipment visuals:** ovens (single, double deck, brick front) and the mixer. Other items work but look the same.
* **Custom pizzas:** orders vary (crust, amounts, well done, half-and-half); there is no recipe builder.
* **Tutorial:** mission briefings, hint line, size ring and topping counts for the first few pizzas; no step-by-step coach.
* **Food pictures:** cheese, crust, burnt and dough use your ChatGPT textures. Sauce and toppings are still painted by code (the images are not delivered yet).
* **Audio:** every sound is synthesised here. No music or recorded sounds.

## Planned, not started

More locations as places you can visit, a dining room, catering as its own mode, iPhone build and TestFlight.

## Tests actually run

* Rule tests (`test.ps1 -Core`), all pass: perfect and faulty pizzas, 300 random orders are all achievable, all 57 missions completed in a simulated perfect career, a second imperfect career, purchases, walkouts, challenges, save round trip, version-1 save, damaged save.
* Self-played game in the development build, all checks pass, at phone shape (1688x780) and iPad shape (1040x780): new career, menu and kitchen buttons really clickable, wipe, fold, station, first mission, two-pizza half-and-half shift, burnt and refused, thin crust, tearing, lease and naming, all equipment, four in the double deck, conveyor, save reload.
* **Whole-campaign play-through** (`test.ps1 -Campaign`): all 57 missions played in order through the real kitchen and the real report buttons, all pass with no errors. The test player stretches dough and spreads sauce and cheese by shortcut and cuts perfectly, so this proves there are no dead ends, not that the difficulty is right.
* Release build starts and runs for 20 seconds with no errors.

**Not tested:** a person playing it; sound by ear (muted in tests); any iPhone or touch screen; performance on a phone.

## Known issues and things to judge

* Timings (customer patience, time goals, the 25-second bake) and prices are my estimates. They need your play-test.
* Many later shifts differ only in their tickets, goal and event. Expect repetition; tell me where it drags.
* The starter oven now has one space (your brief asked for that); the two-space oven you approved is the $35 upgrade.
* Leaving a shift from pause keeps served pizzas and tips but loses that shift's wage.
* See `docs/KNOWN_ISSUES.md`.

## Missing artwork

Listed with file names and sizes in `C:\VicBuiltThis-Collab\PizzaHustle\ASSET_REQUESTS.md` (R1 toppings and sauce, R2 portraits and surfaces, R3 sounds).

## Where things are

* Screenshots: `docs/screenshots/` and the shared folder's `Screenshots/2026-12-28-career/`
* Economy: `docs/ECONOMY.md`
* Git: local commits only, nothing pushed. The state before tonight is commit `6db7d68`.

## Suggested next steps

1. Play it and tell me what feels slow, unfair or confusing.
2. Deliver the remaining food images.
3. Set up TestFlight and try it on your iPhone 13 (needs your Apple keys).
4. Then: dining room view, and more variety in later chapters.
