# Systems
Code lives in Unity/Assets/PizzaHustle/Scripts.

| System (brief name) | Where | State |
|---|---|---|
| IngredientDatabase, RecipeDatabase | Core/Menu.cs | built, self-tested |
| OrderManager | Core/Orders.cs | built, self-tested |
| Pizza state (what was actually made) | Core/Pizza.cs | built, self-tested |
| QualityEvaluationSystem | Core/Quality.cs | built, self-tested |
| EconomyManager, CareerManager, SaveManager | Core/Career.cs | built, self-tested |
| PizzaPreparationController | App/App.cs, Dough.cs, Cheese.cs | dough, sauce, cheese, toppings built |
| OvenController | App/Oven.cs, App.cs | built |
| Slicing, Packaging controllers | App/ | not started |
| AudioManager | App/Sound.cs | first synth sounds |
| TutorialManager | App/ | hint line only |
| Customer, Equipment, Inventory, Employee, Restaurant, Event managers | Phase 2+ | not started |

Rule: Core never touches scenes or input, so it can be tested headless. Stations only write into the Pizza state; Quality only reads it.
Menu data is plain C# tables for now (one file, easy to edit); move to ScriptableObjects when art has to be attached per item.

## Prep controls
- Portion: tap a dough ball or a size button.
- Hands: drag outward from inside the dough; tap presses. Rolling pin: back and forth, makes thin crust.
- Past about 114% of the portion size, or one side yanked, it tears (at most 3).
- Sauce: tap the pan for a ladleful (half a medium), spread by dragging.
- Cheese: hold and move.
- The kitchen, textures and sounds are all made in code (no asset files yet).

## Toppings and oven
- Tap a pan, then tap or drag on the pizza. Take one off / Clear.
- Peel: drag up or Slide it in. Tap a baking pizza to take it out. No door.
- Heat (tap the upper knob): low/medium/high = 0.75/1/1.35 of normal speed.
- A tag under each pizza: baking (with bar), ready, overdone, burnt.
- Two slots. Start the next order while one bakes; a sign at the counter shows the oven and takes you there.

## Scoring
Weighted parts, each 0-1: ingredients, dough, sauce, cheese, topping spread, bake, slicing, box and extras, special instructions, time.
Poor < 50, Acceptable < 70, Good < 85, Excellent < 95, Perfect.

## Reused from Fade District (copied, never edited there)
Patterns: saves kept in memory during automated tests, code-synthesised sound, scripted build and self-test.
Pipeline: cloud-Mac TestFlight build (iphone.ps1 + ci/ios.yml).
