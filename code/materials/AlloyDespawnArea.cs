using Godot;

namespace Game.Materials
{
    public partial class AlloyDespawnArea : Area2D
    {
        [Export] public AlloyPool Pool { get; set; }

        public override void _Ready() => BodyEntered += OnBodyEntered;

        private void OnBodyEntered(Node2D body)
		{
			if (body is not Alloy alloy) return;
			if (!alloy.IsActive) return;
			if (alloy.IsQueuedForDeletion()) return;

			if (Pool != null) Pool.Despawn(alloy);
			else alloy.QueueFree();
        }
    }
}