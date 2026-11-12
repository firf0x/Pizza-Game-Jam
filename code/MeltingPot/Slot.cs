using Game.Materials;
using Godot;

namespace Game.MeltingPot
{
    public sealed class Slot
    {
        public TextureRect Node;
        public AlloyEnum Required;
        public bool Consumed;
    }
}