using MedievalLife.Unity.Config;
using UnityEngine;

namespace MedievalLife.Unity.Rendering
{
    public interface IPlanarReflectionHook
    {
        void ApplyPlanarReflectionSettings(bool enabled, int resolution);
    }

    public interface IVolumetricLightingHook
    {
        void ApplyVolumetricSettings(bool enabled, int steps);
    }

    public interface IPostProcessPillarHook
    {
        void ApplyBloomAndColorGrading(bool bloomEnabled, int bloomIterations, bool colorGradingEnabled, bool highPrecisionLut);
    }

    /// <summary>
    /// Applies all 6 mandatory MEDIEVAL LIFE graphics pillars and enforces Android 4 GB RAM budgets
    /// across Low, Medium, High, and Custom presets.
    /// </summary>
    public sealed class MedievalLifeGraphicsApplier : MonoBehaviour
    {
        [SerializeField] private GraphicsQualityConfigSO _config;
        [SerializeField] private MonoBehaviour _planarReflectionHookBehaviour;
        [SerializeField] private MonoBehaviour _volumetricHookBehaviour;
        [SerializeField] private MonoBehaviour _postProcessHookBehaviour;

        private void OnEnable()
        {
            GraphicsQualityConfigSO.OnSettingsApplied += HandleSettingsApplied;
        }

        private void OnDisable()
        {
            GraphicsQualityConfigSO.OnSettingsApplied -= HandleSettingsApplied;
        }

        private void Start()
        {
            if (_config == null || Application.isBatchMode) return;

            // Auto-select Low preset on devices with <= 4.5 GB system RAM (Android 4 GB target)
            if (Application.isMobilePlatform && SystemInfo.systemMemorySize > 0 && SystemInfo.systemMemorySize <= 4608)
            {
                if (_config.ActiveTier == GraphicsPresetTier.High)
                {
                    _config.ActiveTier = GraphicsPresetTier.Low;
                }
            }

            _config.ApplyToUnity();
        }

        public void SetTier(GraphicsPresetTier tier)
        {
            if (_config == null) return;
            _config.ActiveTier = tier;
            _config.ApplyToUnity();
        }

        private void HandleSettingsApplied(GraphicsPresetTier tier, GraphicsPipelineSettings s)
        {
            // 1. Procedural GPU Instancing budget
            Shader.SetGlobalInt("_ML_MaxInstancesPerBatch", s.EnableProceduralGpuInstancing ? s.MaxInstancesPerBatch : 0);
            Shader.SetGlobalFloat("_ML_InstancingDrawDistance", s.InstancingDrawDistance);

            // 2. PBR Materials quality
            QualitySettings.globalTextureMipmapLimit = s.GlobalTextureMipmapLimit;
            Shader.SetGlobalFloat("_ML_EnablePBR", s.EnablePbrMaterials ? 1f : 0f);

            // 3. Planar Reflections
            IPlanarReflectionHook planar = _planarReflectionHookBehaviour as IPlanarReflectionHook;
            if (planar != null)
            {
                planar.ApplyPlanarReflectionSettings(s.EnablePlanarReflections, s.PlanarReflectionResolution);
            }

            // 4 & 6. Emissive + Bloom & Color Grading
            IPostProcessPillarHook post = _postProcessHookBehaviour as IPostProcessPillarHook;
            if (post != null)
            {
                post.ApplyBloomAndColorGrading(s.EnableEmissiveAndBloom, s.BloomIterations, s.EnableColorGrading, s.UseHighPrecisionLut);
            }

            // 5. Volumetric Lighting
            IVolumetricLightingHook vol = _volumetricHookBehaviour as IVolumetricLightingHook;
            if (vol != null)
            {
                vol.ApplyVolumetricSettings(s.EnableVolumetricLighting, s.VolumetricSteps);
            }

            // RenderScale & FPS budget
            Application.targetFrameRate = s.TargetFrameRate;
            Debug.Log("[Medieval Life] Preset grafis diterapkan: " + tier + " (Scale " + s.RenderScale.ToString("0.00") + ", Target FPS " + s.TargetFrameRate + ")");
        }
    }
}
