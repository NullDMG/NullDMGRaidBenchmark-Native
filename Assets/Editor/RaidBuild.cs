using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;
using UnityEngine.Rendering;

public static class RaidBuild {
    const string Scene = "Assets/Emberfall.unity";
    static string Output => Directory.GetParent(Application.dataPath).FullName + "-Output";

    static void Configure() {
        if (!File.Exists(Scene)) throw new BuildFailedException("Missing " + Scene);
        EditorUserBuildSettings.development=false;
        EditorBuildSettings.scenes = new[]{new EditorBuildSettingsScene(Scene,true)};
        PlayerSettings.productName = "NullDMG Native";
        PlayerSettings.companyName = "NullDMG";
        foreach(string symbol in new[]{"NullDMG","Wordmark"}){
            string path="Assets/Resources/"+symbol+".png";
            var importer=(TextureImporter)AssetImporter.GetAtPath(path);
            if(importer.textureCompression!=TextureImporterCompression.Uncompressed||!importer.alphaIsTransparency){
                importer.textureCompression=TextureImporterCompression.Uncompressed;
                importer.alphaIsTransparency=true;
                importer.wrapMode=TextureWrapMode.Clamp;
                importer.SaveAndReimport();
            }
        }
        PlayerSettings.SetIcons(NamedBuildTarget.Unknown,new[]{AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Resources/NullDMG.png")},IconKind.Application);
        PlayerSettings.defaultScreenWidth = 1600;
        PlayerSettings.defaultScreenHeight = 900;
        PlayerSettings.fullScreenMode = FullScreenMode.Windowed;
        PlayerSettings.resizableWindow = true;
        PlayerSettings.runInBackground = true;
        PlayerSettings.enableFrameTimingStats = true;
        PlayerSettings.SplashScreen.show=false;
        PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.StandaloneWindows64,false);
        PlayerSettings.SetGraphicsAPIs(BuildTarget.StandaloneWindows64,new[]{GraphicsDeviceType.Direct3D11});
        PlayerSettings.SetScriptingBackend(NamedBuildTarget.Standalone,ScriptingImplementation.IL2CPP);
        PlayerSettings.SetIl2CppCompilerConfiguration(NamedBuildTarget.Standalone,Il2CppCompilerConfiguration.Release);
        PlayerSettings.SetManagedStrippingLevel(NamedBuildTarget.Standalone,ManagedStrippingLevel.Minimal);
        var gs = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/GraphicsSettings.asset")[0]);
        var stripping=gs.FindProperty("m_InstancingStripping");
        if(stripping!=null) stripping.intValue=2;
        gs.ApplyModifiedPropertiesWithoutUndo();
        AssetDatabase.SaveAssets();
    }

    [MenuItem("NullDMG/Build Windows x64")]
    public static void Windows() {
        Configure();
        Build(BuildTarget.StandaloneWindows64, "Windows/NullDMG.exe");
    }

    [MenuItem("NullDMG/Build Android ARM64")]
    public static void Android() {
        Configure();
        var android=NamedBuildTarget.Android;
        EditorUserBuildSettings.buildAppBundle=false;
        EditorUserBuildSettings.exportAsGoogleAndroidProject=false;
        EditorUserBuildSettings.development=false;
        PlayerSettings.SetScriptingBackend(android,ScriptingImplementation.IL2CPP);
        PlayerSettings.SetIl2CppCompilerConfiguration(android,Il2CppCompilerConfiguration.Release);
        PlayerSettings.SetManagedStrippingLevel(android,ManagedStrippingLevel.Minimal);
        PlayerSettings.Android.targetArchitectures=AndroidArchitecture.ARM64;
        PlayerSettings.Android.minSdkVersion=AndroidSdkVersions.AndroidApiLevel26;
        PlayerSettings.Android.targetSdkVersion=(AndroidSdkVersions)35;
        PlayerSettings.Android.useCustomKeystore=false;
        PlayerSettings.Android.bundleVersionCode=2;
        PlayerSettings.Android.splitApplicationBinary=false;
        PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.Android,false);
        PlayerSettings.SetGraphicsAPIs(BuildTarget.Android,new[]{GraphicsDeviceType.Vulkan,GraphicsDeviceType.OpenGLES3});
        PlayerSettings.SetApplicationIdentifier(android,"com.nulldmg.raid.nativeapp");
        PlayerSettings.defaultInterfaceOrientation=UIOrientation.LandscapeLeft;
        AssetDatabase.SaveAssets();
        Build(BuildTarget.Android, "Android/NullDMG-Native.apk");
    }

    static void Build(BuildTarget target, string relativePath) {
        string output=Path.Combine(Output,relativePath);
        Directory.CreateDirectory(Path.GetDirectoryName(output));
        var options=new BuildPlayerOptions {
            target=target, scenes=new[]{Scene}, locationPathName=output, options=BuildOptions.None
        };
        var report=BuildPipeline.BuildPlayer(options);
        if(report==null || report.summary.result!=BuildResult.Succeeded)
            throw new BuildFailedException("Build failed for "+target);
    }
}
