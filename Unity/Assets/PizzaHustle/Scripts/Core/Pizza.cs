using System;
using System.Collections.Generic;

namespace PizzaHustle
{
    /// <summary>A layer spread over the pizza (sauce or cheese), as a grid over the board. Units are large-pizza radii.</summary>
    public class Spread
    {
        public const int Size = 48;
        public readonly float[] depth = new float[Size * Size];

        public static float Coord(int i) => (i + 0.5f) / Size * 2f - 1f;

        /// <summary>Lays down material around a point. Amount is depth added at the centre of the brush.</summary>
        public void Add(float x, float y, float radius, float amount)
        {
            for (int j = 0; j < Size; j++)
                for (int i = 0; i < Size; i++)
                {
                    float dx = Coord(i) - x, dy = Coord(j) - y, d = (dx * dx + dy * dy) / (radius * radius);
                    if (d < 1f) depth[j * Size + i] += amount * (1f - d);
                }
        }

        /// <summary>Coverage and mean depth inside the topped area, evenness, and how much spilled onto the crust.</summary>
        public void Measure(float radius, out float coverage, out float mean, out float evenness, out float spill)
        {
            float inner = radius * 0.86f, sum = 0f, sq = 0f, outSum = 0f;
            int n = 0, covered = 0;
            for (int j = 0; j < Size; j++)
                for (int i = 0; i < Size; i++)
                {
                    float x = Coord(i), y = Coord(j), d = MathF.Sqrt(x * x + y * y), v = depth[j * Size + i];
                    if (d > inner) { if (d > radius * 0.92f) outSum += v; continue; }
                    n++; sum += v; sq += v * v;
                    if (v > 0.15f) covered++;
                }
            coverage = n == 0 ? 0f : (float)covered / n;
            mean = n == 0 ? 0f : sum / n;
            float spread = mean <= 0f ? 1f : MathF.Sqrt(MathF.Max(0f, sq / n - mean * mean)) / mean;
            evenness = Math.Clamp(1.3f - spread, 0f, 1f);
            spill = sum + outSum <= 0f ? 0f : outSum / (sum + outSum);
        }
    }

    public struct Piece { public Topping kind; public float x, y; }

    /// <summary>A straight cut: the points where nx*x + ny*y = offset.</summary>
    public struct Cut { public float nx, ny, offset; }

    /// <summary>What was actually made. Stations write it, the scoring reads it.</summary>
    public class Pizza
    {
        public float radius;                 // large = 1
        public float roundness = 1f;         // 1 a true circle
        public int tears;
        public Crust crust = Crust.HandTossed;
        public readonly Spread sauce = new(), cheese = new();
        public readonly List<Piece> pieces = new();
        public readonly List<Cut> cuts = new();
        public float bake;                   // oven seconds at normal heat
        public SauceKind sauceKind = SauceKind.Tomato;
        public bool plated;                  // served on a tray instead of boxed
        public bool boxed, sauceCup, ticketOn;
        public PizzaSize box;
    }
}
