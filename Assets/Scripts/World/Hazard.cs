using UnityEngine;

/// <summary>Шипы/тернии: наносят урон и отбрасывают духа. Ставятся на пол и стены.</summary>
public class Hazard : MonoBehaviour
{
    int _damage = 1;
    float _knockback = 9f;
    float _cooldown;
    SpriteRenderer[] _spikes;

    public static Hazard Spawn(Vector2 position, float width, int damage = 1, bool ceiling = false, Transform parent = null)
    {
        GameObject go = new GameObject("Hazard");
        go.transform.position = position;
        if (parent != null)
            go.transform.SetParent(parent, true);

        Hazard hazard = go.AddComponent<Hazard>();
        hazard.Build(width, damage, ceiling);
        return hazard;
    }

    void Build(float width, int damage, bool ceiling)
    {
        _damage = damage;
        int count = Mathf.Max(2, Mathf.RoundToInt(width / 0.55f));
        _spikes = new SpriteRenderer[count];

        for (int i = 0; i < count; i++)
        {
            float x = -width * 0.5f + (i + 0.5f) * (width / count);
            SpriteRenderer spike = Vis.Sprite(transform, "Spike", ArtLibrary.Triangle(64),
                Palette.DangerDark, 6, new Vector3(x, 0.18f, 0f), new Vector2(0.42f, 0.42f));
            spike.transform.localRotation = Quaternion.Euler(0f, 0f, ceiling ? 180f : 0f);
            _spikes[i] = spike;
        }

        BoxCollider2D trigger = gameObject.AddComponent<BoxCollider2D>();
        trigger.size = new Vector2(width * 0.92f, 0.5f);
        trigger.offset = new Vector2(0f, 0.25f);
        trigger.isTrigger = true;
    }

    void Update()
    {
        if (_cooldown > 0f)
            _cooldown -= Time.deltaTime;

        if (_spikes == null)
            return;

        for (int i = 0; i < _spikes.Length; i++)
        {
            if (_spikes[i] == null)
                continue;
            Color color = Color.Lerp(Palette.DangerDark, Palette.Danger, 0.35f + Mathf.Sin(Time.time * 2f + i) * 0.1f);
            _spikes[i].color = color;
        }
    }

    void OnTriggerStay2D(Collider2D other)
    {
        if (_cooldown > 0f)
            return;

        PlayerHealth player = other.GetComponentInParent<PlayerHealth>();
        if (player == null || !player.IsAlive)
            return;

        Vector2 direction = ((Vector2)player.transform.position - (Vector2)transform.position);
        if (direction.sqrMagnitude < 0.01f)
            direction = Vector2.up;
        direction = (direction.normalized + Vector2.up * 0.8f).normalized;

        player.TakeDamage(new DamageInfo(_damage, direction, _knockback, DamageSource.Hazard, gameObject));
        _cooldown = 0.8f;
    }
}
