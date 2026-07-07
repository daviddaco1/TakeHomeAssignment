using UnityEditor;
using UnityEditor.Events;
using UnityEngine;
using UnityEngine.UI;

/// Builds the BOP nut-tightening minigame layout in the active scene from the
/// provided art assets: a small walkable environment, an FPS player, the
/// flange base with 8 bolts+nuts in an octagon, a test cap on top, dressing,
/// an interact trigger near the flange, and the UI/GameManager.
///
/// ponytail: the exact tightening order per position is a placeholder (the
/// standard 8-bolt star/crisscross pattern) since the reference image wasn't
/// available to this tool. Adjust the `order` field on each Socket_N object
/// (or the `orderByPosition` array below) to match the real reference image.
public static class BOPSceneBuilder
{
    const string BasePath = "Assets/Models/BOP Square Base/BOP SquareBase.fbx";
    const string TestCapPath = "Assets/Models/Test Cap/Test Cap V2.fbx";
    const string BopBodyPath = "Assets/Models/BOPv2_01.fbx";
    const string LadderPath = "Assets/Models/Ladder platform/Prefab/ladder_platform.prefab";
    const string BoltScrewPath = "Assets/Models/Flange Bolts/Bolt_Screw.prefab";
    const string BoltNutPath = "Assets/Models/Flange Bolts/Bolt_Nut.prefab";

    const float BoltCircleRadius = 0.85f;
    const float FlangeSurfaceY = 0.24f;

    static readonly Vector3 BoltCameraPos = new Vector3(0f, 2.0f, -1.6f);
    static readonly Vector3 BoltCameraEuler = new Vector3(47.73f, 0f, 0f);
    static readonly Vector3 PlayerSpawnPos = new Vector3(0f, 1.05f, -6f);

    // Room bounds: wide/long enough to comfortably fit the flange, the BOPv2_01 dressing
    // (which sits between spawn and the flange) and the ladder platform off to the side.
    const float RoomHalfWidth = 5f;
    const float RoomMinZ = -9f;
    const float RoomMaxZ = 3f;
    const float WallHeight = 3f;
    static readonly Vector3 RoomCenter = new Vector3(0f, 0f, (RoomMinZ + RoomMaxZ) / 2f);

    // Slot k (angular position, 0 = +X axis, going counter-clockwise every 45deg)
    // mapped to its place in the correct tightening sequence.
    // Placeholder standard star pattern for 8 bolts: 1,5,3,7,2,6,4,8.
    static readonly int[] orderByPosition = { 1, 5, 3, 7, 2, 6, 4, 8 };

    [MenuItem("Tools/BOP Minigame/Build Scene")]
    public static void Build()
    {
        // Re-runnable: clear out anything left over from a previous build.
        foreach (var goName in new[] { "BOP_Assembly", "Canvas", "GameManager", "Player", "BoltStationTrigger", "Environment", "GameFlowManager" })
        {
            var existing = GameObject.Find(goName);
            if (existing != null) Object.DestroyImmediate(existing);
        }

        BuildEnvironment();
        var boltCamera = BuildBoltCamera();
        var (fpsController, fpsCamera) = BuildPlayer();

        var root = new GameObject("BOP_Assembly");
        BuildFlangeAndCap(root.transform);
        var sockets = BuildBoltsAndNuts(root.transform, boltCamera.transform);
        BuildDressing(root.transform);
        var station = BuildTrigger(root.transform);

        var labelsRoot = GameObject.Find("BOP_Assembly/Bolts/Labels");
        BuildUIAndManager(sockets, fpsController, fpsCamera, boltCamera, labelsRoot, station);

        EditorSceneManager_MarkDirty();
        Debug.Log($"BOPSceneBuilder: built {sockets.Length} bolt sockets, FPS player and bolt-station trigger. " +
                   "Walk up to the flange, press E to start, ESC to go back. Verify the tightening order against " +
                   "the reference image and adjust NutSocket.order per position if needed.");
    }

    static void BuildEnvironment()
    {
        var envRoot = new GameObject("Environment");

        var ground = GameObject.CreatePrimitive(PrimitiveType.Plane);
        ground.name = "Ground";
        ground.transform.SetParent(envRoot.transform, false);
        ground.transform.position = RoomCenter;
        // Default Plane primitive is 10x10 units at scale 1.
        ground.transform.localScale = new Vector3(RoomHalfWidth * 2f / 10f, 1f, (RoomMaxZ - RoomMinZ) / 10f);
        ground.GetComponent<MeshRenderer>().sharedMaterial = MetalWhite;

        BuildWalls(envRoot.transform);
        BuildPathArrow(envRoot.transform);
        BuildExtraLights(envRoot.transform);
    }

    static void BuildWalls(Transform parent)
    {
        var wallsRoot = new GameObject("Walls");
        wallsRoot.transform.SetParent(parent, false);

        float length = RoomMaxZ - RoomMinZ;
        float width = RoomHalfWidth * 2f;
        const float thickness = 0.2f;

        CreateWall(wallsRoot.transform, "Wall_North", new Vector3(0f, WallHeight / 2f, RoomMaxZ), new Vector3(width, WallHeight, thickness));
        CreateWall(wallsRoot.transform, "Wall_South", new Vector3(0f, WallHeight / 2f, RoomMinZ), new Vector3(width, WallHeight, thickness));
        CreateWall(wallsRoot.transform, "Wall_East", new Vector3(RoomHalfWidth, WallHeight / 2f, RoomCenter.z), new Vector3(thickness, WallHeight, length));
        CreateWall(wallsRoot.transform, "Wall_West", new Vector3(-RoomHalfWidth, WallHeight / 2f, RoomCenter.z), new Vector3(thickness, WallHeight, length));
    }

    static void CreateWall(Transform parent, string name, Vector3 position, Vector3 size)
    {
        var wall = GameObject.CreatePrimitive(PrimitiveType.Cube);
        wall.name = name;
        wall.transform.SetParent(parent, false);
        wall.transform.position = position;
        wall.transform.localScale = size;
        wall.GetComponent<MeshRenderer>().sharedMaterial = MetalWhite;
    }

    // A flat ground arrow pointing from the spawn point toward the bolt station, so the
    // player immediately knows which way to walk.
    static void BuildPathArrow(Transform parent)
    {
        var go = new GameObject("PathArrow", typeof(MeshFilter), typeof(MeshRenderer));
        go.transform.SetParent(parent, false);
        go.transform.position = new Vector3(0f, 0f, -4f);
        go.transform.rotation = Quaternion.LookRotation(Vector3.forward, Vector3.up);

        Vector3[] verts =
        {
            new Vector3(-0.15f, 0.02f, 0f),
            new Vector3(0.15f, 0.02f, 0f),
            new Vector3(0.15f, 0.02f, 0.9f),
            new Vector3(-0.15f, 0.02f, 0.9f),
            new Vector3(-0.4f, 0.02f, 0.9f),
            new Vector3(0.4f, 0.02f, 0.9f),
            new Vector3(0f, 0.02f, 1.5f),
        };
        int[] tris = { 0, 1, 2, 0, 2, 3, 4, 5, 6 };
        // Duplicate every triangle with reversed winding so the arrow renders from both sides.
        var allTris = new int[tris.Length * 2];
        tris.CopyTo(allTris, 0);
        for (int i = 0; i < tris.Length; i += 3)
        {
            allTris[tris.Length + i] = tris[i];
            allTris[tris.Length + i + 1] = tris[i + 2];
            allTris[tris.Length + i + 2] = tris[i + 1];
        }

        var mesh = new Mesh { name = "PathArrowMesh" };
        mesh.SetVertices(verts);
        mesh.SetTriangles(allTris, 0);
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();
        go.GetComponent<MeshFilter>().sharedMesh = mesh;

        var mr = go.GetComponent<MeshRenderer>();
        mr.sharedMaterial = new Material(Shader.Find("Standard")) { color = new Color(1f, 0.6f, 0f) };
        mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

        go.AddComponent<Bobber>();
    }

    static void BuildExtraLights(Transform parent)
    {
        var lightsRoot = new GameObject("Lights");
        lightsRoot.transform.SetParent(parent, false);

        CreatePointLight(lightsRoot.transform, "Light_Station", new Vector3(0f, 2.5f, 0f), 3f, 6f, new Color(1f, 0.95f, 0.85f));
        CreatePointLight(lightsRoot.transform, "Light_Spawn", new Vector3(0f, 2.5f, -6f), 2f, 6f, Color.white);
    }

    static void CreatePointLight(Transform parent, string name, Vector3 position, float intensity, float range, Color color)
    {
        var go = new GameObject(name, typeof(Light));
        go.transform.SetParent(parent, false);
        go.transform.position = position;
        var light = go.GetComponent<Light>();
        light.type = LightType.Point;
        light.intensity = intensity;
        light.range = range;
        light.color = color;
    }

    static Camera BuildBoltCamera()
    {
        // Repurpose the scene's default Main Camera as the fixed bolt-tightening view.
        var camGo = GameObject.Find("Main Camera");
        if (camGo == null) camGo = new GameObject("Main Camera", typeof(Camera));
        camGo.name = "BoltCamera";
        camGo.tag = "Untagged";
        camGo.transform.position = BoltCameraPos;
        camGo.transform.eulerAngles = BoltCameraEuler;

        var listener = camGo.GetComponent<AudioListener>();
        if (listener != null) Object.DestroyImmediate(listener);

        var cam = camGo.GetComponent<Camera>();
        cam.enabled = false;
        return cam;
    }

    static (FirstPersonController, Camera) BuildPlayer()
    {
        var playerGo = new GameObject("Player", typeof(CharacterController));
        playerGo.tag = "Player";
        playerGo.transform.position = PlayerSpawnPos;

        var controller = playerGo.GetComponent<CharacterController>();
        controller.height = 1.8f;
        controller.radius = 0.35f;
        controller.center = new Vector3(0f, 0.9f, 0f);

        var camGo = new GameObject("FPSCamera", typeof(Camera), typeof(AudioListener));
        camGo.tag = "MainCamera";
        camGo.transform.SetParent(playerGo.transform, false);
        camGo.transform.localPosition = new Vector3(0f, 1.6f, 0f);

        var fps = playerGo.AddComponent<FirstPersonController>();
        fps.fpsCamera = camGo.GetComponent<Camera>();

        return (fps, camGo.GetComponent<Camera>());
    }

    // The BOP Square Base and BOPv2_01 source meshes were exported without any
    // material assigned on several sub-meshes (they render magenta/default otherwise).
    static Material MetalWhite => AssetDatabase.LoadAssetAtPath<Material>("Assets/Models/BOP Square Base/Metal White.mat");
    static Material MetalRed => AssetDatabase.LoadAssetAtPath<Material>("Assets/Models/BOP Square Base/Metal red.mat");

    static void FillNullMaterials(GameObject go, Material fallback)
    {
        foreach (var mr in go.GetComponentsInChildren<MeshRenderer>())
        {
            var mats = mr.sharedMaterials;
            bool changed = false;
            for (int i = 0; i < mats.Length; i++)
                if (mats[i] == null) { mats[i] = fallback; changed = true; }
            if (changed) mr.sharedMaterials = mats;
        }
    }

    static void BuildFlangeAndCap(Transform root)
    {
        var basePrefab = AssetDatabase.LoadAssetAtPath<GameObject>(BasePath);
        var baseGo = (GameObject)PrefabUtility.InstantiatePrefab(basePrefab, root);
        baseGo.name = "SquareBase";
        baseGo.transform.position = Vector3.zero;
        FillNullMaterials(baseGo, MetalWhite);
        var hub = baseGo.transform.Find("Cylinder.001");
        if (hub != null) hub.GetComponent<MeshRenderer>().sharedMaterial = MetalRed;

        var capPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(TestCapPath);
        var capGo = (GameObject)PrefabUtility.InstantiatePrefab(capPrefab, root);
        capGo.name = "TestCap";
        // Test Cap.fbx was authored at a much larger scale than the flange; normalize it down.
        capGo.transform.localScale = Vector3.one * 0.03f;
        capGo.transform.position = new Vector3(0f, FlangeSurfaceY, 0f);
        FillNullMaterials(capGo, MetalWhite);
    }

    static NutSocket[] BuildBoltsAndNuts(Transform root, Transform boltCameraTransform)
    {
        var screwPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(BoltScrewPath);
        var nutPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(BoltNutPath);

        var boltsRoot = new GameObject("Bolts");
        boltsRoot.transform.SetParent(root, false);

        var labelsRoot = new GameObject("Labels");
        labelsRoot.transform.SetParent(boltsRoot.transform, false);

        var sockets = new NutSocket[8];
        for (int k = 0; k < 8; k++)
        {
            float angle = k * 45f * Mathf.Deg2Rad;
            var pos = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle)) * BoltCircleRadius
                      + new Vector3(0f, FlangeSurfaceY, 0f);

            var socketGo = new GameObject($"Socket_{k}");
            socketGo.transform.SetParent(boltsRoot.transform, false);
            socketGo.transform.position = pos;

            // Clickable hotspot. Deliberately much bigger than the visual nut (4cm) so it stays
            // easy to hit from the gameplay camera distance (~2-3m) without nuts overlapping
            // (adjacent bolts on the octagon are ~0.65m apart).
            var col = socketGo.AddComponent<SphereCollider>();
            col.radius = 0.18f;

            var screwGo = (GameObject)PrefabUtility.InstantiatePrefab(screwPrefab, socketGo.transform);
            screwGo.name = "Bolt_Screw";
            screwGo.transform.position = pos + Vector3.up * 0.08f;

            var nutGo = (GameObject)PrefabUtility.InstantiatePrefab(nutPrefab, socketGo.transform);
            nutGo.name = "Bolt_Nut";
            nutGo.transform.position = pos + Vector3.up * 0.16f;

            var socket = socketGo.AddComponent<NutSocket>();
            socket.nut = nutGo.transform;
            socket.order = orderByPosition[k];
            sockets[k] = socket;

            socket.orderLabel = BuildOrderLabel(labelsRoot.transform, pos + Vector3.up * 0.32f, socket.order, boltCameraTransform);
        }

        return sockets;
    }

    static GameObject BuildOrderLabel(Transform parent, Vector3 worldPos, int order, Transform boltCameraTransform)
    {
        var labelGo = new GameObject($"Label_{order}", typeof(TextMesh));
        labelGo.transform.SetParent(parent, false);
        labelGo.transform.position = worldPos;
        // Face the fixed bolt camera (this view never rotates, so a one-time orientation is enough).
        labelGo.transform.rotation = Quaternion.LookRotation(labelGo.transform.position - boltCameraTransform.position);

        var tm = labelGo.GetComponent<TextMesh>();
        tm.text = order.ToString();
        tm.characterSize = 0.05f;
        tm.fontSize = 48;
        tm.anchor = TextAnchor.MiddleCenter;
        tm.alignment = TextAlignment.Center;
        // Black reads clearly against the light/rusty-white flange and walls.
        tm.color = Color.black;

        return labelGo;
    }

    static void BuildDressing(Transform root)
    {
        var dressingRoot = new GameObject("Dressing");
        dressingRoot.transform.SetParent(root, false);

        var bodyPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(BopBodyPath);
        var bodyGo = (GameObject)PrefabUtility.InstantiatePrefab(bodyPrefab, dressingRoot.transform);
        bodyGo.name = "BOP_Body";
        bodyGo.transform.position = new Vector3(0f, 0f, -2.5f);
        FillNullMaterials(bodyGo, MetalWhite);

        var ladderPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(LadderPath);
        var ladderGo = (GameObject)PrefabUtility.InstantiatePrefab(ladderPrefab, dressingRoot.transform);
        ladderGo.name = "LadderPlatform";
        // The ladder prefab was authored with a large baked-in root offset; recenter it explicitly.
        ladderGo.transform.position = new Vector3(2.5f, 0f, 0f);
        // The source prefab carries a few empty marker objects with no script assigned (harmless
        // console warnings) - strip them so the console stays clean.
        foreach (var t in ladderGo.GetComponentsInChildren<Transform>(true))
            GameObjectUtility.RemoveMonoBehavioursWithMissingScript(t.gameObject);
    }

    static BoltStationTrigger BuildTrigger(Transform root)
    {
        var triggerGo = new GameObject("BoltStationTrigger", typeof(BoxCollider));
        triggerGo.transform.SetParent(root, false);
        triggerGo.transform.position = new Vector3(0f, 1f, -1f);

        var box = triggerGo.GetComponent<BoxCollider>();
        box.isTrigger = true;
        box.size = new Vector3(3f, 2.5f, 3f);

        return triggerGo.AddComponent<BoltStationTrigger>();
    }

    static void BuildUIAndManager(NutSocket[] sockets, FirstPersonController fpsController, Camera fpsCamera, Camera boltCamera, GameObject orderLabels, BoltStationTrigger station)
    {
        var canvasGo = new GameObject("Canvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        var canvas = canvasGo.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        var font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

        // Bolt-tightening UI (hidden until the player interacts with the station).
        var boltUiGo = new GameObject("BoltUI");
        boltUiGo.transform.SetParent(canvasGo.transform, false);

        var statusText = CreateTextWithPanel(boltUiGo.transform, "StatusText", font, 32, TextAnchor.UpperCenter,
            new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -30f), new Vector2(600f, 60f));

        var tutorialText = CreateTextWithPanel(boltUiGo.transform, "TutorialText", font, 20, TextAnchor.UpperCenter,
            new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -70f), new Vector2(900f, 60f));

        var winText = CreateTextWithPanel(boltUiGo.transform, "WinText", font, 48, TextAnchor.MiddleCenter,
            new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(800f, 100f));

        // Interact prompt, shown by BoltStationTrigger while the player is near (independent of BoltUI).
        var promptText = CreateTextWithPanel(canvasGo.transform, "PromptText", font, 28, TextAnchor.LowerCenter,
            new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 80f), new Vector2(700f, 60f));
        promptText.text = "Presiona [E] para ajustar las tuercas";

        // Far hint, visible from spawn until the player reaches the station.
        var hintText = CreateTextWithPanel(canvasGo.transform, "HintText", font, 28, TextAnchor.LowerCenter,
            new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 80f), new Vector2(700f, 60f));
        hintText.text = "Acercate al cuadro para apretar las tuercas";

        // Practice/Normal mode picker: a panel with a title and two clickable buttons,
        // shown once the player presses E at the station.
        var modePanelGo = new GameObject("ModeSelectPanel", typeof(Image));
        modePanelGo.transform.SetParent(canvasGo.transform, false);
        modePanelGo.GetComponent<Image>().color = new Color(0f, 0f, 0f, 0.85f);
        var modePanelRect = modePanelGo.GetComponent<RectTransform>();
        modePanelRect.anchorMin = new Vector2(0.5f, 0.5f);
        modePanelRect.anchorMax = new Vector2(0.5f, 0.5f);
        modePanelRect.pivot = new Vector2(0.5f, 0.5f);
        modePanelRect.anchoredPosition = Vector2.zero;
        modePanelRect.sizeDelta = new Vector2(520f, 280f);

        var modeSelectText = CreateText(modePanelGo.transform, "ModeSelectTitle", font, 26, TextAnchor.UpperCenter, Color.white,
            new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -20f), new Vector2(480f, 40f));
        modeSelectText.text = "Elige un modo:";

        var practiceButton = CreateButton(modePanelGo.transform, "PracticeButton",
            "Practica\n(con numeros y ayuda)", font, new Vector2(0f, 10f), new Vector2(440f, 80f));

        var normalButton = CreateButton(modePanelGo.transform, "NormalButton",
            "Normal\n(sin ayuda, 3 errores reinician)", font, new Vector2(0f, -80f), new Vector2(440f, 80f));

        EnsureEventSystem();

        var managerGo = new GameObject("GameManager");
        var manager = managerGo.AddComponent<BoltTighteningManager>();
        manager.sockets = sockets;
        manager.statusText = statusText;
        manager.winText = winText;

        var flowGo = new GameObject("GameFlowManager");
        var flow = flowGo.AddComponent<GameFlowManager>();
        flow.fpsController = fpsController;
        flow.fpsCamera = fpsCamera;
        flow.boltCamera = boltCamera;
        flow.boltUI = boltUiGo;
        flow.orderLabels = orderLabels;
        flow.promptText = promptText;
        flow.hintText = hintText;
        flow.modeSelectText = modeSelectText;
        flow.tutorialText = tutorialText;
        flow.station = station;

        // Persistent listeners (like the Inspector's OnClick() list) survive the domain reload
        // Unity performs on entering Play mode; a plain runtime AddListener would not.
        UnityEventTools.AddPersistentListener(practiceButton.onClick, flow.SelectPractice);
        UnityEventTools.AddPersistentListener(normalButton.onClick, flow.SelectNormal);
    }

    static void EnsureEventSystem()
    {
        // Required for UI Button clicks to register.
        if (Object.FindObjectOfType<UnityEngine.EventSystems.EventSystem>() != null) return;
        var go = new GameObject("EventSystem",
            typeof(UnityEngine.EventSystems.EventSystem),
            typeof(UnityEngine.EventSystems.StandaloneInputModule));
    }

    static Button CreateButton(Transform parent, string name, string label, Font font, Vector2 anchoredPos, Vector2 size)
    {
        var go = new GameObject(name, typeof(Image), typeof(Button));
        go.transform.SetParent(parent, false);
        var rect = go.GetComponent<RectTransform>();
        rect.anchorMin = new Vector2(0.5f, 0.5f);
        rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = anchoredPos;
        rect.sizeDelta = size;
        go.GetComponent<Image>().color = new Color(0.3f, 0.3f, 0.3f, 1f);

        CreateText(go.transform, "Text", font, 18, TextAnchor.MiddleCenter, Color.white,
            new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, size - new Vector2(20f, 10f))
            .text = label;

        return go.GetComponent<Button>();
    }

    static Text CreateText(Transform parent, string name, Font font, int size, TextAnchor anchor, Color color,
        Vector2 anchorMin, Vector2 anchorMax, Vector2 anchoredPos, Vector2 sizeDelta)
    {
        var go = new GameObject(name, typeof(Text));
        go.transform.SetParent(parent, false);
        var text = go.GetComponent<Text>();
        text.font = font;
        text.fontSize = size;
        text.alignment = anchor;
        text.color = color;
        var rect = go.GetComponent<RectTransform>();
        rect.anchorMin = anchorMin;
        rect.anchorMax = anchorMax;
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = anchoredPos;
        rect.sizeDelta = sizeDelta;
        return text;
    }

    // GUI text (Canvas overlay) gets a black background panel with white text so it stays
    // readable against the mostly light/rusty-white industrial environment. Callers should
    // toggle visibility via `text.transform.parent.gameObject.SetActive(...)` so the panel
    // hides along with its text.
    static Text CreateTextWithPanel(Transform parent, string name, Font font, int size, TextAnchor anchor,
        Vector2 anchorMin, Vector2 anchorMax, Vector2 anchoredPos, Vector2 sizeDelta)
    {
        var panelGo = new GameObject(name + "Panel", typeof(Image));
        panelGo.transform.SetParent(parent, false);
        panelGo.GetComponent<Image>().color = new Color(0f, 0f, 0f, 0.75f);
        var panelRect = panelGo.GetComponent<RectTransform>();
        panelRect.anchorMin = anchorMin;
        panelRect.anchorMax = anchorMax;
        panelRect.pivot = new Vector2(0.5f, 0.5f);
        panelRect.anchoredPosition = anchoredPos;
        panelRect.sizeDelta = sizeDelta + new Vector2(40f, 20f);

        return CreateText(panelGo.transform, name, font, size, anchor, Color.white,
            new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, sizeDelta);
    }

    static void EditorSceneManager_MarkDirty()
    {
        UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(
            UnityEngine.SceneManagement.SceneManager.GetActiveScene());
    }
}
