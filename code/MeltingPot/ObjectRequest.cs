using System;
using System.Collections.Generic;
using Godot;
using Game.Materials;

namespace Game.MeltingPot
{
    public sealed class ObjectRequest
    {
        private static readonly AlloyEnum[] AllAlloys =
            (AlloyEnum[])Enum.GetValues(typeof(AlloyEnum));

        private const float EmptyChance = 0.15f;

        public int SpriteCount { get; }
        public IReadOnlyList<AlloyEnum?> Alloys { get; }

        public ObjectRequest(int minSprites = 1, int maxSprites = 5, bool allowEmpty = true)
        {
            SpriteCount = GD.RandRange(minSprites, maxSprites);

            var list = new List<AlloyEnum?>(SpriteCount);
            for (int i = 0; i < SpriteCount; i++)
                list.Add(RollAlloy(allowEmpty));

            Alloys = list;
        }

        public AlloyEnum? RollAlloy(bool allowEmpty = true)
        {
            if (AllAlloys.Length == 0)
                return null;

            if (allowEmpty && GD.Randf() < EmptyChance)
                return null;

            return AllAlloys[GD.RandRange(0, AllAlloys.Length - 1)];
        }

        public Dictionary<AlloyEnum, int> Summarize()
        {
            var result = new Dictionary<AlloyEnum, int>();
            foreach (var a in Alloys)
            {
                if (a is null) continue;
                result.TryGetValue(a.Value, out int c);
                result[a.Value] = c + 1;
            }
            return result;
        }

        public override string ToString()
        {
            var parts = new List<string>();
            foreach (var kv in Summarize())
                parts.Add($"{kv.Key} x{kv.Value}");
            return $"ObjectRequest: {SpriteCount} спрайтов [{string.Join(", ", parts)}], пусто: {CountEmpty()}";
        }

        private int CountEmpty()
        {
            int n = 0;
            foreach (var a in Alloys) if (a is null) n++;
            return n;
        }
    }
}