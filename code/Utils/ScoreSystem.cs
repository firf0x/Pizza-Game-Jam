using System;

namespace Game.Utils
{
    public static class ScoreSystem
    {
        public static int Current { get; private set; }
        public static int Best { get; private set; }
        public static int SessionTotal { get; private set; }

        public static event Action<int> ScoreChanged;
        public static event Action<int> ScoreDelta;
        public static event Action<int> BestChanged;
        public static event Action RunReset;

        public static int Award(int points)
        {
            if (points <= 0) return 0;
            ApplyDelta(points);
            SessionTotal += points;
            return points;
        }

        public static int Penalty(int points)
        {
            if (points <= 0) return 0;
            int actual = Math.Min(points, Current);
            if (actual > 0)
                ApplyDelta(-actual);
            return -actual;
        }

        public static void ResetRun()
        {
            Current = 0;
            SessionTotal = 0;

            ScoreDelta?.Invoke(0);
            ScoreChanged?.Invoke(Current);
            RunReset?.Invoke();
        }

        public static void ResetAll()
        {
            ResetRun();
            Best = 0;
            BestChanged?.Invoke(Best);
        }

        private static void ApplyDelta(int delta)
        {
            if (delta == 0) return;

            Current += delta;
            if (Current < 0) Current = 0;

            ScoreDelta?.Invoke(delta);
            ScoreChanged?.Invoke(Current);

            if (Current > Best)
            {
                Best = Current;
                BestChanged?.Invoke(Best);
            }
        }
    }
}