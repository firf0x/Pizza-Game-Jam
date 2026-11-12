using Godot;

namespace Game.Lib
{
    public interface IGrabbable
    {
        bool CanBeGrabbed { get; }
        bool IsHeld { get; }

        void OnGrab();
        void OnRelease(Vector2 throwVelocity);
        void FollowHoldPoint(Vector2 targetGlobalPosition);
    }
}