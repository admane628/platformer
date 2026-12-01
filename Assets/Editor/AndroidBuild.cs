using System;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

/// <summary>Construit l'APK en ligne de commande : -executeMethod AndroidBuild.Run -appId ... -appName ... -scenes "a;b" -apkOut ...</summary>
public static class AndroidBuild
{
    static string Arg(string name)
    {
        string[] a = Environment.GetCommandLineArgs();
        int i = Array.IndexOf(a, name);
        if (i < 0 || i + 1 >= a.Length) throw new ArgumentException("argument manquant " + name);
        return a[i + 1];
    }

    public static void Run()
    {
        // scènes, images et prefabs configurés avant chaque build : l'APK ne dépend pas d'une étape manuelle
        NutriRunSetup.Run();

        PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, Arg("-appId"));
        PlayerSettings.productName = Arg("-appName");
        PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
        PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
        EditorUserBuildSettings.buildAppBundle = false;

        var options = new BuildPlayerOptions
        {
            scenes = Arg("-scenes").Split(';'),
            locationPathName = Arg("-apkOut"),
            target = BuildTarget.Android,
            options = BuildOptions.None
        };
        BuildReport report = BuildPipeline.BuildPlayer(options);
        BuildSummary s = report.summary;
        Debug.Log("APKRESULT " + s.result + " erreurs=" + s.totalErrors + " taille=" + s.totalSize);
        EditorApplication.Exit(s.result == BuildResult.Succeeded ? 0 : 1);
    }
}
