using System.Collections;
using UnityEngine;

/// <summary>
/// Арена босса: закрывает проход, будит Стража, показывает полосу здоровья.
/// После смерти игрока бой сбрасывается, после победы ворота открываются навсегда.
/// </summary>
public class BossArena : MonoBehaviour
{
    Rect _arena;
    Vector2 _bossSpawn;
    GameObject _gate;
    EnemyBase _boss;
    bool _started;
    bool _defeated;

    public void Setup(Rect arena, Vector2 bossSpawn, GameObject gate, bool alreadyDefeated)
    {
        _arena = arena;
        _bossSpawn = bossSpawn;
        _gate = gate;
        _defeated = alreadyDefeated;

        BoxCollider2D trigger = gameObject.AddComponent<BoxCollider2D>();
        trigger.isTrigger = true;
        trigger.size = new Vector2(3f, arena.height - 2f);
        trigger.offset = new Vector2(arena.xMin + 1.5f - transform.position.x, arena.center.y - transform.position.y);

        if (_gate != null)
            _gate.SetActive(false);
    }

    void Start()
    {
        if (_defeated && _gate != null)
            _gate.SetActive(false);
    }

    void OnTriggerEnter2D(Collider2D other)
    {
        if (_started || _defeated)
            return;

        PlayerHealth player = other.GetComponentInParent<PlayerHealth>();
        if (player == null)
            return;

        _started = true;
        StartCoroutine(StartFight());
    }

    IEnumerator StartFight()
    {
        if (_gate != null)
            _gate.SetActive(true);

        CameraRig.Instance?.Shake(0.5f, 0.5f);
        AudioDirector.Instance?.PlaySfx(Sfx.BossRoar, 1f, 0f);
        yield return new WaitForSecondsRealtime(0.9f);

        _boss = EnemyFactory.Spawn(EnemyKind.Boss, _bossSpawn, transform.parent);
        if (_boss == null)
            yield break;

        AncientGuardian guardian = _boss as AncientGuardian;
        if (guardian != null)
            guardian.SetArena(_arena);

        _boss.Died += OnBossDied;
        GameManager.Instance?.BossStarted(_boss);
    }

    void OnBossDied(EnemyBase boss)
    {
        _defeated = true;
        _started = false;
        _boss = null;

        if (_gate != null)
            _gate.SetActive(false);
    }

    public void ResetFight()
    {
        if (_defeated)
        {
            if (_gate != null)
                _gate.SetActive(false);
            return;
        }

        if (_boss != null)
        {
            _boss.Died -= OnBossDied;
            Destroy(_boss.gameObject);
            _boss = null;
        }

        _started = false;
        if (_gate != null)
            _gate.SetActive(false);

        GameManager.Instance?.UI?.HideBossBar();
    }
}
