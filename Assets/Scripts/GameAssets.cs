using UnityEngine;

// Referencias a todo lo que genera Modeler3D (así Unity lo incluye en el APK).
public class GameAssets : ScriptableObject
{
    public GameObject[] vehicles;   // mismo orden que GameData.Vehicles
    public GameObject worker;
    public GameObject[] rocks;      // piedra, 3 variantes
    public GameObject[] coal;
    public GameObject[] gold;
    public GameObject dirtPile;
    public GameObject dynamite;
    public GameObject hole;
    public GameObject bridge;
    public Material toon;
    public Material water;
    public Material particle;
}
