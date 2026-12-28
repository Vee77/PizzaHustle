# Economy

All money is stored in cents. The numbers live in `Scripts/Core/` so they can be changed in one place.

## Money in

| Source | Amount | Where |
|---|---|---|
| Shift wage | $7 (Busboy) rising to $70 (Franchise owner) | `Career.cs` |
| Tips | Delighted 30% of the sale, Satisfied 18%, Disappointed 5%, Angry and Refused nothing | `Customers.cs` |
| Streak | +$0.50 per order of 85+ in a row, up to $2.50, on top of a tip | `Shift.cs` |
| Tip multipliers | Fridge station +10%, Premium station +15%, Brick oven +15%, Fridge +5%, Cashier +10% per level, event nights 1.2x to 2x | `Shop.cs`, `Events.cs` |
| Mission reward | $8.50 (chapter 1) to $40 (chapter 10); a replay pays a quarter | `Missions.cs` |
| Three-star bonus | Half the mission reward | `Shift.cs` |
| Good open shift | $5 for 3+ orders averaging 85+ | `Shift.cs` |
| Promotion bonus | $10 to $500 | `Career.cs` |
| Achievements | $5 to $250, once each | `Achievements.cs` |
| Competition event | $150 for averaging 90+ | `Shift.cs` |

Menu prices: small $9, medium $12, large $15, plus the recipe's extra ($0 to $6), extra cheese or toppings $1.50.
While employed the sale goes to the shop, not the player: only wage, tips and bonuses are yours.

## Owning the pizzeria

The lease costs $1,200 and needs the Restaurant manager rank. Once owned there is no wage; each clock-out books a day:

* Sales = your own orders + seats x charm x reputation at $4.50 a cover + $60 per pizza maker level + $40 per driver level + $200 franchise fees (Franchise owner)
* Less food (30% of sales, 27% with storage racks), staff wages, rent $40, utilities $15, repairs $25 every seventh day
* A shift manager cuts rent, utilities and repairs by a third

## Money out

Equipment $25 to $1,400 (19 items), decor $80 to $450 (12 items), staff $40 to $400 to hire and 50% to 150% of that to train (6 roles, 3 levels).

## Pacing

Cheap upgrades ($25 to $40) are within reach after the first few missions. The lease comes into reach around chapter 8.
`CoreTest` plays the whole campaign twice on every test run (perfectly, and slightly imperfectly) and prints money and rank at each chapter in `unity-test.log` (lines starting `PHINFO`).
