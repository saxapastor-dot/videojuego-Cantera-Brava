using UnityEngine;

// Estado general: economía, misiones, cambio entre máquinas y a pie.
public class GameManager : MonoBehaviour
{
    public static GameManager I;
    public GameAssets assets;
    public CameraRig cameraRig;
    public GameUI ui;
    public Crusher[] crushers;

    [HideInInspector] public TerrainSystem terrain;
    [HideInInspector] public Bridges bridges;
    [HideInInspector] public Blasting blasting;
    [HideInInspector] public Vehicle current;
    [HideInInspector] public Worker worker;

    public SaveData Data { get; private set; }
    public bool OnFoot { get; private set; }
    public bool Paving;
    public int ActiveMission { get; private set; }
    public float MissionProgress { get; private set; }

    readonly Vehicle[] fleet = new Vehicle[5];
    bool playing, startedNorth;

    public Vector3 OperatorPosition { get { return OnFoot ? worker.transform.position : current.transform.position; } }

    void Awake()
    {
        I = this;
        Application.targetFrameRate = 60;
        Screen.sleepTimeout = SleepTimeout.NeverSleep;
        QualitySettings.shadows = ShadowQuality.All;
        QualitySettings.shadowDistance = 60f;
        QualitySettings.shadowResolution = ShadowResolution.Medium;
        QualitySettings.antiAliasing = 2;
        Data = SaveData.Load();
        ActiveMission = -1;

        gameObject.AddComponent<Sfx>();
        gameObject.AddComponent<Effects>().Init(assets.particle);
        terrain = new GameObject("Terrain").AddComponent<TerrainSystem>();
        terrain.Build(assets.toon, assets.water);
        bridges = new GameObject("Bridges").AddComponent<Bridges>();
        bridges.Init(assets.bridge);
        blasting = new GameObject("Blasting").AddComponent<Blasting>();

        for (int i = 0; i < fleet.Length; i++)
        {
            var p = Landscape.Yard + new Vector3((i - 2) * 7f, 0, -4f);
            p.y = terrain.HeightAt(p.x, p.z);
            var go = Instantiate(assets.vehicles[i], p, Quaternion.identity);
            fleet[i] = go.AddComponent<Vehicle>();
            fleet[i].Init(i);
        }
        var wp = Landscape.Yard + new Vector3(0, 0, 4f);
        worker = Instantiate(assets.worker, wp, Quaternion.identity).AddComponent<Worker>();
        worker.Init();
        worker.gameObject.SetActive(false);
    }

    void Start()
    {
        ui.Init(this);
        ShowShowroom(Data.vehicle);
        ui.Title();
    }

    public void ShowShowroom(int i)
    {
        playing = false;
        current = fleet[i];
        for (int k = 0; k < fleet.Length; k++)
        {
            // Al volver al campamento, las máquinas aparcan en sus plataformas
            var p = Landscape.Yard + new Vector3((k - 2) * 7f, 0, -4f);
            p.y = terrain.HeightAt(p.x, p.z);
            fleet[k].transform.position = p;
            fleet[k].transform.rotation = Quaternion.identity;
            fleet[k].yaw = 0;
            fleet[k].speed = 0;
            fleet[k].gameObject.SetActive(k == i || Data.owned[k]);
        }
        cameraRig.showroom = true;
        cameraRig.target = fleet[i].transform;
    }

    public int NextMission()
    {
        for (int i = 0; i < GameData.Missions.Length; i++)
            if (!Data.done[i] && Data.Level >= GameData.Missions[i].level) return i;
        return 0;
    }

    public void StartJob(int mission)
    {
        Time.timeScale = 1;
        ActiveMission = mission;
        MissionProgress = 0;
        blasting.Clear();
        OnFoot = false;
        worker.gameObject.SetActive(false);
        current = fleet[Data.vehicle];
        for (int k = 0; k < fleet.Length; k++) fleet[k].gameObject.SetActive(Data.owned[k]);
        startedNorth = IsNorth(current.transform.position);
        if (Data.dynamite < 3) Data.dynamite = 3;
        cameraRig.showroom = false;
        cameraRig.orbit = 0;
        cameraRig.target = current.transform;
        playing = true;
        ui.Hud();
    }

    static bool IsNorth(Vector3 p) { return p.z > Landscape.RiverZ(p.x); }

    public void Leave()
    {
        playing = false;
        ActiveMission = -1;
        blasting.Clear();
        worker.gameObject.SetActive(false);
        OnFoot = false;
        Data.Save();
        terrain.SaveState();
        ui.Home();
    }

    public void ResetWorld()
    {
        TerrainSystem.DeleteState();
        Bridges.DeleteState();
        Data.Save();
        UnityEngine.SceneManagement.SceneManager.LoadScene(0);
    }

    public void ToggleFoot()
    {
        OnFoot = !OnFoot;
        if (OnFoot)
        {
            var side = current.transform.right * 3f;
            worker.transform.position = current.transform.position + side;
            worker.gameObject.SetActive(true);
            cameraRig.target = worker.transform;
        }
        else
        {
            if (Vector3.Distance(worker.transform.position, current.transform.position) > 7f)
            {
                // Subir a la máquina más cercana
                Vehicle near = null;
                foreach (var v in fleet)
                    if (v.gameObject.activeSelf && Vector3.Distance(worker.transform.position, v.transform.position) < 7f) near = v;
                if (near == null) { OnFoot = true; Toast("Acércate a una máquina"); return; }
                current = near;
            }
            worker.gameObject.SetActive(false);
            cameraRig.target = current.transform;
        }
        ui.Hud();
    }

    public void NextVehicle()
    {
        for (int k = 1; k < fleet.Length; k++)
        {
            int i = (current.index + k) % fleet.Length;
            if (!Data.owned[i]) continue;
            current = fleet[i];
            Data.vehicle = i;
            cameraRig.target = current.transform;
            ui.Hud();
            return;
        }
    }

    public void BuildBridge()
    {
        if (Data.money < Bridges.Cost) { Toast("No te llega el dinero"); return; }
        if (bridges.Place(current.transform.position, current.yaw, terrain))
        {
            Data.money -= Bridges.Cost;
            Sfx.I.Play(Sfx.I.build, 1f);
            Effects.I.Dust(current.transform.position + current.transform.forward * 5f, new Color(0.8f, 0.7f, 0.5f, 0.8f), 14);
        }
        else Toast("Apunta hacia el río, cerca de la orilla");
    }

    public void Earn(int v) { Data.money += v; Toast("+$" + v); }

    public bool Spend(int v)
    {
        if (Data.money < v) { Toast("No te llega el dinero"); return false; }
        Data.money -= v;
        Sfx.I.Play(Sfx.I.coin, 0.7f);
        return true;
    }

    public void Toast(string s) { ui.Toast(s); }

    public void Progress(Goal goal, Mat mat, float amount)
    {
        if (!playing || ActiveMission < 0) return;
        var m = GameData.Missions[ActiveMission];
        if (m.goal != goal || (goal == Goal.Deliver && m.mat != mat)) return;
        MissionProgress += amount;
        if (MissionProgress < m.target - 0.001f) return;
        int id = ActiveMission;
        ActiveMission = -1;
        // La primera vez paga completo; repetir paga la mitad
        int pay = Data.done[id] ? m.pay / 2 : m.pay;
        Data.done[id] = true;
        Data.money += pay;
        Data.xp += m.xp;
        Data.dynamite += 3;
        Data.Save();
        terrain.SaveState();
        Sfx.I.Play(Sfx.I.coin, 1f);
        ui.Result("¡Trabajo terminado!", m.title + "\nCobras $" + pay + " y " + m.xp + " XP", false);
    }

    public void GameOver(string why)
    {
        playing = false;
        Data.money = Mathf.Max(0, Data.money - 300);
        Data.Save();
        ui.Result("FIN DE LA JORNADA", why + "\nGastos médicos: $300", true);
    }

    void Update()
    {
        if (!playing) { Sfx.I.Engine(false, 0); return; }
        float dt = Mathf.Min(Time.deltaTime, 0.05f);
        Vector2 move = ui.stick != null ? ui.stick.Value : Vector2.zero;
        bool held = ui.action != null && ui.action.Held;

        if (OnFoot)
        {
            var dir = Quaternion.Euler(0, cameraRig.Yaw, 0) * new Vector3(move.x, 0, move.y);
            worker.Walk(dir, dt, held);
            blasting.Drill(held, worker, dt);
            Sfx.I.Engine(false, 0);
        }
        else
        {
            current.Drive(move.y, move.x, dt);
            current.Work(held, dt);
            if (Paving && Mathf.Abs(current.speed) > 0.5f)
            {
                int cells = current.Pave();
                if (cells > 0) Progress(Goal.Road, Mat.Tierra, cells);
            }
            bool north = IsNorth(current.transform.position);
            float deck;
            if (north != startedNorth && bridges.Deck(current.transform.position.x, current.transform.position.z, out deck) == false)
            {
                startedNorth = north;
                Progress(Goal.Bridge, Mat.Tierra, 1);
            }
            Sfx.I.Engine(true, Mathf.Clamp01(Mathf.Abs(current.speed) / current.def.speed + (held ? 0.4f : 0)));
        }
    }

    void OnApplicationPause(bool paused)
    {
        if (paused && Data != null && terrain != null) { Data.Save(); terrain.SaveState(); }
    }
}
