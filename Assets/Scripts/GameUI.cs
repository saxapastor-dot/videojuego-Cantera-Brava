using UnityEngine;
using UnityEngine.UI;

// Todas las pantallas: título, inicio, trabajos, garaje, taller, HUD, pausa, resultado y fin.
public class GameUI : MonoBehaviour
{
    public Joystick stick;
    public HoldButton action;
    public Lever lever;

    GameManager gm;
    RectTransform screen;
    Text money, mission, info, toast, fuse;
    Image missionFill;
    float toastTime;
    int garageSel, jobSel;

    static readonly Vector2 TL = new Vector2(0, 1), TR = new Vector2(1, 1), BL = new Vector2(0, 0),
        BR = new Vector2(1, 0), C = new Vector2(0.5f, 0.5f), TC = new Vector2(0.5f, 1), BC = new Vector2(0.5f, 0);

    public void Init(GameManager manager) { gm = manager; }

    RectTransform Begin()
    {
        if (screen != null) { screen.gameObject.SetActive(false); Destroy(screen.gameObject); }
        screen = UIKit.Stretch(transform, "Screen");
        money = mission = info = toast = fuse = null;
        missionFill = null;
        stick = null;
        action = null;
        lever = null;
        return screen;
    }

    void Header(string title, UnityEngine.Events.UnityAction back)
    {
        UIKit.IconButton(screen, "back", "", UIKit.Slate2, TL, new Vector2(28, -24), 80, back);
        var p = UIKit.Panel(screen, TL, new Vector2(120, -24), new Vector2(340, 80), UIKit.Slate);
        UIKit.Img(p.transform, UIKit.Round, UIKit.Amber, new Vector2(0, 0.5f), new Vector2(14, 0), new Vector2(10, 48));
        UIKit.Label(p.transform, title.ToUpper(), 40, UIKit.Ice, C, new Vector2(14, 0), new Vector2(290, 70), TextAnchor.MiddleLeft);
        Wallet();
    }

    void Wallet()
    {
        var p = UIKit.Panel(screen, TR, new Vector2(-28, -24), new Vector2(390, 80), UIKit.Slate);
        money = UIKit.Label(p.transform, "", 34, UIKit.Amber, C, Vector2.zero, new Vector2(370, 70), TextAnchor.MiddleCenter);
        RefreshMoney();
    }

    void RefreshMoney()
    {
        if (money != null) money.text = "NIVEL " + gm.Data.Level + "   " + (gm.Data.xp % 200) + "/200 XP   $" + gm.Data.money;
    }

    public void Title()
    {
        var s = Begin();
        var p = UIKit.Panel(s, TL, new Vector2(70, -130), new Vector2(620, 220), UIKit.Slate);
        UIKit.Img(p.transform, UIKit.Round, UIKit.Amber, TL, new Vector2(30, -20), new Vector2(150, 14));
        UIKit.Label(p.transform, "CANTERA\nBRAVA", 96, UIKit.Ice, C, new Vector2(0, -10), new Vector2(560, 180), TextAnchor.MiddleLeft);
        UIKit.Button(s, "TOCA PARA EMPEZAR", UIKit.Amber, BL, new Vector2(70, 110), new Vector2(460, 110), Home);
    }

    public void Home()
    {
        gm.ShowShowroom(gm.Data.vehicle);
        var s = Begin();
        Header("Campamento", Title);
        int next = gm.NextMission();
        var m = GameData.Missions[next];
        var card = UIKit.Panel(s, TL, new Vector2(30, -124), new Vector2(470, 250), UIKit.Slate);
        UIKit.Label(card.transform, "SIGUIENTE TRABAJO", 20, UIKit.Coral, TL, new Vector2(24, -16), new Vector2(420, 30), TextAnchor.MiddleLeft);
        UIKit.Label(card.transform, m.title, 34, UIKit.Ice, TL, new Vector2(24, -52), new Vector2(430, 44), TextAnchor.MiddleLeft);
        UIKit.Label(card.transform, m.desc, 21, UIKit.Muted, TL, new Vector2(24, -102), new Vector2(420, 80), TextAnchor.UpperLeft);
        UIKit.Label(card.transform, "Pago $" + m.pay + "   ·   " + m.xp + " XP", 28, UIKit.Mint, BL, new Vector2(24, 18), new Vector2(420, 40), TextAnchor.MiddleLeft);

        var def = GameData.Vehicles[gm.Data.vehicle];
        var v = UIKit.Panel(s, BL, new Vector2(30, 30), new Vector2(470, 150), UIKit.Slate);
        UIKit.Label(v.transform, def.name + " · " + def.type, 26, UIKit.Ice, TL, new Vector2(24, -14), new Vector2(420, 36), TextAnchor.MiddleLeft);
        float power = def.power * (1f + 0.15f * gm.Data.engine[gm.Data.vehicle]);
        UIKit.Label(v.transform, "Potencia " + Mathf.RoundToInt(power) + " / 160", 22, UIKit.Muted, TL, new Vector2(24, -58), new Vector2(420, 30), TextAnchor.MiddleLeft);
        UIKit.Bar(v.transform, BL, new Vector2(24, 24), new Vector2(420, 22), power / 160f, UIKit.Coral);

        UIKit.Button(s, "TRABAJOS", UIKit.Slate2, TR, new Vector2(-30, -124), new Vector2(240, 90), () => Jobs(gm.NextMission()));
        UIKit.Button(s, "GARAJE", UIKit.Slate2, TR, new Vector2(-30, -226), new Vector2(240, 90), () => Garage(gm.Data.vehicle));
        UIKit.Button(s, "MEJORAS", UIKit.Slate2, TR, new Vector2(-30, -328), new Vector2(240, 90), Workshop);
        UIKit.Button(s, "AJUSTES", UIKit.Slate2, TR, new Vector2(-30, -430), new Vector2(240, 90), () => Options(false));
        UIKit.Button(s, "A TRABAJAR", UIKit.Amber, BR, new Vector2(-30, 30), new Vector2(380, 120), () => gm.StartJob(gm.NextMission()));
        UIKit.Button(s, "Excavar libre", UIKit.Slate2, BR, new Vector2(-430, 30), new Vector2(250, 90), () => gm.StartJob(-1));
    }

    void Jobs(int sel)
    {
        jobSel = sel;
        var s = Begin();
        Header("Tablón de trabajos", Home);
        var list = UIKit.Panel(s, TL, new Vector2(30, -124), new Vector2(880, 560), UIKit.Slate);
        for (int i = 0; i < GameData.Missions.Length; i++)
        {
            int id = i;
            var m = GameData.Missions[i];
            bool locked = gm.Data.Level < m.level;
            string state = locked ? "Nivel " + m.level : (gm.Data.done[i] ? "HECHO · $" + m.pay : "$" + m.pay);
            var b = UIKit.Button(list.transform, m.title + "\n" + state, i == jobSel ? UIKit.Coral : UIKit.Slate2, TL,
                new Vector2(20 + (i % 2) * 425, -20 - (i / 2) * 132), new Vector2(415, 120), () => Jobs(id));
            b.interactable = !locked;
        }
        var md = GameData.Missions[jobSel];
        var d = UIKit.Panel(s, TR, new Vector2(-30, -124), new Vector2(460, 560), UIKit.Slate);
        UIKit.Label(d.transform, md.title, 34, UIKit.Ice, TC, new Vector2(0, -24), new Vector2(420, 80), TextAnchor.MiddleCenter);
        UIKit.Label(d.transform, md.client, 22, UIKit.Coral, TC, new Vector2(0, -108), new Vector2(420, 30), TextAnchor.MiddleCenter);
        UIKit.Label(d.transform, md.desc + "\n\nObjetivo: " + md.target + Unit(md), 24, UIKit.Muted, TC, new Vector2(0, -160), new Vector2(400, 230), TextAnchor.UpperCenter);
        UIKit.Label(d.transform, "$" + md.pay + "   ·   " + md.xp + " XP", 36, UIKit.Mint, BC, new Vector2(0, 140), new Vector2(420, 50), TextAnchor.MiddleCenter);
        UIKit.Button(d.transform, "ACEPTAR", UIKit.Amber, BC, new Vector2(0, 24), new Vector2(400, 100), () => gm.StartJob(jobSel));
    }

    static string Unit(MissionDef m)
    {
        if (m.goal == Goal.Road) return " m² de camino";
        if (m.goal == Goal.Bridge) return " cruce del río";
        if (m.goal == Goal.Blast) return " voladuras";
        return " m³ de " + GameData.MatNames[(int)m.mat].ToLower();
    }

    void Garage(int sel)
    {
        garageSel = sel;
        gm.ShowShowroom(sel);
        var s = Begin();
        Header("Garaje", Home);
        var def = GameData.Vehicles[sel];
        var p = UIKit.Panel(s, TL, new Vector2(30, -124), new Vector2(430, 420), UIKit.Slate);
        UIKit.Label(p.transform, def.name, 40, UIKit.Ice, TL, new Vector2(24, -16), new Vector2(390, 50), TextAnchor.MiddleLeft);
        UIKit.Label(p.transform, def.type + " — " + def.desc, 20, UIKit.Muted, TL, new Vector2(24, -74), new Vector2(390, 80), TextAnchor.UpperLeft);
        string[] names = { "Potencia", "Velocidad", "Agarre", "Carga" };
        float[] values = { def.power / 100f, def.speed / 12f, def.grip / 100f, def.capacity / 144f };
        for (int i = 0; i < 4; i++)
        {
            UIKit.Label(p.transform, names[i], 22, UIKit.Ice, TL, new Vector2(24, -170 - i * 58), new Vector2(140, 30), TextAnchor.MiddleLeft);
            UIKit.Bar(p.transform, TL, new Vector2(170, -175 - i * 58), new Vector2(230, 20), values[i], i == 0 ? UIKit.Coral : UIKit.Mint);
        }
        for (int i = 0; i < GameData.Vehicles.Length; i++)
        {
            int id = i;
            UIKit.Button(s, GameData.Vehicles[i].type, i == sel ? UIKit.Coral : UIKit.Slate2, BL, new Vector2(30 + i * 192, 30), new Vector2(184, 100), () => Garage(id));
        }
        if (gm.Data.owned[sel])
            UIKit.Button(s, "USAR ESTA", UIKit.Mint, BR, new Vector2(-30, 30), new Vector2(300, 110), () => { gm.Data.vehicle = garageSel; gm.Data.Save(); Home(); });
        else if (gm.Data.Level < def.level)
            UIKit.Button(s, "Nivel " + def.level, UIKit.Slate, BR, new Vector2(-30, 30), new Vector2(300, 110), null);
        else
            UIKit.Button(s, "COMPRAR $" + def.price, UIKit.Coral, BR, new Vector2(-30, 30), new Vector2(300, 110), () =>
            {
                if (gm.Spend(def.price)) { gm.Data.owned[garageSel] = true; gm.Data.vehicle = garageSel; gm.Data.Save(); Garage(garageSel); }
            });
    }

    void Workshop()
    {
        int v = gm.Data.vehicle;
        gm.ShowShowroom(v);
        var s = Begin();
        Header("Mejoras", Home);
        string[] names = { "Motor", "Herramienta", "Neumáticos / orugas" };
        string[] desc = { "Más potencia y velocidad", "Más capacidad y fuerza de excavado", "Sube pendientes mayores" };
        int[][] levels = { gm.Data.engine, gm.Data.tool, gm.Data.grip };
        for (int i = 0; i < 3; i++)
        {
            int[] arr = levels[i];
            int lvl = arr[v];
            var p = UIKit.Panel(s, TR, new Vector2(-30, -124 - i * 140), new Vector2(560, 128), UIKit.Slate);
            UIKit.Label(p.transform, names[i], 28, UIKit.Ice, TL, new Vector2(20, -10), new Vector2(340, 36), TextAnchor.MiddleLeft);
            UIKit.Label(p.transform, desc[i], 18, UIKit.Muted, TL, new Vector2(20, -50), new Vector2(340, 26), TextAnchor.MiddleLeft);
            UIKit.Bar(p.transform, BL, new Vector2(20, 18), new Vector2(330, 18), lvl / 5f, UIKit.Mint);
            UIKit.Button(p.transform, lvl >= 5 ? "MÁX" : "$" + GameData.UpgradeCost(lvl), UIKit.Coral, TR, new Vector2(-16, -20), new Vector2(170, 90), () =>
            {
                if (arr[v] < 5 && gm.Spend(GameData.UpgradeCost(arr[v]))) { arr[v]++; gm.Data.Save(); Workshop(); }
            });
        }
        UIKit.Button(s, "5 cartuchos de dinamita  $200  (tienes " + gm.Data.dynamite + ")", UIKit.Slate2, BR, new Vector2(-30, 30), new Vector2(560, 90), () =>
        {
            if (gm.Spend(200)) { gm.Data.dynamite += 5; gm.Data.Save(); Workshop(); }
        });
        UIKit.Label(s, GameData.Vehicles[v].name, 36, UIKit.Ice, BL, new Vector2(40, 40), new Vector2(400, 60), TextAnchor.MiddleLeft);
    }

    public void Hud()
    {
        var s = Begin();
        var pad = UIKit.Stretch(s, "LookPad").gameObject;
        pad.AddComponent<Image>().color = new Color(0, 0, 0, 0);
        pad.AddComponent<LookPad>();

        UIKit.IconButton(s, "pause", "", UIKit.Slate, TL, new Vector2(28, -24), 76, Pause);
        var w = UIKit.Panel(s, TL, new Vector2(116, -24), new Vector2(300, 76), UIKit.Slate);
        money = UIKit.Label(w.transform, "", 30, UIKit.Amber, C, Vector2.zero, new Vector2(290, 70), TextAnchor.MiddleCenter);

        var mp = UIKit.Panel(s, TR, new Vector2(-28, -24), new Vector2(390, 112), UIKit.Slate);
        mission = UIKit.Label(mp.transform, "", 27, UIKit.Ice, TC, new Vector2(0, -6), new Vector2(370, 72), TextAnchor.MiddleCenter);
        var back = UIKit.Img(mp.transform, UIKit.Round, new Color(0, 0, 0, 0.5f), BC, new Vector2(0, 14), new Vector2(350, 14));
        missionFill = UIKit.Img(back.transform, UIKit.Round, UIKit.Amber, new Vector2(0, 0.5f), Vector2.zero, new Vector2(14, 14));

        var area = UIKit.Img(s, UIKit.Circle, new Color(0.07f, 0.09f, 0.13f, 0.38f), BL, new Vector2(56, 44), new Vector2(240, 240));
        area.raycastTarget = true;
        stick = area.gameObject.AddComponent<Joystick>();
        var knob = UIKit.Img(area.transform, UIKit.Circle, new Color(1f, 0.72f, 0.1f, 0.92f), C, Vector2.zero, new Vector2(100, 100));
        stick.knob = knob.rectTransform;

        var ip = UIKit.Panel(s, BC, new Vector2(0, 20), new Vector2(460, 58), UIKit.Slate);
        info = UIKit.Label(ip.transform, "", 27, UIKit.Ice, C, Vector2.zero, new Vector2(450, 54), TextAnchor.MiddleCenter);
        toast = UIKit.Label(s, "", 36, UIKit.Ice, TC, new Vector2(0, -150), new Vector2(760, 50), TextAnchor.MiddleCenter);
        toast.gameObject.AddComponent<Outline>().effectColor = new Color(0, 0, 0, 0.8f);

        UIKit.IconButton(s, "gear", "", UIKit.Slate, TR, new Vector2(-28, -152), 84, () => { Time.timeScale = 0; Options(true); });
        if (gm.OnFoot)
        {
            UIKit.IconButton(s, "truck", "SUBIR", UIKit.Slate, TR, new Vector2(-124, -152), 84, gm.ToggleFoot);
            action = UIKit.Button(s, "TALADRO\nmantener", UIKit.Amber, BR, new Vector2(-36, 44), new Vector2(190, 170), null).gameObject.AddComponent<HoldButton>();
            fuse = UIKit.Button(s, "DINAMITA\n" + gm.Data.dynamite, UIKit.Coral, BR, new Vector2(-246, 44), new Vector2(180, 120),
                () => gm.blasting.PlaceDynamite(gm.worker)).GetComponentInChildren<Text>();
        }
        else
        {
            UIKit.IconButton(s, "exit", "BAJAR", UIKit.Slate, TR, new Vector2(-124, -152), 84, gm.ToggleFoot);
            UIKit.IconButton(s, "swap", "CAMBIAR", UIKit.Slate, TR, new Vector2(-220, -152), 84, gm.NextVehicle);
            UIKit.IconButton(s, "road", "CAMINO", gm.Paving ? UIKit.Mint : UIKit.Slate, TR, new Vector2(-316, -152), 84, () => { gm.Paving = !gm.Paving; Hud(); });
            if (gm.current.def.capacity > 0) BuildLever(s, gm.current.CanDig);
        }
        RefreshMoney();
    }

    void BuildLever(Transform s, bool canDig)
    {
        var body = UIKit.Panel(s, BR, new Vector2(-36, 34), new Vector2(150, 390), UIKit.Slate);
        UIKit.Label(body.transform, "SOLTAR", 28, UIKit.Ice, TC, new Vector2(0, -8), new Vector2(140, 36), TextAnchor.MiddleCenter);
        UIKit.Label(body.transform, canDig ? "CAVAR" : "—", 28, UIKit.Amber, BC, new Vector2(0, 8), new Vector2(140, 36), TextAnchor.MiddleCenter);
        UIKit.Img(body.transform, UIKit.Round, new Color(0, 0, 0, 0.7f), C, Vector2.zero, new Vector2(26, 270));
        UIKit.Img(body.transform, UIKit.Round, UIKit.Muted, C, Vector2.zero, new Vector2(70, 6));
        UIKit.Img(body.transform, UIKit.Icon("up"), UIKit.Muted, C, new Vector2(-48, 88), new Vector2(34, 34));
        UIKit.Img(body.transform, UIKit.Icon("down"), UIKit.Muted, C, new Vector2(-48, -88), new Vector2(34, 34));
        var handle = UIKit.Img(body.transform, UIKit.Round, UIKit.Amber, C, Vector2.zero, new Vector2(112, 62));
        for (int i = -1; i <= 1; i++) UIKit.Img(handle.transform, UIKit.Round, UIKit.Ink, C, new Vector2(0, i * 13), new Vector2(66, 6));
        lever = body.gameObject.AddComponent<Lever>();
        lever.handle = handle.rectTransform;
        lever.travel = 120f;
    }

    // Ajustes: sonido, gráficos, cámara y mapa
    public void Options(bool fromGame)
    {
        var s = Begin();
        var dim = UIKit.Stretch(s, "Dim").gameObject.AddComponent<Image>();
        dim.color = new Color(0, 0, 0, 0.55f);
        var p = UIKit.Panel(s, C, Vector2.zero, new Vector2(860, 660), UIKit.Slate);
        UIKit.Label(p.transform, "AJUSTES", 52, UIKit.Amber, TC, new Vector2(0, -16), new Vector2(800, 70), TextAnchor.MiddleCenter);

        Stepper(p.transform, 0, "Sonido", Percent(Settings.Volume), d => Settings.Volume = Mathf.Clamp01(Settings.Volume + d * 0.2f), fromGame);
        Stepper(p.transform, 1, "Motor", Percent(Settings.EngineVolume), d => Settings.EngineVolume = Mathf.Clamp01(Settings.EngineVolume + d * 0.2f), fromGame);
        Stepper(p.transform, 2, "Gráficos", new[] { "BAJOS", "MEDIOS", "ALTOS" }[Settings.Quality], d => Settings.Quality = Mathf.Clamp(Settings.Quality + d, 0, 2), fromGame);
        Stepper(p.transform, 3, "Sensibilidad de cámara", Percent(Settings.Sensitivity), d => Settings.Sensitivity = Mathf.Clamp(Settings.Sensitivity + d * 0.2f, 0.4f, 2f), fromGame);
        Stepper(p.transform, 4, "Fotogramas por segundo", Settings.Fps60 ? "60" : "30", d => Settings.Fps60 = d > 0, fromGame);

        UIKit.Button(p.transform, "VOLVER", UIKit.Amber, BR, new Vector2(-30, 28), new Vector2(380, 100), () =>
        {
            Time.timeScale = 1;
            if (fromGame) Hud(); else Home();
        });
        if (!fromGame) UIKit.Button(p.transform, "REINICIAR MAPA", UIKit.Coral, BL, new Vector2(30, 28), new Vector2(380, 100), gm.ResetWorld);
        else UIKit.Button(p.transform, "IR AL CAMPAMENTO", UIKit.Slate2, BL, new Vector2(30, 28), new Vector2(380, 100), () => { Time.timeScale = 1; gm.Leave(); });
    }

    static string Percent(float v) { return Mathf.RoundToInt(v * 100) + "%"; }

    delegate void Change(int direction);

    void Stepper(Transform parent, int row, string name, string value, Change change, bool fromGame)
    {
        float y = -104 - row * 84;
        UIKit.Label(parent, name, 34, UIKit.Ice, TL, new Vector2(40, y), new Vector2(420, 70), TextAnchor.MiddleLeft);
        UIKit.Button(parent, "-", UIKit.Slate2, TR, new Vector2(-310, y), new Vector2(90, 70), () => { change(-1); Settings.Save(); Options(fromGame); });
        UIKit.Label(parent, value, 34, UIKit.Amber, TR, new Vector2(-130, y), new Vector2(180, 70), TextAnchor.MiddleCenter);
        UIKit.Button(parent, "+", UIKit.Slate2, TR, new Vector2(-40, y), new Vector2(90, 70), () => { change(1); Settings.Save(); Options(fromGame); });
    }

    public void Pause()
    {
        Time.timeScale = 0;
        var s = Begin();
        UIKit.Stretch(s, "Dim").gameObject.AddComponent<Image>().color = new Color(0, 0, 0, 0.5f);
        UIKit.Label(s, "PAUSA", 72, UIKit.Ice, C, new Vector2(0, 190), new Vector2(600, 90), TextAnchor.MiddleCenter);
        UIKit.Button(s, "SEGUIR", UIKit.Amber, C, new Vector2(0, 70), new Vector2(440, 100), () => { Time.timeScale = 1; Hud(); });
        UIKit.Button(s, "AJUSTES", UIKit.Slate2, C, new Vector2(0, -50), new Vector2(440, 100), () => Options(true));
        UIKit.Button(s, "VOLVER AL CAMPAMENTO", UIKit.Slate2, C, new Vector2(0, -170), new Vector2(440, 100), () => { Time.timeScale = 1; gm.Leave(); });
    }

    public void Result(string title, string body, bool failed)
    {
        var s = Begin();
        UIKit.Stretch(s, "Dim").gameObject.AddComponent<Image>().color = new Color(0, 0, 0, 0.55f);
        var p = UIKit.Panel(s, C, Vector2.zero, new Vector2(640, 420), UIKit.Slate);
        UIKit.Label(p.transform, title, 48, failed ? UIKit.Coral : UIKit.Mint, TC, new Vector2(0, -30), new Vector2(600, 80), TextAnchor.MiddleCenter);
        UIKit.Label(p.transform, body, 28, UIKit.Ice, C, new Vector2(0, 20), new Vector2(580, 130), TextAnchor.MiddleCenter);
        if (failed)
        {
            UIKit.Button(p.transform, "REINTENTAR", UIKit.Coral, BL, new Vector2(30, 30), new Vector2(280, 100), () => gm.StartJob(gm.ActiveMission));
            UIKit.Button(p.transform, "CAMPAMENTO", UIKit.Slate2, BR, new Vector2(-30, 30), new Vector2(280, 100), gm.Leave);
        }
        else
        {
            UIKit.Button(p.transform, "SEGUIR JUGANDO", UIKit.Slate2, BL, new Vector2(30, 30), new Vector2(280, 100), Hud);
            UIKit.Button(p.transform, "CAMPAMENTO", UIKit.Coral, BR, new Vector2(-30, 30), new Vector2(280, 100), gm.Leave);
        }
    }

    public void Toast(string msg) { if (toast != null) { toast.text = msg; toastTime = 2.5f; } }

    void Update()
    {
        RefreshMoney();
        if (money != null && mission != null) money.text = "NV " + gm.Data.Level + "     $" + gm.Data.money;
        if (fuse != null) fuse.text = "DINAMITA\n" + gm.Data.dynamite;
        if (toast != null && toastTime > 0) { toastTime -= Time.deltaTime; if (toastTime <= 0) toast.text = ""; }
        if (mission != null)
        {
            int a = gm.ActiveMission;
            if (a < 0) mission.text = "Excavación libre";
            else
            {
                var m = GameData.Missions[a];
                mission.text = m.title + "  ($" + m.pay + ")\n" + Mathf.FloorToInt(gm.MissionProgress) + " / " + m.target + Unit(m);
                missionFill.rectTransform.sizeDelta = new Vector2(Mathf.Max(14, 350 * Mathf.Clamp01(gm.MissionProgress / m.target)), 14);
            }
        }
        if (info != null)
        {
            if (gm.OnFoot)
            {
                float d = gm.blasting.DrillProgress;
                info.text = d > 0 ? "Taladrando " + Mathf.RoundToInt(d * 100) + "%" : "A pie  ·  Dinamita: " + gm.Data.dynamite;
            }
            else
            {
                var v = gm.current;
                string load = v.def.capacity > 0 ? "   CARGA " + v.Load.ToString("0") + "/" + v.Capacity.ToString("0") + " m³" : "";
                info.text = v.def.name + "  ·  " + Mathf.RoundToInt(Mathf.Abs(v.speed) * 3.6f) + " km/h" + load;
            }
        }
    }
}
