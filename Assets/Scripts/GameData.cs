using System;
using System.IO;
using UnityEngine;

public enum Mat { Tierra = 0, Piedra = 1, Carbon = 2, Oro = 3 }
public enum VehicleKind { Topadora, Cargadora, Volquete, Excavadora, Rodillo }
public enum Goal { Road, Bridge, Deliver, Blast, Dig }

public class VehicleDef
{
    public string name, type, desc;
    public VehicleKind kind;
    public int price, level;
    public float power, speed, grip, capacity;
    public VehicleDef(VehicleKind kind, string name, string type, string desc, int price, int level, float power, float speed, float grip, float capacity)
    {
        this.kind = kind; this.name = name; this.type = type; this.desc = desc; this.price = price; this.level = level;
        this.power = power; this.speed = speed; this.grip = grip; this.capacity = capacity;
    }
}

public class MissionDef
{
    public string title, client, desc;
    public Goal goal;
    public Mat mat;
    public float target;
    public int pay, xp, level;
    public MissionDef(string title, string client, string desc, Goal goal, Mat mat, float target, int pay, int xp, int level)
    {
        this.title = title; this.client = client; this.desc = desc; this.goal = goal; this.mat = mat;
        this.target = target; this.pay = pay; this.xp = xp; this.level = level;
    }
}

public static class GameData
{
    public static readonly VehicleDef[] Vehicles =
    {
        new VehicleDef(VehicleKind.Topadora, "TORO T8", "Topadora", "Baja la palanca para arrancar tierra y súbela para colocarla.", 0, 1, 85, 5f, 90, 48),
        new VehicleDef(VehicleKind.Cargadora, "PALA P4", "Cargadora", "Carga paladas de tierra y rocas, y las coloca donde quieras.", 0, 1, 60, 8f, 60, 64),
        new VehicleDef(VehicleKind.Volquete, "BISONTE B16", "Volquete", "Carga enorme. La cargadora puede llenarlo.", 6000, 2, 65, 11f, 55, 144),
        new VehicleDef(VehicleKind.Excavadora, "GARRA G3", "Excavadora", "Cava hoyos profundos en tierra.", 9000, 3, 80, 3.5f, 85, 40),
        new VehicleDef(VehicleKind.Rodillo, "LOMO R10", "Compactadora", "Convierte tierra suelta en camino rápido y ancho.", 7000, 3, 50, 5.5f, 70, 0),
    };

    public static readonly MissionDef[] Missions =
    {
        new MissionDef("Primer sendero", "Junta del Valle", "Activa el botón de camino y conduce.", Goal.Road, Mat.Tierra, 60, 900, 60, 1),
        new MissionDef("A la otra orilla", "Junta del Valle", "Carga paladas de tierra, rellena el río y crúzalo.", Goal.Bridge, Mat.Tierra, 1, 1800, 90, 1),
        new MissionDef("Primera voladura", "Canteras Luján", "Bájate, taladra, mete dinamita y aléjate.", Goal.Blast, Mat.Tierra, 3, 2200, 100, 1),
        new MissionDef("Grava para el pueblo", "Canteras Luján", "Vuela roca de la montaña y lleva la piedra a la trituradora.", Goal.Deliver, Mat.Piedra, 10, 3200, 120, 2),
        new MissionDef("Carbón de invierno", "La Fragua", "Busca las vetas negras y entrega carbón.", Goal.Deliver, Mat.Carbon, 8, 4200, 140, 2),
        new MissionDef("Vaciar la loma", "Obras Serrano", "Baja la palanca y retira mucha tierra.", Goal.Dig, Mat.Tierra, 300, 3500, 120, 2),
        new MissionDef("Pepitas doradas", "Banco Minero", "Las vetas de oro están al otro lado del río.", Goal.Deliver, Mat.Oro, 6, 9000, 220, 3),
        new MissionDef("Carretera nueva", "Obras Serrano", "Una carretera larga para los camiones.", Goal.Road, Mat.Tierra, 250, 6500, 180, 3),
    };

    public static readonly string[] MatNames = { "Tierra", "Piedra", "Carbón", "Oro" };
    public static readonly int[] MatPrice = { 4, 90, 180, 520 };   // $ por m³ triturado
    public static int UpgradeCost(int lvl) { return 600 + lvl * 550; }
}

[Serializable]
public class SaveData
{
    public int money = 1500;
    public int xp = 0;
    public bool[] owned = { true, true, false, false, false };
    public int[] engine = new int[5];
    public int[] tool = new int[5];
    public int[] grip = new int[5];
    public bool[] done = new bool[32];
    public int vehicle = 0;
    public int dynamite = 10;

    public int Level { get { return 1 + xp / 200; } }

    static string FilePath { get { return Path.Combine(Application.persistentDataPath, "save.json"); } }

    public static SaveData Load()
    {
        try { if (File.Exists(FilePath)) return JsonUtility.FromJson<SaveData>(File.ReadAllText(FilePath)); }
        catch (Exception e) { Debug.LogWarning(e.Message); }
        return new SaveData();
    }

    public void Save()
    {
        try { File.WriteAllText(FilePath, JsonUtility.ToJson(this)); }
        catch (Exception e) { Debug.LogWarning(e.Message); }
    }
}
