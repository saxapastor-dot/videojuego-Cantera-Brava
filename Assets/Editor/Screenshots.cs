using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Juega unos segundos en modo Play y guarda capturas (para revisar el juego sin móvil).
// Uso: -executeMethod Screenshots.Run   (sin -quit y sin -nographics)
public static class Screenshots
{
    class Step { public string shot; public float wait; public Action start, tick; }

    static readonly List<Step> steps = new List<Step>();
    static int index = -1, errors;
    static double stepStart, begin;
    static RenderTexture rt;

    public static void Run()
    {
        BuildMainScene.Build();
        EditorSettings.enterPlayModeOptionsEnabled = true;
        EditorSettings.enterPlayModeOptions = EnterPlayModeOptions.DisableDomainReload;
        EditorSceneManager.OpenScene("Assets/Scenes/Main.unity");
        Directory.CreateDirectory("shots");
        Application.logMessageReceived += (m, s, type) => { if (type == LogType.Exception || type == LogType.Error) errors++; };
        begin = EditorApplication.timeSinceStartup;
        EditorApplication.update += Tick;
        EditorApplication.EnterPlaymode();
    }

    static GameManager Gm { get { return GameManager.I; } }
    static void Add(string shot, float wait, Action start, Action tick = null) { steps.Add(new Step { shot = shot, wait = wait, start = start, tick = tick }); }

    static void Tick()
    {
        double now = EditorApplication.timeSinceStartup;
        if (now - begin > 900) { Debug.LogError("Capturas: tiempo agotado"); EditorApplication.Exit(1); }
        if (!EditorApplication.isPlaying) return;
        EditorApplication.QueuePlayerLoopUpdate();
        if (Gm == null || Gm.current == null) return;
        try
        {
            if (index < 0) { Setup(); Next(); return; }
            var step = steps[index];
            if (step.tick != null) step.tick();
            if (now - stepStart < step.wait) return;
            if (step.shot != null) Capture(step.shot);
            if (index + 1 >= steps.Count)
            {
                Debug.Log("Capturas terminadas. Errores: " + errors);
                EditorApplication.Exit(0);
                return;
            }
            Next();
        }
        catch (Exception e) { Debug.LogException(e); EditorApplication.Exit(1); }
    }

    static void Next()
    {
        index++;
        stepStart = EditorApplication.timeSinceStartup;
        if (steps[index].start != null) steps[index].start();
    }

    static void Setup()
    {
        Application.runInBackground = true;
        rt = new RenderTexture(1600, 720, 24);
        rt.antiAliasing = 2;
        var cam = Camera.main;
        cam.targetTexture = rt;
        var canvas = Gm.ui.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceCamera;
        canvas.worldCamera = cam;
        canvas.planeDistance = 0.5f;
        var rig = Gm.cameraRig;

        Add("01_titulo", 5, null);
        Add("02_campamento", 4, () => Gm.ui.Home());
        Add("03_ajustes", 2, () => Gm.ui.Options(false));
        Add("04_jugando", 4, () => { for (int i = 0; i < 5; i++) Gm.Data.owned[i] = true; Gm.Data.vehicle = 0; Gm.StartJob(0); });
        Add("05_cavando", 4, null, () => { Gm.ui.lever.Set(-1f); Gm.ui.stick.Value = new Vector2(0, 0.7f); });
        Add("06_soltando", 3, () => Debug.Log("Carga tras cavar: " + Gm.current.Load), () => { Gm.ui.lever.Set(1f); Gm.ui.stick.Value = new Vector2(0, 0.3f); });
        Add("07_cargadora", 4, () => Gm.NextVehicle(), () => { Gm.ui.lever.Set(-1f); Gm.ui.stick.Value = new Vector2(0, 0.5f); });
        Add("08_volquete", 3, () => { Gm.NextVehicle(); Gm.current.cargo[0] = 100; });
        Add("09_excavadora", 4, () => Gm.NextVehicle(), () => Gm.ui.lever.Set(-1f));
        Add("10_compactadora", 3, () => Gm.NextVehicle());
        Add("11_a_pie", 3, () => Gm.ToggleFoot());
        Add("12_paso_rio", 4, Causeway);
        Add("12b_paso_lateral", 3, () => { Gm.ui.Hud(); Gm.ui.GetComponent<Canvas>().enabled = false; rig.enabled = false; float r = Landscape.RiverZ(60); View(new Vector3(43, 15, r - 9), new Vector3(60, -1, r + 1)); });
        Add("13_valle", 3, () => { Gm.ui.GetComponent<Canvas>().enabled = true; rig.enabled = false; View(new Vector3(30, 30, -6), new Vector3(46, 0, 50)); });
        Add("14_montana", 3, () => View(new Vector3(60, 16, 50), new Vector3(92, 6, 28)));
        for (int i = 0; i < 5; i++)
        {
            int k = i;
            Add("2" + k + "_modelo", 2.5f, () =>
            {
                Gm.ui.GetComponent<Canvas>().enabled = false;
                rig.enabled = false;
                Gm.ShowShowroom(k);
                var p = Gm.current.transform.position;
                for (int j = 0; j < 5; j++) if (j != k) GameObject.Find(Gm.assets.vehicles[j].name + "(Clone)")?.SetActive(false);
                View(p + new Vector3(-7.5f, 4.5f, 8f), p + Vector3.up * 1.4f);
            });
        }
    }

    static void View(Vector3 from, Vector3 to)
    {
        Camera.main.transform.position = from;
        Camera.main.transform.rotation = Quaternion.LookRotation(to - from);
    }

    // Comprueba que se puede cruzar el río a base de paladas
    static void Causeway()
    {
        Gm.ToggleFoot();
        Gm.Data.vehicle = 1;
        Gm.StartJob(1);
        var v = Gm.current;
        float x = 60;
        v.transform.position = new Vector3(x, Gm.terrain.HeightAt(x, Landscape.RiverZ(x) - 11), Landscape.RiverZ(x) - 11);
        v.yaw = 0;
        // Despeja árboles y peñascos del trayecto de la prueba
        foreach (var o in Obstacle.All.ToArray())
            if (Mathf.Abs(o.transform.position.x - x) < 5f && Mathf.Abs(o.transform.position.z - Landscape.RiverZ(x)) < 16f) o.gameObject.SetActive(false);
        int dumps = 0, i = 0;
        for (; i < 4000 && v.transform.position.z < Landscape.RiverZ(x) + 9; i++)
        {
            var before = v.transform.position;
            v.Drive(1, 0, 0.05f);
            if ((v.transform.position - before).magnitude < 0.001f)
            {
                v.bladeDirt = v.Capacity;
                v.Work(1, 0.4f, Gm.crushers);
                dumps++;
            }
        }
        Gm.cameraRig.orbit = 35;
        float low = 99;
        for (float z = Landscape.RiverZ(x) - 9; z < Landscape.RiverZ(x) + 8; z += 1) low = Mathf.Min(low, Gm.terrain.HeightAt(x, z));
        Debug.Log("Punto más bajo del paso: " + low + " (agua " + Landscape.Water + ")");
        Debug.Log("Paso del río: z=" + v.transform.position.z + " río=" + Landscape.RiverZ(x) + " paladas=" + dumps + " pasos=" + i);
    }

    static void Capture(string name)
    {
        Canvas.ForceUpdateCanvases();
        var cam = Camera.main;
        cam.Render();
        RenderTexture.active = rt;
        var tex = new Texture2D(rt.width, rt.height, TextureFormat.RGB24, false);
        tex.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0);
        tex.Apply();
        RenderTexture.active = null;
        File.WriteAllBytes("shots/" + name + ".png", tex.EncodeToPNG());
        UnityEngine.Object.DestroyImmediate(tex);
        Debug.Log("Captura " + name);
    }
}
