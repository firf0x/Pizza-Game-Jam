using System;
using Game.Shop;
using Godot;

namespace Game.Quota
{
    public static class QuotaSystem
    {
        public const float BaseTimeLimit          = 40f;
        public const int   BaseItemsRequired      = 1;
        public const float TimeReductionPerLevel  = 5f;
        public const float MinTimeLimit           = 15f;

        private static int   _level;
        private static int   _itemsTurnedIn;
        private static int   _itemsRequired;
        private static float _timeRemaining;
        private static float _timeLimit;
        private static bool  _isActive;
        private static bool  _isFailed;

        public static int   Level         => _level;
        public static int   ItemsTurnedIn => _itemsTurnedIn;
        public static int   ItemsRequired => _itemsRequired;
        public static float TimeRemaining => _timeRemaining;
        public static float TimeLimit     => _timeLimit;
        public static bool  IsActive      => _isActive;
        public static bool  IsFailed      => _isFailed;

        public static event Action<int, int, float> QuotaStarted;
        public static event Action<int, int>        QuotaProgressed;
        public static event Action<float>           QuotaTimeChanged;
        public static event Action<int>             QuotaCompleted;
        public static event Action<int>             QuotaFailed;
        public static event Action                  QuotaReset;

        public static void StartQuota()
        {
            _itemsRequired = BaseItemsRequired;
            _timeLimit     = CalculateTimeLimit(_level);
            _timeRemaining = _timeLimit;
            _itemsTurnedIn = 0;
            _isActive      = true;
            _isFailed      = false;

            QuotaStarted?.Invoke(_level, _itemsRequired, _timeLimit);
            QuotaProgressed?.Invoke(_itemsTurnedIn, _itemsRequired);
            QuotaTimeChanged?.Invoke(_timeRemaining);
        }

        public static void Tick(float delta)
        {
            if (!_isActive || _isFailed) return;

            _timeRemaining -= delta;

            if (_timeRemaining <= 0f)
            {
                _timeRemaining = 0f;
                QuotaTimeChanged?.Invoke(_timeRemaining);
                FailQuota();
                return;
            }

            QuotaTimeChanged?.Invoke(_timeRemaining);
        }

        public static void RegisterTurnedIn()
        {
            if (!_isActive || _isFailed) return;

            _itemsTurnedIn++;
            QuotaProgressed?.Invoke(_itemsTurnedIn, _itemsRequired);

            if (_itemsTurnedIn >= _itemsRequired) CompleteQuota();
        }

        private static void CompleteQuota()
        {
            _isActive = false;
            QuotaCompleted?.Invoke(_level);
            _level++;
        }

        private static void FailQuota()
        {
            _isActive = false;
            _isFailed = true;
            QuotaFailed?.Invoke(_level);
        }

        public static void Reset()
        {
            _level         = 0;
            _itemsTurnedIn = 0;
            _itemsRequired = 0;
            _timeRemaining = 0f;
            _timeLimit     = 0f;
            _isActive      = false;
            _isFailed      = false;

            QuotaReset?.Invoke();
        }

        private static float CalculateTimeLimit(int level)
        {
            float baseTime  = Mathf.Max(BaseTimeLimit - TimeReductionPerLevel * level, MinTimeLimit);
            float spawnMult = Mathf.Max(0.01f, UpgradeSystem.SpawnMultiplier);
            return baseTime / spawnMult;
        }
    }
}