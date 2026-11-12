using System;
using Game.Lib;
using Godot;

namespace Game.Materials
{
    public partial class Alloy : AlloyBase
    {
        public AlloyEnum AlloyType { get; internal set; }

        [Export] public Sprite2D LeftEye { get; private set; }
        [Export] public Sprite2D RightEye { get; private set; }
        [Export] public Sprite2D Mouth { get; private set; }
        [Export] public Sprite2D Emotion { get; private set; }
        [Export] public Sprite2D Pupil { get; private set; }
        [Export] public Sprite2D Body { get; private set; }

        [Export] public AlloyVisualFactory VisualFactory { get; private set; }

        public static (AlloyEnum Type, float Weight)[] TypeWeights => AlloyTypeRoller.DefaultTypeWeights;
        public static AlloyEnum PickRandomType(Func<AlloyEnum, bool> isAvailable = null, Func<AlloyEnum, float> weightMultiplier = null) => AlloyTypeRoller.Default.Pick(isAvailable, weightMultiplier);
    }
}