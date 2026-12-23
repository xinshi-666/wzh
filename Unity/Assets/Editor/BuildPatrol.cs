using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditor.Build.Reporting;
using System.IO;

public static class BuildPatrol
{
    [MenuItem("Patrol/Build Windows demo")]
    public static void Build()
    {
        ValidateStation.Run();
        const string scenePath="Assets/Training.unity";
        const string surface="Assets/Resources/StationSurface.mat";
        if(!AssetDatabase.IsValidFolder("Assets/Resources"))
            AssetDatabase.CreateFolder("Assets","Resources");
        if(!File.Exists(surface))
            AssetDatabase.CreateAsset(new Material(Shader.Find("Standard")),surface);
        if(!File.Exists(scenePath))
        {
            var scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
            new GameObject("Metro Training").AddComponent<MetroDemo>();
            if(!EditorSceneManager.SaveScene(scene,scenePath))throw new IOException(scenePath);
        }
        PlayerSettings.companyName="MetroTraining";
        PlayerSettings.productName="MetroPatrol";
        PlayerSettings.fullScreenMode=FullScreenMode.Windowed;
        PlayerSettings.defaultScreenWidth=1440;
        PlayerSettings.defaultScreenHeight=810;
        PlayerSettings.resizableWindow=true;
        PlayerSettings.runInBackground=true;
        PlayerSettings.SetManagedStrippingLevel(UnityEditor.Build.NamedBuildTarget.Standalone,ManagedStrippingLevel.Disabled);
        EditorBuildSettings.scenes=new[]{new EditorBuildSettingsScene(scenePath,true)};
        AssetDatabase.SaveAssets();
        var report=BuildPipeline.BuildPlayer(new[]{scenePath},"../builds/Longxiangqiao/MetroPatrol.exe",
            BuildTarget.StandaloneWindows64,BuildOptions.None);
        if(report.summary.result!=BuildResult.Succeeded)throw new System.Exception("Windows build failed");
        Debug.Log("PATROL_BUILD_OK");
    }
}
