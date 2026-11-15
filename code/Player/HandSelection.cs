using System;

namespace Game.Player
{
    public static class HandSelection
    {
        public static HandType ActiveHand { get; private set; } = HandType.None;
        
        public static event Action<HandType> HandChanged;

        private static bool _isLeftHolding = false;
        private static bool _isRightHolding = false;

        public static void SetHolding(HandType side, bool isHolding)
        {
            if (side == HandType.Left) _isLeftHolding = isHolding;
            if (side == HandType.Right) _isRightHolding = isHolding;

            // Определяем, какая рука активна прямо сейчас
            HandType newActive = HandType.None;
            if (_isLeftHolding) newActive = HandType.Left;
            if (_isRightHolding) newActive = HandType.Right; // Если обе держат, показываем правую

            if (ActiveHand != newActive)
            {
                ActiveHand = newActive;
                HandChanged?.Invoke(ActiveHand);
            }
        }
    }
}