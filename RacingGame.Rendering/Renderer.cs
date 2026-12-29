using System.Numerics;
using ImGuiNET;
using RacingGame.RHI;

namespace RacingGame.Rendering;

public sealed class Renderer : IDisposable
{
    // Lights are brighter than the monitor can show, so that they can glow.
    private const PixelFormat SceneFormat = PixelFormat.Rgba16Float;

    private readonly GraphicsDevice device;
    private readonly Swapchain swapchain;
    private readonly GroundRenderer groundRenderer;
    private readonly SeaRenderer seaRenderer;
    private readonly BoxRenderer boxRenderer;
    private readonly CarRenderer carRenderer;
    private readonly MeshRenderer<MeshVertex> meshRenderer;
    private readonly MeshRenderer<StreetVertex> streetRenderer;
    private readonly MeshRenderer<BuildingVertex> buildingRenderer;
    private readonly NatureRenderer natureRenderer;
    private readonly SkidMarkRenderer skidMarkRenderer;
    private readonly ParticleRenderer particleRenderer;
    private readonly SkyRenderer skyRenderer;
    private readonly ShadowRenderer shadowRenderer;
    private readonly FogRenderer fogRenderer;
    private readonly LampBuffers lamps;
    private readonly MirrorRenderer mirrorRenderer;
    private readonly PostProcessRenderer postProcessRenderer;
    private readonly ImGuiRenderer imGuiRenderer;

    // Both are null until there is a coast.
    private Coast? coast;
    private CityRenderer? cityRenderer;

    private RenderGraph graph;
    private GraphTexture fog;
    private MirrorTextures mirror;
    private GraphicsQuality quality;

    /// <param name="device">Draws everything. Must outlive the renderer.</param>
    /// <param name="width">The width of the window in pixels.</param>
    /// <param name="height">The height of the window in pixels.</param>
    /// <param name="quality">The quality of the picture.</param>
    /// <param name="postProcessing">The look of the picture.</param>
    /// <param name="atmosphere">The light of the night.</param>
    /// <param name="fonts">The fonts of the ImGui context whose output is drawn.</param>
    public Renderer(
        GraphicsDevice device,
        uint width,
        uint height,
        GraphicsQuality quality,
        PostProcessing postProcessing,
        Atmosphere atmosphere,
        ImFontAtlasPtr fonts)
    {
        this.device = device;
        this.quality = quality;
        PostProcessing = postProcessing;
        Atmosphere = atmosphere;
        swapchain = device.CreateSwapchain(width, height);
        groundRenderer = new GroundRenderer(device, SceneFormat);
        seaRenderer = new SeaRenderer(device, SceneFormat);
        boxRenderer = new BoxRenderer(device, SceneFormat);
        carRenderer = new CarRenderer(device, SceneFormat);
        meshRenderer = new MeshRenderer<MeshVertex>(device, SceneFormat, "Mesh");
        streetRenderer = new MeshRenderer<StreetVertex>(device, SceneFormat, "Street");
        buildingRenderer = new MeshRenderer<BuildingVertex>(device, SceneFormat, "Building", hidesFirst: true);
        natureRenderer = new NatureRenderer(device, SceneFormat);
        skidMarkRenderer = new SkidMarkRenderer(device, SceneFormat);
        particleRenderer = new ParticleRenderer(device, SceneFormat);
        skyRenderer = new SkyRenderer(device, SceneFormat);
        shadowRenderer = new ShadowRenderer(
            device, boxRenderer, carRenderer, meshRenderer, streetRenderer, buildingRenderer, natureRenderer);
        fogRenderer = new FogRenderer(device);
        lamps = new LampBuffers(device);
        mirrorRenderer = new MirrorRenderer(device, SceneFormat);
        postProcessRenderer = new PostProcessRenderer(device, swapchain.Format);
        imGuiRenderer = new ImGuiRenderer(device, swapchain.Format, fonts);
        graph = CreateGraph();
    }

    /// <summary>
    /// Can be changed between frames. That creates new pipelines and textures, so the picture stops for a moment.
    /// </summary>
    public GraphicsQuality Quality
    {
        get => quality;
        set
        {
            if (value == quality)
            {
                return;
            }

            quality = value;
            graph.Dispose();
            graph = CreateGraph();
        }
    }

    private SampleCount SampleCount
    {
        get
        {
            var wanted = quality.GetSampleCount();
            return wanted < device.MaxSampleCount ? wanted : device.MaxSampleCount;
        }
    }

    /// <summary>Can be changed at any time.</summary>
    public PostProcessing PostProcessing { get; set; }

    /// <summary>Can be changed at any time.</summary>
    public Atmosphere Atmosphere { get; set; }

    /// <summary>Replaces the ground plane by the sea and a distant city. Only call this once, while loading.</summary>
    public void ShowCoast(Coast value)
    {
        coast = value;
        cityRenderer = new CityRenderer(device, SceneFormat, value.Lights);
        cityRenderer.CreatePipeline(SampleCount);
    }

    /// <summary>Uploads a mesh. Only call this while loading or editing.</summary>
    /// <param name="vertices">The corners.</param>
    /// <param name="indices">Three corners for each triangle, counterclockwise when seen from the front.</param>
    /// <param name="hasGrid">Draws the grid of the ground on top of the colors.</param>
    /// <param name="coarseIndices">Fewer triangles for the shadows of distant things, or none if there are few.</param>
    /// <returns>The number for <see cref="MeshInstance"/>.</returns>
    public int AddMesh(
        ReadOnlySpan<MeshVertex> vertices,
        ReadOnlySpan<ushort> indices,
        bool hasGrid,
        ReadOnlySpan<ushort> coarseIndices = default) =>
        meshRenderer.Add(vertices, indices, hasGrid, coarseIndices);

    /// <summary>Removes a mesh, whose number may then be used for another one.</summary>
    /// <param name="mesh">The number returned by <see cref="AddMesh"/>.</param>
    public void RemoveMesh(int mesh) => meshRenderer.Remove(mesh);

    /// <summary>Uploads a part of the streets. Only call this while loading or editing.</summary>
    /// <param name="vertices">The corners.</param>
    /// <param name="indices">Three corners for each triangle, counterclockwise when seen from the front.</param>
    /// <returns>The number for <see cref="MeshInstance"/>, only valid for streets.</returns>
    public int AddStreetMesh(ReadOnlySpan<StreetVertex> vertices, ReadOnlySpan<ushort> indices) =>
        streetRenderer.Add(vertices, indices, hasGrid: false);

    /// <summary>Removes a part of the streets, whose number may then be used for another one.</summary>
    /// <param name="mesh">The number returned by <see cref="AddStreetMesh"/>.</param>
    public void RemoveStreetMesh(int mesh) => streetRenderer.Remove(mesh);

    /// <summary>Uploads buildings. Only call this while loading or editing.</summary>
    /// <param name="vertices">The corners.</param>
    /// <param name="indices">Three corners for each triangle, counterclockwise when seen from the front.</param>
    /// <returns>The number for <see cref="MeshInstance"/>, only valid for buildings.</returns>
    public int AddBuildingMesh(ReadOnlySpan<BuildingVertex> vertices, ReadOnlySpan<ushort> indices) =>
        buildingRenderer.Add(vertices, indices, hasGrid: false);

    /// <summary>Removes buildings, whose number may then be used for others.</summary>
    /// <param name="mesh">The number returned by <see cref="AddBuildingMesh"/>.</param>
    public void RemoveBuildingMesh(int mesh) => buildingRenderer.Remove(mesh);

    /// <summary>Uploads the body or the wheel of a car. Only call this while loading.</summary>
    /// <param name="vertices">The corners.</param>
    /// <param name="indices">Three corners for each triangle, counterclockwise when seen from the front.</param>
    /// <param name="glassIndexCount">How many of the last indices belong to windows.</param>
    /// <returns>The number for <see cref="CarInstance"/>.</returns>
    public int AddCarShape(ReadOnlySpan<CarVertex> vertices, ReadOnlySpan<ushort> indices, int glassIndexCount) =>
        carRenderer.AddShape(vertices, indices, glassIndexCount);

    /// <summary>Uploads the shape of a plant or a rock. Only call this while loading.</summary>
    /// <param name="vertices">The corners.</param>
    /// <param name="indices">Three corners for each triangle, counterclockwise when seen from the front.</param>
    /// <returns>The number for <see cref="NatureBatch"/>.</returns>
    public int AddNatureShape(ReadOnlySpan<MeshVertex> vertices, ReadOnlySpan<ushort> indices) =>
        natureRenderer.AddShape(vertices, indices);

    /// <summary>
    /// Uploads all plants and rocks in place of the previous ones. Only call this while loading or editing.
    /// </summary>
    public void ShowNature(ReadOnlySpan<NatureInstance> instances) => natureRenderer.SetInstances(instances);

    /// <summary>
    /// Uploads all lamps that never move in place of the previous ones. Any number of them may exist, only those close
    /// to each other cost time. Only call this while loading or editing.
    /// </summary>
    /// <param name="values">The lamps relative to an origin that <see cref="SceneContent.LampOrigin"/> follows.</param>
    public void SetLamps(ReadOnlySpan<SpotLight> values) => lamps.Set(values);

    /// <param name="width">The current width of the window in pixels.</param>
    /// <param name="height">The current height of the window in pixels.</param>
    /// <param name="scene">What to draw.</param>
    /// <param name="userInterface">The output of ImGui, or default to draw none.</param>
    /// <returns>False if nothing could be drawn, because the window is minimized or changed its size.</returns>
    public bool Render(
        uint width,
        uint height,
        in SceneContent scene,
        ImDrawDataPtr userInterface)
    {
        if (width != swapchain.Width || height != swapchain.Height)
        {
            swapchain.Resize(width, height);
        }

        if (!device.TryBeginFrame(swapchain, out var frame))
        {
            swapchain.Resize(width, height);
            return false;
        }

        graph.Resize(swapchain.Width, swapchain.Height);

        var content = new FrameContent
        {
            View = CreateView(scene, out var mirrorView),
            MirrorView = mirrorView,
            Boxes = boxRenderer.Upload(scene.Boxes),
            RailBeams = boxRenderer.Upload(scene.RailBeams),
            Cars = carRenderer.Upload(scene.Cars),
            Scene = scene,
            PostProcessing = PostProcessing,
            UserInterface = userInterface
        };

        graph.Execute(frame.Commands, frame.BackBuffer, content);
        device.EndFrame();

        return true;
    }

    /// <returns>The GPU time of a pass a few frames ago in milliseconds.</returns>
    public float GetGpuTime(RenderPass pass) => device.GetPassTime((int)pass);

    public void Dispose()
    {
        graph.Dispose();
        imGuiRenderer.Dispose();
        postProcessRenderer.Dispose();
        fogRenderer.Dispose();
        lamps.Dispose();
        mirrorRenderer.Dispose();
        shadowRenderer.Dispose();
        skyRenderer.Dispose();
        particleRenderer.Dispose();
        skidMarkRenderer.Dispose();
        natureRenderer.Dispose();
        buildingRenderer.Dispose();
        streetRenderer.Dispose();
        meshRenderer.Dispose();
        carRenderer.Dispose();
        boxRenderer.Dispose();
        cityRenderer?.Dispose();
        seaRenderer.Dispose();
        groundRenderer.Dispose();
        swapchain.Dispose();
    }

    /// <summary>Creates everything that depends on the quality.</summary>
    private RenderGraph CreateGraph()
    {
        var sampleCount = SampleCount;

        groundRenderer.CreatePipeline(sampleCount);
        seaRenderer.CreatePipeline(sampleCount);
        cityRenderer?.CreatePipeline(sampleCount);
        boxRenderer.CreatePipeline(sampleCount);
        carRenderer.CreatePipeline(sampleCount);
        meshRenderer.CreatePipeline(sampleCount);
        streetRenderer.CreatePipeline(sampleCount);
        buildingRenderer.CreatePipeline(sampleCount);
        natureRenderer.CreatePipeline(sampleCount);
        skidMarkRenderer.CreatePipeline(sampleCount);
        particleRenderer.CreatePipeline(sampleCount);
        skyRenderer.CreatePipeline(sampleCount);

        var result = new RenderGraph(device);
        var shadowMaps = shadowRenderer.AddPasses(result, quality);
        fog = fogRenderer.AddPasses(result, shadowMaps, quality);
        mirror = mirrorRenderer.AddPasses(result, quality.GetMirrorLevel(), shadowMaps, DrawMirror);
        var scene = result.AddTexture("Scene", SceneFormat);
        var depth = result.AddTexture("Depth", PixelFormat.Depth32Float, sampleCount: sampleCount);
        var hasSamples = sampleCount != SampleCount.One;
        var target = hasSamples ? result.AddTexture("Scene samples", SceneFormat, sampleCount: sampleCount) : scene;

        result.AddPass(new GraphPass(RenderPass.Scene, target, DrawScene)
        {
            // The sky covers everything that nothing else does.
            ClearColor = Vector4.Zero,
            DepthTarget = depth,
            ResolveTarget = hasSamples ? scene : null,
            Reads = [.. shadowMaps, fog, mirror.Sharp, mirror.Blurred]
        });
        postProcessRenderer.AddPasses(result, scene, quality);
        result.AddPass(new GraphPass(RenderPass.UserInterface, RenderGraph.BackBuffer, DrawUserInterface));
        result.Compile();

        return result;
    }

    private GpuView CreateView(in SceneContent scene, out GpuView? mirrorView)
    {
        var camera = scene.Camera;
        var aspectRatio = (float)swapchain.Width / swapchain.Height;
        var viewRotation = Matrix4x4.CreateFromQuaternion(Quaternion.Conjugate(camera.Orientation));
        var halfHeight = MathF.Tan(camera.VerticalFieldOfView / 2f);
        var viewProjection = viewRotation * Projection.CreatePerspective(camera.VerticalFieldOfView, aspectRatio);

        var shadowMaps = shadowRenderer.PrepareFrame(graph, scene, aspectRatio, Atmosphere.MoonDirection);

        var right = Vector3.Transform(Vector3.UnitX, camera.Orientation) * (halfHeight * aspectRatio);
        var up = Vector3.Transform(Vector3.UnitY, camera.Orientation) * halfHeight;
        var forward = Vector3.Transform(-Vector3.UnitZ, camera.Orientation);
        var ground = scene.WetGround ?? default;
        var hasMirror = scene.WetGround != null && Mirror.IsVisible(ground);
        var mirrorProjection = hasMirror
            ? Mirror.CreateProjection(viewProjection, (right + up + forward).Length(), ground)
            : default;
        var lightData = UploadLights(
            scene.Lights,
            new Frustum(viewProjection),
            hasMirror ? new Frustum(mirrorProjection) : null,
            out var lightCount);

        var constants = new ViewConstants(
            viewProjection,
            right,
            up,
            forward,
            new Vector2(1f / swapchain.Width, 1f / swapchain.Height),
            camera.GroundPosition,
            Atmosphere.MoonDirection,
            Atmosphere.MoonColor,
            Atmosphere.SkyColor,
            lightData.Buffer.Index,
            lightData.FirstElement,
            (uint)lightCount,
            shadowMaps.Buffer.Index,
            shadowMaps.FirstElement,
            shadowRenderer.Sampler,
            Atmosphere.Fog,
            FogRenderer.Range,
            FogRenderer.GetPatternPosition(camera, scene.Time),
            graph.GetTexture(fog).Index,
            fogRenderer.Sampler,
            coast == null
                ? -Vector3.UnitZ
                : new Vector3((float)(coast.CityX - camera.X), (float)-camera.Y, (float)(coast.CityZ - camera.Z)),
            coast == null ? 0f : Atmosphere.CityBrightness,
            lamps.CreateConstants(scene.LampOrigin, scene.BrokenLamps),
            mirrorProjection,
            graph.GetTexture(mirror.Sharp).Index,
            graph.GetTexture(mirror.Blurred).Index,
            hasMirror ? 1u : 0u,
            IsMirror: 0);

        mirrorView = hasMirror
            ? UploadView(constants with
            {
                ViewProjection = mirrorProjection,
                Right = -Vector3.TransformNormal(right, Matrix4x4.CreateReflection(ground)),
                Up = Vector3.TransformNormal(up, Matrix4x4.CreateReflection(ground)),
                Forward = Vector3.TransformNormal(forward, Matrix4x4.CreateReflection(ground)),
                IsMirror = 1
            })
            : null;

        return UploadView(constants);
    }

    /// <summary>Uploads the lights that reach something visible. Each one costs time in every pixel.</summary>
    /// <param name="lights">All lights.</param>
    /// <param name="frustum">What the camera sees.</param>
    /// <param name="mirrorFrustum">What it sees in wet streets, or null without them.</param>
    /// <param name="count">Receives the number of uploaded lights.</param>
    private FrameData<SpotLight> UploadLights(
        ReadOnlySpan<SpotLight> lights, in Frustum frustum, in Frustum? mirrorFrustum, out int count)
    {
        count = 0;

        if (lights.IsEmpty)
        {
            return default;
        }

        var result = device.AllocateFrameData<SpotLight>(lights.Length);

        for (var i = 0; i < lights.Length; i++)
        {
            ref readonly var light = ref lights[i];

            // The first one always stays the first, because the shadow map belongs to it.
            if (i == 0 || frustum.CanSee(light.Position, light.Range) ||
                mirrorFrustum?.CanSee(light.Position, light.Range) == true)
            {
                result.Elements[count++] = light;
            }
        }

        return result;
    }

    private GpuView UploadView(in ViewConstants constants)
    {
        var data = device.AllocateFrameData<ViewConstants>(1);
        data.Elements[0] = constants;

        return new GpuView(
            data.Buffer.Index, data.FirstElement, new Frustum(constants.ViewProjection), constants.IsMirror != 0);
    }

    /// <summary>Draws what stands out from the ground. Terrain and nature are hidden behind the buildings.</summary>
    private void DrawMirror(CommandList commands, in FrameContent content)
    {
        if (content.MirrorView is not { } view)
        {
            return;
        }

        carRenderer.Draw(commands, view, content);
        boxRenderer.Draw(commands, view, content);
        buildingRenderer.Draw(commands, view, content.Scene.Buildings);
        skyRenderer.Draw(commands, view);
        cityRenderer?.Draw(commands, view);
        carRenderer.DrawGlass(commands, view, content);
    }

    private void DrawScene(CommandList commands, in FrameContent content)
    {
        // Ground and sky come after the others, because they hide parts of them. Marks, windows of cars and particles
        // blend with what is behind.
        carRenderer.Draw(commands, content.View, content);
        boxRenderer.Draw(commands, content.View, content);
        natureRenderer.Draw(commands, content.View, content.Scene.Nature);
        buildingRenderer.Draw(commands, content.View, content.Scene.Buildings);
        streetRenderer.Draw(commands, content.View, content.Scene.Streets);
        meshRenderer.Draw(commands, content.View, content.Scene.Meshes);

        if (coast == null)
        {
            groundRenderer.Draw(commands, content.View);
        }
        else
        {
            seaRenderer.Draw(commands, content.View);
        }

        skyRenderer.Draw(commands, content.View);
        cityRenderer?.Draw(commands, content.View);
        skidMarkRenderer.Draw(commands, content.View, content.Scene.SkidMarks);
        carRenderer.DrawGlass(commands, content.View, content);
        particleRenderer.Draw(commands, content.View, content.Scene.Particles);
        particleRenderer.Draw(commands, content.View, content.Scene.Flames);
    }

    private void DrawUserInterface(CommandList commands, in FrameContent content)
    {
        if (ImGuiRenderer.HasContent(content.UserInterface))
        {
            imGuiRenderer.Draw(commands, content.UserInterface);
        }
    }
}
