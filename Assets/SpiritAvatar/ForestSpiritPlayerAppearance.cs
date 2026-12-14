using ForestSpiritFresh;
using UnityEngine;

// Visual-only bridge. Not_Ori remains the sole owner of movement, abilities,
// collider, respawn, damage, and input.
[DefaultExecutionOrder(80)]
public sealed class ForestSpiritPlayerAppearance : MonoBehaviour
{
    const float AvatarScale = .52f;
    static readonly int FlashId = Shader.PropertyToID("_AvatarFlash");
    static readonly int OpacityId = Shader.PropertyToID("_AvatarOpacity");
    readonly SpiritMotionFrame frame = new SpiritMotionFrame();
    MaterialPropertyBlock block;
    Transform anchor;
    PlayerController player;
    PlayerMotor motor;
    SpiritFlowVisual flow;
    SpiritFlowCloth cloth;
    Renderer[] renderers;
    Vector2 lastPosition;
    bool seenPosition;
    Color flash = Color.clear;
    float opacity = 1;

    public bool Initialize(PlayerController owner)
    {
        var prefab = Resources.Load<GameObject>("NotOriSpirit/ForestSpirit");
        var material = Resources.Load<Material>("NotOriSpirit/ClothInk");
        if (!prefab || !material || !prefab.GetComponent<SpiritRig2D>()) return false;
        block = new MaterialPropertyBlock();
        player = owner;
        motor = owner.Motor;
        anchor = Instantiate(prefab, transform, false).transform;
        anchor.name = "Forest Spirit (visual only)";
        anchor.localScale = Vector3.one * AvatarScale;
        var rig = anchor.GetComponent<SpiritRig2D>();
        flow = anchor.gameObject.AddComponent<SpiritFlowVisual>();
        flow.rig = rig;
        flow.motor = frame;
        flow.manual = true;
        cloth = anchor.gameObject.AddComponent<SpiritFlowCloth>();
        cloth.flow = flow;
        cloth.clothInk = material;
        cloth.manual = true;
        player.Jumped += OnJump;
        return true;
    }

    void OnJump(bool fromGround) => frame.JumpCount++;

    public void SetFeedback(Color tint, float strength, float alpha)
    {
        flash = new Color(tint.r, tint.g, tint.b, strength);
        opacity = alpha;
    }

    void OnDisable()
    {
        seenPosition = false;
        frame.Respawns++;
    }

    void OnDestroy()
    {
        if (player) player.Jumped -= OnJump;
    }

    void LateUpdate()
    {
        float dt = Mathf.Min(Time.deltaTime, .05f);
        if (!anchor || dt <= 0f) return;
        Vector2 up = motor.Up.sqrMagnitude > .5f ? motor.Up : Vector2.up;
        var box = motor.Collider;
        var center = box ? box.transform.TransformPoint(box.offset) : transform.position;
        // The current game uses an axis-aligned box, including in gravity zones.
        float support = box ? .5f * (Mathf.Abs(up.x) * box.bounds.size.x + Mathf.Abs(up.y) * box.bounds.size.y) : .6f;
        anchor.position = center - (Vector3)up * support + Vector3.back * 1.3f;
        anchor.rotation = Quaternion.FromToRotation(Vector3.up, (Vector3)up);
        Vector2 position = motor.Position;
        if (seenPosition && (lastPosition - position).sqrMagnitude > 4f) frame.Respawns++;
        lastPosition = position;
        seenPosition = true;

        frame.Velocity = new Vector2(motor.HorizontalVelocity, motor.VerticalVelocity);
        frame.WorldVelocity = motor.Velocity;
        frame.Grounded = motor.IsGrounded;
        frame.Dashing = player.StateId == PlayerStateId.Dash;
        frame.Facing = player.FacingRight ? 1 : -1;
        frame.Axis = player.MoveInput.x;
        frame.maxRun = Mathf.Max(1f, player.Config.runSpeed);
        frame.jumpSpeed = Mathf.Sqrt(Mathf.Max(1f, 2f * motor.GravityMagnitude * player.Config.jumpHeight));
        frame.terrain = PlayerLayers.StandMask;
        frame.WorldUp = up.y > .99f;
        flow.StepVisual(dt);
        cloth.Tick(dt);

        // Preserve the existing feedback while retaining each renderer's blend values.
        if (renderers == null) renderers = anchor.GetComponentsInChildren<Renderer>(true);
        foreach (var renderer in renderers)
        {
            if (!renderer) continue;
            renderer.GetPropertyBlock(block);
            block.SetColor(FlashId, flash);
            block.SetFloat(OpacityId, opacity);
            renderer.SetPropertyBlock(block);
        }
    }
}
