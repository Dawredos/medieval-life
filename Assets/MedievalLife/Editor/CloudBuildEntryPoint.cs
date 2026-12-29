using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Rendering;
using UnityEngine;
using UnityEngine.Rendering;

namespace MedievalLife.Editor
{
    /// <summary>
    /// Unity Build Automation (UBA) pre-export and post-export entry points for MEDIEVAL LIFE.
    /// Ensures Android ARM64 IL2CPP ASTC APK/AAB and Linux Headless Dedicated Server builds work
    /// completely in the cloud without requiring a local Unity Editor installation.
    ///
    /// Security rule: NEVER log tokens, passwords, keystore secrets, or environment credentials.
    /// </summary>
    public static class CloudBuildEntryPoint
    {
        public const string DefaultPackageId = "com.medievallife.game";
        public const string DefaultProductName = "MEDIEVAL LIFE";
        public const string DefaultCompanyName = "Medieval Life Studio";
        public const string DefaultVersionName = "0.1.0";
        public const string DefaultDemoScenePath = "Assets/MedievalLife/Scenes/MedievalLife_Demo.unity";

        // ------------------------------------------------------------------
        // UBA Pre-Export Methods (Configure these exact names in Unity Dashboard)
        // ------------------------------------------------------------------

        /// <summary>UBA Target: Android Development APK (branch: develop)</summary>
        public static void PreExportAndroidDevelopment()
        {
            PrepareProjectAssetsAndScene();
            ApplyCommonIdentity();
            ApplyAndroidSettings(false);
            LogSafeBuildHeader("Android Development APK");
        }

        /// <summary>UBA Target: Android Signed Release APK (manual / version tag)</summary>
        public static void PreExportAndroidRelease()
        {
            PrepareProjectAssetsAndScene();
            ApplyCommonIdentity();
            ApplyAndroidSettings(true);
            EditorUserBuildSettings.buildAppBundle = false;
            LogSafeBuildHeader("Android Signed Release APK");
        }

        /// <summary>UBA Target: Android Signed Release AAB (Google Play optional output)</summary>
        public static void PreExportAndroidReleaseAab()
        {
            PrepareProjectAssetsAndScene();
            ApplyCommonIdentity();
            ApplyAndroidSettings(true);
            EditorUserBuildSettings.buildAppBundle = true;
            LogSafeBuildHeader("Android Signed Release AAB");
        }

        /// <summary>UBA Target: Linux Headless Dedicated Server (max 10 players)</summary>
        public static void PreExportLinuxDedicatedServer()
        {
            PrepareProjectAssetsAndScene();
            ApplyCommonIdentity();

            if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.StandaloneLinux64)
            {
                EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.Standalone, BuildTarget.StandaloneLinux64);
            }
#if UNITY_2021_2_OR_NEWER
            EditorUserBuildSettings.standaloneBuildSubtarget = StandaloneBuildSubtarget.Server;
#endif
            PlayerSettings.SetScriptingBackend(BuildTargetGroup.Standalone, ScriptingImplementation.IL2CPP);
            PlayerSettings.SetScriptingDefineSymbolsForGroup(
                BuildTargetGroup.Standalone,
                AppendDefine(PlayerSettings.GetScriptingDefineSymbolsForGroup(BuildTargetGroup.Standalone), "MEDIEVAL_LIFE_SERVER"));

            LogSafeBuildHeader("Linux Headless Dedicated Server");
        }

        // ------------------------------------------------------------------
        // UBA Post-Export Validation Method
        // ------------------------------------------------------------------

        public static void PostExportValidateBuild(string exportPath)
        {
            Debug.Log("[MEDIEVAL LIFE UBA] Memulai validasi pasca-build...");

            if (string.IsNullOrEmpty(exportPath))
            {
                throw new BuildFailedException("[MEDIEVAL LIFE UBA] Path export build kosong.");
            }

            if (File.Exists(exportPath))
            {
                long sizeBytes = new FileInfo(exportPath).Length;
                if (sizeBytes <= 0)
                {
                    throw new BuildFailedException("[MEDIEVAL LIFE UBA] Artifact kosong (0 byte): " + exportPath);
                }

                Debug.Log("[MEDIEVAL LIFE UBA] Artifact valid: " + Path.GetFileName(exportPath) + " (" + sizeBytes + " byte)");
            }
            else if (Directory.Exists(exportPath))
            {
                string[] files = Directory.GetFiles(exportPath, "*", SearchOption.AllDirectories);
                if (files.Length == 0)
                {
                    throw new BuildFailedException("[MEDIEVAL LIFE UBA] Direktori artifact kosong: " + exportPath);
                }

                Debug.Log("[MEDIEVAL LIFE UBA] Direktori artifact valid berisi " + files.Length + " file.");
            }
            else
            {
                throw new BuildFailedException("[MEDIEVAL LIFE UBA] Artifact tidak ditemukan di path: " + exportPath);
            }

            // Re-log verified metadata without any credentials
            Debug.Log("[MEDIEVAL LIFE UBA] Package ID: " + PlayerSettings.GetApplicationIdentifier(BuildTargetGroup.Android));
            Debug.Log("[MEDIEVAL LIFE UBA] Arsitektur Android: " + PlayerSettings.Android.targetArchitectures);
            Debug.Log("[MEDIEVAL LIFE UBA] Versi: " + PlayerSettings.bundleVersion + " (Build Code: " + PlayerSettings.Android.bundleVersionCode + ")");
            Debug.Log("[MEDIEVAL LIFE UBA] Catatan: Pengujian pada perangkat fisik Android tetap wajib dilakukan terpisah setelah APK diunduh.");
        }

        // ------------------------------------------------------------------
        // Internal Deterministic Setup Helpers
        // ------------------------------------------------------------------

        private static void PrepareProjectAssetsAndScene()
        {
            PhaseAAssetMenu.CreateDefaultPresets();
            PhaseBAssetMenu.CreateStarterPhaseBAssets();
            PhaseCDEAssetMenu.CreateStarterPhaseCDEAssets();

            if (!File.Exists(DefaultDemoScenePath))
            {
                MedievalLifeSceneBuilder.CreateDemoScene();
            }

            EditorBuildSettings.scenes = new[]
            {
                new EditorBuildSettingsScene(DefaultDemoScenePath, true)
            };

            AssetDatabase.SaveAssets();
        }

        private static void ApplyCommonIdentity()
        {
            PlayerSettings.companyName = DefaultCompanyName;
            PlayerSettings.productName = DefaultProductName;

            string manifestVersion = TryReadManifestField("buildNumber");
            if (string.IsNullOrEmpty(PlayerSettings.bundleVersion) || PlayerSettings.bundleVersion == "0.1")
            {
                PlayerSettings.bundleVersion = DefaultVersionName;
            }

            int buildNum;
            if (!string.IsNullOrEmpty(manifestVersion) && int.TryParse(manifestVersion, out buildNum) && buildNum > 0)
            {
                PlayerSettings.Android.bundleVersionCode = buildNum;
            }
            else if (PlayerSettings.Android.bundleVersionCode < 1)
            {
                PlayerSettings.Android.bundleVersionCode = 1;
            }
        }

        private static void ApplyAndroidSettings(bool isRelease)
        {
            if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.Android)
            {
                EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.Android, BuildTarget.Android);
            }
            EditorUserBuildSettings.development = !isRelease;
            EditorUserBuildSettings.allowDebugging = !isRelease;
            EditorUserBuildSettings.androidBuildSubtarget = MobileTextureSubtarget.ASTC;
            EditorUserBuildSettings.buildAppBundle = false;

            PlayerSettings.SetApplicationIdentifier(BuildTargetGroup.Android, DefaultPackageId);
            PlayerSettings.SetScriptingBackend(BuildTargetGroup.Android, ScriptingImplementation.IL2CPP);
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
            PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel26;
            PlayerSettings.Android.targetSdkVersion = AndroidSdkVersions.AndroidApiLevelAuto;
            PlayerSettings.Android.forceInternetPermission = true;
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.LandscapeLeft;

            // Graphics APIs optimized for Android 4 GB RAM + PBR/Bloom/Volumetric/Planar hooks
            PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.Android, false);
            PlayerSettings.SetGraphicsAPIs(BuildTarget.Android, new[]
            {
                GraphicsDeviceType.Vulkan,
                GraphicsDeviceType.OpenGLES3
            });

            // Never reuse a debug key for release builds; UBA injects signing keystore securely at runtime.
            if (isRelease)
            {
                PlayerSettings.Android.useCustomKeystore = true;
                bool envHasKeystore = !string.IsNullOrEmpty(PlayerSettings.Android.keystoreName);
                if (!envHasKeystore)
                {
                    Debug.LogWarning("[MEDIEVAL LIFE UBA] Release signing keystore harus dikonfigurasi lewat Credential Management di Unity Dashboard (bukan di GitHub).");
                }
            }
            else
            {
                PlayerSettings.Android.useCustomKeystore = false;
            }

            // Optional scripting define override for build type
            string defines = PlayerSettings.GetScriptingDefineSymbolsForGroup(BuildTargetGroup.Android);
            if (isRelease)
            {
                defines = RemoveDefine(defines, "MEDIEVAL_LIFE_DEV");
                defines = AppendDefine(defines, "MEDIEVAL_LIFE_RELEASE");
            }
            else
            {
                defines = RemoveDefine(defines, "MEDIEVAL_LIFE_RELEASE");
                defines = AppendDefine(defines, "MEDIEVAL_LIFE_DEV");
            }
            PlayerSettings.SetScriptingDefineSymbolsForGroup(BuildTargetGroup.Android, defines);
        }

        private static void LogSafeBuildHeader(string targetLabel)
        {
            string commit = TryReadManifestField("scmCommitId");
            string branch = TryReadManifestField("scmBranch");
            string buildNum = TryReadManifestField("buildNumber");

            Debug.Log("==================================================");
            Debug.Log("[MEDIEVAL LIFE UBA] Target : " + targetLabel);
            Debug.Log("[MEDIEVAL LIFE UBA] Versi  : " + PlayerSettings.bundleVersion + " (Code: " + PlayerSettings.Android.bundleVersionCode + ")");
            Debug.Log("[MEDIEVAL LIFE UBA] Branch : " + (string.IsNullOrEmpty(branch) ? "(lokal/tidak diketahui)" : branch));
            Debug.Log("[MEDIEVAL LIFE UBA] Commit : " + (string.IsNullOrEmpty(commit) ? "(lokal/tidak diketahui)" : commit));
            Debug.Log("[MEDIEVAL LIFE UBA] Build# : " + (string.IsNullOrEmpty(buildNum) ? "(lokal)" : buildNum));
            Debug.Log("[MEDIEVAL LIFE UBA] Waktu  : " + DateTime.UtcNow.ToString("yyyy-MM-dd HH:mm:ss 'UTC'"));
            Debug.Log("==================================================");
        }

        /// <summary>
        /// Safely reads Unity Cloud Build manifest properties without hard assembly coupling
        /// and without printing credentials or unrelated manifest fields.
        /// </summary>
        private static string TryReadManifestField(string key)
        {
            try
            {
                UnityEngine.Object manifest = Resources.Load("UnityCloudBuildManifest.json");
                if (manifest == null) return string.Empty;

                TextAsset ta = manifest as TextAsset;
                if (ta == null || string.IsNullOrEmpty(ta.text)) return string.Empty;

                // Minimal JSON key extraction (avoids printing full manifest or unexpected fields)
                string pattern = "\"" + key + "\":\"";
                int idx = ta.text.IndexOf(pattern, StringComparison.Ordinal);
                if (idx < 0)
                {
                    pattern = "\"" + key + "\":";
                    idx = ta.text.IndexOf(pattern, StringComparison.Ordinal);
                    if (idx < 0) return string.Empty;
                    int start = idx + pattern.Length;
                    int end = ta.text.IndexOfAny(new[] { ',', '}' }, start);
                    return end > start ? ta.text.Substring(start, end - start).Trim() : string.Empty;
                }
                else
                {
                    int start = idx + pattern.Length;
                    int end = ta.text.IndexOf('"', start);
                    return end > start ? ta.text.Substring(start, end - start) : string.Empty;
                }
            }
            catch
            {
                return string.Empty;
            }
        }

        private static string AppendDefine(string existing, string symbol)
        {
            if (string.IsNullOrEmpty(existing)) return symbol;
            string[] parts = existing.Split(';');
            for (int i = 0; i < parts.Length; i++)
            {
                if (parts[i].Trim() == symbol) return existing;
            }
            return existing + ";" + symbol;
        }

        private static string RemoveDefine(string existing, string symbol)
        {
            if (string.IsNullOrEmpty(existing)) return string.Empty;
            string[] parts = existing.Split(';');
            string result = string.Empty;
            for (int i = 0; i < parts.Length; i++)
            {
                string trimmed = parts[i].Trim();
                if (trimmed.Length == 0 || trimmed == symbol) continue;
                result = result.Length == 0 ? trimmed : (result + ";" + trimmed);
            }
            return result;
        }
    }
}
