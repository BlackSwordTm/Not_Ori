using UnityEngine;

/// <summary>
/// Точка входа в игру. Создаёт менеджеры, камеру, игрока, фон и интерфейс. Биом может быть
/// уже собран в Forest (Biome_01 после синхронизации с BiomePreview) — тогда LevelBuilder
/// принимает готовую геометрию и восстанавливает данные святынь, колодцев и сфер; если
/// Biome_01 нет, мир собирается из кода как раньше.
/// </summary>
public class GameBootstrap : MonoBehaviour
{
    static bool _autoStarted;

    [Tooltip("Конфиг движения. Если пуст — используются значения по умолчанию из кода.")]
    public PlayerMovementConfig movementConfig;

    public GameManager Manager { get; private set; }
    public PlayerController Player { get; private set; }

    void Awake()
    {
        bool benchmark = HasArg("-benchmark");
        Application.targetFrameRate = benchmark ? -1 : 120;
        QualitySettings.vSyncCount = 0;
        Time.fixedDeltaTime = PhysicsWorld.FixedDeltaTime;

        SettingsStore.Load();

        Manager = gameObject.AddComponent<GameManager>();

        GameObject audioGo = new GameObject("Audio");
        audioGo.transform.SetParent(transform, false);
        audioGo.AddComponent<AudioDirector>();

        GameObject vfxGo = new GameObject("VFX");
        vfxGo.transform.SetParent(transform, false);
        vfxGo.AddComponent<VfxManager>();

        Camera camera = BuildCamera();

        LevelBuilder level = gameObject.AddComponent<LevelBuilder>();
        level.Build();

        CameraRig rig = camera.GetComponent<CameraRig>();
        rig.SetBounds(level.WorldBounds);
        rig.SnapTo(level.MenuViewPosition);

        Player = BuildPlayer(level.StartPosition);

        GameObject backgroundGo = new GameObject("Background");
        backgroundGo.transform.SetParent(transform, false);
        ForestBackground background = backgroundGo.AddComponent<ForestBackground>();
        background.Build(camera, level.WorldBounds);

        UIRoot ui = new GameObject("UI").AddComponent<UIRoot>();

        Manager.Bind(Player, Player.GetComponent<PlayerHealth>(), rig, level, ui);
        Manager.Boot();

        // служебный автозапуск для профилирования/скриншотов: NotOriDev.exe -autostart
        if (!_autoStarted)
        {
            foreach (string arg in System.Environment.GetCommandLineArgs())
            {
                if (arg == "-autostart")
                {
                    _autoStarted = true;
                    Manager.StartNewGame();
                    break;
                }
            }
        }
    }

    static bool HasArg(string value)
    {
        foreach (string arg in System.Environment.GetCommandLineArgs())
            if (arg == value)
                return true;
        return false;
    }

    Camera BuildCamera()
    {
        GameObject go = new GameObject("Main Camera");
        go.tag = "MainCamera";
        go.transform.position = new Vector3(10f, 8f, -10f);

        Camera camera = go.AddComponent<Camera>();
        camera.orthographic = true;
        camera.orthographicSize = 7.2f;
        camera.nearClipPlane = 0.1f;
        camera.farClipPlane = 500f;
        camera.clearFlags = CameraClearFlags.SolidColor;
        camera.backgroundColor = Palette.BgDeep;
        camera.allowHDR = false;

        go.AddComponent<AudioListener>();
        go.AddComponent<CameraRig>();
        return camera;
    }

    PlayerController BuildPlayer(Vector2 spawn)
    {
        GameObject go = new GameObject("Player");
        go.layer = LayerMask.NameToLayer("Player");
        go.transform.position = spawn;

        // сначала визуал: контроллер в Awake ищет готовый visualRoot
        PlayerVisual visual = go.AddComponent<PlayerVisual>();

        PlayerController.QuietConfigWarning = true;
        PlayerController controller = go.AddComponent<PlayerController>();
        PlayerController.QuietConfigWarning = false;
        PlayerMovementConfig config = movementConfig != null
            ? movementConfig
            : ScriptableObject.CreateInstance<PlayerMovementConfig>();

        controller.ConfigureRuntime(config, PlayerAbility.None, visual.Root, spawn);

        go.AddComponent<PlayerHealth>();
        go.AddComponent<PlayerCombat>();

        return controller;
    }
}
