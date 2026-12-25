using System;
using RetroPSX;
using RetroPSX.Rendering;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Outward.Editor
{
    public static class GibbonsEstatePreset
    {
        private const string ProfilePath = "Assets/RetroPSXPipelineProfile.asset";
        private const string FeatureName = "RetroPSX";

        [MenuItem("Tools/Outward/RetroPSX/Apply Gibbons Estate (VHS Horror)", priority = 10)]
        public static void ApplyVhsHorror()
        {
            ApplyPreset(psxHybrid: false);
        }

        [MenuItem("Tools/Outward/RetroPSX/Apply Gibbons Estate (PSX + VHS Hybrid)", priority = 11)]
        public static void ApplyPsxVhsHybrid()
        {
            ApplyPreset(psxHybrid: true);
        }

        [MenuItem("Tools/Outward/RetroPSX/Attach RetroPSX Renderer Feature", priority = 30)]
        public static void AttachRendererFeatureOnly()
        {
            RetroPSXPipelineProfile profile = LoadProfile();
            if (profile == null)
            {
                Debug.LogError($"[GibbonsEstatePreset] Profile not found at '{ProfilePath}'.");
                return;
            }

            if (EnsureRendererFeature(profile))
            {
                AssetDatabase.SaveAssets();
                SceneView.RepaintAll();
            }
        }

        private static void ApplyPreset(bool psxHybrid)
        {
            RetroPSXPipelineProfile profile = LoadProfile();
            if (profile == null || !profile.IsComplete)
            {
                Debug.LogError($"[GibbonsEstatePreset] Complete RetroPSXPipelineProfile not found at '{ProfilePath}'.");
                return;
            }

            Undo.RecordObjects(new UnityEngine.Object[]
            {
                profile,
                profile.Raster,
                profile.Geometry,
                profile.Color,
                profile.Lighting,
                profile.Fog,
                profile.Volumetrics,
                profile.Display,
                profile.Debug
            }, psxHybrid ? "Apply Gibbons Estate (PSX + VHS Hybrid)" : "Apply Gibbons Estate (VHS Horror)");

            profile.Enabled = true;
            profile.SceneViewPreview = RetroSceneViewMode.WorldEffects;

            // Raster: VHS/camcorder resolution (360p) or chunkier PSX+VHS hybrid (240p)
            RetroRasterProfile raster = profile.Raster;
            raster.Mode = RetroRasterMode.InternalHeight;
            raster.InternalHeight = psxHybrid ? 240 : 360;
            raster.Presentation = RetroPresentationMode.Stretch;
            raster.LetterboxColor = Color.black;

            // Geometry: clean for found-footage VHS, mild wobble/warp for PSX+VHS hybrid
            RetroGeometryProfile geometry = profile.Geometry;
            if (psxHybrid)
            {
                geometry.PrecisionMode = RetroGeometryPrecisionMode.Artistic;
                geometry.SnapStrength = 0.55f;
                geometry.PrecisionScale = 1f;
                geometry.DistanceInfluence = 0.25f;
                geometry.NearCameraFade = 0.35f;
                geometry.AffineMode = RetroAffineMode.ArtisticBlend;
                geometry.AffineStrength = 0.45f;
            }
            else
            {
                geometry.PrecisionMode = RetroGeometryPrecisionMode.Off;
                geometry.SnapStrength = 0f;
                geometry.PrecisionScale = 1f;
                geometry.DistanceInfluence = 0f;
                geometry.NearCameraFade = 0.2f;
                geometry.AffineMode = RetroAffineMode.Off;
                geometry.AffineStrength = 0f;
            }

            // Color: compressed dark analog range with blue-noise (VHS) or PSX dither (hybrid)
            RetroColorProfile color = profile.Color;
            color.Mode = psxHybrid ? RetroColorMode.RGB555 : RetroColorMode.RGB666;
            color.CustomBits = new Vector3Int(5, 5, 5);
            color.MaterialDither = psxHybrid ? RetroDitherMode.PSX : RetroDitherMode.Off;
            color.MaterialDitherStrength = psxHybrid ? 0.85f : 0f;
            color.QuantizeFinalImage = true;
            color.FinalImageDither = psxHybrid ? RetroDitherMode.Bayer4x4 : RetroDitherMode.BlueNoise;
            color.FinalImageDitherStrength = psxHybrid ? 0.65f : 0.45f;
            color.PosterizeMode = RetroPosterizeMode.Off;
            color.PaletteEnabled = false;

            // Lighting: moody dim ambient for unlit corners
            RetroLightingProfile lighting = profile.Lighting;
            lighting.DefaultMode = RetroLightingMode.VertexLit;
            lighting.AmbientColor = new Color(0.09f, 0.095f, 0.105f, 1f);
            lighting.Intensity = 1f;
            lighting.AdditionalLightLimit = 4;
            lighting.VertexLightExaggeration = 1f;

            // Fog: murky whole-frame 3D distance fog swallowing corridors/yard
            RetroFogProfile fog = profile.Fog;
            fog.Mode = RetroFogMode.DistanceColor;
            fog.Color = new Color(0.055f, 0.06f, 0.065f, 1f);
            fog.Strength = 1f;
            fog.ApplyToWholeFrame = true;
            fog.NearDistance = 4f;
            fog.FarDistance = 28f;
            fog.Steps = 0;
            fog.Density = 0.095f;
            fog.BaseHeight = 0f;
            fog.HeightFalloff = 0.12f;
            fog.SkyCoverage = 1f;
            fog.LightResponse = 0.65f;
            fog.WindDirection = new Vector3(1f, 0f, 0.35f);
            fog.WindSpeed = 0.45f;
            fog.Turbulence = 0.65f;
            fog.NoiseScale = 0.09f;
            fog.NoiseStrength = 0.55f;
            fog.DensityBands = 0;
            fog.CellSize = 1f;

            // Volumetrics: soft flashlight beams & hazy indoor air with light shadows
            RetroVolumetricProfile volumetrics = profile.Volumetrics;
            volumetrics.Enabled = true;
            volumetrics.Quality = RetroVolumetricQuality.Medium;
            volumetrics.ResolutionDivisor = 2;
            volumetrics.RaySteps = 28;
            volumetrics.Pixelated = false;
            volumetrics.RayDither = 0.35f;
            volumetrics.MaxDistance = 32f;
            volumetrics.Density = 0.055f;
            volumetrics.BaseHeight = 0f;
            volumetrics.HeightFalloff = 0.25f;
            volumetrics.Extinction = 1f;
            volumetrics.Scattering = 1f;
            volumetrics.Anisotropy = 0.28f;
            volumetrics.Ambient = new Color(0.03f, 0.035f, 0.042f, 1f);
            volumetrics.AmbientInShadow = 0.35f;
            volumetrics.NearFade = 0.2f;
            volumetrics.DirectionalContribution = 0.5f;
            volumetrics.SunShafts = 0f;
            volumetrics.MaximumLocalLights = 8;

            // Display: VHS / found-footage analog degradation (bleed, noise, interlacing, bloom, vignette)
            RetroDisplayProfile display = profile.Display;
            display.Enabled = true;
            display.Scanlines = psxHybrid ? 0.22f : 0.10f;
            display.MaskMode = RetroCRTMaskMode.Off;
            display.MaskStrength = 0f;
            display.Curvature = 0f;
            display.Overscan = 0f;
            display.Vignette = 0.28f;
            display.HorizontalBleed = 0.55f;
            display.ChromaBleed = 0.45f;
            display.ChromaticMisalignment = 0.35f;
            display.SignalNoise = psxHybrid ? 0.10f : 0.08f;
            display.Brightness = 1f;
            display.Interlacing = true;
            display.PixelBloom = 0.18f;

            // Debug: off
            profile.Debug.Mode = RetroDebugMode.None;

            // Texture import policy (read-only properties, set via SerializedObject)
            if (profile.Texture != null)
            {
                var texSerialized = new SerializedObject(profile.Texture);
                texSerialized.FindProperty("filterMode").enumValueIndex = (int)(psxHybrid ? FilterMode.Point : FilterMode.Bilinear);
                texSerialized.FindProperty("mipmaps").boolValue = !psxHybrid;
                texSerialized.FindProperty("maxSize").intValue = psxHybrid ? 256 : 512;
                texSerialized.ApplyModifiedProperties();
                EditorUtility.SetDirty(profile.Texture);
            }

            EditorUtility.SetDirty(profile);
            EditorUtility.SetDirty(profile.Raster);
            EditorUtility.SetDirty(profile.Geometry);
            EditorUtility.SetDirty(profile.Color);
            EditorUtility.SetDirty(profile.Lighting);
            EditorUtility.SetDirty(profile.Fog);
            EditorUtility.SetDirty(profile.Volumetrics);
            EditorUtility.SetDirty(profile.Display);
            EditorUtility.SetDirty(profile.Debug);

            // Prevent double fog with Unity built-in fog
            if (RenderSettings.fog)
            {
                RenderSettings.fog = false;
                EditorSceneManager.MarkAllScenesDirty();
            }

            EnsureRendererFeature(profile);
            AssetDatabase.SaveAssets();
            SceneView.RepaintAll();

            Debug.Log(psxHybrid
                ? "[GibbonsEstatePreset] Applied 'PSX + VHS Hybrid' preset to RetroPSXPipelineProfile and verified renderer feature."
                : "[GibbonsEstatePreset] Applied 'VHS Horror' preset to RetroPSXPipelineProfile and verified renderer feature.");
        }

        private static RetroPSXPipelineProfile LoadProfile()
        {
            return AssetDatabase.LoadAssetAtPath<RetroPSXPipelineProfile>(ProfilePath);
        }

        private static bool EnsureRendererFeature(RetroPSXPipelineProfile profile)
        {
            var pipeline = (QualitySettings.renderPipeline != null
                ? QualitySettings.renderPipeline
                : GraphicsSettings.defaultRenderPipeline) as UniversalRenderPipelineAsset;

            if (pipeline == null)
            {
                Debug.LogError("[GibbonsEstatePreset] Active render pipeline is not a UniversalRenderPipelineAsset.");
                return false;
            }

            ReadOnlySpan<ScriptableRendererData> renderers = pipeline.rendererDataList;
            int defaultIndex = new SerializedObject(pipeline).FindProperty("m_DefaultRendererIndex").intValue;
            ScriptableRendererData renderer = defaultIndex >= 0 && defaultIndex < renderers.Length ? renderers[defaultIndex] : null;
            if (renderer == null)
            {
                Debug.LogError("[GibbonsEstatePreset] Could not locate the default ScriptableRendererData on the active URP asset.");
                return false;
            }

            RetroPSXRendererFeature existing = null;
            foreach (ScriptableRendererFeature candidate in renderer.rendererFeatures)
            {
                if (candidate is RetroPSXRendererFeature retro)
                {
                    existing = retro;
                    break;
                }
            }

            if (existing == null)
            {
                existing = ScriptableObject.CreateInstance<RetroPSXRendererFeature>();
                existing.name = FeatureName;
                AssetDatabase.AddObjectToAsset(existing, renderer);
                AssetDatabase.TryGetGUIDAndLocalFileIdentifier(existing, out _, out long localId);

                var rendererSerialized = new SerializedObject(renderer);
                SerializedProperty features = rendererSerialized.FindProperty("m_RendererFeatures");
                SerializedProperty map = rendererSerialized.FindProperty("m_RendererFeatureMap");
                int index = features.arraySize;
                features.InsertArrayElementAtIndex(index);
                features.GetArrayElementAtIndex(index).objectReferenceValue = existing;
                map.InsertArrayElementAtIndex(index);
                map.GetArrayElementAtIndex(index).longValue = localId;
                rendererSerialized.ApplyModifiedProperties();
                EditorUtility.SetDirty(renderer);
            }

            var featureSerialized = new SerializedObject(existing);
            featureSerialized.FindProperty("profile").objectReferenceValue = profile;
            featureSerialized.FindProperty("renderGameCameras").boolValue = true;
            featureSerialized.ApplyModifiedProperties();
            existing.SetActive(true);
            existing.Create();

            EditorUtility.SetDirty(existing);
            EditorUtility.SetDirty(renderer);
            AssetDatabase.SaveAssetIfDirty(renderer);
            return true;
        }
    }
}
