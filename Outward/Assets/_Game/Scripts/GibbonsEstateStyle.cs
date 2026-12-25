using RetroPSX;
using UnityEngine;

namespace Outward
{
    public sealed class GibbonsEstateStyle : MonoBehaviour
    {
        public enum StyleMode
        {
            UseProfileAsset,
            VhsHorror,
            PsxVhsHybrid,
            Off
        }

        [SerializeField] private RetroPSXPipelineProfile pipelineProfile;
        [SerializeField] private StyleMode mode = StyleMode.UseProfileAsset;

        private void OnEnable()
        {
            if (pipelineProfile != null)
                RetroPSXRuntime.Use(pipelineProfile);

            Apply(mode);
        }

        private void OnDisable()
        {
            RetroPSXRuntime.Reset();
        }

        public void Apply(StyleMode targetMode)
        {
            mode = targetMode;

            if (targetMode == StyleMode.UseProfileAsset)
            {
                RetroPSXRuntime.Reset();
                return;
            }

            RetroPSXPipelineProfile profile = RetroPSXRuntime.Profile;
            if (profile == null || !profile.IsComplete)
                return;

            if (targetMode == StyleMode.Off)
            {
                profile.Enabled = false;
                RetroPSXRuntime.CRT = false;
                RetroPSXRuntime.Dither = false;
                RetroPSXRuntime.Quantize = false;
                return;
            }

            bool psxHybrid = targetMode == StyleMode.PsxVhsHybrid;

            profile.Enabled = true;
            RetroPSXRuntime.CRT = true;
            RetroPSXRuntime.Scanlines = true;
            RetroPSXRuntime.PhosphorMask = false;
            RetroPSXRuntime.Curvature = false;
            RetroPSXRuntime.Vignette = true;
            RetroPSXRuntime.Dither = true;
            RetroPSXRuntime.Quantize = true;

            profile.Raster.Mode = RetroRasterMode.InternalHeight;
            profile.Raster.InternalHeight = psxHybrid ? 240 : 360;

            if (psxHybrid)
            {
                profile.Geometry.PrecisionMode = RetroGeometryPrecisionMode.Artistic;
                profile.Geometry.SnapStrength = 0.55f;
                profile.Geometry.AffineMode = RetroAffineMode.ArtisticBlend;
                profile.Geometry.AffineStrength = 0.45f;
            }
            else
            {
                profile.Geometry.PrecisionMode = RetroGeometryPrecisionMode.Off;
                profile.Geometry.SnapStrength = 0f;
                profile.Geometry.AffineMode = RetroAffineMode.Off;
                profile.Geometry.AffineStrength = 0f;
            }

            profile.Color.Mode = psxHybrid ? RetroColorMode.RGB555 : RetroColorMode.RGB666;
            profile.Color.QuantizeFinalImage = true;
            profile.Color.MaterialDither = psxHybrid ? RetroDitherMode.PSX : RetroDitherMode.Off;
            profile.Color.MaterialDitherStrength = psxHybrid ? 0.85f : 0f;
            profile.Color.FinalImageDither = psxHybrid ? RetroDitherMode.Bayer4x4 : RetroDitherMode.BlueNoise;
            profile.Color.FinalImageDitherStrength = psxHybrid ? 0.65f : 0.45f;

            profile.Fog.Mode = RetroFogMode.DistanceColor;
            profile.Fog.ApplyToWholeFrame = true;
            profile.Fog.Color = new Color(0.055f, 0.06f, 0.065f, 1f);
            profile.Fog.NearDistance = 4f;
            profile.Fog.FarDistance = 28f;
            profile.Fog.Density = 0.095f;

            profile.Volumetrics.Enabled = true;
            profile.Volumetrics.Quality = RetroVolumetricQuality.Medium;
            profile.Volumetrics.Density = 0.055f;
            profile.Volumetrics.Anisotropy = 0.28f;

            profile.Display.Enabled = true;
            profile.Display.Scanlines = psxHybrid ? 0.22f : 0.10f;
            profile.Display.MaskMode = RetroCRTMaskMode.Off;
            profile.Display.MaskStrength = 0f;
            profile.Display.Curvature = 0f;
            profile.Display.Overscan = 0f;
            profile.Display.Vignette = 0.28f;
            profile.Display.HorizontalBleed = 0.55f;
            profile.Display.ChromaBleed = 0.45f;
            profile.Display.ChromaticMisalignment = 0.35f;
            profile.Display.SignalNoise = psxHybrid ? 0.10f : 0.08f;
            profile.Display.Interlacing = true;
            profile.Display.PixelBloom = 0.18f;
        }
    }
}
