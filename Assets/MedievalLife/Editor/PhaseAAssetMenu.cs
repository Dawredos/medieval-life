using MedievalLife.Unity.Config;
using UnityEditor;
using UnityEngine;

namespace MedievalLife.Editor
{
    public static class PhaseAAssetMenu
    {
        [MenuItem("Medieval Life/Buat Preset Default (Fase A)")]
        public static void CreateDefaultPresets()
        {
            const string folder = "Assets/MedievalLife/Resources/Config";
            if (!AssetDatabase.IsValidFolder("Assets/MedievalLife/Resources"))
            {
                AssetDatabase.CreateFolder("Assets/MedievalLife", "Resources");
            }
            if (!AssetDatabase.IsValidFolder(folder))
            {
                AssetDatabase.CreateFolder("Assets/MedievalLife/Resources", "Config");
            }

            CreateAssetIfMissing<NetworkSessionConfigSO>(folder + "/NetworkSessionConfig.asset", null);
            CreateAssetIfMissing<GraphicsQualityConfigSO>(folder + "/GraphicsQualityConfig.asset", null);
            CreateAssetIfMissing<AllianceRolePresetSO>(folder + "/AllianceRolePreset.asset", asset => asset.ResetToDefaults());

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[Medieval Life] Preset default Fase A berhasil dibuat di " + folder);
        }

        private static void CreateAssetIfMissing<T>(string path, System.Action<T> initializer) where T : ScriptableObject
        {
            T existing = AssetDatabase.LoadAssetAtPath<T>(path);
            if (existing != null)
            {
                return;
            }

            T instance = ScriptableObject.CreateInstance<T>();
            initializer?.Invoke(instance);
            AssetDatabase.CreateAsset(instance, path);
        }
    }
}
