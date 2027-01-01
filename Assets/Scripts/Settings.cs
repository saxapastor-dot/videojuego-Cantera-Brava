using UnityEngine;

// Ajustes guardados en el móvil.
public static class Settings
{
    public static float Volume = 0.8f, EngineVolume = 0.7f, Sensitivity = 1f;
    public static int Quality = 1;      // 0 baja, 1 media, 2 alta
    public static bool Fps60 = true;

    public static void Load()
    {
        Volume = PlayerPrefs.GetFloat("vol", 0.8f);
        EngineVolume = PlayerPrefs.GetFloat("engine", 0.7f);
        Sensitivity = PlayerPrefs.GetFloat("sens", 1f);
        Quality = PlayerPrefs.GetInt("quality", 1);
        Fps60 = PlayerPrefs.GetInt("fps60", 1) == 1;
        Apply();
    }

    public static void Save()
    {
        PlayerPrefs.SetFloat("vol", Volume);
        PlayerPrefs.SetFloat("engine", EngineVolume);
        PlayerPrefs.SetFloat("sens", Sensitivity);
        PlayerPrefs.SetInt("quality", Quality);
        PlayerPrefs.SetInt("fps60", Fps60 ? 1 : 0);
        PlayerPrefs.Save();
        Apply();
    }

    public static void Apply()
    {
        AudioListener.volume = Volume;
        Application.targetFrameRate = Fps60 ? 60 : 30;
        QualitySettings.shadows = Quality == 0 ? ShadowQuality.Disable : ShadowQuality.All;
        QualitySettings.shadowDistance = Quality == 2 ? 60f : 40f;
        QualitySettings.shadowResolution = Quality == 2 ? ShadowResolution.VeryHigh : ShadowResolution.High;
        QualitySettings.shadowProjection = ShadowProjection.CloseFit;
        QualitySettings.shadowCascades = 2;
        QualitySettings.antiAliasing = Quality == 0 ? 0 : (Quality == 1 ? 2 : 4);
    }
}
