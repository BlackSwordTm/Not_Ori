/// <summary>Глобальные состояния игры.</summary>
public enum GameState
{
    MainMenu,
    Playing,
    Paused,
    Dead,
    Victory
}

/// <summary>Типы звуковых эффектов. Клип генерируется процедурно в AudioDirector.</summary>
public enum Sfx
{
    Jump,
    DoubleJump,
    Dash,
    Land,
    Hurt,
    Die,
    Slash,
    Hit,
    Bash,
    Pickup,
    Checkpoint,
    Heal,
    Shrine,
    BossRoar,
    BossSlam,
    Victory,
    MenuClick,
    MenuHover,
    Unlock,
    FootNear, FootFar, FootBrake, LandHeavy,
    WallGrip, WallStep, WallJump,
    HookSwing, HookPull, HookRelease, GlideOpen, BashAim, BashLaunch,
    SpiritWind, SpiritScrape, RopeStrain
}

/// <summary>Тип источника урона — нужен для разных реакций (игрок/враг/шипы).</summary>
public enum DamageSource
{
    Player,
    Enemy,
    Hazard,
    Environment
}

/// <summary>Типы подобранных сфер.</summary>
public enum OrbKind
{
    Life,
    Energy,
    Essence
}

/// <summary>Виды платформ биома (влияют на внешний вид и физику).</summary>
public enum PlatformKind
{
    Moss,
    Stone,
    Wood,
    OneWay,
    Moving,
    Breakable
}
