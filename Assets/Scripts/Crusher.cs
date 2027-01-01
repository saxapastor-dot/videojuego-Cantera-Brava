using UnityEngine;

// Trituradora: recibe material, lo procesa poco a poco y paga por cada m³.
public class Crusher : MonoBehaviour
{
    public bool gold;           // true: lavadora de oro. false: piedra, carbón y tierra.
    public float radius = 7f;
    readonly float[] queue = new float[4];
    float money, timer;
    Transform drum;

    public bool Accepts(Mat m) { return gold ? m == Mat.Oro : m != Mat.Oro; }

    public void Feed(Mat m, float v) { queue[(int)m] += v; }

    void Start() { drum = transform.Find("Drum"); }

    void Update()
    {
        bool working = false;
        for (int i = 0; i < queue.Length; i++)
        {
            if (queue[i] <= 0) continue;
            float v = Mathf.Min(queue[i], 2.5f * Time.deltaTime);
            queue[i] -= v;
            money += v * GameData.MatPrice[i];
            working = true;
            break;
        }
        if (working && drum != null) drum.Rotate(220f * Time.deltaTime, 0, 0);
        timer += Time.deltaTime;
        if (money >= 1f && (timer > 0.8f || !working))
        {
            int pay = Mathf.RoundToInt(money);
            money = 0;
            timer = 0;
            GameManager.I.Earn(pay);
            Effects.I.Dust(transform.position + Vector3.up * 2f, new Color(0.6f, 0.6f, 0.65f, 0.8f), 10);
            Sfx.I.Play(Sfx.I.coin, 0.6f);
        }
    }
}
