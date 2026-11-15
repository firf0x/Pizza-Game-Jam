using System;
using System.Collections.Generic;
using Game.Materials;
using Godot;

namespace Game.MeltingPot
{
    public class SlotManager
    {
        private readonly List<Slot> _slots = new();

        private Container _container;
        private Vector2 _spriteSize;
        private int _spriteSpacing;
        private Color _consumedTint;

        public int TotalRequired { get; private set; }
        public int Remaining { get; private set; }

        public event Action Completed;

        public void Initialize(Container container, Vector2 spriteSize, int spacing, Color consumedTint)
        {
            _container = container;
            _spriteSize = spriteSize;
            _spriteSpacing = spacing;
            _consumedTint = consumedTint;
            ApplyContainerSpacing();
        }

        private void ApplyContainerSpacing()
        {
            if (_container == null) return;

            switch (_container)
            {
                case BoxContainer:
                    _container.AddThemeConstantOverride("separation", _spriteSpacing);
                    break;
                case FlowContainer flow:
                    flow.AddThemeConstantOverride("h_separation", _spriteSpacing);
                    flow.AddThemeConstantOverride("v_separation", _spriteSpacing);
                    break;
                case GridContainer grid:
                    grid.AddThemeConstantOverride("h_separation", _spriteSpacing);
                    grid.AddThemeConstantOverride("v_separation", _spriteSpacing);
                    break;
            }
        }

        public void Clear()
        {
            foreach (var slot in _slots)
            {
                if (GodotObject.IsInstanceValid(slot.Node)) slot.Node.QueueFree();
            }

            _slots.Clear();
            TotalRequired = 0;
            Remaining = 0;
        }

        public void AddSlot(AlloyEnum alloy, Texture2D texture)
        {
            if (_container == null) return;

            var rect = new TextureRect
            {
                Texture = texture,
                CustomMinimumSize = _spriteSize,
                ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
                StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered,
                Name = $"Alloy_{alloy}",
            };

            _container.AddChild(rect);
            _slots.Add(new Slot { Node = rect, Required = alloy, Consumed = false });
            TotalRequired++;
            Remaining++;
        }

        public bool TryConsume(Alloy alloy)
        {
            for (int i = 0; i < _slots.Count; i++)
            {
                var slot = _slots[i];
                if (slot.Consumed) continue;
                if (slot.Required != alloy.AlloyType) continue;

                slot.Consumed = true;
                Remaining--;

                if (GodotObject.IsInstanceValid(slot.Node))
                    slot.Node.Modulate = _consumedTint;

                return true;
            }
            return false;
        }

        public void CheckCompletion()
        {
            if (Remaining > 0) return;
            Completed?.Invoke();
        }

        public Dictionary<AlloyEnum, int> GetRemainingCounts()
        {
            var counts = new Dictionary<AlloyEnum, int>();
            foreach (var slot in _slots)
            {
                if (slot.Consumed) continue;
                counts.TryGetValue(slot.Required, out int c);
                counts[slot.Required] = c + 1;
            }
            return counts;
        }

        public int GetConsumedPoints(Func<AlloyEnum, int> pointsFor)
        {
            if (pointsFor == null) return 0;

            int sum = 0;
            foreach (var slot in _slots)
            {
                if (!slot.Consumed) continue;
                sum += pointsFor(slot.Required);
            }
            return sum;
        }
    }
}