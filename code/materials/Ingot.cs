using Game.Anvil;
using Godot;

namespace Game.Materials
{
    public partial class Ingot : AlloyBase
    {
        public int Points { get; private set; }

        public AnvilArea CapturedBy { get; internal set; }
        public bool IsCaptured => CapturedBy != null && GodotObject.IsInstanceValid(CapturedBy);

        public void SetPoints(int points) => Points = Mathf.Max(0, points);

        public override void _Ready()
        {
            base._Ready();
            IsActive = true;
        }
    }
}