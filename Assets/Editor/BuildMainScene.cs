using System;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Rendering;
using UnityEngine.UI;

public static class BuildMainScene
{
    const string ScenePath = "Assets/Scenes/Main.unity";

    [MenuItem("Cantera Brava/Construir escena principal")]
    public static void Build()
    {
        try { BuildAll(); }
        catch (Exception e)
        {
            Debug.LogException(e);
            if (Application.isBatchMode) EditorApplication.Exit(1);
            throw;
        }
    }

    static void BuildAll()
    {
        Modeler3D.GenerateAll();
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        // Se recarga tras crear la escena para no guardar una referencia descargada
        var assets = AssetDatabase.LoadAssetAtPath<GameAssets>(Modeler3D.AssetsPath);

        var sun = new GameObject("Sun").AddComponent<Light>();
        sun.type = LightType.Directional;
        sun.color = new Color(1f, 0.90f, 0.72f);
        sun.intensity = 1.15f;
        sun.shadows = LightShadows.Soft;
        sun.shadowStrength = 0.75f;
        sun.transform.rotation = Quaternion.Euler(42f, -35f, 0);

        var sky = new Color(0.66f, 0.74f, 0.88f);
        RenderSettings.ambientMode = AmbientMode.Trilight;
        RenderSettings.ambientSkyColor = new Color(0.52f, 0.60f, 0.78f);
        RenderSettings.ambientEquatorColor = new Color(0.46f, 0.43f, 0.47f);
        RenderSettings.ambientGroundColor = new Color(0.28f, 0.21f, 0.18f);
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.Linear;
        RenderSettings.fogColor = sky;
        RenderSettings.fogStartDistance = 35f;
        RenderSettings.fogEndDistance = 140f;

        var cam = new GameObject("Main Camera").AddComponent<Camera>();
        cam.tag = "MainCamera";
        cam.fieldOfView = 48f;
        cam.farClipPlane = 220f;
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = sky;
        cam.gameObject.AddComponent<AudioListener>();
        cam.gameObject.AddComponent<CameraGrade>().material = AssetDatabase.LoadAssetAtPath<Material>("Assets/Generated/Grade.mat");
        var rig = cam.gameObject.AddComponent<CameraRig>();
        cam.transform.position = Landscape.Yard + new Vector3(5, 6, 12);

        var crushers = PlaceWorld();

        new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
        var canvasGo = new GameObject("Canvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        canvasGo.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
        var scaler = canvasGo.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1600, 720);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
        var ui = canvasGo.AddComponent<GameUI>();

        var gm = new GameObject("GameManager").AddComponent<GameManager>();
        gm.assets = assets;
        gm.cameraRig = rig;
        gm.ui = ui;
        gm.crushers = crushers;

        System.IO.Directory.CreateDirectory("Assets/Scenes");
        if (!EditorSceneManager.SaveScene(scene, ScenePath)) throw new Exception("No se pudo guardar la escena");
        EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
        ConfigurePlayer();
        AssetDatabase.SaveAssets();
        Debug.Log("Cantera Brava: escena y modelos generados.");
    }

    static GameObject Place(string prefab, Vector3 p, float yaw, float scale, Transform parent)
    {
        var asset = AssetDatabase.LoadAssetAtPath<GameObject>(Modeler3D.Prefabs + "/" + prefab + ".prefab");
        var go = (GameObject)PrefabUtility.InstantiatePrefab(asset);
        p.y = Landscape.Height(p.x, p.z);
        go.transform.position = p;
        go.transform.rotation = Quaternion.Euler(0, yaw, 0);
        go.transform.localScale = Vector3.one * scale;
        go.transform.SetParent(parent, true);
        return go;
    }

    static Crusher[] PlaceWorld()
    {
        var world = new GameObject("World").transform;
        var a = Place("Crusher", Landscape.CrusherStone, 20, 1, world).GetComponent<Crusher>();
        var b = Place("GoldWasher", Landscape.CrusherGold, -25, 1, world).GetComponent<Crusher>();

        var yard = Landscape.Yard;
        Place("Cabin", yard + new Vector3(-16, 0, 6), 20, 1, world);
        Place("LightTower", yard + new Vector3(-11, 0, -10), 0, 1, world);
        Place("LightTower", yard + new Vector3(15, 0, -8), 0, 1, world);
        // Plataforma del escaparate bajo la máquina elegible (posiciones iguales que en GameManager)
        for (int i = 0; i < 5; i++) Place("Platform", yard + new Vector3((i - 2) * 7f, 0, -4f), 0, 0.8f, world);

        var rnd = new System.Random(1234);
        int trees = 0;
        for (int tries = 0; tries < 4000 && trees < 320; tries++)
        {
            float x = 2 + (float)rnd.NextDouble() * (Landscape.Size - 4);
            float z = 2 + (float)rnd.NextDouble() * (Landscape.Size - 4);
            if (Vector2.Distance(new Vector2(x, z), new Vector2(34, 38)) < 23f) continue;
            if (Mathf.Abs(z - Landscape.RiverZ(x)) < 9f || Landscape.Mountains(x, z) > 4f) continue;
            if (Mathf.PerlinNoise(x * 0.06f + 5f, z * 0.06f + 5f) < 0.45f) continue;
            Place(rnd.NextDouble() < 0.65 ? "Pine" : "Birch", new Vector3(x, 0, z), rnd.Next(360), 0.8f + (float)rnd.NextDouble() * 0.6f, world);
            trees++;
        }
        for (int i = 0; i < 40; i++)
        {
            float x = 5 + (float)rnd.NextDouble() * (Landscape.Size - 10);
            float z = 5 + (float)rnd.NextDouble() * (Landscape.Size - 10);
            if (Vector2.Distance(new Vector2(x, z), new Vector2(34, 38)) < 22f) continue;
            if (Mathf.Abs(z - Landscape.RiverZ(x)) < 6f) continue;
            Place("Boulder", new Vector3(x, 0, z), rnd.Next(360), 0.6f + (float)rnd.NextDouble() * 0.6f, world);
        }
        return new[] { a, b };
    }

    static void ConfigurePlayer()
    {
        PlayerSettings.companyName = "CanteraBrava";
        PlayerSettings.productName = "Cantera Brava";
        PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, "com.canterabrava.juego");
        PlayerSettings.bundleVersion = "1.0.0";
        PlayerSettings.Android.bundleVersionCode = 1;
        PlayerSettings.defaultInterfaceOrientation = UIOrientation.LandscapeLeft;
        PlayerSettings.colorSpace = ColorSpace.Gamma;
        PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
        PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARMv7 | AndroidArchitecture.ARM64;

        // Entrada clásica (la que usa StandaloneInputModule)
        var settings = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/ProjectSettings.asset");
        if (settings.Length > 0)
        {
            var so = new SerializedObject(settings[0]);
            var input = so.FindProperty("activeInputHandler");
            if (input != null) { input.intValue = 0; so.ApplyModifiedPropertiesWithoutUndo(); }
        }
    }
}
