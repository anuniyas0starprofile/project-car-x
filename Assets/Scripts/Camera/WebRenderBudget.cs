#if UNITY_WEBGL && !UNITY_EDITOR
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Roadster
{
    public sealed class WebRenderBudget : MonoBehaviour
    {
        static readonly float[] DesktopScales = { .62f, .72f, .8f };
        static readonly float[] TouchScales = { .72f, .82f, .92f, 1f };
        const float SampleDuration = 1.75f;
        SwissPrototype game;
        UniversalRenderPipelineAsset pipeline;
        float[] scales;
        int level;
        int frames, steadyWindows;
        float elapsed;
        SwissPrototype.VisualQuality graphics;

        public void Configure(SwissPrototype prototype)
        {
            game = prototype;
            pipeline = GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;
            if (!pipeline) enabled = false;
        }

        void Update()
        {
            float[] targetScales = game.Touch.Active ? TouchScales : DesktopScales;
            if (scales != targetScales || graphics != game.Graphics)
            {
                scales = targetScales;
                graphics = game.Graphics;
                level = graphics == SwissPrototype.VisualQuality.Smooth ? 0 : scales.Length - 1;
                pipeline.renderScale = graphics == SwissPrototype.VisualQuality.Sharp ? 1 : scales[level];
                elapsed = 0;
                frames = steadyWindows = 0;
            }
            if (graphics != SwissPrototype.VisualQuality.Auto) return;
            if (game.State != SwissPrototype.SessionState.Driving || !Application.isFocused)
            {
                elapsed = 0;
                frames = steadyWindows = 0;
                return;
            }
            elapsed += Time.unscaledDeltaTime;
            frames++;
            if (elapsed < SampleDuration) return;

            float fps = frames / elapsed;
            elapsed = 0;
            frames = 0;
            steadyWindows = fps >= 57 ? steadyWindows + 1 : 0;
            int next = level;
            if (fps < 43 && level > 0)
                next--;
            else if (steadyWindows >= 4 && level < scales.Length - 1)
                next++;

            if (next == level) return;

            steadyWindows = 0;
            level = next;
            pipeline.renderScale = scales[level];
        }
    }
}
#endif
