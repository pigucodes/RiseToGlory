using System;
using System.Collections.Generic;

namespace RiseToGlory.Core
{
    [Serializable]
    public class RngState
    {
        public uint s = 2463534242u;
    }

    /// <summary>Small deterministic RNG (xorshift32) whose state lives in the save file.</summary>
    public class Rng
    {
        readonly RngState state;

        public Rng(RngState state)
        {
            this.state = state;
            if (state.s == 0) state.s = 2463534242u;
        }

        public static RngState Seeded(uint seed)
        {
            var st = new RngState { s = seed == 0 ? 2463534242u : seed };
            var r = new Rng(st);
            for (int i = 0; i < 8; i++) r.NextUInt(); // warm up
            return st;
        }

        public uint NextUInt()
        {
            uint x = state.s;
            x ^= x << 13;
            x ^= x >> 17;
            x ^= x << 5;
            state.s = x;
            return x;
        }

        /// <summary>[0, 1)</summary>
        public double Value() => (NextUInt() >> 8) / 16777216.0;

        public float Range(float min, float max) => (float)(min + (max - min) * Value());

        /// <summary>Inclusive min, exclusive max.</summary>
        public int Range(int min, int max) => max <= min ? min : min + (int)(Value() * (max - min));

        public bool Chance(double p) => Value() < p;

        public double Normal()
        {
            double u1 = 1.0 - Value();
            double u2 = Value();
            return Math.Sqrt(-2.0 * Math.Log(u1)) * Math.Cos(2.0 * Math.PI * u2);
        }

        public int Poisson(double lambda)
        {
            double l = Math.Exp(-lambda), p = 1.0;
            int k = 0;
            do { k++; p *= Value(); } while (p > l && k < 15);
            return k - 1;
        }

        public T Pick<T>(IList<T> list) => list[Range(0, list.Count)];

        public void Shuffle<T>(IList<T> list)
        {
            for (int i = list.Count - 1; i > 0; i--)
            {
                int j = Range(0, i + 1);
                (list[i], list[j]) = (list[j], list[i]);
            }
        }
    }
}
