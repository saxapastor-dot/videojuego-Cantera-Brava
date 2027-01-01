using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

// Compila el APK desde la línea de comandos.
public static class BuildAndroid
{
    public static void Perform()
    {
        System.IO.Directory.CreateDirectory("build/Android");
        var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
        {
            scenes = new[] { "Assets/Scenes/Main.unity" },
            locationPathName = "build/Android/CanteraBrava.apk",
            target = BuildTarget.Android,
            targetGroup = BuildTargetGroup.Android,
            options = BuildOptions.None
        });
        if (report.summary.result != BuildResult.Succeeded)
        {
            Debug.LogError("La compilación ha fallado: " + report.summary.result);
            EditorApplication.Exit(1);
        }
    }
}
