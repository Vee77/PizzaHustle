#if (UNITY_STANDALONE_WIN || UNITY_EDITOR) && !PH_SHOTS
using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;

namespace PizzaHustle
{
    /// <summary>For testing on the PC: one press (or T) builds the pizza on the ticket, never quite the same way twice,
    /// and sends it to the oven. Pulling, cutting and boxing stay with the player. Not in the phone builds.</summary>
    public partial class App
    {
        GameObject _autoButton;
        enum Goof { None, ForgotTopping, WrongStretch, HeavySauce, ThinCheese, Bunched }

        partial void TestKit()
        {
            bool can = !_screens.Open && !_moving && _current != null
                && (Stage == Stage.Portion || Stage == Stage.Stretch || Stage == Stage.Sauce || Stage == Stage.Cheese || Stage == Stage.Toppings);
            if (_autoButton == null)
            {
                if (!can) return;
                _autoButton = _hud.TestButton("Auto-make (T)", () => AutoMake());
            }
            _autoButton.SetActive(can);
            if (can && Keyboard.current != null && Keyboard.current.tKey.wasPressedThisFrame) AutoMake();
        }

        public void AutoMake()
        {
            var order = _current.order;
            // how careful this one is: mostly good, sometimes only fair, now and then sloppy
            float roll = UnityEngine.Random.value;
            float off = roll < 0.55f ? 0.05f : roll < 0.85f ? 0.18f : 0.4f;
            float Wobble() => 1f + UnityEngine.Random.Range(-off, off);
            // and about one pizza in four has a real slip, the kind a person makes
            var slip = UnityEngine.Random.value < 0.25f ? (Goof)UnityEngine.Random.Range(1, 6) : Goof.None;
            var toppings = System.Array.FindAll((Topping[])System.Enum.GetValues(typeof(Topping)), t => order.Need(t) > 0);
            Topping? forgotten = slip == Goof.ForgotTopping && toppings.Length > 0 ? toppings[UnityEngine.Random.Range(0, toppings.Length)] : null;

            Portion(order.size);
            var dough = _current.dough;
            float want = Menu.Radius(order.size);
            dough.Fit(want * (slip == Goof.WrongStretch ? (UnityEngine.Random.value < 0.5f ? 0.82f : 1.14f) : 1f + UnityEngine.Random.Range(-off, off) * 0.3f));
            if (order.crust == Crust.Thin) dough.pizza.crust = Crust.Thin;

            SauceStage();
            ChooseSauce(order.sauceKind);
            if (order.sauce != Amount.None) Spill(dough.pizza.sauce, want * Mathf.Min(1.05f, Wobble()), Menu.Depth(order.sauce) * (slip == Goof.HeavySauce ? 1.9f : Wobble()), off);
            CheeseStage();
            if (order.cheese != Amount.None) Spill(dough.pizza.cheese, want * Mathf.Min(1.05f, Wobble()), Menu.Depth(order.cheese) * (slip == Goof.ThinCheese ? 0.35f : Wobble()), off);
            Strew(want);
            dough.Paint(-1.25f, -1.25f, 1.25f, 1.25f);

            ToppingStage();
            foreach (Topping t in System.Enum.GetValues(typeof(Topping)))
            {
                int need = order.Need(t);
                if (need == 0 || t == forgotten) continue;
                Pick(t);
                int put = Mathf.Max(1, Mathf.RoundToInt(need * Wobble()));
                bool left = order.toppings.Contains(t), right = order.otherHalf != null && order.otherHalf.Contains(t);
                for (int i = 0; i < put; i++)
                {
                    float d = want * 0.78f * Mathf.Sqrt((i + 0.5f) / put), a = i * 2.39996f + (int)t;
                    var p = new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * d + UnityEngine.Random.insideUnitCircle * off * 0.3f;
                    if (slip == Goof.Bunched) p = p * 0.45f + new Vector2(0.25f, 0.2f);
                    if (order.otherHalf != null && left != right) p.x = left ? -Mathf.Abs(p.x) - 0.03f : Mathf.Abs(p.x) + 0.03f;
                    Lay(p);
                }
            }
            OvenStage();
            if (_loaded >= 0) StartCoroutine(SlideWhenShown());
        }

        IEnumerator SlideWhenShown()
        {
            yield return new WaitForSeconds(0.35f);
            if (Stage == Stage.Oven) SlideIn();
        }

        // the shreds you see on a raw pizza, thicker where more cheese was laid
        void Strew(float radius)
        {
            int n = Mathf.RoundToInt(1200f * radius * radius / 0.69f);
            for (int i = 0; i < n; i++)
            {
                float d = radius * 0.87f * Mathf.Sqrt((i + 0.5f) / n), a = i * 2.39996f;
                var p = new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * d + UnityEngine.Random.insideUnitCircle * 0.05f;
                float depth = Depth(p);
                if (UnityEngine.Random.value > depth || !_current.dough.Holds(p)) continue;
                var world = new Vector3(p.x * Dough.Metre, _current.dough.HeightAt(p) + 0.0015f + Mathf.Min(depth, 2.5f) * 0.0022f * UnityEngine.Random.value + UnityEngine.Random.value * 0.001f, p.y * Dough.Metre);
                _current.shreds.Drop(world, 0.01f);
            }
        }

        // sauce or cheese laid in one go, patchier the sloppier the cook
        static void Spill(Spread s, float radius, float depth, float off)
        {
            float x0 = UnityEngine.Random.value * 9f, y0 = UnityEngine.Random.value * 9f;
            for (int j = 0; j < Spread.Size; j++)
                for (int i = 0; i < Spread.Size; i++)
                {
                    float x = Spread.Coord(i), y = Spread.Coord(j);
                    if (x * x + y * y < radius * radius * 0.76f) s.depth[j * Spread.Size + i] = depth * (1f + (Look.Fbm(x0 + x * 3f, y0 + y * 3f) - 0.5f) * off * 2.5f);
                }
        }
    }
}
#endif
