using Godot;
using System;

namespace Game.Materials
{
    public partial class Alloy : RigidBody2D
    {
        [Export] public AlloyEnum AlloyType { get; private set; }
    }
}