using System;
using Game.Utils;
using Godot;

namespace Game.Shop
{
    public enum UpgradeType
    {
        SpawnCount,
        Heating,
        Value
    }

    public static class UpgradeSystem
    {
        public const int MaxLevel = 10;

        public const float SpawnPerLevel   = 0.2f;
        public const float HeatingPerLevel = 0.02f;
        public const float ValuePerLevel   = 0.25f;

        private static int _spawnLevel;
        private static int _heatingLevel;
        private static int _valueLevel;

        public static float SpawnMultiplier   => 1f + SpawnPerLevel   * _spawnLevel;
        public static float HeatingMultiplier => 1f + HeatingPerLevel * _heatingLevel;
        public static float ValueMultiplier   => 1f + ValuePerLevel   * _valueLevel;

        public static event Action<UpgradeType, int> LevelChanged;

        public static int GetLevel(UpgradeType type) => type switch
        {
            UpgradeType.SpawnCount => _spawnLevel,
            UpgradeType.Heating    => _heatingLevel,
            UpgradeType.Value      => _valueLevel,
            _ => 0
        };

        public static bool IsMaxLevel(UpgradeType type) => GetLevel(type) >= MaxLevel;

        public static float GetMultiplier(UpgradeType type) => type switch
        {
            UpgradeType.SpawnCount => SpawnMultiplier,
            UpgradeType.Heating    => HeatingMultiplier,
            UpgradeType.Value      => ValueMultiplier,
            _ => 1f
        };

        public static bool TryUpgrade(UpgradeType type, int cost)
        {
            if (IsMaxLevel(type))       return false;
            if (cost <= 0)              return false;
            if (ScoreSystem.Current < cost) return false;

            ScoreSystem.Penalty(cost);

            switch (type)
            {
                case UpgradeType.SpawnCount: _spawnLevel++;   break;
                case UpgradeType.Heating:    _heatingLevel++; break;
                case UpgradeType.Value:      _valueLevel++;   break;
            }

            LevelChanged?.Invoke(type, GetLevel(type));
            return true;
        }

        public static void Reset()
        {
            _spawnLevel   = 0;
            _heatingLevel = 0;
            _valueLevel   = 0;

            LevelChanged?.Invoke(UpgradeType.SpawnCount, 0);
            LevelChanged?.Invoke(UpgradeType.Heating,    0);
            LevelChanged?.Invoke(UpgradeType.Value,      0);
        }
    }
}