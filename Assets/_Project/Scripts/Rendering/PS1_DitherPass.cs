using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.RenderGraphModule;
using UnityEngine.Rendering.RenderGraphModule.Util;
using UnityEngine.Rendering.Universal;

namespace MidnightProtocol.Rendering
{
    public sealed class PS1_DitherPass : ScriptableRendererFeature
    {
        [SerializeField] private Material material;
        private DitherRenderPass pass;

        public override void Create() => pass = new DitherRenderPass(material)
        {
            renderPassEvent = RenderPassEvent.AfterRenderingTransparents,
            requiresIntermediateTexture = true
        };

        public override void AddRenderPasses(ScriptableRenderer renderer, ref RenderingData renderingData)
        {
            var camera = renderingData.cameraData.camera;
            if (material != null && camera.TryGetComponent<PS1CameraOutput>(out var output) && output.isActiveAndEnabled)
                renderer.EnqueuePass(pass);
        }

        private sealed class DitherRenderPass : ScriptableRenderPass
        {
            private readonly Material material;

            public DitherRenderPass(Material material) => this.material = material;

            public override void RecordRenderGraph(RenderGraph graph, ContextContainer frameData)
            {
                var resources = frameData.Get<UniversalResourceData>();
                if (resources.isActiveTargetBackBuffer)
                    return;

                var source = resources.activeColorTexture;
                var descriptor = source.GetDescriptor(graph);
                descriptor.name = "PS1 15-bit color";
                descriptor.filterMode = FilterMode.Point;
                var dithered = graph.CreateTexture(descriptor);
                var parameters = new RenderGraphUtils.BlitMaterialParameters(source, dithered, material, 0);
                graph.AddBlitPass(parameters, "PS1 Bayer 4x4");
                graph.AddBlitPass(dithered, source, Vector2.one, Vector2.zero,
                    filterMode: RenderGraphUtils.BlitFilterMode.ClampNearest, passName: "PS1 Present Color");
            }
        }
    }
}
