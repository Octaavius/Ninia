using System.Diagnostics;
using System.IO;
using UnityEditor;
using UnityEditor.Android;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;
using Debug = UnityEngine.Debug;

namespace NiniaPrototype.EditorTools
{
    /// <summary>
    /// Menu items that build only the combat prototype scene as a development APK, for testing on a phone.
    /// Doesn't change the project's scene list or player settings.
    /// "Build and Run" installs with adb itself instead of Unity's AutoRunPlayer: Unity 2022.3.35 crashes
    /// (FormatException in AndroidDeviceInfo.SDKVersion) on phones with newer Android versions.
    /// </summary>
    public static class BuildPrototype
    {
        const string ScenePath = "Assets/Scenes/CombatPrototype.unity";
        const string ApkPath = "Builds/Ninia-prototype.apk";
        const string PackageId = "com.TheBestCompany.Ninia.prototype";

        [MenuItem("Ninia/Build Prototype APK")]
        static void BuildApk() => Build(false);

        [MenuItem("Ninia/Build and Run Prototype on Phone")]
        static void BuildAndRun() => Build(true);

        static void Build(bool run)
        {
            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath) == null)
            {
                EditorUtility.DisplayDialog("Build prototype", $"{ScenePath} not found. Create it first: Ninia > Create Combat Prototype Scene.", "OK");
                return;
            }

            EditorUserBuildSettings.buildAppBundle = false; // an .apk to install directly, not a Play Store bundle

            var options = new BuildPlayerOptions
            {
                scenes = new[] { ScenePath },
                locationPathName = ApkPath,
                target = BuildTarget.Android,
                options = BuildOptions.Development,
            };

            // Own app ID and name, so the prototype installs next to the original game instead of over it.
            // Set only for this build; the project's settings are restored afterwards.
            string oldId = PlayerSettings.GetApplicationIdentifier(NamedBuildTarget.Android);
            string oldName = PlayerSettings.productName;
            BuildReport report;
            try
            {
                PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, PackageId);
                PlayerSettings.productName = "Ninia Prototype";
                report = BuildPipeline.BuildPlayer(options);
            }
            finally
            {
                PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, oldId);
                PlayerSettings.productName = oldName;
                AssetDatabase.SaveAssets(); // the build saved the temporary values to disk: write the real ones back
            }
            if (report.summary.result == BuildResult.Succeeded)
            {
                Debug.Log($"Prototype APK built: {ApkPath} ({report.summary.totalSize / (1024 * 1024)} MB).");
                if (run) InstallAndStart();
                else EditorUtility.RevealInFinder(ApkPath);
            }
            else
            {
                Debug.LogError($"Prototype build {report.summary.result}: see the errors above in the Console.");
            }
        }

        static void InstallAndStart()
        {
            string adb = Path.Combine(AndroidExternalToolsSettings.sdkRootPath, "platform-tools", "adb.exe");
            if (!File.Exists(adb))
            {
                Debug.LogError($"adb not found at {adb}. Install the APK by hand: {ApkPath}");
                return;
            }

            EditorUtility.DisplayProgressBar("Prototype", "Installing on the phone...", 0.5f);
            try
            {
                if (!RunAdb(adb, $"install -r \"{Path.GetFullPath(ApkPath)}\"", out string output))
                {
                    Debug.LogError("Install failed. Is the phone connected with USB debugging on and the computer allowed?\n" + output);
                    return;
                }
                RunAdb(adb, $"shell monkey -p {PackageId} -c android.intent.category.LAUNCHER 1", out _);
                Debug.Log($"Installed and started {PackageId} on the phone.");
            }
            finally
            {
                EditorUtility.ClearProgressBar();
            }
        }

        static bool RunAdb(string adb, string arguments, out string output)
        {
            var info = new ProcessStartInfo(adb, arguments)
            {
                UseShellExecute = false,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                CreateNoWindow = true,
            };
            using Process process = Process.Start(info);
            output = process.StandardOutput.ReadToEnd() + process.StandardError.ReadToEnd();
            process.WaitForExit(120000);
            return process.ExitCode == 0 && !output.Contains("Failure");
        }
    }
}
