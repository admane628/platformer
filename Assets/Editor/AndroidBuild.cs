using System;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

/// <summary>Construit l'APK en ligne de commande : -executeMethod AndroidBuild.Run -appId ... -appName ... -scenes "a;b" -apkOut ... [-x86] (-x86 : ajoute X86_64 pour un APK de test émulateur, pour ce build seulement)</summary>
public static class AndroidBuild
{
    static string Arg(string name)
    {
        string[] a = Environment.GetCommandLineArgs();
        int i = Array.IndexOf(a, name);
        if (i < 0 || i + 1 >= a.Length) throw new ArgumentException("argument manquant " + name);
        return a[i + 1];
    }

    // l'enum AndroidArchitecture.X86_64 est marqué obsolète dans cette version d'Unity : valeur numérique utilisée pour ne pas produire d'avertissement
    const AndroidArchitecture X86_64 = (AndroidArchitecture)8;

    static bool Flag(string name)
    {
        return Array.IndexOf(Environment.GetCommandLineArgs(), name) >= 0;
    }

    public static void Run()
    {
        // scènes, images et prefabs configurés avant chaque build : l'APK ne dépend pas d'une étape manuelle
        NutriRunSetup.Run();

        PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, Arg("-appId"));
        PlayerSettings.productName = Arg("-appName");
        PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
        bool x86 = Flag("-x86");
        PlayerSettings.Android.targetArchitectures = x86 ? AndroidArchitecture.ARM64 | X86_64 : AndroidArchitecture.ARM64;
        EditorUserBuildSettings.buildAppBundle = false;

        var options = new BuildPlayerOptions
        {
            scenes = Arg("-scenes").Split(';'),
            locationPathName = Arg("-apkOut"),
            target = BuildTarget.Android,
            options = BuildOptions.None
        };
        BuildReport report = BuildPipeline.BuildPlayer(options);
        // l'état du projet reste ARM64 seul, quel que soit le build demandé
        PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
        BuildSummary s = report.summary;
        Debug.Log("APKRESULT " + s.result + " erreurs=" + s.totalErrors + " taille=" + s.totalSize);
        EditorApplication.Exit(s.result == BuildResult.Succeeded ? 0 : 1);
    }
}
