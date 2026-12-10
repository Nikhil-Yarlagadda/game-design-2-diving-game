using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.RenderGraphModule;
using UnityEngine.Rendering.RenderGraphModule.Util;
using UnityEngine.Rendering.Universal;

/// <summary>Applies the CRT material only to terminal cameras, before screen-space overlays.</summary>
public sealed class TerminalCrtRendererFeature : ScriptableRendererFeature
{
    private CrtPass pass;

    /// <inheritdoc/>
    public override void Create()
    {
        pass = new CrtPass
        {
            renderPassEvent = RenderPassEvent.AfterRenderingPostProcessing
        };
        // Renderer2D uses the color input request to allocate a sampleable camera attachment.
        pass.ConfigureInput(ScriptableRenderPassInput.Color);
    }

    /// <inheritdoc/>
    public override void AddRenderPasses(ScriptableRenderer renderer, ref RenderingData renderingData)
    {
        CameraData cameraData = renderingData.cameraData;
        if (cameraData.cameraType == CameraType.Game && cameraData.resolveFinalTarget &&
            cameraData.camera.TryGetComponent(out TerminalCrtCamera crt) &&
            crt.isActiveAndEnabled && crt.Material != null)
        {
            renderer.EnqueuePass(pass);
        }
    }

    private sealed class CrtPass : ScriptableRenderPass
    {
        /// <inheritdoc/>
        public override void RecordRenderGraph(RenderGraph renderGraph, ContextContainer frameData)
        {
            var resources = frameData.Get<UniversalResourceData>();
            var camera = frameData.Get<UniversalCameraData>().camera;
            var source = resources.activeColorTexture;
            var descriptor = renderGraph.GetTextureDesc(source);
            descriptor.name = "_TerminalCrtColor";
            descriptor.clearBuffer = false;
            var destination = renderGraph.CreateTexture(descriptor);
            var parameters = new RenderGraphUtils.BlitMaterialParameters(
                source, destination, camera.GetComponent<TerminalCrtCamera>().Material, 0);

            renderGraph.AddBlitPass(parameters, "Terminal CRT");
            resources.cameraColor = destination;
        }
    }
}
