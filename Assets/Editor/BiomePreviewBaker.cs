using System.Collections.Generic;
using System.IO;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace NotOri
{
    /// <summary>
    /// Собирает статическую сцену-превью биома: все платформы, декор, врагов, святыни,
    /// колодцы и элементы платформинга становятся обычными объектами сцены, которые можно
    /// рассматривать в Scene view. Игровая сцена Forest остаётся нетронутой.
    /// </summary>
    public static class BiomePreviewBaker
    {
        const string PreviewPath = "Assets/Scenes/BiomePreview.unity";
        const string ForestPath = "Assets/Scenes/Forest.unity";
        const string SpriteFolder = "Assets/Generated/BiomePreview";

        static readonly Dictionary<int, Sprite> SpriteCache = new Dictionary<int, Sprite>();

        [MenuItem("Not Ori/Собрать сцену-превью биома", priority = 20)]
        public static void Bake()
        {
            if (EditorApplication.isPlaying)
            {
                EditorUtility.DisplayDialog("Not Ori", "Сначала выйдите из Play Mode.", "Ок");
                return;
            }

            if (!AssetDatabase.IsValidFolder("Assets/Generated"))
                AssetDatabase.CreateFolder("Assets", "Generated");
            if (!AssetDatabase.IsValidFolder(SpriteFolder))
                AssetDatabase.CreateFolder("Assets/Generated", "BiomePreview");

            Scene current = SceneManager.GetActiveScene();
            bool untitled = string.IsNullOrEmpty(current.path);
            Scene preview = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,
                untitled ? NewSceneMode.Single : NewSceneMode.Additive);
            SceneManager.SetActiveScene(preview);

            GameObject root = new GameObject("BiomePreview");
            AddNote(root.transform);

            GameObject builderGo = new GameObject("PreviewBuilder");
            LevelBuilder builder = builderGo.AddComponent<LevelBuilder>();
            builder.Build();

            Transform world = builder.World;
            if (world != null)
                world.SetParent(root.transform, true);

            Object.DestroyImmediate(builderGo);

            foreach (SkillTree tree in root.GetComponentsInChildren<SkillTree>(true))
                tree.EnsureBuilt();

            foreach (EnemyBase enemy in root.GetComponentsInChildren<EnemyBase>(true))
                BuildEnemyVisual(enemy);

            // манекен духа для просмотра модели в превью
            GameObject playerPreview = new GameObject("PreviewPlayer");
            playerPreview.transform.SetParent(root.transform, true);
            playerPreview.transform.position = new Vector3(builder.StartPosition.x, builder.StartPosition.y, 0f);
            playerPreview.AddComponent<PlayerVisual>().EnsureBuilt();
            AddLabel(root.transform, new Vector3(builder.StartPosition.x, builder.StartPosition.y + 2.1f, 0f),
                "Дух", 20, new Color(0.62f, 0.93f, 0.85f, 0.95f));

            // босс не спавнится LevelBuilder-ом — добавляем его в арену для превью
            EnemyBase boss = EnemyFactory.Spawn(EnemyKind.Boss, new Vector2(128f, 2f), root.transform);
            if (boss != null)
            {
                BuildEnemyVisual(boss);
                AddLabel(root.transform, new Vector3(128f, 5.4f, 0f), "Древний Страж", 28, new Color(0.75f, 0.36f, 0.88f, 1f));
            }

            AddBackground(root.transform, builder.WorldBounds);
            PersistSprites(root.transform);
            AddRoomLabels(root.transform, builder);
            AddPlatformingLabels(root.transform);
            AddLabel(root.transform, new Vector3(builder.StartPosition.x, builder.StartPosition.y + 2.2f, 0f),
                "Старт игрока", 20, new Color(0.62f, 0.93f, 0.85f, 0.95f));
            AddCamera(root.transform, builder.WorldBounds);

            EditorSceneManager.SaveScene(preview, PreviewPath);
            if (!untitled)
            {
                SceneManager.SetActiveScene(current);
                EditorSceneManager.CloseScene(preview, true);
            }

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            Debug.Log("[Not Ori] Сцена-превью собрана: " + PreviewPath);
            EditorSceneManager.OpenScene(PreviewPath, OpenSceneMode.Single);
        }

        [MenuItem("Not Ori/Открыть сцену-превью биома", priority = 21)]
        public static void OpenPreview()
        {
            if (File.Exists(PreviewPath))
                EditorSceneManager.OpenScene(PreviewPath, OpenSceneMode.Single);
            else
                Bake();
        }

        /// <summary>
        /// Перенести актуальный Biome_01 из BiomePreview в Forest. Forest остаётся игровой
        /// сценой: в нём лежат GameBootstrap и уже собранный биом; при запуске LevelBuilder
        /// не строит второй мир, а восстанавливает данные компонентов.
        /// </summary>
        [MenuItem("Not Ori/Синхронизировать Forest с превью", priority = 22)]
        public static void SyncForestFromPreview()
        {
            if (EditorApplication.isPlaying)
            {
                EditorUtility.DisplayDialog("Not Ori", "Сначала выйдите из Play Mode.", "Ок");
                return;
            }

            if (!Application.isBatchMode)
                EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo();

            Scene preview = EditorSceneManager.OpenScene(PreviewPath, OpenSceneMode.Single);
            Scene forest = EditorSceneManager.OpenScene(ForestPath, OpenSceneMode.Additive);
            SceneManager.SetActiveScene(forest);

            GameObject source = null;
            foreach (GameObject root in preview.GetRootGameObjects())
            {
                if (root.name == "Biome_01")
                    source = root;
                else
                {
                    Transform child = root.transform.Find("Biome_01");
                    if (child != null)
                        source = child.gameObject;
                }
            }

            GameObject game = null;
            foreach (GameObject root in forest.GetRootGameObjects())
                if (root.name == "Game")
                    game = root;

            if (source == null || game == null)
            {
                Debug.LogError("[Not Ori] Не найден Biome_01 в превью или Game в Forest.");
                return;
            }

            foreach (GameObject root in forest.GetRootGameObjects())
                if (root.name == "Biome_01")
                    Object.DestroyImmediate(root);

            GameObject clone = Object.Instantiate(source);
            clone.name = "Biome_01";
            clone.transform.SetParent(null, true);
            SceneManager.MoveGameObjectToScene(clone, forest);
            clone.transform.SetParent(game.transform, false);
            clone.transform.localPosition = Vector3.zero;

            EditorSceneManager.SaveScene(forest, ForestPath);
            EditorSceneManager.CloseScene(preview, true);
            EditorSceneManager.OpenScene(ForestPath, OpenSceneMode.Single);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            Debug.Log("[Not Ori] Forest синхронизирован с превью: " + ForestPath);
        }

        /// <summary>Диагностика: крупные спрайты в превью.</summary>
        public static void DumpLarge()
        {
            EditorSceneManager.OpenScene(PreviewPath, OpenSceneMode.Single);
            SpriteRenderer[] renderers = Object.FindObjectsByType<SpriteRenderer>(FindObjectsSortMode.None);
            foreach (SpriteRenderer renderer in renderers)
            {
                Vector3 size = renderer.bounds.size;
                if (size.x > 4f || size.y > 4f)
                    Debug.Log($"[LARGE] {renderer.name} pos={renderer.transform.position} size={size} color={renderer.color} parent={renderer.transform.parent?.name}");
            }
        }

        /// <summary>Диагностика пересечений коллайдеров и точек интереса.</summary>
        public static void AuditOverlaps()
        {
            EditorSceneManager.OpenScene(PreviewPath, OpenSceneMode.Single);
            Collider2D[] colliders = Object.FindObjectsByType<Collider2D>(FindObjectsSortMode.None);
            int groundLayer = LayerMask.NameToLayer("Ground");
            var grounds = new List<Collider2D>();
            foreach (Collider2D collider in colliders)
            {
                if (!collider.isTrigger && collider.gameObject.layer == groundLayer)
                    grounds.Add(collider);
            }

            for (int i = 0; i < grounds.Count; i++)
            {
                for (int j = i + 1; j < grounds.Count; j++)
                {
                    Bounds a = grounds[i].bounds;
                    Bounds b = grounds[j].bounds;
                    if (a.Intersects(b) && Mathf.Min(a.max.x, b.max.x) - Mathf.Max(a.min.x, b.min.x) > 0.02f
                        && Mathf.Min(a.max.y, b.max.y) - Mathf.Max(a.min.y, b.min.y) > 0.02f)
                    {
                        Debug.Log($"[OVERLAP] {grounds[i].name}@{grounds[i].transform.position} <-> {grounds[j].name}@{grounds[j].transform.position}");
                    }
                }
            }

            foreach (Collider2D collider in colliders)
            {
                if (!collider.isTrigger)
                    continue;

                string type = null;
                if (collider.GetComponentInParent<PickupOrb>() != null) type = "Orb";
                else if (collider.GetComponentInParent<AbilityShrine>() != null) type = "Shrine";
                else if (collider.GetComponentInParent<SoulLink>() != null) type = "SoulLink";
                else if (collider.GetComponentInParent<LoreStone>() != null) type = "Lore";
                else if (collider.GetComponentInParent<EnemyBase>() != null) type = "Enemy";
                if (type == null)
                    continue;

                foreach (Collider2D ground in grounds)
                {
                    if (ground.bounds.Contains(collider.bounds.center))
                        Debug.Log($"[INSIDE-GROUND] {type} {collider.name}@{collider.transform.position} inside {ground.name}@{ground.transform.position} bounds={ground.bounds}");
                }
            }

            // платформы, чьи SPRITE-рамки пересекаются, даже если коллайдеры разнесены
            SpriteRenderer[] renderers = Object.FindObjectsByType<SpriteRenderer>(FindObjectsSortMode.None);
            var slabs = new List<SpriteRenderer>();
            foreach (SpriteRenderer renderer in renderers)
            {
                string n = renderer.name;
                if (n == "Floor" || n == "Ledge" || n == "Ceiling" || n == "WallLeft" || n == "WallRight" ||
                    n == "FadingPlatform" || n == "PillarL" || n == "PillarR")
                    slabs.Add(renderer);
            }

            for (int i = 0; i < slabs.Count; i++)
            {
                for (int j = i + 1; j < slabs.Count; j++)
                {
                    Bounds a = slabs[i].bounds;
                    Bounds b = slabs[j].bounds;
                    float ox = Mathf.Min(a.max.x, b.max.x) - Mathf.Max(a.min.x, b.min.x);
                    float oy = Mathf.Min(a.max.y, b.max.y) - Mathf.Max(a.min.y, b.min.y);
                    if (ox > 0.1f && oy > 0.1f)
                        Debug.Log($"[SPRITE-OVERLAP] {slabs[i].name}@{slabs[i].transform.position} <-> {slabs[j].name}@{slabs[j].transform.position} ox={ox:0.00} oy={oy:0.00}");
                }
            }
        }

        /// <summary>Проверка проходимости: связность верхних поверхностей платформ.</summary>
        public static void AuditTraversal()
        {
            EditorSceneManager.OpenScene(PreviewPath, OpenSceneMode.Single);
            BoxCollider2D[] boxes = Object.FindObjectsByType<BoxCollider2D>(FindObjectsSortMode.None);
            int groundLayer = LayerMask.NameToLayer("Ground");
            var surfaces = new List<(string name, float minX, float maxX, float top)>();

            foreach (BoxCollider2D box in boxes)
            {
                if (box.isTrigger || box.gameObject.layer != groundLayer)
                    continue;
                Bounds b = box.bounds;
                string n = box.gameObject.name;
                bool standable = n == "Floor" || n == "Ledge" || n == "FadingPlatform" ||
                                 n.StartsWith("Surface_") || n == "PillarL" || n == "PillarR";
                if (!standable || b.size.x < 0.5f || b.size.x < b.size.y * 1.3f)
                    continue;
                surfaces.Add((n, b.min.x, b.max.x, b.max.y));
            }

            int start = -1;
            for (int i = 0; i < surfaces.Count; i++)
                if (surfaces[i].minX <= 8f && surfaces[i].maxX >= 8f && surfaces[i].top <= 1f)
                    start = i;

            if (start < 0)
            {
                Debug.LogError("[TRAVERSAL] стартовая поверхность не найдена");
                return;
            }

            bool[] seen = new bool[surfaces.Count];
            var queue = new Queue<int>();
            queue.Enqueue(start);
            seen[start] = true;
            int visited = 0;

            while (queue.Count > 0)
            {
                int i = queue.Dequeue();
                visited++;
                for (int j = 0; j < surfaces.Count; j++)
                {
                    if (seen[j])
                        continue;

                    float gap = surfaces[j].minX > surfaces[i].maxX
                        ? surfaces[j].minX - surfaces[i].maxX
                        : surfaces[i].minX > surfaces[j].maxX
                            ? surfaces[i].minX - surfaces[j].maxX
                            : 0f;
                    float rise = surfaces[j].top - surfaces[i].top;

                    bool jump = rise >= -0.5f && rise <= 6.2f && gap <= 7.5f;
                    bool drop = rise < -0.5f && -rise <= 22f && gap <= 10f;
                    if (jump || drop)
                    {
                        seen[j] = true;
                        queue.Enqueue(j);
                    }
                }
            }

            Debug.Log($"[TRAVERSAL] surfaces={surfaces.Count} reachable={visited} start=({surfaces[start].minX:0.0}..{surfaces[start].maxX:0.0}, top {surfaces[start].top:0.0})");
            for (int i = 0; i < surfaces.Count; i++)
            {
                if (!seen[i])
                    Debug.Log($"[TRAVERSAL-ISOLATED] {surfaces[i].name} x={surfaces[i].minX:0.0}..{surfaces[i].maxX:0.0} top={surfaces[i].top:0.0}");
            }

            int lowCeiling = 0;
            foreach (var surface in surfaces)
            {
                float x = (surface.minX + surface.maxX) * 0.5f;
                RaycastHit2D hit = Physics2D.Raycast(new Vector2(x, surface.top + 0.05f),
                    Vector2.up, 2.2f, PlayerLayers.GroundMask);
                if (hit.collider != null && hit.distance < 1.35f &&
                    hit.collider.GetComponentInParent<SurfaceModifier>() == null)
                {
                    lowCeiling++;
                    Debug.Log($"[LOW-CEILING] {surface.name} x={surface.minX:0.0}..{surface.maxX:0.0} top={surface.top:0.0} clearance={hit.distance:0.00}");
                }
            }
            Debug.Log($"[TRAVERSAL] lowCeilings={lowCeiling}");
        }

        /// <summary>Крупные кадры моделей для проверки/презентации.</summary>
        public static void CaptureShowcase()
        {
            EditorSceneManager.OpenScene(PreviewPath, OpenSceneMode.Single);
            Camera camera = GameObject.Find("PreviewCamera")?.GetComponent<Camera>();
            GameObject root = GameObject.Find("BiomePreview");
            if (camera == null || root == null)
                return;

            camera.backgroundColor = new Color(0.055f, 0.13f, 0.15f, 1f);

            foreach (TrailRenderer trail in Object.FindObjectsByType<TrailRenderer>(FindObjectsSortMode.None))
            {
                trail.Clear();
                trail.enabled = false;
            }

            foreach (Transform child in root.transform)
            {
                if (child.name != "PreviewPlayer" && child.name != "PreviewCamera")
                    child.gameObject.SetActive(false);
            }

            GameObject player = GameObject.Find("PreviewPlayer");
            if (player != null)
            {
                player.transform.position = Vector3.zero;
                HideNamed(player, "Aura");
                RenderAt(camera, new Vector3(0f, 0.55f, -10f), 1.45f, "models_player.png");
                player.SetActive(false);
            }

            GameObject stage = new GameObject("ModelStage");
            stage.transform.SetParent(root.transform, true);

            CaptureEnemy(camera, stage.transform, EnemyKind.Crawler, 1.0f, "models_crawler.png");
            CaptureEnemy(camera, stage.transform, EnemyKind.Spitter, 1.7f, "models_spitter.png");
            CaptureEnemy(camera, stage.transform, EnemyKind.Charger, 1.4f, "models_charger.png");
            CaptureEnemy(camera, stage.transform, EnemyKind.Flyer, 1.3f, "models_flyer.png");
            CaptureEnemy(camera, stage.transform, EnemyKind.Boss, 3.1f, "models_boss.png");

            Debug.Log("[Not Ori] Модели отрендерены в Docs/screenshots/models_*.png");
        }

        static void CaptureEnemy(Camera camera, Transform parent, EnemyKind kind, float orthoSize, string fileName)
        {
            EnemyBase enemy = EnemyFactory.Spawn(kind, new Vector2(0f, kind == EnemyKind.Boss ? 1.8f : 0.45f), parent);
            if (enemy == null)
                return;

            BuildEnemyVisual(enemy);
            HideNamed(enemy.gameObject, "Glow");
            HideNamed(enemy.gameObject, "Rim");
            HideNamed(enemy.gameObject, "Aura");

            float centerY = kind == EnemyKind.Boss ? 1.7f : 0.45f;
            RenderAt(camera, new Vector3(0f, centerY, -10f), orthoSize, fileName);
            Object.DestroyImmediate(enemy.gameObject);
        }

        static void HideNamed(GameObject root, string name)
        {
            foreach (SpriteRenderer renderer in root.GetComponentsInChildren<SpriteRenderer>(true))
                if (renderer.name == name)
                    renderer.enabled = false;
        }

        /// <summary>Служебный дамп: что именно строит LevelBuilder (для сверки с превью).</summary>
        public static void DumpCodeLayout()
        {
            Scene temp = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            SceneManager.SetActiveScene(temp);

            GameObject go = new GameObject("LayoutBuilder");
            LevelBuilder builder = go.AddComponent<LevelBuilder>();
            builder.Build();

            var lines = new List<string>();
            foreach (Transform t in builder.World.GetComponentsInChildren<Transform>(true))
            {
                string n = t.name;
                bool platform = n == "Ledge" || n == "Floor" || n == "Ceiling" || n == "WallLeft" || n == "WallRight" ||
                                n == "PillarL" || n == "PillarR" || n.StartsWith("Surface_") || n == "FadingPlatform" ||
                                n == "MovingPlatform" || n == "BossGate" || n.StartsWith("BreakableWall_");
                SpriteRenderer sr = t.GetComponent<SpriteRenderer>();
                if (platform)
                {
                    Vector3 p = t.position;
                    Vector3 s = t.lossyScale;
                    Vector2 size = sr != null ? sr.size : Vector2.zero;
                    lines.Add($"PLATFORM|{n}|{p.x:0.###}|{p.y:0.###}|{size.x:0.###}|{size.y:0.###}|{s.x:0.###}|{s.y:0.###}|{(t.parent ? t.parent.name : "")}");
                }
            }

            foreach (EnemyBase e in builder.World.GetComponentsInChildren<EnemyBase>(true))
                lines.Add($"ENEMY|{e.GetType().Name}|{e.transform.position.x:0.###}|{e.transform.position.y:0.###}");
            foreach (AbilityShrine s in builder.World.GetComponentsInChildren<AbilityShrine>(true))
                lines.Add($"SHRINE|{s.name}|{s.transform.position.x:0.###}|{s.transform.position.y:0.###}");
            foreach (PickupOrb o in builder.World.GetComponentsInChildren<PickupOrb>(true))
                lines.Add($"ORB|{o.name}|{o.transform.position.x:0.###}|{o.transform.position.y:0.###}");
            foreach (SoulLink l in builder.World.GetComponentsInChildren<SoulLink>(true))
                lines.Add($"SOUL|{l.name}|{l.transform.position.x:0.###}|{l.transform.position.y:0.###}");
            foreach (GrappleAnchor g in builder.World.GetComponentsInChildren<GrappleAnchor>(true))
                lines.Add($"GRAPPLE|{g.name}|{g.transform.position.x:0.###}|{g.transform.position.y:0.###}");
            foreach (SkillTree st in builder.World.GetComponentsInChildren<SkillTree>(true))
                lines.Add($"TREE|{st.name}|{st.transform.position.x:0.###}|{st.transform.position.y:0.###}");
            foreach (LoreStone ls in builder.World.GetComponentsInChildren<LoreStone>(true))
                lines.Add($"LORE|{ls.name}|{ls.transform.position.x:0.###}|{ls.transform.position.y:0.###}");

            string path = "Assets/../Docs/_code_layout.txt";
            System.IO.File.WriteAllLines(path, lines);
            Debug.Log("[Not Ori] DumpCodeLayout: " + path + " lines=" + lines.Count);

            EditorSceneManager.CloseScene(temp, true);
        }

        /// <summary>Диагностика модели духа в превью.</summary>
        public static void DumpPlayerModel()
        {
            EditorSceneManager.OpenScene(PreviewPath, OpenSceneMode.Single);
            GameObject player = GameObject.Find("PreviewPlayer");
            if (player == null)
            {
                Debug.Log("no player");
                return;
            }

            foreach (SpriteRenderer renderer in player.GetComponentsInChildren<SpriteRenderer>(true))
                Debug.Log($"[PLAYER] {renderer.name} active={renderer.gameObject.activeInHierarchy} enabled={renderer.enabled} layer={renderer.sortingLayerName} order={renderer.sortingOrder} pos={renderer.transform.position} scale={renderer.transform.lossyScale} bounds={renderer.bounds.size} color={renderer.color}");
        }

        static void RenderAt(Camera camera, Vector3 position, float orthoSize, string fileName)
        {
            const int width = 1600;
            const int height = 900;
            camera.transform.position = position;
            camera.orthographicSize = orthoSize;
            camera.aspect = (float)width / height;

            RenderTexture target = new RenderTexture(width, height, 24);
            camera.targetTexture = target;
            camera.Render();

            RenderTexture.active = target;
            Texture2D texture = new Texture2D(width, height, TextureFormat.RGB24, false);
            texture.ReadPixels(new Rect(0, 0, width, height), 0, 0);
            texture.Apply();
            string path = Path.Combine(Directory.GetCurrentDirectory(), "Docs/screenshots/" + fileName);
            File.WriteAllBytes(path, texture.EncodeToPNG());

            camera.targetTexture = null;
            RenderTexture.active = null;
            Object.DestroyImmediate(texture);
            Object.DestroyImmediate(target);
        }

        /// <summary>Пересобрать превью и сразу отрендерить PNG.</summary>
        public static void BakeAndCapture()
        {
            Bake();
            CapturePreview();
        }

        /// <summary>Служебный рендер превью в PNG (для проверки и презентации).</summary>
        public static void CapturePreview()
        {
            EditorSceneManager.OpenScene(PreviewPath, OpenSceneMode.Single);
            Camera camera = GameObject.Find("PreviewCamera")?.GetComponent<Camera>();
            if (camera == null)
            {
                Debug.LogError("[Not Ori] PreviewCamera не найдена.");
                return;
            }

            const int width = 1600;
            const int height = 900;
            RenderTexture target = new RenderTexture(width, height, 24);
            camera.aspect = (float)width / height;
            camera.targetTexture = target;
            camera.Render();

            RenderTexture.active = target;
            Texture2D texture = new Texture2D(width, height, TextureFormat.RGB24, false);
            texture.ReadPixels(new Rect(0, 0, width, height), 0, 0);
            texture.Apply();

            string path = Path.Combine(Directory.GetCurrentDirectory(), "Docs/screenshots/preview_quality.png");
            File.WriteAllBytes(path, texture.EncodeToPNG());

            camera.targetTexture = null;
            RenderTexture.active = null;
            Object.DestroyImmediate(texture);
            Object.DestroyImmediate(target);

            Debug.Log("[Not Ori] Превью сохранено: " + path);
        }

        static void BuildEnemyVisual(EnemyBase enemy)
        {
            if (enemy == null)
                return;

            MethodInfo method = enemy.GetType().GetMethod("BuildVisual",
                BindingFlags.Instance | BindingFlags.NonPublic);
            method?.Invoke(enemy, null);
        }

        static void AddNote(Transform parent)
        {
            AddLabel(parent, new Vector3(70f, 56f, 0f), "BIOME PREVIEW · для игры открой Assets/Scenes/Forest.unity", 26,
                new Color(0.62f, 0.93f, 0.85f, 0.9f));
        }

        static void AddRoomLabels(Transform parent, LevelBuilder builder)
        {
            foreach (RoomDef room in builder.Rooms)
            {
                AddLabel(parent,
                    new Vector3(room.Bounds.center.x, room.Bounds.yMax - 1.3f, 0f),
                    room.Title, 30, new Color(0.58f, 0.7f, 0.66f, 0.82f));
            }
        }

        static void AddBackground(Transform parent, Rect bounds)
        {
            GameObject go = new GameObject("PreviewBackground");
            go.transform.SetParent(parent, true);
            go.transform.position = new Vector3(bounds.center.x, bounds.center.y, 1f);
            go.transform.localScale = new Vector3(bounds.width + 40f, bounds.height + 40f, 1f);

            SpriteRenderer renderer = go.AddComponent<SpriteRenderer>();
            renderer.sprite = ArtLibrary.White;
            renderer.color = new Color(0.015f, 0.05f, 0.055f, 1f);
            renderer.sortingOrder = -1000;
        }

        static void AddPlatformingLabels(Transform parent)
        {
            foreach (FadingPlatform platform in parent.GetComponentsInChildren<FadingPlatform>(true))
                AddLabel(parent, platform.transform.position + Vector3.up * 1.4f, "Пропадающая платформа", 18, new Color(1f, 0.77f, 0.42f, 0.9f));

            foreach (GravityZone zone in parent.GetComponentsInChildren<GravityZone>(true))
                AddLabel(parent, zone.transform.position + Vector3.up * 4.2f, "Антигравитация", 18, new Color(0.75f, 0.36f, 0.88f, 0.9f));

            foreach (SurfaceModifier surface in parent.GetComponentsInChildren<SurfaceModifier>(true))
                AddLabel(parent, surface.transform.position + Vector3.up * 1.0f,
                    surface.Type == SurfaceType.Ice ? "Лёд" : "Мёд", 18,
                    surface.Type == SurfaceType.Ice ? new Color(0.42f, 0.78f, 1f, 0.9f) : new Color(1f, 0.77f, 0.42f, 0.9f));

            foreach (Launcher launcher in parent.GetComponentsInChildren<Launcher>(true))
                AddLabel(parent, launcher.transform.position + Vector3.up * 1.4f, "Поток / батут", 18, new Color(0.62f, 0.93f, 0.85f, 0.9f));

            foreach (GrappleAnchor anchor in parent.GetComponentsInChildren<GrappleAnchor>(true))
                AddLabel(parent, anchor.transform.position + Vector3.up * 1.2f, "Крюк", 16, new Color(0.62f, 0.93f, 0.85f, 0.85f));
        }

        static void AddLabel(Transform parent, Vector3 position, string value, int fontSize, Color color)
        {
            GameObject go = new GameObject("Label_" + value);
            go.transform.SetParent(parent, true);
            go.transform.position = position;

            TextMesh mesh = go.AddComponent<TextMesh>();
            mesh.text = value;
            mesh.fontSize = fontSize;
            mesh.characterSize = 0.55f;
            mesh.anchor = TextAnchor.MiddleCenter;
            mesh.alignment = TextAlignment.Center;
            mesh.color = color;
            mesh.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

            MeshRenderer renderer = go.GetComponent<MeshRenderer>();
            if (renderer != null)
                renderer.sortingOrder = 200;
        }

        static void AddCamera(Transform parent, Rect bounds)
        {
            GameObject go = new GameObject("PreviewCamera");
            go.transform.SetParent(parent, true);
            go.transform.position = new Vector3(bounds.center.x, bounds.center.y, -10f);

            Camera camera = go.AddComponent<Camera>();
            camera.orthographic = true;
            camera.orthographicSize = Mathf.Max(bounds.height * 0.6f, bounds.width / 3.7f);
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(0.03f, 0.08f, 0.09f, 1f);
            camera.nearClipPlane = 0.1f;
            camera.farClipPlane = 200f;
        }

        // ------------------------------------------------------------------ спрайты в ассеты

        static void PersistSprites(Transform root)
        {
            SpriteRenderer[] renderers = root.GetComponentsInChildren<SpriteRenderer>(true);
            foreach (SpriteRenderer renderer in renderers)
            {
                if (renderer == null || renderer.sprite == null)
                    continue;

                if (AssetDatabase.Contains(renderer.sprite))
                    continue;

                Sprite saved = SaveSprite(renderer.sprite);
                if (saved != null)
                    renderer.sprite = saved;
            }
        }

        static Sprite SaveSprite(Sprite sprite)
        {
            int id = sprite.GetInstanceID();
            if (SpriteCache.TryGetValue(id, out Sprite cached) && cached != null)
                return cached;

            Texture2D texture = sprite.texture;
            if (texture == null)
                return null;

            string name = Sanitize(sprite.name) + "_" + texture.width + "x" + texture.height;
            string path = SpriteFolder + "/" + name + ".png";
            string fullPath = Path.Combine(Directory.GetCurrentDirectory(), path);

            try
            {
                File.WriteAllBytes(fullPath, texture.EncodeToPNG());
            }
            catch (System.Exception e)
            {
                Debug.LogWarning($"[Not Ori] Не удалось сохранить спрайт {sprite.name}: {e.Message}");
                return null;
            }

            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
            TextureImporter importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer != null)
            {
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.spritePixelsPerUnit = ArtLibrary.PPU;
                importer.spriteBorder = sprite.border;
                importer.mipmapEnabled = false;
                importer.alphaIsTransparency = true;
                importer.filterMode = FilterMode.Bilinear;
                importer.wrapMode = TextureWrapMode.Clamp;
                importer.SaveAndReimport();
            }

            Sprite asset = AssetDatabase.LoadAssetAtPath<Sprite>(path);
            SpriteCache[id] = asset;
            return asset;
        }

        static string Sanitize(string value)
        {
            if (string.IsNullOrEmpty(value))
                value = "sprite";

            foreach (char c in Path.GetInvalidFileNameChars())
                value = value.Replace(c, '_');
            value = value.Replace(',', '_').Replace(' ', '_').Replace('.', '_');
            return value.Length > 90 ? value.Substring(0, 90) : value;
        }
    }
}
