using System.Collections.Generic;
using UnityEngine;

// Colisión circular sencilla (árboles, peñascos, trituradoras): barata y estable en móvil.
public class Obstacle : MonoBehaviour
{
    public static readonly List<Obstacle> All = new List<Obstacle>();
    public float radius = 0.6f;
    public bool fellable;   // la topadora puede derribarlo

    void OnEnable() { All.Add(this); }
    void OnDisable() { All.Remove(this); }
}
