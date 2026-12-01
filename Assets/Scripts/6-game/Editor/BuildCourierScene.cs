using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Tilemaps;
using UnityEngine.UI;

/**
 * A one-time tool that builds the scene Scenes/6-game/israel-courier.unity:
 * a copy of the Israel-map scene, with five collectible scrolls in five villages,
 * a guard (the same components as Enemy2 in Scenes/3-enemies/d-rotate) patrolling around each village,
 * lives, a HUD, an end screen and a framed minimap.
 *
 * Run it from the menu: Tools > Build Courier Scene.
 * After the scene is saved, this script is not needed any more, and can be deleted.
 *
 * The scrolls are instances of the prefab Assets/Prefabs/Scroll.prefab (created if missing).
 * Tools > Replace Scrolls With Prefab converts scrolls in the open scene that are not prefab instances yet.
 */
public static class BuildCourierScene {
    const string SourceScene = "Assets/Scenes/2-player/d-israel-map-tile-mover.unity";
    const string TargetFolder = "Assets/Scenes/6-game";
    const string TargetScene = TargetFolder + "/israel-courier.unity";
    const string MinimapLayerName = "Minimap";

    const string PeopleSheet = "Assets/Spritesheets/u4graphics-32-people.png";
    // The enemy sprites of Scenes/3-enemies: blue (Enemy2) and green (Enemy1). The guards alternate between them.
    static readonly string[] GuardSpriteNames = { "u4graphics-32-people_2", "u4graphics-32-people_8" };
    const string ScrollSprite = "Assets/Spritesheets/scroll.png";
    const string PrefabFolder = "Assets/Prefabs";
    const string ScrollPrefab = PrefabFolder + "/Scroll.prefab";

    // Cell coordinates on the Israel tilemap. They were computed offline with BFS on the map:
    // all of them are on allowed tiles, and all are in the same connected region.
    // At Euclidean distance at least 10 from every cell on every guard's patrol route,
    // so that no guard sees the player at the start point (radiusToWatch is 5).
    static readonly Vector3Int PlayerStart = new(-22, -9, 0);

    static readonly Vector3Int[] Villages = {
        new(-27, -23, 0), new(-13, -33, 0), new(-10, -19, 0), new(-8, -7, 0), new(-7, 11, 0),
    };

    // For each village: three patrol points, at BFS distance 4 from the village.
    static readonly Vector3Int[][] PatrolPoints = {
        new Vector3Int[] { new(-26, -20, 0), new(-28, -26, 0), new(-23, -23, 0) },
        new Vector3Int[] { new(-12, -30, 0), new(-17, -33, 0), new( -9, -33, 0) },
        new Vector3Int[] { new(-10, -15, 0), new(-14, -19, 0), new( -6, -19, 0) },
        new Vector3Int[] { new( -8,  -3, 0), new(-12,  -7, 0), new( -5,  -8, 0) },
        new Vector3Int[] { new( -7,  15, 0), new(-11,  11, 0), new( -3,  11, 0) },
    };

    // The minimap shows this rectangle of the world:
    static readonly Vector2 MinimapCenter = new(-17.5f, -9f);
    const float MinimapHalfHeight = 31f;
    static readonly Rect MinimapViewport = new(0.80f, 0.54f, 0.18f, 0.44f);  // Top-right corner of the screen

    [MenuItem("Tools/Build Courier Scene")]
    public static void Build() {
        if (AssetDatabase.LoadAssetAtPath<SceneAsset>(TargetScene) != null &&
            !EditorUtility.DisplayDialog("Build Courier Scene", TargetScene + " already exists. Overwrite it?", "Overwrite", "Cancel"))
            return;
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            return;

        if (!AssetDatabase.IsValidFolder(TargetFolder))
            AssetDatabase.CreateFolder("Assets/Scenes", "6-game");
        AssetDatabase.DeleteAsset(TargetScene);
        if (!AssetDatabase.CopyAsset(SourceScene, TargetScene))
            throw new System.Exception("Could not copy " + SourceScene);
        var scene = EditorSceneManager.OpenScene(TargetScene, OpenSceneMode.Single);

        int minimapLayer = EnsureLayer(MinimapLayerName);
        var tilemap = Object.FindFirstObjectByType<Tilemap>();
        var allowedTiles = Object.FindFirstObjectByType<AllowedTiles>();
        var player = GameObject.Find("Player");
        var mainCamera = GameObject.Find("Main Camera").GetComponent<Camera>();
        var marker = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Knob.psd");

        // Player: the same components as before, plus collision, lives, collecting and respawn.
        player.transform.position = tilemap.GetCellCenterWorld(PlayerStart);
        var clickMover = player.GetComponent<ClickMover>();
        SetFloat(clickMover, "speed", 4f);
        SetInt(clickMover, "maxIterations", 5000);   // Enough for BFS to find paths across the whole play area
        var body = player.AddComponent<Rigidbody2D>();
        body.bodyType = RigidbodyType2D.Kinematic;
        body.sleepMode = RigidbodySleepMode2D.NeverSleep;   // So that OnTriggerStay2D keeps being called
        player.AddComponent<CircleCollider2D>().radius = 0.4f;
        var lives = player.AddComponent<Lives>();
        var collector = player.AddComponent<Collector>();
        var respawner = player.AddComponent<Respawner>();
        AddMinimapMarker(player, marker, Color.white, 4f, minimapLayer);

        // Cameras: the main camera sees farther, and does not show the minimap markers.
        mainCamera.orthographicSize = 16;
        mainCamera.cullingMask &= ~(1 << minimapLayer);
        var minimap = new GameObject("Minimap Camera").AddComponent<Camera>();
        minimap.orthographic = true;
        minimap.orthographicSize = MinimapHalfHeight;
        minimap.transform.position = new Vector3(MinimapCenter.x, MinimapCenter.y, -10);
        minimap.rect = MinimapViewport;
        minimap.depth = mainCamera.depth + 1;
        minimap.clearFlags = CameraClearFlags.SolidColor;
        minimap.backgroundColor = Color.black;
        minimap.cullingMask = ~0;

        // Scrolls and guards.
        var guardSprites = GuardSpriteNames.Select(name => LoadSprite(PeopleSheet, name)).ToArray();
        var scrollPrefab = GetOrCreateScrollPrefab();
        for (int i = 0; i < Villages.Length; ++i) {
            var scroll = (GameObject)PrefabUtility.InstantiatePrefab(scrollPrefab, scene);
            scroll.name = $"Scroll{i + 1}";
            scroll.transform.position = tilemap.GetCellCenterWorld(Villages[i]);

            var path = new GameObject($"PatrolPath{i + 1}");
            var cycle = path.AddComponent<Cycle>();
            for (int j = 0; j < PatrolPoints[i].Length; ++j) {
                var point = new GameObject($"point{j + 1}");
                point.transform.SetParent(path.transform);
                point.transform.position = tilemap.GetCellCenterWorld(PatrolPoints[i][j]);
            }

            var guard = new GameObject($"Guard{i + 1}");
            guard.transform.position = tilemap.GetCellCenterWorld(PatrolPoints[i][0]);
            var guardRenderer = guard.AddComponent<SpriteRenderer>();
            guardRenderer.sprite = guardSprites[i % guardSprites.Length];
            guardRenderer.sortingOrder = 2;
            // The same components and values as Enemy2 in d-rotate:
            var snap = GetOrAdd<SnapToGrid>(guard);
            SetObject(snap, "tilemap", tilemap);
            var patroller = GetOrAdd<Patroller>(guard);
            SetObject(patroller, "tilemap", tilemap);
            SetObject(patroller, "allowedTiles", allowedTiles);
            SetFloat(patroller, "speed", 2f);
            SetObject(patroller, "patrolPath", cycle);
            var chaser = GetOrAdd<Chaser>(guard);
            SetObject(chaser, "tilemap", tilemap);
            SetObject(chaser, "allowedTiles", allowedTiles);
            SetFloat(chaser, "speed", 2f);
            SetObject(chaser, "targetObject", player.transform);
            var rotator = GetOrAdd<Rotator>(guard);
            SetFloat(rotator, "minAngle", -30f);
            SetFloat(rotator, "maxAngle", 30f);
            SetVector3(rotator, "angularVelocity", new Vector3(0, 60, 0));
            var controller = GetOrAdd<EnemyControllerStateMachine>(guard);
            SetFloat(controller, "radiusToWatch", 5f);
            SetFloat(controller, "probabilityToRotate", 0.2f);
            SetFloat(controller, "probabilityToStopRotating", 0.2f);
            // New: catching the player.
            var guardCollider = guard.AddComponent<CircleCollider2D>();
            guardCollider.radius = 0.4f;
            guardCollider.isTrigger = true;
            guard.AddComponent<Damager>();
        }

        // HUD and end screen.
        var canvasObject = new GameObject("HUD", typeof(RectTransform));
        var canvas = canvasObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        var scaler = canvasObject.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);

        var counters = CreateImage(canvasObject.transform, "Counters", new Color(0, 0, 0, 0.6f));
        Place(counters, new Vector2(0, 1), new Vector2(0, 1), new Vector2(24, -24), new Vector2(380, 130));
        var livesText = CreateText(counters.transform, "LivesText", 40, TextAlignmentOptions.Left);
        Place(livesText.gameObject, new Vector2(0, 1), new Vector2(0, 1), new Vector2(20, -10), new Vector2(340, 55));
        var livesField = livesText.gameObject.AddComponent<NumberField>();
        SetString(livesField, "format", "Lives: {0}");
        var scrollsText = CreateText(counters.transform, "ScrollsText", 40, TextAlignmentOptions.Left);
        Place(scrollsText.gameObject, new Vector2(0, 1), new Vector2(0, 1), new Vector2(20, -65), new Vector2(340, 55));
        var scrollsField = scrollsText.gameObject.AddComponent<NumberField>();
        SetString(scrollsField, "format", "Scrolls left: {0}");

        // A frame around the minimap, so that it is clearly separated from the map:
        // UI anchors are in normalized screen coordinates, like the camera viewport, so the frame fits it at any resolution.
        var minimapFrame = new GameObject("MinimapFrame", typeof(RectTransform));
        minimapFrame.transform.SetParent(canvasObject.transform, false);
        var frameRect = (RectTransform)minimapFrame.transform;
        frameRect.anchorMin = MinimapViewport.min;
        frameRect.anchorMax = MinimapViewport.max;
        frameRect.offsetMin = frameRect.offsetMax = Vector2.zero;
        AddBorder(minimapFrame.transform, Color.black, 10f);   // A thin dark line outside the white frame, for contrast with light terrain
        AddBorder(minimapFrame.transform, Color.white, 7f);

        var endScreenObject = new GameObject("EndScreen", typeof(RectTransform));
        endScreenObject.transform.SetParent(canvasObject.transform, false);
        Stretch(endScreenObject);
        var panel = CreateImage(endScreenObject.transform, "Panel", new Color(0, 0, 0, 0.75f));
        Stretch(panel);
        var message = CreateText(panel.transform, "Message", 80, TextAlignmentOptions.Center);
        Stretch(message.gameObject);
        var endScreen = endScreenObject.AddComponent<EndScreen>();
        SetObject(endScreen, "panel", panel);
        SetObject(endScreen, "message", message);
        panel.SetActive(false);   // Hidden in the editor too, so that it does not cover the map in the Scene and Game views

        // Wiring: who reacts to what.
        UnityEventTools.AddPersistentListener<int>(lives.onLivesChanged, livesField.SetNumber);
        UnityEventTools.AddPersistentListener(lives.onHit, respawner.Respawn);
        UnityEventTools.AddStringPersistentListener(lives.onDeath, endScreen.Show, "Caught!\nPress R to restart");
        UnityEventTools.AddPersistentListener<int>(collector.onRemainingChanged, scrollsField.SetNumber);
        UnityEventTools.AddStringPersistentListener(collector.onAllCollected, endScreen.Show, "You won!\nPress R to play again");

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        AddToBuildSettings(TargetScene);
        Debug.Log("Built and saved " + TargetScene);
    }

    [MenuItem("Tools/Replace Scrolls With Prefab")]
    public static void ReplaceScrollsWithPrefab() {
        var prefab = GetOrCreateScrollPrefab();
        var scene = SceneManager.GetActiveScene();
        int count = 0;
        foreach (var collectible in Object.FindObjectsByType<Collectible>(FindObjectsInactive.Include, FindObjectsSortMode.None)) {
            var old = collectible.gameObject;
            if (PrefabUtility.IsPartOfPrefabInstance(old))
                continue;
            var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab, old.scene);
            instance.name = old.name;
            instance.transform.SetParent(old.transform.parent, false);
            instance.transform.SetPositionAndRotation(old.transform.position, old.transform.rotation);
            instance.transform.SetSiblingIndex(old.transform.GetSiblingIndex());
            Undo.RegisterCreatedObjectUndo(instance, "Replace scrolls with prefab");
            Undo.DestroyObjectImmediate(old);
            count++;
        }
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        Debug.Log($"Replaced {count} scrolls in {scene.name} with instances of {ScrollPrefab}");
    }

    // The scroll prefab: a sprite, a trigger collider, a Collectible, and a yellow minimap marker.
    static GameObject GetOrCreateScrollPrefab() {
        var existing = AssetDatabase.LoadAssetAtPath<GameObject>(ScrollPrefab);
        if (existing != null)
            return existing;
        if (!AssetDatabase.IsValidFolder(PrefabFolder))
            AssetDatabase.CreateFolder("Assets", "Prefabs");
        var scrollSprite = AssetDatabase.LoadAssetAtPath<Sprite>(ScrollSprite);
        if (scrollSprite == null)
            throw new System.Exception("Sprite not found: " + ScrollSprite);
        var marker = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Knob.psd");
        int minimapLayer = EnsureLayer(MinimapLayerName);

        var scroll = new GameObject("Scroll");   // Temporary: it is saved as a prefab, and then destroyed
        var scrollRenderer = scroll.AddComponent<SpriteRenderer>();
        scrollRenderer.sprite = scrollSprite;
        scrollRenderer.sortingOrder = 1;   // Above the tilemap, below the player and the guards
        var scrollCollider = scroll.AddComponent<CircleCollider2D>();
        scrollCollider.radius = 0.4f;
        scrollCollider.isTrigger = true;
        scroll.AddComponent<Collectible>();
        AddMinimapMarker(scroll, marker, Color.yellow, 3f, minimapLayer);
        var prefab = PrefabUtility.SaveAsPrefabAsset(scroll, ScrollPrefab);
        Object.DestroyImmediate(scroll);
        return prefab;
    }

    static T GetOrAdd<T>(GameObject gameObject) where T : Component {
        // Components that are required by other components ([RequireComponent]) may already be there.
        return gameObject.TryGetComponent(out T component) ? component : gameObject.AddComponent<T>();
    }

    static Sprite LoadSprite(string sheetPath, string spriteName) {
        var sprite = AssetDatabase.LoadAllAssetsAtPath(sheetPath).OfType<Sprite>().FirstOrDefault(s => s.name == spriteName);
        if (sprite == null)
            throw new System.Exception($"Sprite {spriteName} not found in {sheetPath}");
        return sprite;
    }

    static void AddMinimapMarker(GameObject parent, Sprite sprite, Color color, float sizeInWorld, int layer) {
        var marker = new GameObject("MinimapMarker");
        marker.layer = layer;
        marker.transform.SetParent(parent.transform, false);
        var renderer = marker.AddComponent<SpriteRenderer>();
        renderer.sprite = sprite;
        renderer.color = color;
        renderer.sortingOrder = 10;
        marker.transform.localScale = Vector3.one * (sizeInWorld / sprite.bounds.size.x);
    }

    static int EnsureLayer(string name) {
        int existing = LayerMask.NameToLayer(name);
        if (existing >= 0)
            return existing;
        var tagManager = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset")[0]);
        var layers = tagManager.FindProperty("layers");
        for (int i = 8; i < layers.arraySize; ++i) {   // Layers 0-7 are reserved by Unity
            var layer = layers.GetArrayElementAtIndex(i);
            if (string.IsNullOrEmpty(layer.stringValue)) {
                layer.stringValue = name;
                tagManager.ApplyModifiedPropertiesWithoutUndo();
                return i;
            }
        }
        throw new System.Exception("There is no free layer for " + name);
    }

    static void AddToBuildSettings(string scenePath) {
        var scenes = EditorBuildSettings.scenes.ToList();
        if (!scenes.Any(s => s.path == scenePath)) {
            scenes.Add(new EditorBuildSettingsScene(scenePath, true));
            EditorBuildSettings.scenes = scenes.ToArray();
        }
    }

    // UI helpers

    static GameObject CreateImage(Transform parent, string name, Color color) {
        var gameObject = new GameObject(name, typeof(RectTransform));
        gameObject.transform.SetParent(parent, false);
        gameObject.AddComponent<Image>().color = color;
        return gameObject;
    }

    static TextMeshProUGUI CreateText(Transform parent, string name, float fontSize, TextAlignmentOptions alignment) {
        var gameObject = new GameObject(name, typeof(RectTransform));
        gameObject.transform.SetParent(parent, false);
        var text = gameObject.AddComponent<TextMeshProUGUI>();
        text.fontSize = fontSize;
        text.alignment = alignment;
        text.color = Color.white;
        return text;
    }

    // Four bars just outside the edges of the parent rectangle.
    static void AddBorder(Transform parent, Color color, float thickness) {
        (string name, Vector2 anchorMin, Vector2 anchorMax, Vector2 offsetMin, Vector2 offsetMax)[] bars = {
            ("Top",    new Vector2(0, 1), new Vector2(1, 1), new Vector2(-thickness, 0),          new Vector2(thickness, thickness)),
            ("Bottom", new Vector2(0, 0), new Vector2(1, 0), new Vector2(-thickness, -thickness), new Vector2(thickness, 0)),
            ("Left",   new Vector2(0, 0), new Vector2(0, 1), new Vector2(-thickness, 0),          new Vector2(0, 0)),
            ("Right",  new Vector2(1, 0), new Vector2(1, 1), new Vector2(0, 0),                   new Vector2(thickness, 0)),
        };
        foreach (var bar in bars) {
            var gameObject = CreateImage(parent, $"{bar.name}Border", color);
            var rect = (RectTransform)gameObject.transform;
            rect.anchorMin = bar.anchorMin;
            rect.anchorMax = bar.anchorMax;
            rect.offsetMin = bar.offsetMin;
            rect.offsetMax = bar.offsetMax;
        }
    }

    static void Place(GameObject gameObject, Vector2 anchor, Vector2 pivot, Vector2 position, Vector2 size) {
        var rect = (RectTransform)gameObject.transform;
        rect.anchorMin = rect.anchorMax = anchor;
        rect.pivot = pivot;
        rect.anchoredPosition = position;
        rect.sizeDelta = size;
    }

    static void Stretch(GameObject gameObject) {
        var rect = (RectTransform)gameObject.transform;
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = rect.offsetMax = Vector2.zero;
    }

    // Helpers for setting private [SerializeField] fields of existing components, without changing their code.

    static SerializedProperty Find(SerializedObject serialized, string name) {
        var property = serialized.FindProperty(name);
        if (property == null)
            throw new System.Exception($"Field {name} not found in {serialized.targetObject.GetType().Name}");
        return property;
    }

    static void SetFloat(Object target, string name, float value) {
        var serialized = new SerializedObject(target);
        Find(serialized, name).floatValue = value;
        serialized.ApplyModifiedPropertiesWithoutUndo();
    }

    static void SetInt(Object target, string name, int value) {
        var serialized = new SerializedObject(target);
        Find(serialized, name).intValue = value;
        serialized.ApplyModifiedPropertiesWithoutUndo();
    }

    static void SetString(Object target, string name, string value) {
        var serialized = new SerializedObject(target);
        Find(serialized, name).stringValue = value;
        serialized.ApplyModifiedPropertiesWithoutUndo();
    }

    static void SetVector3(Object target, string name, Vector3 value) {
        var serialized = new SerializedObject(target);
        Find(serialized, name).vector3Value = value;
        serialized.ApplyModifiedPropertiesWithoutUndo();
    }

    static void SetObject(Object target, string name, Object value) {
        var serialized = new SerializedObject(target);
        Find(serialized, name).objectReferenceValue = value;
        serialized.ApplyModifiedPropertiesWithoutUndo();
    }
}
