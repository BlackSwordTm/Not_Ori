using UnityEngine;

/// <summary>Фабрика врагов: собирает тело, коллайдер, BashTarget и визуал из кода.</summary>
public static class EnemyFactory
{
    public static EnemyBase Spawn(EnemyKind kind, Vector2 position, Transform parent = null)
    {
        GameObject go = new GameObject(kind.ToString());
        go.transform.position = position;
        go.layer = LayerMask.NameToLayer("Enemy");
        if (parent != null)
            go.transform.SetParent(parent, true);

        Rigidbody2D body = go.AddComponent<Rigidbody2D>();
        body.freezeRotation = true;
        body.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
        body.interpolation = RigidbodyInterpolation2D.Interpolate;

        EnemyBase enemy = null;

        switch (kind)
        {
            case EnemyKind.Crawler:
            {
                body.gravityScale = 3f;
                BoxCollider2D col = go.AddComponent<BoxCollider2D>();
                col.size = new Vector2(1.0f, 0.55f);
                go.AddComponent<BashTarget>();
                enemy = go.AddComponent<CrawlerEnemy>();
                break;
            }
            case EnemyKind.Spitter:
            {
                body.bodyType = RigidbodyType2D.Kinematic;
                body.gravityScale = 0f;
                BoxCollider2D col = go.AddComponent<BoxCollider2D>();
                col.size = new Vector2(0.75f, 1.5f);
                col.offset = new Vector2(0f, 0.1f);
                go.AddComponent<BashTarget>();
                enemy = go.AddComponent<SpitterEnemy>();
                break;
            }
            case EnemyKind.Charger:
            {
                body.gravityScale = 3f;
                body.mass = 2.5f;
                BoxCollider2D col = go.AddComponent<BoxCollider2D>();
                col.size = new Vector2(1.3f, 0.85f);
                go.AddComponent<BashTarget>();
                enemy = go.AddComponent<ChargerEnemy>();
                break;
            }
            case EnemyKind.Flyer:
            {
                body.gravityScale = 0f;
                body.linearDamping = 0.2f;
                CircleCollider2D col = go.AddComponent<CircleCollider2D>();
                col.radius = 0.38f;
                go.AddComponent<BashTarget>();
                enemy = go.AddComponent<FlyerEnemy>();
                break;
            }
            case EnemyKind.Boss:
            {
                body.gravityScale = 3f;
                body.mass = 8f;
                BoxCollider2D col = go.AddComponent<BoxCollider2D>();
                col.size = new Vector2(2.6f, 2.9f);
                go.AddComponent<BashTarget>();
                AncientGuardian boss = go.AddComponent<AncientGuardian>();
                enemy = boss;
                break;
            }
        }

        return enemy;
    }
}
