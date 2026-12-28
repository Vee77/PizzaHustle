# Systems

Code lives in `Unity/Assets/PizzaHustle/Scripts`. `Core` never touches scenes or input, so it is tested headless.

| Area | Files |
|---|---|
| Numbers, recipes, tickets | Core/Menu, Recipes, Orders |
| What was made and how it is judged | Core/Pizza, Quality |
| Shift, customers, events | Core/Shift, Customers, Events |
| Career, save, shop, restaurant, achievements | Core/Career, Shop, Restaurant, Achievements |
| Campaign data | Core/Missions |
| Kitchen flow, oven, finishing, chores | App/App, Finishing, Chores, Steam, Oven, Dough, Cheese, Toppings, Kitchen |
| Screens | App/Screens (page builder), Menus, Hud, Portraits |
| Sound | App/Sound |
| Development builds only | App/DevMode, AutoTest |

## Adding content
* Recipe: one line in `Recipes.All`.
* Mission: one `S(...)` line in `Missions.Build`. Order spec: `recipe@size,thin,well,xc,lc,nc,xs,ls,ns,xt,lt,sq,4,6,8,dine,cup`, `half:a+b`, or `*` for random.
* Equipment: one line in `Shop.All` and its effect in `Shop.PerksOf`.
* Save: only ever add fields to `SaveData`, so old saves keep loading.

## Controls
* Dough: tap a ball; drag outward to stretch, tap to press; rolling pin makes thin crust.
* Sauce: tap the pan for a ladle, drag to spread. Cheese: hold and move.
* Toppings: pick a pan or a chip, tap or drag.
* Oven: drag up or "Slide it in"; tap a pizza to take it out; tap the upper knob for heat.
* Slicing: drag straight across. Boxing: buttons.

## Testing
`test.ps1` runs rule tests, builds the development player and plays it. `-Core` rules only, `-NoBuild` replay, `-Release` the player's build, `-Campaign` plays all missions through the kitchen (about half an hour at most).

## Reused from Fade District (copied, never edited there)
Code-synthesised sound, scripted build and self-test. The cloud-Mac TestFlight pipeline is iphone.ps1 + ci/ios.yml (bundle id com.pizzahustle.career, iPhone only); needs a GitHub remote with APPLE_KEY, APPLE_KEY_ID and APPLE_ISSUER_ID secrets.
