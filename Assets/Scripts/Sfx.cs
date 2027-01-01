using UnityEngine;

// Sonidos sintetizados por código.
public class Sfx : MonoBehaviour
{
    public static Sfx I;
    public AudioClip click, coin, boom, drill, build;
    AudioSource one, engine;

    void Awake()
    {
        I = this;
        one = gameObject.AddComponent<AudioSource>();
        engine = gameObject.AddComponent<AudioSource>();
        click = Make("click", 0.06f, t => Mathf.Sin(t * 5200f) * (1f - t / 0.06f));
        coin = Make("coin", 0.25f, t => Mathf.Sin(t * 6.283f * (t < 0.08f ? 988f : 1319f)) * (1f - t / 0.25f) * 0.6f);
        boom = Make("boom", 1.4f, t => (Random.value * 2f - 1f) * Mathf.Exp(-t * 3.5f) + Mathf.Sin(t * 300f) * Mathf.Exp(-t * 2f) * 0.6f);
        drill = Make("drill", 0.5f, t => ((t * 95f) % 1f - 0.5f) * 0.5f + (Random.value - 0.5f) * 0.35f);
        build = Make("build", 0.3f, t => Mathf.Sin(t * 900f) * Mathf.Exp(-t * 14f) + (Random.value - 0.5f) * Mathf.Exp(-t * 25f));
        engine.clip = Make("engine", 1f, t => ((t * 48f) % 1f - 0.5f) * 0.35f + Mathf.Sin(t * 6.283f * 96f) * 0.15f);
        engine.loop = true;
        engine.volume = 0;
        engine.Play();
    }

    delegate float Wave(float t);

    static AudioClip Make(string name, float seconds, Wave f)
    {
        const int rate = 22050;
        var data = new float[(int)(rate * seconds)];
        for (int i = 0; i < data.Length; i++) data[i] = Mathf.Clamp(f(i / (float)rate), -1f, 1f);
        var clip = AudioClip.Create(name, data.Length, 1, rate, false);
        clip.SetData(data, 0);
        return clip;
    }

    public void Play(AudioClip c, float volume) { one.PlayOneShot(c, volume); }

    public void Engine(bool on, float load)
    {
        engine.volume = Mathf.Lerp(engine.volume, on ? (0.18f + load * 0.15f) * Settings.EngineVolume : 0f, Time.deltaTime * 5f);
        engine.pitch = Mathf.Lerp(engine.pitch, 0.8f + load * 0.8f, Time.deltaTime * 4f);
    }
}
