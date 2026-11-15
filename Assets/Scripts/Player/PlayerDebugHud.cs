using System.Text;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Отладочный HUD для проверки механик перемещения. Показывает текущее состояние контроллера
/// и «сырые» величины сенсоров — по нему сразу видно, почему механика не срабатывает
/// (например, игрок ещё стоит на земле, или направление в стену меньше порога).
///
/// Как использовать: повесить компонент на объект игрока (или на любой объект сцены) и нажать Play.
/// F1 — скрыть/показать. На геймпаде — кнопка Select/Back.
///
/// На сборку не влияет, если компонент не добавлен.
/// </summary>
public class PlayerDebugHud : MonoBehaviour
{
    [SerializeField] PlayerController player;
    [SerializeField] bool visible = true;
    [SerializeField] int fontSize = 13;

    GUIStyle _style;
    readonly StringBuilder _builder = new StringBuilder(512);

    void Awake()
    {
        if (player == null)
            player = GetComponent<PlayerController>();
        if (player == null)
            player = GetComponentInParent<PlayerController>();
        if (player == null)
            player = FindAnyObjectByType<PlayerController>();
    }

    void Update()
    {
        bool toggle = false;

        Keyboard keyboard = Keyboard.current;
        if (keyboard != null && keyboard.f1Key.wasPressedThisFrame)
            toggle = true;

        Gamepad gamepad = Gamepad.current;
        if (gamepad != null && gamepad.selectButton.wasPressedThisFrame)
            toggle = true;

        if (toggle)
            visible = !visible;
    }

    void OnGUI()
    {
        if (!visible || player == null || player.Motor == null || player.Config == null)
            return;

        if (_style == null)
        {
            _style = new GUIStyle(GUI.skin.label)
            {
                fontSize = fontSize,
                richText = true,
                alignment = TextAnchor.UpperLeft
            };
        }

        PlayerMotor motor = player.Motor;
        PlayerMotor.SurfaceInfo wall = player.CurrentWall;

        float towards = Vector2.Dot(player.MoveInput, motor.Right) * player.WallSide;
        float vertical = Vector2.Dot(player.MoveInput, motor.Up);

        _builder.Clear();
        _builder.AppendLine($"<b>State:</b> {StateColor(player.StateId)}");
        _builder.AppendLine($"<b>Grounded:</b> {Yes(motor.IsGrounded)}   <b>Coyote:</b> {player.CoyoteTimer:0.00}");
        _builder.AppendLine($"<b>Glide:</b> {Yes(player.IsGliding)}   <b>InputLock:</b> {Yes(player.InputLocked)}");
        _builder.AppendLine($"<b>Velocity:</b> world {Fmt(motor.Velocity)}   local h {motor.HorizontalVelocity:0.0} / v {motor.VerticalVelocity:0.0}");
        _builder.AppendLine($"<b>Up:</b> {Fmt(motor.Up)}   <b>Gravity:</b> {Fmt(motor.Gravity)}");
        _builder.AppendLine($"<b>Wall:</b> side {player.WallSide,+2}  hit {Yes(wall.Hit)}  dist {wall.Distance:0.000}  climbable {Yes(wall.Climbable != null)}");
        _builder.AppendLine($"<b>Into wall:</b> {towards:0.00}  <span style='color:#888888'>(вход &gt; 0.30, удержание &gt; -0.30)</span>");
        _builder.AppendLine($"<b>Vertical:</b> {vertical:0.00}  <span style='color:#888888'>(лазание вверх — &gt; 0)</span>");
        _builder.AppendLine($"<b>Dash:</b> {player.DashCharges}/{player.Config.maxDashCharges}   <b>AirJumpUsed:</b> {Yes(player.AirJumpUsed)}");
        _builder.AppendLine($"<b>WorldTimeScale:</b> {PhysicsWorld.WorldTimeScale:0.00}");

        // Подсказки под текущее состояние
        _builder.AppendLine();
        _builder.Append($"<i>{Hint(player.StateId, motor, wall, towards, vertical)}</i>");
        GUILayout.BeginArea(new Rect(12, 12, 430, 300), GUI.skin.box);
        GUILayout.Label(_builder.ToString(), _style);
        GUILayout.EndArea();
    }

    string Hint(PlayerStateId state, PlayerMotor motor, PlayerMotor.SurfaceInfo wall,
                float towards, float vertical)
    {
        switch (state)
        {
            case PlayerStateId.Normal:
                if (motor.IsGrounded)
                    return "Лазание: нужно оторваться от земли (прыгнуть) и держать направление В стену.";
                if (!wall.Hit)
                    return "Стены не видно: прижмись ближе (проба 0.06 юнита).";
                if (wall.Climbable == null)
                    return "На этой стене нет ClimbableSurface — будет только скольжение.";
                if (towards <= 0.3f)
                    return "Жми направление В стену (порог 0.30).";
                if (!player.Has(PlayerAbility.WallClimb))
                    return "Способность WallClimb не разблокирована (поле Unlocked в PlayerController).";
                return "Условия выполнены — должно переключиться в Climb.";

            case PlayerStateId.Climb:
                return "Лазание: W/S (вверх-вниз), направление ОТ стены — отпустить, прыжок — отпрыгнуть.";

            case PlayerStateId.WallSlide:
                return "Скольжение: стена не помечена ClimbableSurface (или не нажато В стену для лазания).";

            case PlayerStateId.Grapple:
                return "Крюк: Swing — держи E, отпусти для отцепа; Pull — тянет сам, E ещё раз отменяет.";

            case PlayerStateId.Bash:
                return "Bash: крути прицел мышью или стиком/WASD, отпусти кнопку — отскок.";

            default:
                return string.Empty;
        }
    }

    static string StateColor(PlayerStateId state)
    {
        switch (state)
        {
            case PlayerStateId.Climb: return "<color=#7CFC00>Climb</color>";
            case PlayerStateId.Dash: return "<color=#FFD700>Dash</color>";
            case PlayerStateId.Grapple: return "<color=#00E5FF>Grapple</color>";
            case PlayerStateId.Bash: return "<color=#FF7BC8>Bash</color>";
            case PlayerStateId.WallSlide: return "<color=#FFA500>WallSlide</color>";
            default: return "<color=#FFFFFF>Normal</color>";
        }
    }

    static string Yes(bool value) => value ? "<color=#7CFC00>да</color>" : "<color=#FF6B6B>нет</color>";

    static string Fmt(Vector2 value) => $"({value.x:0.00}, {value.y:0.00})";
}
