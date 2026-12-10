using UnityEngine;

/// <summary>Летающий враг: порхает вокруг дома, замечает духа и преследует его.</summary>
public class FlyerEnemy : EnemyBase
{
    Vector2 _home;
    float _phase;
    Transform _bodyRoot;
    Transform _wingUL;
    Transform _wingUR;
    Transform _wingLL;
    Transform _wingLR;
    Transform _antennaL;
    Transform _antennaR;
    SpriteRenderer _body;
    SpriteRenderer _glow;

    protected override void BuildVisual()
    {
        MaxHealth = 2;
        ContactDamage = 1;
        EssenceDrop = 5;
        _home = transform.position;
        _phase = Random.value * 6f;

        Vis.Sprite(transform, "Shadow", ArtLibrary.SoftCircle(128, 2.4f),
            Palette.WithAlpha(Palette.Ink, 0.3f), 12, new Vector3(0f, -0.62f, 0f), new Vector2(0.75f, 0.2f));

        _glow = Vis.Sprite(transform, "Glow", ArtLibrary.SoftCircle(128, 2f),
            Palette.WithAlpha(Palette.Boss, 0.09f), 13, Vector3.zero, new Vector2(1.5f, 1.5f));

        Vis.Sprite(transform, "Rim", ArtLibrary.SoftCircle(128, 0.55f),
            Palette.WithAlpha(Palette.Boss, 0.22f), 12, Vector3.zero, new Vector2(1.4f, 1.1f));

        _bodyRoot = Vis.Node("BodyRoot", transform, Vector3.zero).transform;

        Vis.Sprite(_bodyRoot, "Outline", ArtLibrary.SoftCircle(128, 0.5f),
            Palette.WithAlpha(Palette.Ink, 0.85f), 14, new Vector3(0f, 0.02f, 0f), new Vector2(1.15f, 0.9f));

        // крылья: две пары
        _wingUL = Vis.Sprite(_bodyRoot, "WingUL", ArtLibrary.Leaf(41),
            Palette.WithAlpha(Palette.Boss, 0.72f), 15, new Vector3(-0.3f, 0.15f, 0f), new Vector2(0.62f, 0.38f)).transform;
        _wingUL.localRotation = Quaternion.Euler(0f, 0f, 34f);
        _wingUR = Vis.Sprite(_bodyRoot, "WingUR", ArtLibrary.Leaf(42),
            Palette.WithAlpha(Palette.Boss, 0.72f), 15, new Vector3(0.3f, 0.15f, 0f), new Vector2(0.62f, 0.38f)).transform;
        _wingUR.localRotation = Quaternion.Euler(0f, 0f, -34f);

        _wingLL = Vis.Sprite(_bodyRoot, "WingLL", ArtLibrary.Leaf(43),
            Palette.WithAlpha(Palette.BossDeep, 0.7f), 14, new Vector3(-0.25f, -0.12f, 0f), new Vector2(0.42f, 0.28f)).transform;
        _wingLL.localRotation = Quaternion.Euler(0f, 0f, -12f);
        _wingLR = Vis.Sprite(_bodyRoot, "WingLR", ArtLibrary.Leaf(44),
            Palette.WithAlpha(Palette.BossDeep, 0.7f), 14, new Vector3(0.25f, -0.12f, 0f), new Vector2(0.42f, 0.28f)).transform;
        _wingLR.localRotation = Quaternion.Euler(0f, 0f, 12f);

        // пятна на крыльях
        Vis.Sprite(_wingUL, "Spot", ArtLibrary.SoftCircle(64, 1.6f), Palette.Gold, 16,
            new Vector3(0.08f, 0.02f, 0f), new Vector2(0.09f, 0.09f));
        Vis.Sprite(_wingUR, "Spot", ArtLibrary.SoftCircle(64, 1.6f), Palette.Gold, 16,
            new Vector3(0.08f, 0.02f, 0f), new Vector2(0.09f, 0.09f));

        // тело и голова
        _body = Vis.Sprite(_bodyRoot, "Body", ArtLibrary.SoftCircle(128, 0.45f),
            Palette.Boss, 17, new Vector3(0f, -0.06f, 0f), new Vector2(0.42f, 0.5f));
        Vis.Sprite(_bodyRoot, "Thorax", ArtLibrary.SoftCircle(128, 0.45f),
            Palette.MossBright, 18, new Vector3(0f, 0.1f, 0f), new Vector2(0.34f, 0.3f));
        Vis.Sprite(_bodyRoot, "Head", ArtLibrary.SoftCircle(128, 0.45f),
            Palette.WithAlpha(Palette.Ink, 0.85f), 19, new Vector3(0f, 0.27f, 0f), new Vector2(0.28f, 0.22f));

        Vis.Sprite(_bodyRoot, "EyeL", ArtLibrary.SoftCircle(64, 1.2f), Palette.Gold, 20,
            new Vector3(-0.08f, 0.3f, 0f), new Vector2(0.07f, 0.06f));
        Vis.Sprite(_bodyRoot, "EyeR", ArtLibrary.SoftCircle(64, 1.2f), Palette.Gold, 20,
            new Vector3(0.08f, 0.3f, 0f), new Vector2(0.07f, 0.06f));

        _antennaL = Vis.Sprite(_bodyRoot, "AntennaL", ArtLibrary.RoundedRect(64, 8f, 12),
            Palette.WithAlpha(Palette.MossBright, 0.8f), 19, new Vector3(-0.06f, 0.4f, 0f),
            new Vector2(0.025f, 0.22f)).transform;
        _antennaL.localRotation = Quaternion.Euler(0f, 0f, 26f);
        _antennaR = Vis.Sprite(_bodyRoot, "AntennaR", ArtLibrary.RoundedRect(64, 8f, 12),
            Palette.WithAlpha(Palette.MossBright, 0.8f), 19, new Vector3(0.06f, 0.4f, 0f),
            new Vector2(0.025f, 0.22f)).transform;
        _antennaR.localRotation = Quaternion.Euler(0f, 0f, -26f);

        RegisterRenderers(_body, _glow);
    }

    protected override void TickAI(float dt)
    {
        if (Body == null)
            return;

        Vector3 target;
        bool chasing = Player != null && Vector2.Distance(transform.position, Player.transform.position) < 12f;

        if (chasing)
        {
            target = Player.transform.position + Vector3.up * 0.6f;
        }
        else
        {
            float t = Time.time + _phase;
            target = (Vector3)_home + new Vector3(Mathf.Sin(t * 0.9f) * 2.2f, Mathf.Sin(t * 1.7f) * 1.1f, 0f);
        }

        Vector2 delta = target - transform.position;
        Vector2 desired = delta.sqrMagnitude > 0.04f
            ? delta.normalized * (chasing ? 3.8f : 2.2f)
            : Vector2.zero;

        Vector2 bob = new Vector2(0f, Mathf.Sin(Time.time * 5f + _phase) * 0.4f);
        Body.linearVelocity = Vector2.Lerp(Body.linearVelocity, desired + bob, 1f - Mathf.Exp(-4f * dt));

        if (Mathf.Abs(delta.x) > 0.05f)
            FaceTowards(delta.x);
    }

    protected override void Animate()
    {
        float t = Time.time;
        float flap = Mathf.Sin(t * 17f + _phase);

        if (_wingUL != null)
        {
            _wingUL.localRotation = Quaternion.Euler(0f, 0f, 34f + flap * 22f);
            _wingUL.localScale = new Vector3(0.62f * (1f + flap * 0.08f), 0.38f, 1f);
        }
        if (_wingUR != null)
        {
            _wingUR.localRotation = Quaternion.Euler(0f, 0f, -34f - flap * 22f);
            _wingUR.localScale = new Vector3(0.62f * (1f - flap * 0.08f), 0.38f, 1f);
        }
        if (_wingLL != null)
            _wingLL.localRotation = Quaternion.Euler(0f, 0f, -12f + Mathf.Sin(t * 17f + 1.6f) * 12f);
        if (_wingLR != null)
            _wingLR.localRotation = Quaternion.Euler(0f, 0f, 12f - Mathf.Sin(t * 17f + 1.6f) * 12f);

        if (_bodyRoot != null)
        {
            _bodyRoot.localPosition = new Vector3(0f, Mathf.Sin(t * 5f + _phase) * 0.05f, 0f);
            _bodyRoot.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(t * 3f) * 3f);
        }

        if (_antennaL != null)
            _antennaL.localRotation = Quaternion.Euler(0f, 0f, 26f + Mathf.Sin(t * 6f) * 10f);
        if (_antennaR != null)
            _antennaR.localRotation = Quaternion.Euler(0f, 0f, -26f - Mathf.Sin(t * 6f + 1f) * 10f);

        if (_glow != null)
            _glow.color = Palette.WithAlpha(Palette.Boss, 0.14f + Mathf.Sin(t * 4f) * 0.05f);
    }
}
