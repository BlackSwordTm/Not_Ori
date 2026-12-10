using UnityEngine;

/// <summary>Мшистый жук: патрулирует платформу, разворачивается у края и стены.</summary>
public class CrawlerEnemy : EnemyBase
{
    int _direction = 1;
    float _speed = 2.4f;
    float _homeX;
    const float PatrolRange = 4.5f;

    Transform _bodyRoot;
    Transform _headRoot;
    Transform _antennaL;
    Transform _antennaR;
    SpriteRenderer _shell;
    SpriteRenderer _eyeL;
    SpriteRenderer _eyeR;
    SpriteRenderer _glow;
    SpriteRenderer _mandibleL;
    SpriteRenderer _mandibleR;
    Transform[] _legs;

    protected override void BuildVisual()
    {
        MaxHealth = 2;
        ContactDamage = 1;
        EssenceDrop = 4;
        _homeX = transform.position.x;

        Vis.Sprite(transform, "Shadow", ArtLibrary.SoftCircle(128, 2.2f),
            Palette.WithAlpha(Palette.Ink, 0.5f), 12, new Vector3(0f, -0.42f, 0f), new Vector2(1.15f, 0.28f));

        _glow = Vis.Sprite(transform, "Glow", ArtLibrary.SoftCircle(128, 2f),
            Palette.WithAlpha(Palette.Danger, 0.07f), 13, Vector3.zero, new Vector2(1.4f, 1.0f));

        Vis.Sprite(transform, "Rim", ArtLibrary.SoftCircle(128, 0.55f),
            Palette.WithAlpha(Palette.MossBright, 0.18f), 14, Vector3.zero, new Vector2(1.45f, 0.9f));

        _bodyRoot = Vis.Node("ShellRoot", transform, Vector3.zero).transform;

        Vis.Sprite(_bodyRoot, "Outline", ArtLibrary.SoftCircle(128, 0.5f),
            Palette.WithAlpha(Palette.Ink, 0.85f), 15, Vector3.zero, new Vector2(1.3f, 0.84f));

        // брюшко и сегменты панциря
        Vis.Sprite(_bodyRoot, "Abdomen", ArtLibrary.SoftCircle(128, 0.45f),
            Palette.Terrain, 16, new Vector3(-0.2f, -0.02f, 0f), new Vector2(0.95f, 0.62f));

        SpriteRenderer back = Vis.Sprite(_bodyRoot, "ShellBack", ArtLibrary.SoftCircle(128, 0.45f),
            Palette.TerrainLight, 17, new Vector3(-0.38f, 0.05f, 0f), new Vector2(0.64f, 0.56f));
        SpriteRenderer mid = Vis.Sprite(_bodyRoot, "ShellMid", ArtLibrary.SoftCircle(128, 0.45f),
            Palette.Moss, 18, new Vector3(-0.05f, 0.1f, 0f), new Vector2(0.66f, 0.6f));
        _shell = Vis.Sprite(_bodyRoot, "ShellFront", ArtLibrary.SoftCircle(128, 0.45f),
            Palette.MossBright, 19, new Vector3(0.27f, 0.07f, 0f), new Vector2(0.56f, 0.5f));

        // прожилки и мох
        Vis.Sprite(_bodyRoot, "Ridge", ArtLibrary.RoundedRect(64, 12f, 18),
            Palette.WithAlpha(Palette.MossBright, 0.55f), 20, new Vector3(-0.08f, 0.3f, 0f),
            new Vector2(0.72f, 0.06f), true);
        Vis.Sprite(_bodyRoot, "MossA", ArtLibrary.MossPatch(3), Palette.WithAlpha(Palette.Moss, 0.8f),
            20, new Vector3(-0.32f, 0.22f, 0f), new Vector2(0.34f, 0.2f));
        Vis.Sprite(_bodyRoot, "MossB", ArtLibrary.MossPatch(5), Palette.WithAlpha(Palette.MossBright, 0.55f),
            20, new Vector3(0.18f, 0.26f, 0f), new Vector2(0.22f, 0.14f));

        // голова
        _headRoot = Vis.Node("HeadRoot", transform, new Vector3(0.56f, 0.02f, 0f)).transform;
        Vis.Sprite(_headRoot, "HeadOutline", ArtLibrary.SoftCircle(128, 0.45f),
            Palette.WithAlpha(Palette.Ink, 0.9f), 18, Vector3.zero, new Vector2(0.54f, 0.46f));
        Vis.Sprite(_headRoot, "Head", ArtLibrary.SoftCircle(128, 0.45f),
            Palette.Stone, 19, Vector3.zero, new Vector2(0.46f, 0.38f));
        Vis.Sprite(_headRoot, "Face", ArtLibrary.SoftCircle(128, 1.8f),
            Palette.WithAlpha(Palette.Ink, 0.85f), 20, new Vector3(0.08f, -0.02f, 0f), new Vector2(0.3f, 0.2f));

        _eyeL = Vis.Sprite(_headRoot, "EyeL", ArtLibrary.SoftCircle(64, 1.2f),
            Palette.Danger, 21, new Vector3(0.08f, 0.1f, 0f), new Vector2(0.1f, 0.08f));
        _eyeR = Vis.Sprite(_headRoot, "EyeR", ArtLibrary.SoftCircle(64, 1.2f),
            Palette.Danger, 21, new Vector3(0.2f, 0.08f, 0f), new Vector2(0.07f, 0.07f));

        _mandibleL = Vis.Sprite(_headRoot, "MandibleL", ArtLibrary.Triangle(64),
            Palette.Gold, 20, new Vector3(0.25f, -0.12f, 0f), new Vector2(0.1f, 0.16f));
        _mandibleL.transform.localRotation = Quaternion.Euler(0f, 0f, -30f);
        _mandibleR = Vis.Sprite(_headRoot, "MandibleR", ArtLibrary.Triangle(64),
            Palette.Gold, 20, new Vector3(0.25f, 0.02f, 0f), new Vector2(0.08f, 0.13f));
        _mandibleR.transform.localRotation = Quaternion.Euler(0f, 0f, 30f);

        _antennaL = Vis.Sprite(_headRoot, "AntennaL", ArtLibrary.RoundedRect(64, 8f, 14),
            Palette.WithAlpha(Palette.MossBright, 0.85f), 20, new Vector3(0.08f, 0.28f, 0f),
            new Vector2(0.035f, 0.3f)).transform;
        _antennaL.localRotation = Quaternion.Euler(0f, 0f, 28f);
        _antennaR = Vis.Sprite(_headRoot, "AntennaR", ArtLibrary.RoundedRect(64, 8f, 14),
            Palette.WithAlpha(Palette.MossBright, 0.85f), 20, new Vector3(-0.04f, 0.29f, 0f),
            new Vector2(0.03f, 0.26f)).transform;
        _antennaR.localRotation = Quaternion.Euler(0f, 0f, -24f);

        // шесть лап
        _legs = new Transform[6];
        for (int i = 0; i < _legs.Length; i++)
        {
            float x = -0.44f + i * 0.17f;
            float side = i < 3 ? -1f : 1f;
            Transform root = Vis.Node("Leg" + i, transform, new Vector3(x, -0.22f, 0f)).transform;
            SpriteRenderer upper = Vis.Sprite(root, "Upper", ArtLibrary.RoundedRect(64, 8f, 14),
                Palette.Moss, 15, new Vector3(0f, -0.1f, 0f), new Vector2(0.06f, 0.18f));
            upper.transform.localRotation = Quaternion.Euler(0f, 0f, side * 18f);
            Vis.Sprite(root, "Foot", ArtLibrary.SoftCircle(64, 1.6f),
                Palette.TerrainLight, 15, new Vector3(side * 0.07f, -0.2f, 0f), new Vector2(0.12f, 0.06f));
            _legs[i] = root;
        }

        RegisterRenderers(back, mid, _shell, _eyeL, _eyeR, _glow, _mandibleL, _mandibleR);
    }

    protected override void TickAI(float dt)
    {
        if (Body == null)
            return;

        bool wallAhead = Physics2D.Raycast(
            (Vector2)transform.position + Vector2.right * _direction * 0.6f,
            Vector2.right * _direction, 0.35f, PlayerLayers.GroundMask).collider != null;

        bool groundAhead = Physics2D.Raycast(
            (Vector2)transform.position + Vector2.right * _direction * 0.55f + Vector2.down * 0.2f,
            Vector2.down, 0.7f, PlayerLayers.GroundMask).collider != null;

        if (wallAhead || !groundAhead ||
            (transform.position.x > _homeX + PatrolRange && _direction > 0) ||
            (transform.position.x < _homeX - PatrolRange && _direction < 0))
        {
            _direction *= -1;
            FaceTowards(_direction);
        }

        Body.linearVelocity = new Vector2(_direction * _speed, Body.linearVelocity.y);
    }

    protected override void Animate()
    {
        if (_bodyRoot == null)
            return;

        float t = Time.time;
        _bodyRoot.localPosition = new Vector3(0f, Mathf.Sin(t * 9f) * 0.025f, 0f);
        _bodyRoot.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(t * 6f) * 2f);

        if (_headRoot != null)
            _headRoot.localPosition = new Vector3(0.56f, 0.02f + Mathf.Sin(t * 9f + 1f) * 0.02f, 0f);

        if (_legs != null)
        {
            for (int i = 0; i < _legs.Length; i++)
            {
                if (_legs[i] == null)
                    continue;
                float side = i < 3 ? -1f : 1f;
                float angle = side * 18f + Mathf.Sin(t * 11f + i * 1.1f) * 16f;
                _legs[i].localRotation = Quaternion.Euler(0f, 0f, angle);
            }
        }

        if (_antennaL != null)
            _antennaL.localRotation = Quaternion.Euler(0f, 0f, 28f + Mathf.Sin(t * 5f) * 8f);
        if (_antennaR != null)
            _antennaR.localRotation = Quaternion.Euler(0f, 0f, -24f - Mathf.Sin(t * 5.6f + 1f) * 8f);

        if (_mandibleL != null)
            _mandibleL.transform.localRotation = Quaternion.Euler(0f, 0f, -30f + Mathf.Sin(t * 8f) * 10f);
        if (_mandibleR != null)
            _mandibleR.transform.localRotation = Quaternion.Euler(0f, 0f, 30f - Mathf.Sin(t * 8f + 1f) * 10f);

        if (_shell != null)
        {
            float breathe = 1f + Mathf.Sin(t * 4f) * 0.025f;
            _shell.transform.localScale = new Vector3(0.56f * breathe, 0.5f * breathe, 1f);
        }

        if (_glow != null)
            _glow.color = Palette.WithAlpha(Palette.Danger, 0.1f + Mathf.Sin(t * 3f) * 0.04f);
    }
}
