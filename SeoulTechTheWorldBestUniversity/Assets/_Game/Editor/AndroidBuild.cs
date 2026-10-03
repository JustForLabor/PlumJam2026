using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace Game.EditorTools
{
    /// <summary>
    /// Android APK 빌드. 파일 이름은 빌드·배포 규칙대로 MergeBlaster_v&lt;bundleVersion&gt;_&lt;MMdd-HHmm&gt;.apk.
    /// 씬은 Build Settings에서 켜진 것, 버전·패키지 이름은 Player Settings 값을 그대로 쓴다.
    /// batchmode: -buildTarget Android -executeMethod Game.EditorTools.AndroidBuild.BuildDevelopment(또는 BuildRelease)
    ///            [-buildOutput &lt;폴더&gt;] — 폴더를 빼면 프로젝트의 Builds/Android(git 제외).
    /// 실패하면 예외를 던져 batchmode가 0이 아닌 코드로 끝난다.
    /// </summary>
    public static class AndroidBuild
    {
        private const string DefaultOutputFolder = "Builds/Android";

        [MenuItem("PlumJam/Build/Android APK (Development)")]
        public static void BuildDevelopment() => Build(development: true);

        [MenuItem("PlumJam/Build/Android APK (Release)")]
        public static void BuildRelease() => Build(development: false);

        private static void Build(bool development)
        {
            string[] scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray();
            if (scenes.Length == 0)
                throw new InvalidOperationException("[Build] Build Settings에 켜진 씬이 없습니다. Build Profiles의 Scene List를 확인하세요.");
            if (string.IsNullOrEmpty(PlayerSettings.GetApplicationIdentifier(NamedBuildTarget.Android)))
                throw new InvalidOperationException("[Build] Android 패키지 이름이 비어 있습니다. Player Settings > Android > Package Name을 확인하세요.");

            string folder = CommandLineValue("-buildOutput") ?? DefaultOutputFolder;
            Directory.CreateDirectory(folder);
            string path = Path.Combine(folder, $"MergeBlaster_v{PlayerSettings.bundleVersion}_{DateTime.Now:MMdd-HHmm}.apk");

            // Gradle 증분 패키징은 이전 APK를 덧써서 빈 공간(약 17MB)을 남긴다. 이전 출력을 지워 매번 새로 묶게 한다.
            const string gradleProjects = "Library/Bee/Android/Prj";
            if (Directory.Exists(gradleProjects))
                foreach (string apkOutput in Directory.GetDirectories(gradleProjects, "apk", SearchOption.AllDirectories)
                             .Where(d => d.Replace('\\', '/').EndsWith("launcher/build/outputs/apk")))
                    Directory.Delete(apkOutput, recursive: true);

            EditorUserBuildSettings.buildAppBundle = false;
            BuildReport report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = scenes,
                locationPathName = path,
                target = BuildTarget.Android,
                targetGroup = BuildTargetGroup.Android,
                options = development ? BuildOptions.Development : BuildOptions.None,
            });

            BuildSummary summary = report.summary;
            if (summary.result != BuildResult.Succeeded)
                throw new InvalidOperationException(
                    $"[Build] Android 빌드 실패: {summary.result}, 오류 {summary.totalErrors}개. 빌드 로그의 error 줄을 확인하세요.");
            Debug.Log($"[Build] APK 완료: {Path.GetFullPath(path)} ({new FileInfo(path).Length / (1024f * 1024f):0.0} MB,{summary.totalTime:mm\\:ss}, " +
                      $"v{PlayerSettings.bundleVersion} code {PlayerSettings.Android.bundleVersionCode}, {(development ? "Development" : "Release")})");
        }

        private static string CommandLineValue(string name)
        {
            string[] args = Environment.GetCommandLineArgs();
            int i = Array.IndexOf(args, name);
            if (i < 0) return null;
            if (i + 1 >= args.Length || args[i + 1].StartsWith("-"))
                throw new ArgumentException($"[Build] {name} 뒤에 폴더 경로가 없습니다.", name);
            return args[i + 1];
        }
    }
}
