using System;
using System.Collections.Generic;
using Cosmoteer.Backgrounds;
using Cosmoteer.GalaxyMap;
using Cosmoteer.Ships;
using Cosmoteer.Ships.Rendering;
using Cosmoteer.Simulation.Doodads;
using Halfling;
using Halfling.Collections;
using Halfling.Developer.Editing;
using Halfling.Geometry;
using Halfling.Graphics;
using Halfling.Pooling;
using Halfling.Random;
using Halfling.Scene2D;

namespace Cosmoteer.Simulation;

/// <summary>
/// Manages all of the high-level simulation rendering.
/// </summary>
internal class SimRenderManager : SimComponent
{
	private static readonly Texture s_blackTex = App.Graphics.Textures.Create(new IntVector2(1, 1), 1);

	private readonly List<ILightSource> _lightSources = new List<ILightSource>();

	private RenderTarget? _mainRenderTarget;

	private RenderTarget? _sightMask;

	private RenderTarget? _miniviewSightMask;

	private RenderTarget? _stencilTarget;

	private RenderTarget? _miniviewStencilTarget;

	private RenderTarget? _normalsTarget;

	private RenderTarget? _miniviewNormalsTarget;

	private RenderTarget? _diffuseTarget;

	private RenderTarget? _miniviewDiffuseTarget;

	private RenderTarget? _lightBuffer;

	private RenderTarget? _miniviewLightBuffer;

	private RenderTarget? _roofDecalsTarget;

	private RenderTarget? _miniviewRoofDecalsTarget;

	private RenderTarget? _capturedBackground;

	private RenderTarget? _miniviewCapturedBackground;

	private RenderTarget? _regularResTarget;

	private RenderTarget? _miniviewRegularResTarget;

	private RenderTarget? _resScaleTarget;

	private RenderTarget? _miniviewResScaleTarget;

	private RenderTarget? _restoreRenderTarget;

	private readonly CircleRenderer _innerSightCircleRenderer;

	private readonly CircleRenderer _outerSightCircleRenderer;

	private readonly Vector3 _defaultLightNormal;

	private float _resMultiplier;

	private readonly HashSet<ShipRenderer> _shipsInViewThisFrame = new HashSet<ShipRenderer>();

	private readonly HashSet<ShipRenderer> _shipsInViewLastFrame = new HashSet<ShipRenderer>();

	/// <summary>
	/// Gets the rules for this SimRenderManager.
	/// </summary>
	public SimRules Rules => Sim.Rules;

	/// <summary>
	/// Gets the component that renders the space background.
	/// </summary>
	[Editable]
	public BackgroundRenderer Background { get; private set; }

	/// <summary>
	/// Gets the component that renders the visibility shroud.
	/// </summary>
	[Editable]
	public ShroudRenderer Shroud { get; }

	/// <summary>
	/// Gets the component that renders the grid.
	/// </summary>
	[Editable]
	public GridRenderer Grid { get; }

	/// <summary>
	/// Gets the component that renders the lowest ship stage.
	/// </summary>
	public ShipStageRenderer ShipLowestStage { get; }

	/// <summary>
	/// Gets the component that renders the lower ship stage.
	/// </summary>
	public ShipStageRenderer ShipLowerStage { get; }

	/// <summary>
	/// Gets the component that renders the middle ship stage.
	/// </summary>
	public ShipStageRenderer ShipMiddleStage { get; }

	/// <summary>
	/// Gets the component that renders the crew ship stage.
	/// </summary>
	public ShipStageRenderer ShipCrewStage { get; }

	/// <summary>
	/// Gets the component that renders the upper ship stage.
	/// </summary>
	public ShipStageRenderer ShipUpperStage { get; }

	/// <summary>
	/// Gets the component that renders the highest ship stage.
	/// </summary>
	public ShipStageRenderer ShipHighestStage { get; }

	/// <summary>
	/// Gets the component that renders the status indicators ship stage.
	/// </summary>
	public ShipStageRenderer ShipIndicatorsStage { get; }

	/// <summary>
	/// Gets the object that allows rendering of "underlays" (overlays below the ship) to be rendered at the proper time.
	/// </summary>
	public RenderHook UnderlayHook { get; }

	/// <summary>
	/// Gets the object that allows rendering of overlays to be rendered at the proper time.
	/// </summary>
	public RenderHook OverlayHook { get; }

	/// <summary>
	/// Gets the RenderTarget to which sight circles are rendered.
	/// </summary>
	[Editable]
	public RenderTarget? SightMask
	{
		get
		{
			if (!IsRenderingMiniview)
			{
				return _sightMask;
			}
			return _miniviewSightMask;
		}
	}

	/// <summary>
	/// Gets the RenderTarget to which stencil layers will be rendered.
	/// </summary>
	[Editable]
	public RenderTarget? StencilTarget
	{
		get
		{
			if (!IsRenderingMiniview)
			{
				return _stencilTarget;
			}
			return _miniviewStencilTarget;
		}
	}

	/// <summary>
	/// Gets the RenderTarget to which sprite normals will be rendered.
	/// This will be null if fancy lighting is disabled.
	/// </summary>
	[Editable]
	public RenderTarget? NormalsTarget
	{
		get
		{
			if (!IsRenderingMiniview)
			{
				return _normalsTarget;
			}
			return _miniviewNormalsTarget;
		}
	}

	/// <summary>
	/// Gets the RenderTarget to which sprite diffuse colors will be rendered.
	/// This will be null if fancy lighting is disabled.
	/// </summary>
	[Editable]
	public RenderTarget? DiffuseTarget
	{
		get
		{
			if (!IsRenderingMiniview)
			{
				return _diffuseTarget;
			}
			return _miniviewDiffuseTarget;
		}
	}

	/// <summary>
	/// Gets the RenderTarget to which lights are accumulated.
	/// This will be null if fancy lighting is disabled.
	/// </summary>
	[Editable]
	public RenderTarget? LightBuffer
	{
		get
		{
			if (!IsRenderingMiniview)
			{
				return _lightBuffer;
			}
			return _miniviewLightBuffer;
		}
	}

	/// <summary>
	/// Gets the RenderTarget to which roof decals will be rendered.
	/// </summary>
	[Editable]
	public RenderTarget? RoofDecalsTarget
	{
		get
		{
			if (!IsRenderingMiniview)
			{
				return _roofDecalsTarget;
			}
			return _miniviewRoofDecalsTarget;
		}
	}

	/// <summary>
	/// Gets the RenderTarget into which the background was captured.
	/// </summary>
	[Editable]
	public RenderTarget? CapturedBackground
	{
		get
		{
			if (!IsRenderingMiniview)
			{
				return _capturedBackground;
			}
			return _miniviewCapturedBackground;
		}
	}

	/// <summary>
	/// Gets whether the roofs should be shown for friendly selected ships.
	/// </summary>
	public bool ShowRoofs => !(Game?.Gui.ShipGui.IsShowingShipInteriors ?? false);

	/// <summary>
	/// Gets a modifiable collection of ships whose roof visibility state should be overridden.
	/// This collection will be cleared every frame.
	/// </summary>
	public Dictionary<Ship, bool> ForceShowRoofs { get; } = new Dictionary<Ship, bool>();

	/// <summary>
	/// Gets or sets whether the miniview is currently being rendered.
	/// </summary>
	public bool IsRenderingMiniview { get; set; }

	/// <summary>
	/// Creates the SimRenderManager.
	/// </summary>
	/// <param name="backgroundKey">The key to use to generate a deterministic background, or null to generate the background randomly.</param>
	public SimRenderManager(SimRoot sim, BackgroundKey? backgroundKey, Vector3 defaultLightNormal, MapNode? mapNode)
		: base(sim)
	{
		_defaultLightNormal = defaultLightNormal;
		_innerSightCircleRenderer = new CircleRenderer();
		_innerSightCircleRenderer.QuadCount = 256;
		_innerSightCircleRenderer.TargetBlendMode = TargetBlendMode.Max;
		_innerSightCircleRenderer.VertexColor = Color.White;
		_innerSightCircleRenderer.InnerRadius = 0f;
		_outerSightCircleRenderer = new CircleRenderer();
		_outerSightCircleRenderer.QuadCount = 256;
		_outerSightCircleRenderer.TargetBlendMode = TargetBlendMode.Max;
		_outerSightCircleRenderer.InnerVertexColor = Color.White;
		_outerSightCircleRenderer.OuterVertexColor = Color.Zero;
		_outerSightCircleRenderer.Thickness = GameApp.Rules.Game.Backgrounds.SightMaskEdgeSize;
		ulong bgSeed;
		BackgroundStyleRules bgStyle;
		if (!backgroundKey.HasValue)
		{
			bgSeed = App.Rand.UInt64();
			bgStyle = new FastRand(bgSeed).SelectElement(GameApp.Rules.Game.Backgrounds.DefaultInGameStyles);
		}
		else
		{
			bgStyle = GameApp.Rules.Game.Backgrounds.GetStyleByID(backgroundKey.Value.Style) ?? new FastRand(backgroundKey.Value.Seed).SelectElement(GameApp.Rules.Game.Backgrounds.DefaultInGameStyles);
			bgSeed = backgroundKey.Value.Seed;
		}
		sim.Components.Add(Background = new BackgroundRenderer(sim, bgStyle, bgSeed, -1070));
		Shroud = new ShroudRenderer(sim);
		Grid = new GridRenderer(sim, Rules.Grid, -1040);
		ShipLowestStage = new ShipStageRenderer(sim, ShipRenderStage.Lowest);
		ShipLowerStage = new ShipStageRenderer(sim, ShipRenderStage.Low);
		ShipMiddleStage = new ShipStageRenderer(sim, ShipRenderStage.Middle);
		ShipCrewStage = new ShipStageRenderer(sim, ShipRenderStage.Crew);
		ShipUpperStage = new ShipStageRenderer(sim, ShipRenderStage.High);
		ShipHighestStage = new ShipStageRenderer(sim, ShipRenderStage.Highest);
		ShipIndicatorsStage = new ShipStageRenderer(sim, ShipRenderStage.Indicators);
		sim.Components.Add(UnderlayHook = new RenderHook(-1020, 4));
		sim.Components.Add(OverlayHook = new RenderHook(5050, 5));
		RenderHook captureBackgroundHook = new RenderHook(-1008);
		sim.Components.Add(captureBackgroundHook);
		captureBackgroundHook.AfterDraw += OnCaptureBackground;
		RenderHook beginFogOverlaysHook = new RenderHook(-1007);
		sim.Components.Add(beginFogOverlaysHook);
		beginFogOverlaysHook.BeforeDraw += OnBeginFogOverlays;
		RenderHook endFogOverlaysHook = new RenderHook(-1004);
		sim.Components.Add(endFogOverlaysHook);
		endFogOverlaysHook.AfterDraw += OnEndFogOverlays;
		RenderHook beginResScale1Hook = new RenderHook(-1065);
		sim.Components.Add(beginResScale1Hook);
		beginResScale1Hook.BeforeDraw += OnBeginResScale1;
		RenderHook endResScale1Hook = new RenderHook(-1055);
		sim.Components.Add(endResScale1Hook);
		endResScale1Hook.AfterDraw += OnEndResScale1;
		RenderHook beginResScale2Hook = new RenderHook(-1003);
		sim.Components.Add(beginResScale2Hook);
		beginResScale2Hook.BeforeDraw += OnBeginResScale2;
		RenderHook renderLightbufferHook = new RenderHook(5010);
		sim.Components.Add(renderLightbufferHook);
		renderLightbufferHook.BeforeDraw += OnRenderLightBuffer;
		RenderHook endResScale2Hook = new RenderHook(5020);
		sim.Components.Add(endResScale2Hook);
		endResScale2Hook.AfterDraw += OnEndResScale2;
		sim.BeforeDraw += OnBeforeDraw;
		sim.CustomRenderCuller = (CustomRenderCuller)Delegate.Combine(sim.CustomRenderCuller, new CustomRenderCuller(OnCullOutOfSight));
		ShipUpperStage.AfterDraw += OnAfterShipsDraw;
		sim.Components.Add(this);
	}

	/// <summary>
	/// Releases all of the video memory allocated by this SimRenderManager.
	/// </summary>
	public void Dispose()
	{
		_sightMask?.Dispose();
		_sightMask = null;
		_miniviewSightMask?.Dispose();
		_miniviewSightMask = null;
		_stencilTarget?.Dispose();
		_stencilTarget = null;
		_miniviewStencilTarget?.Dispose();
		_miniviewStencilTarget = null;
		_normalsTarget?.Dispose();
		_normalsTarget = null;
		_miniviewNormalsTarget?.Dispose();
		_miniviewNormalsTarget = null;
		_diffuseTarget?.Dispose();
		_diffuseTarget = null;
		_miniviewDiffuseTarget?.Dispose();
		_miniviewDiffuseTarget = null;
		_lightBuffer?.Dispose();
		_lightBuffer = null;
		_miniviewLightBuffer?.Dispose();
		_miniviewLightBuffer = null;
		_roofDecalsTarget?.Dispose();
		_roofDecalsTarget = null;
		_miniviewRoofDecalsTarget?.Dispose();
		_miniviewRoofDecalsTarget = null;
		_capturedBackground?.Dispose();
		_capturedBackground = null;
		_miniviewCapturedBackground?.Dispose();
		_miniviewCapturedBackground = null;
		_regularResTarget?.Dispose();
		_regularResTarget = null;
		_miniviewRegularResTarget?.Dispose();
		_miniviewRegularResTarget = null;
		_resScaleTarget?.Dispose();
		_resScaleTarget = null;
		_miniviewResScaleTarget?.Dispose();
		_miniviewResScaleTarget = null;
		_innerSightCircleRenderer.Dispose();
		_outerSightCircleRenderer.Dispose();
		Background.Dispose();
	}

	/// <summary>
	/// Sets the current background.
	/// </summary>
	public void SetBackground(BackgroundStyleRules style, ulong? seed)
	{
		Background.Dispose();
		Sim.Components.Remove(Background);
		SceneNode.NodeComponents components = Sim.Components;
		BackgroundRenderer item = (Background = new BackgroundRenderer(Sim, style, seed ?? App.Rand.UInt64(), -1070));
		components.Add(item);
	}

	/// <summary>
	/// Draws ship sight circles to the current render target/viewport in world space.
	/// </summary>
	public void DrawSightCircles(RotRect worldViewRect, float sightMaskEdgeSize)
	{
		IReadOnlyList<SightCircle> unconvertedCircles = Sim.Ships.GetSightCirclesForLocalPlayer(deterministic: false);
		using TempList<(Circle, float)> circles = TempList<(Circle, float)>.Alloc();
		Circle c = default;
		for (int i = 0; i < unconvertedCircles.Count; i++)
		{
			SightCircle sc = unconvertedCircles[i];
			if (float.IsInfinity(sc.Circle.Radius))
			{
				c = sc.Circle;
			}
			else
			{
				Vector2 from = sc.PrevCenter;
				Circle circle = sc.Circle;
				c.Center = Vector2.Lerp(in from, in circle.Center, Sim.FixedUpdater.TValue);
				float radiusDelta = Mathx.Abs(sc.TweenedRadius - sc.Circle.Radius);
				c.Radius = Mathx.MoveToward(sc.TweenedRadius, sc.Circle.Radius, (float)App.Clock.DeltaTime * (float)Rules.SightCircleSizeTweenSpeed * Mathx.Max(radiusDelta, 1f));
				sc.TweenedRadius = c.Radius;
			}
			circles.Add((c, sc.Alpha));
		}
		bool containsView = false;
		for (int j = 0; j < circles.Count; j++)
		{
			if (circles[j].Item1.Contains(in worldViewRect) && circles[j].Item2 >= 1f)
			{
				containsView = true;
				break;
			}
		}
		Shroud.SelfActive = !containsView;
		if (containsView)
		{
			App.Graphics.Clear(Color.White, 1f, 0);
			return;
		}
		App.Graphics.Clear(Color.Zero, 1f, 0);
		foreach (var item in circles)
		{
			var (c2, alpha) = item;
			if (worldViewRect.IntersectsWith(in c2))
			{
				float edgeSize = Mathx.Min(sightMaskEdgeSize, c2.Radius);
				float innerRadius = c2.Radius - edgeSize;
				float f1 = Mathx.InverseLerp(0.5f, 1f, alpha);
				float f2 = Mathx.InverseLerp(0f, 0.5f, alpha);
				Color color = new Color(f1, f1, f1, f2);
				_innerSightCircleRenderer.Thickness = innerRadius;
				_innerSightCircleRenderer.Draw(App.Graphics, c2.Center, color);
				_outerSightCircleRenderer.InnerRadius = innerRadius;
				_outerSightCircleRenderer.Thickness = edgeSize;
				_outerSightCircleRenderer.Draw(App.Graphics, c2.Center, color);
			}
		}
	}

	/// <summary>
	/// Adds the specified light source to the scene.
	/// </summary>
	public void AddLightSource(ILightSource lightSource)
	{
		if (lightSource == null)
		{
			throw new ArgumentNullException("lightSource");
		}
		_lightSources.Add(lightSource);
	}

	/// <summary>
	/// Removes the specified light source from the scene.
	/// </summary>
	public void RemoveLightSource(ILightSource lightSource)
	{
		if (lightSource == null)
		{
			throw new ArgumentNullException("lightSource");
		}
		_lightSources.Remove(lightSource);
	}

	/// <summary>
	/// Returns the light normal for an object at the specified location.
	/// </summary>
	public Vector3 GetLightNormal(Vector3 objectLoc, bool useStandardLightHeight)
	{
		Vector3 baseNrml = (objectLoc - ((_lightSources.Count > 0) ? _lightSources[0].LightSource : (_defaultLightNormal * 100000f * -10f))).Normalize();
		if (useStandardLightHeight)
		{
			return new Vector3(baseNrml.XY, Rules.StandardLightHeight).Normalize();
		}
		return baseNrml;
	}

	/// <summary>
	/// Returns the world location of the global light source.
	/// </summary>
	public Vector3 GetWorldLightSource(bool useStandardLightHeight)
	{
		Vector3 source = ((_lightSources.Count > 0) ? _lightSources[0].LightSource : (_defaultLightNormal * 100000f * -10f));
		if (useStandardLightHeight)
		{
			source.Z = 0f - Rules.StandardLightHeight;
		}
		return source;
	}

	/// <summary>
	/// Should be called by a ship whenever it is in view to be drawn.
	/// </summary>
	public void OnShipInView(ShipRenderer sr)
	{
		_shipsInViewThisFrame.Add(sr);
	}

	/// <summary>
	/// Called immediately before the scene renders.
	/// </summary>
	private unsafe void OnBeforeDraw(object? sender, DrawEventArgs e)
	{
		ref RenderTarget sightMask = ref IsRenderingMiniview ? ref _miniviewSightMask : ref _sightMask;
		ref RenderTarget stencilTarget = ref IsRenderingMiniview ? ref _miniviewStencilTarget : ref _stencilTarget;
		ref RenderTarget roofDecalsTarget = ref IsRenderingMiniview ? ref _miniviewRoofDecalsTarget : ref _roofDecalsTarget;
		ref RenderTarget normalsTarget = ref IsRenderingMiniview ? ref _miniviewNormalsTarget : ref _normalsTarget;
		ref RenderTarget diffuseTarget = ref IsRenderingMiniview ? ref _miniviewDiffuseTarget : ref _diffuseTarget;
		ref RenderTarget lightBuffer = ref IsRenderingMiniview ? ref _miniviewLightBuffer : ref _lightBuffer;
		ref RenderTarget resScaleTarget = ref IsRenderingMiniview ? ref _miniviewResScaleTarget : ref _resScaleTarget;
		ref RenderTarget regularResTarget = ref IsRenderingMiniview ? ref _miniviewRegularResTarget : ref _regularResTarget;
		_mainRenderTarget = App.Graphics.RenderTarget;
		_resMultiplier = GetResolutionScale();
		if (App.Graphics.UpdateOrCreateFullViewportRenderTarget(ref sightMask, GameApp.Rules.Game.Backgrounds.SightMaskScale))
		{
			sightMask.DebugName = (IsRenderingMiniview ? "_miniviewSightMask" : "_sightMask");
		}
		if (App.Graphics.UpdateOrCreateFullViewportRenderTarget(ref stencilTarget, _resMultiplier))
		{
			stencilTarget.DebugName = (IsRenderingMiniview ? "_miniviewStencilTarget" : "_stencilTarget");
		}
		if (App.Graphics.UpdateOrCreateFullViewportRenderTarget(ref roofDecalsTarget, _resMultiplier))
		{
			roofDecalsTarget.DebugName = (IsRenderingMiniview ? "_miniviewRoofDecalsTarget" : "_roofDecalsTarget");
		}
		if (Settings.FancyLighting)
		{
			if (App.Graphics.UpdateOrCreateFullViewportRenderTarget(ref normalsTarget, _resMultiplier))
			{
				normalsTarget.DebugName = (IsRenderingMiniview ? "_miniviewNormalsTarget" : "_normalsTarget");
			}
			if (App.Graphics.UpdateOrCreateFullViewportRenderTarget(ref diffuseTarget, _resMultiplier))
			{
				diffuseTarget.DebugName = (IsRenderingMiniview ? "_miniviewDiffuseTarget" : "_diffuseTarget");
			}
			if (App.Graphics.UpdateOrCreateFullViewportRenderTarget(ref lightBuffer, _resMultiplier))
			{
				lightBuffer.DebugName = (IsRenderingMiniview ? "_miniviewLightBuffer" : "_lightBuffer");
			}
		}
		else
		{
			if (normalsTarget != null)
			{
				normalsTarget.Dispose();
				normalsTarget = null;
			}
			if (diffuseTarget != null)
			{
				diffuseTarget.Dispose();
				diffuseTarget = null;
			}
			if (lightBuffer != null)
			{
				lightBuffer.Dispose();
				lightBuffer = null;
			}
		}
		if (!_resMultiplier.Equals(1f))
		{
			float r = _resMultiplier;
			int mipLevels = 1;
			while (r > 2f)
			{
				mipLevels++;
				r /= 2f;
			}
			if (App.Graphics.UpdateOrCreateFullViewportRenderTarget(ref resScaleTarget, _resMultiplier, depthStencil: true, mipLevels))
			{
				resScaleTarget.DebugName = (IsRenderingMiniview ? "_miniviewResScaleTarget" : "_resScaleTarget");
			}
			if (_resMultiplier < 1f)
			{
				App.Graphics.RenderTarget = resScaleTarget;
				App.Graphics.Viewport = null;
				App.Graphics.Clear();
			}
			stencilTarget.LinkDepthStencilTo(resScaleTarget);
			diffuseTarget?.LinkDepthStencilTo(resScaleTarget);
			normalsTarget?.LinkDepthStencilTo(resScaleTarget);
			lightBuffer?.LinkDepthStencilTo(resScaleTarget);
		}
		else
		{
			if (resScaleTarget != null)
			{
				resScaleTarget.Dispose();
				resScaleTarget = null;
			}
			if (_mainRenderTarget != null)
			{
				stencilTarget.LinkDepthStencilTo(_mainRenderTarget);
				diffuseTarget?.LinkDepthStencilTo(_mainRenderTarget);
				normalsTarget?.LinkDepthStencilTo(_mainRenderTarget);
				lightBuffer?.LinkDepthStencilTo(_mainRenderTarget);
			}
			else
			{
				stencilTarget.LinkDepthStencilToBackBuffer();
				diffuseTarget?.LinkDepthStencilToBackBuffer();
				normalsTarget?.LinkDepthStencilToBackBuffer();
				lightBuffer?.LinkDepthStencilToBackBuffer();
			}
		}
		if (_resMultiplier > 1f)
		{
			if (App.Graphics.UpdateOrCreateFullViewportRenderTarget(ref regularResTarget))
			{
				regularResTarget.DebugName = (IsRenderingMiniview ? "_miniviewRegularResTarget" : "_regularResTarget");
			}
			App.Graphics.RenderTarget = regularResTarget;
			App.Graphics.Viewport = null;
			App.Graphics.Clear();
		}
		else if (regularResTarget != null)
		{
			regularResTarget.Dispose();
			regularResTarget = null;
		}
		sightMask.SampleMode = TextureSampleMode.Linear;
		stencilTarget.SampleMode = TextureSampleMode.Point;
		if (Settings.FancyLighting)
		{
			normalsTarget.SampleMode = TextureSampleMode.Point;
			diffuseTarget.SampleMode = TextureSampleMode.Point;
			lightBuffer.SampleMode = TextureSampleMode.Point;
		}
		roofDecalsTarget.SampleMode = TextureSampleMode.Point;
		using (App.Graphics.PushViewport(null))
		{
			App.Graphics.SetTexture(ShaderConstantIDs.StencilTarget, null);
			App.Graphics.SetTexture(ShaderConstantIDs.NormalsTarget, null);
			App.Graphics.SetTexture(ShaderConstantIDs.DiffuseTarget, null);
			App.Graphics.SetTexture(ShaderConstantIDs.RoofDecalsTarget, null);
			using (App.Graphics.PushRenderTarget(stencilTarget))
			{
				App.Graphics.Clear(Color.Zero, 1f, 0);
			}
			if (Settings.FancyLighting)
			{
				// These targets share the depth/stencil buffer already cleared through stencilTarget.
				using (App.Graphics.PushRenderTarget(normalsTarget))
				{
					App.Graphics.Clear(new Color(0.5f, 0.5f, 0.5f, 0f), null, null);
				}
				using (App.Graphics.PushRenderTarget(diffuseTarget))
				{
					App.Graphics.Clear(Color.Zero, null, null);
				}
				using (App.Graphics.PushRenderTarget(lightBuffer))
				{
					App.Graphics.Clear(Color.Black, null, null);
				}
			}
			using (App.Graphics.PushRenderTarget(roofDecalsTarget))
			{
				App.Graphics.Clear(Color.Zero, 1f, 0);
			}
		}
		Sim.Mode.GetUnexploredTexture(out Texture unexploredTex, out Matrix unexploredWorldToUVTransform);
		App.Graphics.SetTexture(ShaderConstantIDs.UnexploredTexture, unexploredTex ?? s_blackTex);
		App.Graphics.SetMatrix(ShaderConstantIDs.UnexploredWorldToUVTransform, &unexploredWorldToUVTransform);
		App.Graphics.SetTexture(ShaderConstantIDs.SightTarget, null);
		using (App.Graphics.PushRenderTarget(sightMask))
		{
			using (App.Graphics.PushViewport(null))
			{
				DrawSightCircles(e.Viewport.GetWorldViewRect(), GameApp.Rules.Game.Backgrounds.SightMaskEdgeSize * e.Viewport.Camera.Node.WorldUniformScale);
			}
		}
		App.Graphics.SetTexture(ShaderConstantIDs.SightTarget, sightMask);
		App.Graphics.SetTexture(ShaderConstantIDs.StencilTarget, stencilTarget);
		App.Graphics.SetTexture(ShaderConstantIDs.NormalsTarget, normalsTarget);
		App.Graphics.SetTexture(ShaderConstantIDs.DiffuseTarget, diffuseTarget);
		App.Graphics.SetTexture(ShaderConstantIDs.RoofDecalsTarget, roofDecalsTarget);
		App.Graphics.SetFloat(ShaderConstantIDs.CamScale, Sim.Camera.UniformScale);
		App.Graphics.SetVector3(ShaderConstantIDs.GlobalAmbientLight, (Vector3)Background.Rules.GlobalAmbientLight);
		App.Graphics.SetVector3(ShaderConstantIDs.GlobalDiffuseLight, (Vector3)Background.Rules.GlobalDiffuseLight);
		App.Graphics.SetVector3(ShaderConstantIDs.GlobalMinDiffuseLight, (Vector3)Background.Rules.GlobalMinDiffuseLight);
		App.Graphics.SetVector3(ShaderConstantIDs.GlobalSpecularLight, (Vector3)Background.Rules.GlobalSpecularLight);
		App.Graphics.SetVector3(ShaderConstantIDs.WorldLightSource, GetWorldLightSource(useStandardLightHeight: true));
		if (IsRenderingMiniview)
		{
			App.Graphics.SetVector2(ShaderConstantIDs.ViewportScale, Game.Gui.Miniview.GetWorldViewRect().Size);
		}
		else
		{
			App.Graphics.SetVector2(ShaderConstantIDs.ViewportScale, Sim.Viewport.GetWorldViewRect().Size);
		}
	}

	/// <summary>
	/// Called after ships have been rendered.
	/// </summary>
	private void OnAfterShipsDraw(object? sender, DrawEventArgs e)
	{
		ForceShowRoofs.Clear();
		foreach (ShipRenderer sr in _shipsInViewLastFrame)
		{
			if (!_shipsInViewThisFrame.Contains(sr))
			{
				sr.OnNowNotInView();
			}
		}
		_shipsInViewLastFrame.Clear();
		_shipsInViewLastFrame.AddRange(_shipsInViewThisFrame);
		_shipsInViewThisFrame.Clear();
	}

	/// <summary>
	/// Called when the current contents of the back buffer should be captured into the texture.
	/// </summary>
	private void OnCaptureBackground(object? sender, DrawEventArgs e)
	{
		if (IsRenderingMiniview)
		{
			App.Graphics.UpdateOrCreateFullViewportRenderTarget(ref _miniviewCapturedBackground);
		}
		else
		{
			App.Graphics.UpdateOrCreateFullViewportRenderTarget(ref _capturedBackground);
		}
		CapturedBackground.SampleMode = TextureSampleMode.Point;
		if (App.Graphics.RenderTarget != null)
		{
			App.Graphics.RenderTarget.CopyTo(CapturedBackground);
			return;
		}
		IntRect sourceRect = App.Graphics.Viewport ?? new IntRect(in IntVector2.Zero, App.Graphics.CurrentViewportSize);
		App.Graphics.CopyBackBufferTo(CapturedBackground, sourceRect, IntVector2.Zero);
	}

	/// <summary>
	/// Called to begin fog overlay rendering.
	/// </summary>
	private void OnBeginFogOverlays(object? sender, DrawEventArgs e)
	{
		_restoreRenderTarget = App.Graphics.RenderTarget;
		App.Graphics.RenderTarget = CapturedBackground;
	}

	/// <summary>
	/// Called to end fog overlay rendering.
	/// </summary>
	private void OnEndFogOverlays(object? sender, DrawEventArgs e)
	{
		App.Graphics.RenderTarget = _restoreRenderTarget;
	}

	/// <summary>
	/// Called to potentially cull an object that is out-of-sight.
	/// </summary>
	private bool OnCullOutOfSight(IRenderableSceneObject obj, Rect? bounds)
	{
		if (bounds.HasValue)
		{
			int renderBucket = obj.RenderBucket;
			if (renderBucket < 5030 && renderBucket > -1005)
			{
				return Sim.Ships.LocalPlayerSightCirclesIntersectWith(bounds.Value, deterministic: false);
			}
		}
		return true;
	}

	/// <summary>
	/// Called to initialize scaled resolution rendering.
	/// </summary>
	private void OnBeginResScale1(object? sender, DrawEventArgs e)
	{
		if (!(_resMultiplier <= 1f))
		{
			App.Graphics.RenderTarget = (IsRenderingMiniview ? _miniviewResScaleTarget : _resScaleTarget);
			App.Graphics.Viewport = null;
			App.Graphics.Clear();
			RenderTarget regularResTarget = (IsRenderingMiniview ? _miniviewRegularResTarget : _regularResTarget);
			regularResTarget.SampleMode = TextureSampleMode.Linear;
			App.Graphics.SetToMaterial(regularResTarget);
			App.Graphics.TargetBlendMode = TargetBlendMode.ReplaceNoBlend;
			using (App.Graphics.PushTransform(Matrix.ProjectionOrthographic(1f, 1f)))
			{
				App.Graphics.Draw<Quad>(new Quad(new Rect(0f, 0f, 1f, 1f)));
			}
			App.Graphics.Texture = null;
		}
	}

	/// <summary>
	/// Called to end scaled resolution rendering and render back to the actual regular res target.
	/// </summary>
	private void OnEndResScale1(object? sender, DrawEventArgs e)
	{
		if (!(_resMultiplier <= 1f))
		{
			App.Graphics.RenderTarget = (IsRenderingMiniview ? _miniviewRegularResTarget : _regularResTarget);
			App.Graphics.Viewport = e.Viewport.GetViewportRect();
			RenderTarget resScaleTarget = (IsRenderingMiniview ? _miniviewResScaleTarget : _resScaleTarget);
			resScaleTarget.GenerateMipLevels();
			resScaleTarget.SampleMode = ((!(_resMultiplier < 1f)) ? TextureSampleMode.Linear : TextureSampleMode.Point);
			App.Graphics.SetToMaterial(resScaleTarget);
			App.Graphics.TargetBlendMode = TargetBlendMode.ReplaceNoBlend;
			using (App.Graphics.PushTransform(Matrix.ProjectionOrthographic(1f, 1f)))
			{
				App.Graphics.Draw<Quad>(new Quad(new Rect(0f, 0f, 1f, 1f)));
			}
			App.Graphics.Texture = null;
		}
	}

	/// <summary>
	/// Called to initialize scaled resolution rendering.
	/// </summary>
	private void OnBeginResScale2(object? sender, DrawEventArgs e)
	{
		if (!(_resMultiplier <= 1f))
		{
			App.Graphics.RenderTarget = (IsRenderingMiniview ? _miniviewResScaleTarget : _resScaleTarget);
			App.Graphics.Viewport = null;
			App.Graphics.Clear();
			RenderTarget regularResTarget = (IsRenderingMiniview ? _miniviewRegularResTarget : _regularResTarget);
			regularResTarget.SampleMode = TextureSampleMode.Linear;
			App.Graphics.SetToMaterial(regularResTarget);
			App.Graphics.TargetBlendMode = TargetBlendMode.ReplaceNoBlend;
			using (App.Graphics.PushTransform(Matrix.ProjectionOrthographic(1f, 1f)))
			{
				App.Graphics.Draw<Quad>(new Quad(new Rect(0f, 0f, 1f, 1f)));
			}
			App.Graphics.Texture = null;
		}
	}

	/// <summary>
	/// Called to render the light buffer.
	/// </summary>
	private void OnRenderLightBuffer(object? sender, DrawEventArgs e)
	{
		if (Settings.FancyLighting)
		{
			Game?.DebugTools?.DrawDebugPointLight();
			App.Graphics.SetToMaterial(LightBuffer);
			App.Graphics.TargetBlendMode = new TargetBlendMode(BlendFactor.InverseDestColor, BlendFactor.One, BlendOperator.Add, BlendFactor.One, BlendFactor.One, BlendOperator.Add);
			App.Graphics.Shader = GameApp.Rules.LightBufferShader;
			using (App.Graphics.PushTransform(Matrix.ProjectionOrthographic(1f, 1f)))
			{
				App.Graphics.Draw<Quad>(new Quad(new Rect(0f, 0f, 1f, 1f)));
			}
			App.Graphics.Texture = null;
		}
	}

	/// <summary>
	/// Called to end scaled resolution rendering and render to the actual back buffer.
	/// </summary>
	private void OnEndResScale2(object? sender, DrawEventArgs e)
	{
		if (!_resMultiplier.Equals(1f))
		{
			App.Graphics.RenderTarget = _mainRenderTarget;
			_mainRenderTarget = null;
			App.Graphics.Viewport = e.Viewport.GetViewportRect();
			RenderTarget resScaleTarget = (IsRenderingMiniview ? _miniviewResScaleTarget : _resScaleTarget);
			resScaleTarget.GenerateMipLevels();
			resScaleTarget.SampleMode = ((!(_resMultiplier < 1f)) ? TextureSampleMode.Linear : TextureSampleMode.Point);
			App.Graphics.SetToMaterial(resScaleTarget);
			App.Graphics.TargetBlendMode = TargetBlendMode.ReplaceNoBlend;
			using (App.Graphics.PushTransform(Matrix.ProjectionOrthographic(1f, 1f)))
			{
				App.Graphics.Draw<Quad>(new Quad(new Rect(0f, 0f, 1f, 1f)));
			}
			App.Graphics.Texture = null;
		}
	}

	/// <summary>
	/// Returns the current resolution rendering scale, limited by the maximum texture size supported by the GPU.
	/// </summary>
	private static float GetResolutionScale()
	{
		IntVector2 screenSize = App.Window.Size;
		IntVector2 maxTexSize = App.Graphics.Capabilities.MaxTextureSize;
		float xMax = Mathx.Max((float)maxTexSize.X / (float)screenSize.X, 1f);
		float yMax = Mathx.Max((float)maxTexSize.Y / (float)screenSize.Y, 1f);
		return Mathx.Min(Settings.ResolutionScale, Mathx.Min(xMax, yMax));
	}
}
