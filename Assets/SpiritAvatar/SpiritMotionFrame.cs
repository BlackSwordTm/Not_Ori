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
        public bool OnWall, Climbing;
        public int WallSide, WallJumpCount, WallJumpSide;
        public Collider2D WallCollider;
        public Vector2 WallNormal;
        public bool Grappling, GrapplePull;
        public int GrappleAttachCount;
        public Vector2 GrappleDirection, GrappleAnchor;
        public bool Gliding, BashAiming, Dead;
        public int DoubleJumpCount, BashCount, AttackCount, HealCount, HurtCount;
        public int AttackFacing=1;
        public Vector2 Right=Vector2.right, BashDirection=Vector2.up, HurtDirection;
    }
}
