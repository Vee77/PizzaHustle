# Original brief (2026-12-28, verbatim)

Pizza Hustle — Pizzeria Career Simulator
Master Game Design and Development Specification
1. Game vision
Develop an original, realistic 3D mobile pizzeria career simulator using Unity and C#.
The player begins as an inexperienced employee at a small neighborhood pizza restaurant and gradually develops their skills, earns money, purchases equipment, unlocks recipes, manages employees and eventually builds their own pizza restaurant empire.
The gameplay must be satisfying, addictive, tactile and rewarding.
This is not a cartoon cooking game, an idle clicker or a basic restaurant management spreadsheet. The player should physically participate in preparing pizzas and operating a restaurant.
Working title: Pizza Hustle. The final title will be confirmed later.
2. Visual direction
The entire game should have a realistic, premium 3D appearance.
Visual inspiration:

* Nostalgic late-1990s and early-2000s American neighborhood pizzerias.
* Red vinyl booths.
* Black-and-white checkered flooring.
* Warm overhead lighting.
* Stainless steel kitchen equipment.
* Brick pizza ovens.
* Wooden countertops.
* Vintage fictional pizza advertisements.
* Arcade machines.
* Neon signs.
* Cardboard pizza boxes.
* Authentic kitchen clutter.

Use realistic materials, detailed food textures, believable proportions and warm cinematic lighting.
Avoid cartoon graphics, exaggerated food models, flat illustrations, generic mobile game aesthetics and excessive visual clutter.
Every gameplay station must feel like part of the same physical restaurant.
Use original fictional brands, logos and restaurant names.
3. Platform and controls

* Unity and C#.
* iPhone as the initial target platform.
* Android support later.
* Landscape orientation.
* Touchscreen controls only.
* Optimize for the iPhone 13.
* First-person or interactive close-up workstation cameras.
* Smooth transitions between workstations.
* No keyboard or controller prompts in the mobile interface.

Players should interact with equipment and food through dragging, tapping, swiping, pinching and holding.
Prioritize responsive, satisfying interactions over unnecessarily complicated physics.
4. Career progression
The player begins as a newly hired employee at a modest neighborhood pizzeria.
Career stages:
Busboy

* Clean tables.
* Clear trays.
* Sweep floors.
* Fold cardboard pizza boxes.
* Learn the restaurant layout.
* Earn hourly wages and small bonuses.

Kitchen assistant

* Prepare ingredients.
* Portion cheese.
* Prepare sauce.
* Stretch dough.
* Restock ingredient containers.

Pizza maker

* Receive customer tickets.
* Prepare complete pizzas.
* Operate ovens.
* Slice and box orders.

Senior pizza maker

* Complete complicated recipes.
* Manage multiple pizzas simultaneously.
* Handle rush periods.
* Unlock specialty ingredients.

Shift leader

* Coordinate kitchen employees.
* Manage order queues.
* Resolve customer complaints.
* Maintain equipment.

Restaurant manager

* Manage inventory.
* Set schedules.
* Control expenses.
* Purchase equipment.
* Improve restaurant reputation.

Pizzeria owner

* Purchase a restaurant.
* Create a fictional brand.
* Customize the building.
* Hire staff.
* Set menu prices.

Franchise owner

* Purchase additional locations.
* Unlock larger commercial contracts.
* Build a successful restaurant chain.

Do not make the introductory busboy stage excessively long. Introduce pizza preparation within the first few minutes of gameplay.
5. Complete pizza-making gameplay loop
Each customer order generates a realistic kitchen ticket.
Example:
ORDER #104
Large pepperoni pizza
Thin crust
Extra cheese
Well done
8 slices
Takeout
The player must accurately fulfill all requested specifications.
Station A — Dough preparation
Create a realistic dough stretching mechanic.

* Dust the countertop with flour.
* Select the appropriate dough portion.
* Press and stretch the dough using touchscreen gestures.
* Match the requested pizza size.
* Maintain a reasonably even shape.
* Avoid tearing the dough.

Different crust types should require different preparation techniques.
Include flour particles, subtle dough deformation and satisfying sounds.
Station B — Sauce
The player scoops sauce using a ladle and spreads it across the dough using circular gestures.
Evaluate:

* Coverage.
* Quantity.
* Distribution.
* Distance from crust edges.

Unlock different sauces and better ladles.
Station C — Cheese
Allow the player to sprinkle cheese onto the pizza.
Cheese should visibly accumulate on the surface.
Evaluate:

* Quantity.
* Even distribution.
* Requested cheese type.
* Extra or light cheese instructions.

Station D — Toppings
Create realistic ingredient containers surrounding the preparation counter.
Players drag, sprinkle or place ingredients onto the pizza.
Support:

* Pepperoni.
* Sausage.
* Mushrooms.
* Onions.
* Green peppers.
* Black olives.
* Bacon.
* Ham.
* Pineapple.
* Jalapeños.
* Tomatoes.
* Fresh basil.
* Chicken.
* Specialty cheeses.

Additional ingredients unlock through progression.
Toppings must appear as realistic 3D objects or optimized realistic layered assets, not emoji graphics.
Support special instructions such as:

* Extra toppings.
* Light toppings.
* Half-and-half pizzas.
* No cheese.
* Extra sauce.
* Multiple topping combinations.

Evaluate ingredient accuracy and distribution.
Station E — Oven
Create a functioning pizza oven with visually changing cooking states.
Cooking stages:

* Raw.
* Undercooked.
* Properly cooked.
* Well done.
* Overcooked.
* Burnt.

The crust should gradually rise and change color. Cheese should melt and brown. Toppings should visibly cook.
Use a pizza peel to move pizzas into and out of the oven.
Initially, the player can cook one pizza at a time. Better equipment allows multiple pizzas simultaneously.
Cooking must continue while the player prepares other orders.
Include adjustable oven settings where appropriate, cooking sounds, heat effects and warning indicators.
Timing should be compressed for enjoyable gameplay rather than requiring realistic cooking durations.
Station F — Slicing
Allow players to swipe across the pizza with a pizza cutter.
Evaluate:

* Number of slices.
* Cut accuracy.
* Slice size consistency.
* Requested cutting pattern.

Support traditional slices, square cuts and different slice counts.
Include authentic cutting sounds and visible cut lines.
Station G — Boxing
Allow the player to:

* Select the appropriate box size.
* Fold the box.
* Transfer the pizza into the box.
* Add requested accessories such as sauce cups.
* Close the lid.
* Attach the order ticket.
* Send the order to the correct pickup or delivery area.

Create satisfying cardboard movement and sound effects.
Different fictional box designs can be unlocked later.
6. Order evaluation
Every completed pizza receives a quality score based on:

* Ingredient accuracy.
* Dough preparation.
* Sauce coverage.
* Cheese amount.
* Topping distribution.
* Cooking accuracy.
* Slicing accuracy.
* Order completion time.
* Correct packaging.
* Special instruction compliance.

Quality ratings:

* Poor.
* Acceptable.
* Good.
* Excellent.
* Perfect.

Higher ratings improve tips, reputation and XP.
Provide informative customer feedback explaining mistakes.
Do not make minor errors excessively punishing. Players should learn and improve naturally.
7. Multitasking and difficulty
The main source of replayability should be managing increasingly complicated kitchen workflows.
Begin with one simple order at a time.
As the player progresses:

* Multiple tickets appear simultaneously.
* Customers become more demanding.
* Specialty orders are introduced.
* Pizzas cook while new pizzas are prepared.
* Ingredients run low.
* Equipment may require attention.
* Rush periods increase order volume.
* Large group orders arrive.

Introduce difficulty gradually.
The game should reward planning, accuracy and efficient movement between stations instead of simply encouraging frantic tapping.
8. Combo and reward system
Implement:

* Perfect order streaks.
* Consecutive satisfied customers.
* Efficient shift bonuses.
* Rush-hour bonuses.
* Employee performance awards.
* Daily challenges.
* Career milestones.
* Customer loyalty rewards.

Provide satisfying audiovisual feedback for exceptional orders.
Show a shift-end summary containing:

* Orders completed.
* Average pizza quality.
* Customer satisfaction.
* Mistakes.
* Tips.
* Wages.
* Experience earned.
* Career progress.

9. Equipment progression
Create upgradeable equipment categories.
Ovens

* Small starter oven.
* Commercial single-deck oven.
* Double-deck oven.
* Conveyor oven.
* Premium brick oven.

Preparation equipment

* Basic countertop.
* Larger preparation station.
* Refrigerated ingredient station.
* Premium commercial preparation station.

Dough preparation

* Hand preparation.
* Basic mixer.
* Commercial mixer.
* Advanced dough preparation equipment.

Pizza tools

* Pizza peels.
* Cutters.
* Sauce ladles.
* Cheese dispensers.
* Ingredient scales.
* Dough rollers.

Storage

* Basic refrigerator.
* Larger refrigerator.
* Commercial walk-in cooler.
* Expanded dry storage.

Each upgrade should provide a meaningful gameplay advantage such as capacity, preparation speed, consistency or durability.
Equipment should visibly change inside the restaurant when purchased.
10. Restaurant ownership and customization
After earning enough money and experience, players can purchase their first restaurant.
Allow customization of:

* Restaurant name.
* Original fictional logo.
* Wall colors.
* Flooring.
* Booths.
* Tables.
* Chairs.
* Countertops.
* Lighting.
* Signs.
* Pizza boxes.
* Employee uniforms.
* Arcade machines.
* Televisions.
* Kitchen equipment.
* Exterior appearance.

Each restaurant should feel increasingly personal.
Decorations can improve customer satisfaction and restaurant appeal, while practical upgrades improve kitchen efficiency.
11. Customers
Create a diverse collection of original customer characters.
Customer types:

* Families.
* School students.
* Office workers.
* Construction workers.
* Sports fans.
* Regular customers.
* Food critics.
* Tourists.
* Large parties.
* Delivery customers.

Each customer can have:

* Favorite recipes.
* Patience levels.
* Ordering habits.
* Spending preferences.
* Loyalty.
* Personality traits.

Introduce returning customers who remember good service.
12. Random events
Create a configurable event system supporting:

* Friday night rush.
* Sporting event rush.
* Birthday party orders.
* Large corporate orders.
* Broken ovens.
* Ingredient shortages.
* Employee absences.
* Food critic visits.
* Customer complaints.
* Health inspections.
* Pizza competitions.
* Equipment discounts.
* New supplier offers.

Events should create variety without excessively interrupting gameplay.
13. Recipes and menu progression
Begin with simple recipes:

* Cheese pizza.
* Pepperoni pizza.
* Mushroom pizza.

Gradually introduce:

* Supreme pizza.
* Meat lovers.
* Vegetarian pizza.
* Hawaiian pizza.
* BBQ chicken pizza.
* Buffalo chicken pizza.
* Margherita pizza.
* Stuffed crust.
* Deep dish.
* Specialty house pizzas.

Allow restaurant owners to create original signature pizzas, choose names and configure their menus.
Additional food stations could eventually support wings, breadsticks, calzones and desserts, but these should not distract from the initial pizza-making experience.
14. Economy
Use a balanced, persistent in-game economy.
Employee income:

* Hourly wages.
* Tips.
* Performance bonuses.
* Competition rewards.

Business income:

* Pizza sales.
* Takeout orders.
* Delivery orders.
* Commercial contracts.
* Catering orders.

Business expenses:

* Ingredients.
* Rent.
* Employee wages.
* Equipment repairs.
* Utilities.
* Upgrades.
* Marketing.

The beginning should feel humble, but progression must remain rewarding.
Avoid unrealistic grinding, excessive waiting timers and progression barriers designed solely to encourage purchases.
15. Employee management
When the player becomes a restaurant owner, allow hiring:

* Busboys.
* Cashiers.
* Pizza makers.
* Kitchen assistants.
* Delivery drivers.
* Shift managers.

Employees have skill levels and wages.
Better employees improve restaurant efficiency.
The player should always retain the option to personally prepare pizzas, regardless of how large the business becomes.
16. Audio and feedback
Create authentic, satisfying sound effects for:

* Dough stretching.
* Flour dusting.
* Sauce spreading.
* Cheese sprinkling.
* Topping placement.
* Oven doors.
* Pizza sizzling.
* Pizza cutters.
* Cardboard folding.
* Receipt printers.
* Cash registers.
* Restaurant ambience.
* Kitchen equipment.

Use original or properly licensed music and sound effects.
Include adjustable sound settings and optional haptic feedback.
17. User interface
Design a premium, realistic interface that complements the restaurant atmosphere.
Potential visual palette:

* Deep red.
* Warm cream.
* Charcoal.
* Stainless steel.
* Muted gold.
* Kraft cardboard brown.

Use restaurant-inspired interface elements such as:

* Printed order tickets.
* Kitchen display systems.
* Employee timecards.
* Cash register receipts.
* Restaurant menus.
* Equipment catalogs.

Keep the gameplay view unobstructed.
All text must remain readable on an iPhone 13 in landscape orientation.
18. Tutorial
Create a playable onboarding sequence.
The player arrives for their first shift at a neighborhood pizza restaurant.
A manager introduces the kitchen and explains each workstation through short, contextual tutorial popups.
Teach:

1. Read the order ticket.
2. Prepare the dough.
3. Apply sauce.
4. Add cheese.
5. Add requested toppings.
6. Bake the pizza.
7. Slice it.
8. Box it.
9. Complete the order.

The first order should be simple and forgiving.
Avoid overwhelming new players with management systems or excessive text.
19. Monetization
Design the game to be enjoyable without spending money.
Potential monetization:

* Optional rewarded advertisements.
* Cosmetic restaurant customization packs.
* One-time advertisement removal purchase.
* Optional premium expansion content.

Never interrupt active pizza preparation with advertisements.
Do not introduce real-money gambling mechanics or mandatory purchases.
Use official mobile platform purchasing and advertising integrations only when necessary.
20. Technical architecture
Develop modular systems that can be expanded independently.
Suggested systems:

* GameManager.
* CareerManager.
* EconomyManager.
* SaveManager.
* OrderManager.
* RecipeDatabase.
* IngredientDatabase.
* PizzaPreparationController.
* OvenController.
* SlicingController.
* PackagingController.
* QualityEvaluationSystem.
* CustomerManager.
* EquipmentManager.
* InventoryManager.
* EmployeeManager.
* RestaurantManager.
* EventManager.
* TutorialManager.
* AudioManager.

Use ScriptableObjects or another appropriate data-driven architecture for recipes, ingredients, equipment, customers and career progression.
Use versioned save data and automatic saves between gameplay stages.
Inspect my existing Fade District project for reusable progression, equipment, economy, tutorial, audio and customization systems where possible.
Do not modify Fade District while developing this separate game.
21. Art production workflow
Create a master asset inventory covering:

* Restaurant environments.
* Kitchen equipment.
* Ingredient models and textures.
* Dough and pizza models.
* Customer characters.
* Employee characters.
* Tools.
* Furniture.
* Pizza boxes.
* Interface elements.
* Icons.
* Tutorial artwork.
* Achievement artwork.
* App icon.
* Promotional screenshots.

Identify whether each asset should be a 3D model, material, texture, sprite, animation or interface graphic.
I will use ChatGPT to assist with concept art and original artwork production.
Do not confuse attractive concept images with functional 3D models.
Maintain a consistent visual reference guide throughout development.
22. Development phases
Phase 1 — Vertical slice
Build one realistic kitchen containing:

* Order ticket system.
* Dough preparation station.
* Sauce and cheese application.
* Five basic ingredients.
* Functional oven.
* Pizza slicing.
* Pizza boxing.
* Order scoring.
* Shift completion rewards.
* Basic save system.

The player must be able to complete an entire pizza from beginning to end.
Phase 2 — Career progression
Add:

* Experience.
* Wages and tips.
* Promotions.
* Recipes.
* Equipment purchases.
* Multiple orders.
* Increasing difficulty.
* Tutorial improvements.

Phase 3 — Business ownership
Add:

* Restaurant purchasing.
* Restaurant customization.
* Inventory management.
* Menu management.
* Employees.
* Business expenses.
* Customer reputation.

Phase 4 — Expansion
Add:

* Additional restaurant locations.
* Advanced ingredients.
* Specialty pizzas.
* Competitions.
* Random events.
* Achievements.
* Daily challenges.
* Advanced equipment.

Phase 5 — Mobile release
Optimize performance, test on physical devices, polish controls, complete accessibility settings, prepare App Store screenshots and configure approved monetization.
23. Final development instructions
Before developing, create a persistent project documentation folder containing:

* GAME_DESIGN.md
* DEVELOPMENT_ROADMAP.md
* ART_DIRECTION.md
* ASSET_LIST.md
* GAMEPLAY_SYSTEMS.md
* ECONOMY.md
* PROGRESS.md
* KNOWN_ISSUES.md

Keep these documents updated throughout development.
Inspect the development environment and determine which technologies and assets are available.
Do not attempt to implement every feature simultaneously.
Build a fully functional and visually impressive pizza-making vertical slice first.
Prioritize satisfying food interactions, realistic visual feedback, intuitive touchscreen controls and an enjoyable progression loop.
Every new feature must support the central vision: starting as an ordinary pizza shop employee and working your way up to owning a pizza empire.
