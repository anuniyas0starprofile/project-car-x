#if UNITY_WEBGL && !UNITY_EDITOR
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Roadster
{
    public sealed class WebRenderBudget : MonoBehaviour
    {
        static readonly float[] RenderScales = { .62f, .72f, .8f };
        const float SampleDuration = 1.75f;
        SwissPrototype game;
        UniversalRenderPipelineAsset pipeline;
        int level = RenderScales.Length - 1;
        int frames, steadyWindows;
        float elapsed;

        public void Configure(SwissPrototype prototype)
        {
            game = prototype;
            pipeline = GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;
            if (!pipeline) enabled = false;
        }

        void Update()
        {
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
            else if (steadyWindows >= 4 && level < RenderScales.Length - 1)
                next++;

            if (next == level) return;

            steadyWindows = 0;
            level = next;
            pipeline.renderScale = RenderScales[level];
        }
    }
}
#endif
