using UnityEngine;
namespace ForestSpiritFresh
{
    // Presentation snapshot: never writes to the original game motor.
    public sealed class SpiritMotionFrame
    {
        public Vector2 Velocity;
        public Vector2 WorldVelocity;
        public float Axis, maxRun = 8f, jumpSpeed = 13f;
        public int Facing = 1, JumpCount, Respawns;
        public bool Grounded, Dashing, WorldUp = true;
        public LayerMask terrain;
    }
}
