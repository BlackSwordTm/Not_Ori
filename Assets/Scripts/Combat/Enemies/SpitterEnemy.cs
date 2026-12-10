using UnityEngine;

/// <summary>Плевун: сидит на месте и стреляет снарядами, которые можно отбить Bash'ем.</summary>
public class SpitterEnemy : EnemyBase
{
    float _shootTimer = 1.6f;
    Transform _stemRoot;
    Transform _bulb;
    SpriteRenderer _bulbRenderer;
    SpriteRenderer _eye;
    SpriteRenderer _glow;
    SpriteRenderer _mouth;
    Transform[] _petals;

    protected override void BuildVisual()
    {
        MaxHealth = 3;
        ContactDamage = 1;
        EssenceDrop = 6;

        Vis.Sprite(transform, "Shadow", ArtLibrary.SoftCircle(128, 2.2f),
            Palette.WithAlpha(Palette.Ink, 0.5f), 12, new Vector3(0f, -0.68f, 0f), new Vector2(0.9f, 0.26f));

        _glow = Vis.Sprite(transform, "Glow", ArtLibrary.SoftCircle(128, 2f),
            Palette.WithAlpha(Palette.Boss, 0.07f), 13, new Vector3(0f, 0.45f, 0f), new Vector2(1.5f, 1.5f));

        Vis.Sprite(transform, "Rim", ArtLibrary.SoftCircle(128, 0.55f),
            Palette.WithAlpha(Palette.MossBright, 0.16f), 14, new Vector3(0f, 0.35f, 0f), new Vector2(1.35f, 1.45f));

        // корневище
        for (int i = 0; i < 3; i++)
        {
            float angle = -28f + i * 28f;
            SpriteRenderer root = Vis.Sprite(transform, "Root", ArtLibrary.RoundedRect(64, 12f, 18),
                Palette.Wood, 14, new Vector3(0f, -0.62f, 0f), new Vector2(0.16f, 0.65f), true);
            root.transform.localRotation = Quaternion.Euler(0f, 0f, angle);
            root.transform.localPosition = new Vector3(Mathf.Sin(angle * Mathf.Deg2Rad) * 0.2f, -0.62f, 0f);
        }

        _stemRoot = Vis.Node("StemRoot", transform, new Vector3(0f, -0.55f, 0f)).transform;
        Vis.Sprite(_stemRoot, "StemLower", ArtLibrary.RoundedRect(64, 12f, 18),
            Palette.Terrain, 15, new Vector3(0f, 0.2f, 0f), new Vector2(0.24f, 0.75f), true);
        Vis.Sprite(_stemRoot, "StemUpper", ArtLibrary.RoundedRect(64, 12f, 18),
            Palette.Moss, 15, new Vector3(0f, 0.62f, 0f), new Vector2(0.17f, 0.6f), true);

        // листья
        Vis.Sprite(transform, "LeafL", ArtLibrary.Leaf(21), Palette.Moss, 16,
            new Vector3(-0.3f, -0.18f, 0f), new Vector2(0.42f, 0.18f)).transform.localRotation =
            Quaternion.Euler(0f, 0f, 35f);
        Vis.Sprite(transform, "LeafR", ArtLibrary.Leaf(22), Palette.MossBright, 16,
            new Vector3(0.32f, -0.28f, 0f), new Vector2(0.36f, 0.16f)).transform.localRotation =
            Quaternion.Euler(0f, 0f, -32f);
        Vis.Sprite(transform, "LeafLow", ArtLibrary.Leaf(23), Palette.TerrainLight, 15,
            new Vector3(-0.16f, -0.5f, 0f), new Vector2(0.3f, 0.13f)).transform.localRotation =
            Quaternion.Euler(0f, 0f, 72f);

        // головка-бутон
        _bulb = Vis.Node("Bulb", transform, new Vector3(0f, 0.55f, 0f)).transform;

        _petals = new Transform[6];
        for (int i = 0; i < _petals.Length; i++)
        {
            float angle = i * 60f;
            SpriteRenderer petal = Vis.Sprite(_bulb, "Petal", ArtLibrary.Leaf(30 + i),
                Palette.WithAlpha(Palette.Boss, 0.92f), 16, Vector3.zero, new Vector2(0.2f, 0.52f));
            petal.transform.localRotation = Quaternion.Euler(0f, 0f, angle);
            petal.transform.localPosition = Quaternion.Euler(0f, 0f, angle) * Vector3.up * 0.26f;
            _petals[i] = petal.transform;
        }

        _bulbRenderer = Vis.Sprite(_bulb, "Bulb", ArtLibrary.SoftCircle(128, 0.45f),
            Palette.BossDeep, 17, Vector3.zero, new Vector2(0.72f, 0.68f));
        Vis.Sprite(_bulb, "BulbOutline", ArtLibrary.SoftCircle(128, 0.5f),
            Palette.WithAlpha(Palette.Ink, 0.9f), 16, Vector3.zero, new Vector2(0.82f, 0.78f));
        _mouth = Vis.Sprite(_bulb, "Mouth", ArtLibrary.SoftCircle(128, 0.5f),
            Palette.Ink, 18, new Vector3(0f, -0.02f, 0f), new Vector2(0.34f, 0.3f));
        _eye = Vis.Sprite(_bulb, "Eye", ArtLibrary.SoftCircle(64, 1.1f),
            Palette.Gold, 19, new Vector3(0f, 0.04f, 0f), new Vector2(0.18f, 0.18f));

        // усики
        for (int i = 0; i < 2; i++)
        {
            SpriteRenderer tendril = Vis.Sprite(_bulb, "Tendril", ArtLibrary.RoundedRect(64, 8f, 14),
                Palette.WithAlpha(Palette.Moss, 0.8f), 17, new Vector3(i == 0 ? -0.32f : 0.32f, 0.1f, 0f),
                new Vector2(0.04f, 0.32f));
            tendril.transform.localRotation = Quaternion.Euler(0f, 0f, i == 0 ? 38f : -38f);
        }

        RegisterRenderers(_bulbRenderer, _eye, _glow, _mouth);
    }

    protected override void TickAI(float dt)
    {
        if (Player == null)
            return;

        float distance = Vector2.Distance(transform.position, Player.transform.position);
        if (distance > 14f)
            return;

        _shootTimer -= dt;
        Vector2 toPlayer = ((Vector2)Player.transform.position - (Vector2)transform.position).normalized;
        float angle = Mathf.Atan2(toPlayer.y, toPlayer.x) * Mathf.Rad2Deg - 90f;
        _bulb.localRotation = Quaternion.Euler(0f, 0f, Mathf.LerpAngle(_bulb.localRotation.eulerAngles.z, angle, dt * 4f));

        if (_shootTimer > 0f)
            return;

        _shootTimer = 2.6f;

        if (!SeePlayer(15f))
            return;

        Vector2 spawn = (Vector2)_bulb.position + toPlayer * 0.45f;
        Projectile.Spawn(spawn, toPlayer, 7.5f, 1, false, Palette.Boss, 0.3f, 6f);

        VfxManager.Instance?.Burst(spawn, Palette.Boss, 10, 2.4f, 0.16f, 0.35f);
        AudioDirector.Instance?.PlaySfx(Sfx.Hit, 0.35f);
    }

    protected override void Animate()
    {
        if (_bulbRenderer == null)
            return;

        float t = Time.time;
        float pulse = 1f + Mathf.Sin(t * 2.4f) * 0.05f;
        _bulbRenderer.transform.localScale = new Vector3(0.72f * pulse, 0.68f * pulse, 1f);

        if (_stemRoot != null)
        {
            _stemRoot.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(t * 1.7f) * 2.2f);
            _stemRoot.localPosition = new Vector3(0f, -0.55f + Mathf.Sin(t * 2.1f) * 0.012f, 0f);
        }

        // лепестки приоткрываются перед выстрелом
        float charge = 1f - Mathf.Clamp01(_shootTimer / 2.6f);
        float open = 0.02f + charge * 0.12f;
        if (_petals != null)
        {
            for (int i = 0; i < _petals.Length; i++)
            {
                if (_petals[i] == null)
                    continue;
                float angle = i * 60f;
                _petals[i].localRotation = Quaternion.Euler(0f, 0f, angle);
                _petals[i].localPosition = Quaternion.Euler(0f, 0f, angle) * Vector3.up * (0.26f + open);
            }
        }

        if (_eye != null)
            _eye.color = Color.Lerp(Palette.Gold, Palette.Danger, 0.28f + Mathf.Sin(t * 3f) * 0.18f + charge * 0.4f);

        if (_mouth != null)
            _mouth.transform.localScale = new Vector3(0.34f + charge * 0.07f, 0.3f + charge * 0.06f, 1f);

        if (_glow != null)
            _glow.color = Palette.WithAlpha(Palette.Boss, 0.1f + Mathf.Sin(t * 2f) * 0.03f + charge * 0.1f);
    }
}
