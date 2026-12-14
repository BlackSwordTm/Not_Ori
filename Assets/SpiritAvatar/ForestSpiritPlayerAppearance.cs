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
    GrappleAnchor grappleAnchor;
    PlayerCombat combat;
    PlayerHealth health;
    int lastHealth;
    Vector2 worldBashDirection=Vector2.up;
    SpiritFlowVisual flow;
    SpiritFlowCloth cloth;
    SpiritMotionAudio sound;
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
        sound = anchor.gameObject.AddComponent<SpiritMotionAudio>();
        player.Jumped += OnJump;
        player.GrappleAttached += OnGrappleAttached;
        player.Bashed += OnBashed;
        player.Launched += OnLaunched;
        combat=owner.GetComponent<PlayerCombat>();
        health=owner.GetComponent<PlayerHealth>();
        if(combat){combat.Attacked+=OnAttacked;combat.FocusHealed+=OnFocusHealed;}
        if(health){lastHealth=health.Health;health.HealthChanged+=OnHealthChanged;}
        return true;
    }

    void OnAttacked(bool right){frame.AttackFacing=right?1:-1;frame.AttackCount++;}
    void OnFocusHealed(){frame.HealCount++;}
    void OnHealthChanged(int current,int maximum)
    {
        if(current<lastHealth)frame.HurtCount++;
        lastHealth=current;
    }
    void OnLaunched(Vector2 velocity)=>frame.HurtDirection=velocity;
    void OnBashed(IBashable target,Vector2 direction){worldBashDirection=direction;frame.BashCount++;}

    void OnGrappleAttached(GrappleAnchor target)
    {
        grappleAnchor = target;
        frame.GrappleAttachCount++;
    }

    void OnJump(bool fromGround)
    {
        frame.JumpCount++;
        if(!fromGround&&player.StateId==PlayerStateId.Normal&&player.AirJumpUsed)
            frame.DoubleJumpCount++;
        // The wall states emit Jumped before switching to Normal.
        if (player.StateId != PlayerStateId.WallSlide && player.StateId != PlayerStateId.Climb) return;
        frame.WallJumpSide = player.WallSide;
        frame.WallJumpCount++;
    }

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
        if (!player) return;
        player.Jumped -= OnJump;
        player.GrappleAttached -= OnGrappleAttached;
        player.Bashed -= OnBashed;
        player.Launched -= OnLaunched;
        if(combat){combat.Attacked-=OnAttacked;combat.FocusHealed-=OnFocusHealed;}
        if(health)health.HealthChanged-=OnHealthChanged;
    }

    void LateUpdate()
    {
        float dt = Mathf.Min(Time.deltaTime, .05f);
        if (!anchor) return;
        bool audible=(!GameManager.Instance||GameManager.Instance.InGameplay)&&dt>0f;
        if(dt<=0f){sound.Sample(frame,flow,null,0f,false);return;}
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
        frame.Axis = Vector2.Dot(player.MoveInput, motor.Right);
        frame.Climbing = !frame.Grounded && player.StateId == PlayerStateId.Climb;
        frame.OnWall = !frame.Grounded && (frame.Climbing || player.StateId == PlayerStateId.WallSlide);
        frame.WallSide = player.WallSide;
        var wall = frame.OnWall ? player.CurrentWall : default;
        frame.WallCollider = wall.Hit ? wall.Collider : null;
        frame.WallNormal = wall.Normal;
        frame.maxRun = Mathf.Max(1f, player.Config.runSpeed);
        frame.jumpSpeed = Mathf.Sqrt(Mathf.Max(1f, 2f * motor.GravityMagnitude * player.Config.jumpHeight));
        frame.terrain = PlayerLayers.StandMask;
        frame.WorldUp = up.y > .99f;
        frame.Right=motor.Right;
        frame.Dead=health&&health.IsDead;
        frame.Gliding=player.IsGliding;
        frame.BashAiming=player.StateId==PlayerStateId.Bash;
        var aim=player.AimLine;
        if(frame.BashAiming&&aim&&aim.enabled&&aim.positionCount>=2)
            worldBashDirection=(aim.GetPosition(1)-aim.GetPosition(0)).normalized;
        frame.BashDirection=new Vector2(Vector2.Dot(worldBashDirection,motor.Right),Vector2.Dot(worldBashDirection,up));
        frame.Grappling = player.StateId == PlayerStateId.Grapple && grappleAnchor && grappleAnchor.IsAvailable;
        if (frame.Grappling)
        {
            frame.GrappleAnchor = grappleAnchor.Position;
            frame.GrapplePull = grappleAnchor.Mode == GrappleAnchorMode.Pull;
            Vector2 delta = (frame.GrappleAnchor - position).normalized;
            frame.GrappleDirection = new Vector2(Vector2.Dot(delta,motor.Right),Vector2.Dot(delta,up));
        }
        else grappleAnchor = null;
        flow.StepVisual(dt);
        cloth.Tick(dt);
        sound.Sample(frame,flow,motor.Ground.Modifier,dt,audible);

        // Only move the displayed end of the existing line. The motor still
        // measures the rope from its own position and owns the anchor endpoint.
        var rope = player.RopeLine;
        if (frame.Grappling && rope && rope.enabled && rope.positionCount==2)
        {
            Vector3 from = rope.GetPosition(0);
            Vector2 grip = flow.GrappleGrip;
            rope.SetPosition(0,new Vector3(grip.x,grip.y,from.z));
        }

        // Preserve the existing feedback while retaining each renderer's blend values.
        if (renderers == null) renderers = anchor.GetComponentsInChildren<Renderer>(true);
        foreach (var renderer in renderers)
        {
            if (!renderer) continue;
            renderer.GetPropertyBlock(block);
            block.SetColor(FlashId, flash);
            block.SetFloat(OpacityId, frame.Dead ? flow.CorpseOpacity : opacity);
            renderer.SetPropertyBlock(block);
        }
    }
}
