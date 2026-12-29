using System;
using UnityEngine;

namespace MedievalLife.Unity.Config
{
    public enum GraphicsPresetTier : byte
    {
        Low = 0,
        Medium = 1,
        High = 2,
        Custom = 3
    }

    /// <summary>
    /// Konfigurasi 6 pilar grafis wajib MEDIEVAL LIFE yang dioptimalkan untuk Android RAM 4 GB.
    /// Mendukung Low, Medium, High, dan Custom.
    /// </summary>
    [Serializable]
    public struct GraphicsPipelineSettings
    {
        [Header("1. Procedural GPU Instancing")]
        public bool EnableProceduralGpuInstancing;
        [Range(128, 4096)] public int MaxInstancesPerBatch;
        [Range(30f, 200f)] public float InstancingDrawDistance;

        [Header("2. PBR Materials")]
        public bool EnablePbrMaterials;
        [Range(0, 2)] public int GlobalTextureMipmapLimit; // 0 = Full, 1 = Half, 2 = Quarter

        [Header("3. Planar Reflections")]
        public bool EnablePlanarReflections;
        [Range(256, 1024)] public int PlanarReflectionResolution;

        [Header("4. Emissive Materials + Bloom")]
        public bool EnableEmissiveAndBloom;
        [Range(1, 6)] public int BloomIterations;

        [Header("5. Volumetric Lighting")]
        public bool EnableVolumetricLighting;
        [Range(4, 32)] public int VolumetricSteps;

        [Header("6. Color Grading")]
        public bool EnableColorGrading;
        public bool UseHighPrecisionLut;

        [Header("Optimasi Android 4 GB RAM")]
        [Range(0.6f, 1.0f)] public float RenderScale;
        [Range(30, 60)] public int TargetFrameRate;
    }

    [CreateAssetMenu(fileName = "GraphicsQualityConfig", menuName = "Medieval Life/Konfigurasi/Kualitas Grafis")]
    public sealed class GraphicsQualityConfigSO : ScriptableObject
    {
        public GraphicsPresetTier ActiveTier = GraphicsPresetTier.Medium;

        public GraphicsPipelineSettings Low = new GraphicsPipelineSettings
        {
            EnableProceduralGpuInstancing = true,
            MaxInstancesPerBatch = 512,
            InstancingDrawDistance = 65f,
            EnablePbrMaterials = true,
            GlobalTextureMipmapLimit = 1,
            EnablePlanarReflections = true,
            PlanarReflectionResolution = 256,
            EnableEmissiveAndBloom = true,
            BloomIterations = 2,
            EnableVolumetricLighting = true,
            VolumetricSteps = 6,
            EnableColorGrading = true,
            UseHighPrecisionLut = false,
            RenderScale = 0.75f,
            TargetFrameRate = 30
        };

        public GraphicsPipelineSettings Medium = new GraphicsPipelineSettings
        {
            EnableProceduralGpuInstancing = true,
            MaxInstancesPerBatch = 1024,
            InstancingDrawDistance = 100f,
            EnablePbrMaterials = true,
            GlobalTextureMipmapLimit = 0,
            EnablePlanarReflections = true,
            PlanarReflectionResolution = 512,
            EnableEmissiveAndBloom = true,
            BloomIterations = 3,
            EnableVolumetricLighting = true,
            VolumetricSteps = 12,
            EnableColorGrading = true,
            UseHighPrecisionLut = false,
            RenderScale = 0.85f,
            TargetFrameRate = 30
        };

        public GraphicsPipelineSettings High = new GraphicsPipelineSettings
        {
            EnableProceduralGpuInstancing = true,
            MaxInstancesPerBatch = 2048,
            InstancingDrawDistance = 160f,
            EnablePbrMaterials = true,
            GlobalTextureMipmapLimit = 0,
            EnablePlanarReflections = true,
            PlanarReflectionResolution = 1024,
            EnableEmissiveAndBloom = true,
            BloomIterations = 5,
            EnableVolumetricLighting = true,
            VolumetricSteps = 24,
            EnableColorGrading = true,
            UseHighPrecisionLut = true,
            RenderScale = 1.0f,
            TargetFrameRate = 60
        };

        public GraphicsPipelineSettings Custom = new GraphicsPipelineSettings
        {
            EnableProceduralGpuInstancing = true,
            MaxInstancesPerBatch = 1024,
            InstancingDrawDistance = 100f,
            EnablePbrMaterials = true,
            GlobalTextureMipmapLimit = 0,
            EnablePlanarReflections = true,
            PlanarReflectionResolution = 512,
            EnableEmissiveAndBloom = true,
            BloomIterations = 3,
            EnableVolumetricLighting = true,
            VolumetricSteps = 12,
            EnableColorGrading = true,
            UseHighPrecisionLut = false,
            RenderScale = 0.9f,
            TargetFrameRate = 30
        };

        public GraphicsPipelineSettings GetActiveSettings()
        {
            switch (ActiveTier)
            {
                case GraphicsPresetTier.Low: return Low;
                case GraphicsPresetTier.High: return High;
                case GraphicsPresetTier.Custom: return Custom;
                default: return Medium;
            }
        }

        public void ApplyToUnity()
        {
            GraphicsPipelineSettings s = GetActiveSettings();
            Application.targetFrameRate = s.TargetFrameRate;
            QualitySettings.globalTextureMipmapLimit = s.GlobalTextureMipmapLimit;
            // Pipeline-specific hooks (URP RenderScale, planar reflection RT, volumetric pass, bloom, color grading)
            // subscribe to OnGraphicsSettingsApplied so rendering stays decoupled from Core gameplay.
            OnSettingsApplied?.Invoke(ActiveTier, s);
        }

        public static event Action<GraphicsPresetTier, GraphicsPipelineSettings> OnSettingsApplied;
    }
}
