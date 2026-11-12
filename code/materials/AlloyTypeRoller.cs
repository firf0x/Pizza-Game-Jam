using System;
using System.Collections.Generic;
using Godot;

namespace Game.Materials
{
    public sealed class AlloyTypeRoller
    {
        public static readonly (AlloyEnum Type, float Weight)[] DefaultTypeWeights =
        {
            (AlloyEnum.Stone,    1f),
            (AlloyEnum.Copper,   1f),
            (AlloyEnum.Iron,     1f),
            (AlloyEnum.Gold,     1f),
            (AlloyEnum.Titanium, 1f),
            (AlloyEnum.Mithril,  1f),
        };

        public static readonly AlloyTypeRoller Default = new(DefaultTypeWeights);

        private readonly (AlloyEnum Type, float Weight)[] _typeWeights;
        private readonly float[] _scratch;

        public AlloyTypeRoller((AlloyEnum Type, float Weight)[] typeWeights)
        {
            _typeWeights = typeWeights ?? throw new ArgumentNullException(nameof(typeWeights));
            _scratch = new float[_typeWeights.Length];
        }

        public IReadOnlyList<(AlloyEnum Type, float Weight)> TypeWeights => _typeWeights;

        public AlloyEnum Pick(Func<AlloyEnum, bool> isAvailable = null, Func<AlloyEnum, float> weightMultiplier = null)
        {
            float total = 0f;

            for (int i = 0; i < _typeWeights.Length; i++)
            {
                var (type, weight) = _typeWeights[i];

                if (isAvailable != null && !isAvailable(type))
                {
                    _scratch[i] = 0f;
                    continue;
                }

                float m = 1f;
                if (weightMultiplier != null)
                    m = Mathf.Max(0f, weightMultiplier(type));

                float w = weight * m;
                _scratch[i] = w;
                total += w;
            }

            if (total <= 0f) return default;

            float roll = (float)GD.RandRange(0.0, total);
            float acc = 0f;

            for (int i = 0; i < _scratch.Length; i++)
            {
                if (_scratch[i] <= 0f) continue;
                acc += _scratch[i];
                if (roll < acc) return _typeWeights[i].Type;
            }

            for (int i = _scratch.Length - 1; i >= 0; i--)
            {
                if (_scratch[i] > 0f) return _typeWeights[i].Type;
            }

            return default;
        }
    }
}