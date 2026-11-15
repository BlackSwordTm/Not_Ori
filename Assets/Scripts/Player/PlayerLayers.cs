using UnityEngine;

/// <summary>
/// Кэш слоёв и масок, которые нужны контроллеру персонажа.
/// Единственное место, где читываются имена слоёв из <see cref="PhysicsWorld.Layers"/>.
/// Если слой не создан в проекте — пишет понятную ошибку вместо тихого «ничего не работает».
/// </summary>
public static class PlayerLayers
{
    static bool _initialized;
    static bool _valid;
    static int _groundMask;
    static int _playerMask;
    static int _enemyMask;

    /// <summary>Слой статичной геометрии и платформ (Ground).</summary>
    public static int GroundMask { get { Ensure(); return _groundMask; } }
    /// <summary>Слой персонажа (Player).</summary>
    public static int PlayerMask { get { Ensure(); return _playerMask; } }
    /// <summary>Слой врагов (Enemy).</summary>
    public static int EnemyMask { get { Ensure(); return _enemyMask; } }

    /// <summary>
    /// Маска для проб «на чём стою / во что упираюсь»: земля + враги (по врагам тоже можно стоять)
    /// + Default (страховка, если геометрию забыли перевести на слой Ground).
    /// </summary>
    public static int StandMask => GroundMask | EnemyMask | 1;

    /// <summary>Сбросить кэш (например, после правки слоёв в редакторе).</summary>
    public static void Invalidate()
    {
        _initialized = false;
    }

    static void Ensure()
    {
        if (_initialized)
            return;

        _initialized = true;

        int ground = PhysicsWorld.Layers.Ground;
        int player = PhysicsWorld.Layers.Player;
        int enemy = PhysicsWorld.Layers.Enemy;

        _valid = ground >= 0 && player >= 0 && enemy >= 0;
        if (_valid)
        {
            _groundMask = 1 << ground;
            _playerMask = 1 << player;
            _enemyMask = 1 << enemy;
            return;
        }

        // Fallback: чтобы прототип можно было запустить до настройки слоёв,
        // считаем землёй всё, что не игрок (включая Default).
        _groundMask = ~0;
        _playerMask = 0;
        _enemyMask = 0;

        Debug.LogError(
            "PlayerLayers: в проекте не созданы слои 'Ground', 'Player', 'Enemy'!\n" +
            "Project Settings -> Tags and Layers -> Layers: 8 = Ground, 9 = Player, 10 = Enemy.\n" +
            "Пока используются резервные маски — физика персонажа может вести себя непредсказуемо.");
    }
}
