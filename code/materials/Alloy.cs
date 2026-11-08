using Godot;
using System;

namespace game.materials
{
    public partial class Alloy : RigidBody2D
    {
        [Export] public AlloyEnum AlloyType { get; private set; }
    }
}