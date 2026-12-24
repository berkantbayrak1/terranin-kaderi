using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace Terra.Editor
{
    public static class TerraWebBuild
    {
        [MenuItem("Terra/Web sürümünü derle")]
        public static void Build()
        {
            if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.WebGL)
                throw new InvalidOperationException("Build Profiles içinden önce Web platformuna geç.");
            StoryChecks.Run();
            const string scene = "Assets/_Terra/Scenes/YelovaPrototip.unity";
            var data = JsonUtility.FromJson<MeadowEvent>(AssetDatabase.LoadAssetAtPath<TextAsset>(
                "Assets/_Terra/Data/Yelova01.json").text);
            if (data.challenge == null || data.challenge.reasons.Length != 3 ||
                !File.Exists("Assets/StreamingAssets/Zincir.mp4"))
                throw new InvalidOperationException("Ders materyali eksik.");
            int wins = 0;
            for (int i = -1; i <= 1; i += 2)
                for (int g = -1; g <= 1; g += 2)
                    for (int r = 0; r < 3; ++r)
                        if (data.challenge.Solved(i, g, r)) ++wins;
            if (wins != 1 || !data.challenge.Solved(1, -1, 0))
                throw new InvalidOperationException("Gölet görevinin çözümü tutarsız.");
            PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Disabled;
            PlayerSettings.defaultWebScreenWidth = 960;
            PlayerSettings.defaultWebScreenHeight = 540;
            AssetDatabase.SaveAssets();
            var report = BuildPipeline.BuildPlayer(new[] {scene}, "docs", BuildTarget.WebGL, BuildOptions.None);
            if (report.summary.result != BuildResult.Succeeded)
                throw new InvalidOperationException("Web derlemesi başarısız.");
            File.WriteAllText("docs/.nojekyll", "");
            Debug.Log("Terra Web hazır. Gölet görevinin 12 olası yanıtı sınandı.");
        }
    }
}