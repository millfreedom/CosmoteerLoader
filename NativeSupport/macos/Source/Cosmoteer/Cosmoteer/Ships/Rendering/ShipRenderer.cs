using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Cosmoteer.Data;
using Cosmoteer.Game;
using Cosmoteer.Input;
using Cosmoteer.Ships.Crew;
using Cosmoteer.Ships.Parts;
using Cosmoteer.Ships.Parts.Ftl;
using Cosmoteer.Simulation;
using Cosmoteer.Simulation.MediaEffects;
using Halfling;
using Halfling.Geometry;
using Halfling.Graphics;
using Halfling.Logging;
using Halfling.Scene2D;
using Halfling.Timing;

namespace Cosmoteer.Ships.Rendering;

/// <summary>
/// Renders a single ship to the screen.
/// </summary>
internal class ShipRenderer : PermanentShipComponent, IDisposable
{
	/// <summary>
	/// Stores information about a rendered icon.
	/// </summary>
	private class IconInfo
	{
		public RenderTarget? Icon;

		public uint ChangeCount;

		public Time LastChangeTime;
	}

	public const float BOUNDS_EXTEND = 3f;

	private readonly Dictionary<ID<ShipRenderLayerRules>, AtlasQuadManager> _layersByID = new Dictionary<ID<ShipRenderLayerRules>, AtlasQuadManager>();

	private readonly Dictionary<ShipRenderLayerRules, AtlasQuadManager> _layersByRules = new Dictionary<ShipRenderLayerRules, AtlasQuadManager>();

	private readonly HashSet<IGeometryRefreshable> _geometryRefreshes = new HashSet<IGeometryRefreshable>();

	private readonly Dictionary<int, ShipCrew> _crewByStartIndex = new Dictionary<int, ShipCrew>();

	private readonly Queue<Action> _preCrewDrawCallbacks = new Queue<Action>();

	private readonly PrimitiveManager<Quad>[][] _decalLayerQuads = new PrimitiveManager<Quad>[GameApp.Rules.DecalLayers][];

	private readonly Dictionary<ShipIconType, IconInfo> _icons = new Dictionary<ShipIconType, IconInfo>();

	private float _ftlEffect;

	private Direction _worldJumpDirection;

	/// <summary>
	/// Gets the ship's rules.
	/// </summary>
	public ShipRules Rules => Ship.Rules;

	/// <summary>
	/// Gets the ship's cycling indicator renderer.
	/// </summary>
	public ShipIndicatorRenderer Indicators { get; }

	/// <summary>
	/// Gets the infrequently-changing quads for the crew.
	/// </summary>
	public GraphicsList<CrewQuadStatic> CrewQuadsStatic { get; } = new GraphicsList<CrewQuadStatic>(App.Graphics, PerformanceMode.Dynamic);

	/// <summary>
	/// Gets the frequently-changing quads for the crew.
	/// </summary>
	public GraphicsList<CrewQuadDynamic> CrewQuadsDynamic { get; } = new GraphicsList<CrewQuadDynamic>(App.Graphics, PerformanceMode.Dynamic);

	/// <summary>
	/// Gets the current opacity of the ship's roof.
	/// </summary>
	public float RoofOpacity { get; private set; }

	/// <summary>
	/// The ship's alpha factor based on its 'hidden' state. Null if the ship is out of view.
	/// </summary>
	public float? HiddenAlpha { get; private set; }

	/// <summary>
	/// Gets the factor that should be multiplied with all effects played on or in this ship.
	/// </summary>
	public float IntensityDampenFactor => Mathx.InverseLerp(Rules.FtlEffects.CropTime.Max, Rules.FtlEffects.CropTime.Min, _ftlEffect);

	/// <summary>
	/// Gets whether this ship is currently playing the FTL jump effect animation.
	/// </summary>
	public bool IsDoingFtlAnimation => _ftlEffect > 0f;

	/// <summary>
	/// Creates a new ship renderer component.
	/// </summary>
	public ShipRenderer(Ship ship)
		: base(ship)
	{
		if (ship == null)
		{
			throw new ArgumentNullException("ship");
		}
		RenderBucket = -1002;
		RenderLayer = 1;
		for (int layer = 0; layer < GameApp.Rules.DecalLayers; layer++)
		{
			ref PrimitiveManager<Quad>[] decalQuads = ref _decalLayerQuads[layer];
			decalQuads = new PrimitiveManager<Quad>[ship.Rules.Roofs.AtlasTextures?.Length ?? 0];
			for (int i = 0; i < decalQuads.Length; i++)
			{
				decalQuads[i] = new PrimitiveManager<Quad>(App.Graphics, PerformanceMode.Static);
			}
		}
		Indicators = new ShipIndicatorRenderer(Ship);
		ship.Components.Add(this);
		new ExternalWallsManager(ship);
	}

	/// <summary>
	/// Releases the video memory allocated by this ship renderer component.
	/// </summary>
	public void Dispose()
	{
		foreach (AtlasQuadManager aqm in _layersByRules.Values)
		{
			aqm.Dispose();
		}
		_layersByRules.Clear();
		_layersByID.Clear();
		Indicators.Dispose();
		CrewQuadsStatic.Dispose();
		CrewQuadsDynamic.Dispose();
		for (int layer = 0; layer < _decalLayerQuads.Length; layer++)
		{
			PrimitiveManager<Quad>[] decalQuads = _decalLayerQuads[layer];
			for (int i = 0; i < decalQuads.Length; i++)
			{
				decalQuads[i].Dispose();
			}
		}
		foreach (IconInfo info in _icons.Values)
		{
			info.Icon?.Dispose();
		}
		_icons.Clear();
	}

	/// <summary>
	/// Returns the quad manager for the specified bucket, creating it if it doesn't exist.
	/// </summary>
	public AtlasQuadManager GetLayerQuads(ID<ShipRenderLayerRules> layerID)
	{
		try
		{
			if (!_layersByID.TryGetValue(layerID, out AtlasQuadManager aqm))
			{
				ShipRenderLayerRules layer = Ship.Rules.RenderLayers[layerID];
				aqm = new AtlasQuadManager(Ship, PerformanceMode.Dynamic);
				_layersByID.Add(layerID, aqm);
				_layersByRules.Add(layer, aqm);
			}
			return aqm;
		}
		catch
		{
			Logger.Log("Layer ID: " + layerID);
			throw;
		}
	}

	/// <summary>
	/// Returns the primitive managers (one for each atlas) for the specified decal layer.
	/// </summary>
	public PrimitiveManager<Quad>[] GetDecalLayerQuads(int layer)
	{
		return _decalLayerQuads[layer];
	}

	/// <summary>
	/// Renders a single stage of this ship to the screen. Should only be called by ShipStageRenderer.
	/// </summary>
	public void DrawStage(ShipRenderStage stage, bool suppressIndicators)
	{
		using (App.Graphics.PushTransformMultiply(Ship.WorldTransform))
		{
			Direction cameraRot = (Sim.Rendering.IsRenderingMiniview ? Game.Gui.Miniview.CameraRotation : Sim.Camera.Rotation);
			App.Graphics.SetMatrix(ShaderConstantIDs.InvShipRotMatrix, Matrix.RotationZ(0f - (float)Ship.Rotation + cameraRot));
			bool hasStencil = _ftlEffect > 0f;
			Circle? boundingCircle;
			if (hasStencil)
			{
				boundingCircle = Ship.Parts.BoundingCircle;
				if (boundingCircle.HasValue)
				{
					Circle boundingCircle2 = boundingCircle.GetValueOrDefault();
					App.Graphics.SetToMaterial(null);
					ChannelMask oldWriteMask = App.Graphics.ChannelWriteMask;
					App.Graphics.ChannelWriteMask = ChannelMask.None;
					float cropT = Mathx.InverseLerp(Rules.FtlEffects.CropTime.Min, Rules.FtlEffects.CropTime.Max, _ftlEffect * (float)Rules.FtlEffects.TotalDuration);
					Direction ftlDirection = _worldJumpDirection - (float)Ship.Rotation;
					App.Graphics.StencilBufferMode = new StencilBufferMode(0, 1, 1, StencilComparison.AlwaysPass, StencilModification.Zero);
					RotRect rr = ((RotRect)boundingCircle2.Inflate(1f).BoundingRect).RotateAroundCenter(ftlDirection);
					rr.Width *= cropT;
					App.Graphics.Draw<Quad>(new Quad(rr));
					App.Graphics.StencilBufferMode = new StencilBufferMode(0, 1, 1, StencilComparison.AlwaysPass, StencilModification.ReplaceWithReference);
					RotRect rr2 = ((RotRect)boundingCircle2.Inflate(1f).BoundingRect).RotateAroundCenter(ftlDirection);
					rr2.Left += rr2.Width * cropT;
					App.Graphics.Draw<Quad>(new Quad(rr2));
					App.Graphics.StencilBufferMode = new StencilBufferMode(1, 0, 1, StencilComparison.Equal, StencilModification.None);
					App.Graphics.ChannelWriteMask = oldWriteMask;
				}
			}
			switch (stage)
			{
			case ShipRenderStage.Lowest:
				DrawStage(Rules.LowestRenderLayers, Sim.Rendering.StencilTarget, Sim.Rendering.NormalsTarget, Sim.Rendering.DiffuseTarget, Sim.Rendering.LightBuffer, null, RoofOpacity, suppressIndicators);
				break;
			case ShipRenderStage.Low:
				DrawStage(Rules.LowRenderLayers, Sim.Rendering.StencilTarget, Sim.Rendering.NormalsTarget, Sim.Rendering.DiffuseTarget, Sim.Rendering.LightBuffer, Sim.Rendering.RoofDecalsTarget, RoofOpacity, suppressIndicators);
				break;
			case ShipRenderStage.Middle:
				DrawStage(Rules.MiddleRenderLayers, Sim.Rendering.StencilTarget, Sim.Rendering.NormalsTarget, Sim.Rendering.DiffuseTarget, Sim.Rendering.LightBuffer, Sim.Rendering.RoofDecalsTarget, RoofOpacity, suppressIndicators);
				break;
			case ShipRenderStage.Crew:
				DrawCrew();
				break;
			case ShipRenderStage.High:
			{
				float targetRoofOpacity = GetTargetRoofOpacity();
				if (targetRoofOpacity > RoofOpacity)
				{
					RoofOpacity = Mathx.MoveToward(RoofOpacity, targetRoofOpacity, App.Clock.DeltaTime / Rules.Roofs.RoofFadeInDuration);
				}
				else
				{
					RoofOpacity = Mathx.MoveToward(RoofOpacity, targetRoofOpacity, App.Clock.DeltaTime / Rules.Roofs.RoofFadeOutDuration);
				}
				DrawStage(Rules.HighRenderLayers, Sim.Rendering.StencilTarget, Sim.Rendering.NormalsTarget, Sim.Rendering.DiffuseTarget, Sim.Rendering.LightBuffer, (RoofOpacity > 0f) ? Sim.Rendering.RoofDecalsTarget : null, RoofOpacity, suppressIndicators);
				break;
			}
			case ShipRenderStage.Highest:
				DrawStage(Rules.HighestRenderLayers, Sim.Rendering.StencilTarget, Sim.Rendering.NormalsTarget, Sim.Rendering.DiffuseTarget, Sim.Rendering.LightBuffer, null, RoofOpacity, suppressIndicators);
				break;
			case ShipRenderStage.Indicators:
				if (!suppressIndicators && Settings.ShowOnShipIndicators && Ship.IsViewableByLocalPlayer && (Game == null || Game.Gui.RootWidget.SelfActive))
				{
					Indicators.Draw();
				}
				break;
			default:
				throw new NotSupportedException($"Unknown ShipRenderStage '{stage}'.");
			}
			if (!hasStencil)
			{
				return;
			}
			boundingCircle = Ship.Parts.BoundingCircle;
			if (boundingCircle.HasValue)
			{
				Circle boundingCircle3 = boundingCircle.GetValueOrDefault();
				App.Graphics.StencilBufferMode = StencilBufferMode.Disabled;
				if (stage == ShipRenderStage.High)
				{
					App.Graphics.StencilBufferMode = new StencilBufferMode(1, 0, 1, StencilComparison.NotEqual, StencilModification.None);
					Direction ftlDirection2 = _worldJumpDirection - (float)Ship.Rotation;
					float warpT = ((_ftlEffect * (float)Rules.FtlEffects.TotalDuration < Rules.FtlEffects.WarpEffectIn.Max) ? Mathx.InverseLerp(Rules.FtlEffects.WarpEffectIn.Min, Rules.FtlEffects.WarpEffectIn.Max, _ftlEffect * (float)Rules.FtlEffects.TotalDuration) : Mathx.InverseLerp(Rules.FtlEffects.WarpEffectOut.Max, Rules.FtlEffects.WarpEffectOut.Min, _ftlEffect * (float)Rules.FtlEffects.TotalDuration));
					App.Graphics.SetTexture(ShaderConstantIDs.FtlBackground, BackBuffer.Capture(1150, Sim.Rendering.IsRenderingMiniview));
					App.Graphics.SetTexture(ShaderConstantIDs.WarpTexture, Rules.FtlEffects.WarpEffectTexture);
					DrawLocalShipGhost(new Color(1f, 1f, 1f, warpT), Rules.FtlEffects.WarpEffectShader);
					float t = (_ftlEffect * (float)Rules.FtlEffects.TotalDuration - Rules.FtlEffects.CropTime.Min) / (Rules.FtlEffects.CropTime.Max - Rules.FtlEffects.CropTime.Min);
					Rect r = boundingCircle3.Inflate(1f).BoundingRect;
					App.Graphics.SetFloat(ShaderConstantIDs.CropLoc, r.X + r.Width * t);
					App.Graphics.SetFloat(ShaderConstantIDs.CropShipSize, r.Width);
					App.Graphics.SetVector2(ShaderConstantIDs.JumpDirNormal, Vector2.FromAngle(ftlDirection2));
					Color c = Rules.FtlEffects.LightSpeedEffectColor;
					c.A *= 1f - _ftlEffect.Squared();
					DrawLocalShipGhost(c, Rules.FtlEffects.LightSpeedEffectShader, Rules.FtlEffects.LightSpeedEffectBlendMode);
					App.Graphics.StencilBufferMode = StencilBufferMode.Disabled;
					float cropT2 = Mathx.InverseLerp(Rules.FtlEffects.CropTime.Min, Rules.FtlEffects.CropTime.Max, _ftlEffect * (float)Rules.FtlEffects.TotalDuration);
					Circle c2 = Ship.Parts.BoundingCircle.Value.Inflate(1f);
					Vector2 center = new Vector2(c2.Center.X - c2.Radius + cropT2 * c2.Radius * 2f, c2.Center.Y).RotateAround(in c2.Center, ftlDirection2);
					float pulse = Mathx.Wave(Sim.Clock.Time, Rules.FtlEffects.CropPulseInterval);
					float f = cropT2 * 2f - 1f;
					float s = Mathx.Sqrt(1f - f * f);
					Vector2 sizeFactor = Rules.FtlEffects.CropSizeFactor;
					sizeFactor.X += pulse * Rules.FtlEffects.CropWidthPulse;
					sizeFactor.Y += pulse * Rules.FtlEffects.CropHeightPulse;
					Rect r2 = Rect.CenteredOn(in center, sizeFactor * s * new Vector2(Ship.Parts.GetLocalConvexHullWidth(ftlDirection2), Ship.Parts.GetLocalConvexHullWidth(ftlDirection2 + Angle.Ninety)));
					Color col = Rules.FtlEffects.CropSprite.VertexColor;
					col.A += pulse * Rules.FtlEffects.CropAlphaPulse;
					col.A *= Mathx.InverseLerp(Rules.FtlEffects.CropZeroAlphaSize, Rules.FtlEffects.CropFullAlphaSize, 1f - Mathx.Abs(f));
					App.Graphics.SetToMaterial(Rules.FtlEffects.CropSprite);
					App.Graphics.Draw<Quad>(new Quad(r2, ftlDirection2, col, Rules.FtlEffects.CropSprite.UVRect));
				}
			}
		}
	}

	/// <summary>
	/// Called when this ship isn't in view this frame but was last frame.
	/// </summary>
	public void OnNowNotInView()
	{
		HiddenAlpha = null;
	}

	/// <summary>
	/// Returns the icon for this ship matching the specified type and resolution.
	/// </summary>
	public Texture GetIcon(ShipIconType type, IntVector2 resolution)
	{
		if (!_icons.TryGetValue(type, out IconInfo info))
		{
			_icons.Add(type, info = new IconInfo());
		}
		RefreshIcon(info, resolution);
		return info.Icon;
	}

	/// <summary>
	/// Draws an icon for this ship at the specified location.
	/// </summary>
	public void DrawIcon(ShipIconType type, IntVector2 resolution, RotRect rr, Color color, Shader? shaderOverride = null)
	{
		if (Ship.Parts.Count != 0)
		{
			Texture icon = GetIcon(type, resolution);
			App.Graphics.SetToMaterial(icon);
			if (shaderOverride != null)
			{
				App.Graphics.Shader = shaderOverride;
			}
			Vector2 size = rr.Size / GameApp.Rules.Game.GameGui.ObjectIndicators.ShipIconGlowShipScale;
			rr = RotRect.CenteredOn(rr.Center, in size, rr.Rotation);
			App.Graphics.Draw<Quad>(new Quad(rr, color, icon.SourceUVRect));
		}
	}

	/// <summary>
	/// Draws an icon for this ship at the specified location.
	/// </summary>
	public void DrawIcon(ShipIconType type, IntVector2 resolution, Rect r, Direction rot, Color color, Shader? shaderOverride = null)
	{
		DrawIcon(type, resolution, r.RotateAroundCenter(rot), color, shaderOverride);
	}

	/// <summary>
	/// Draws the ship in world space as a single "ghost" color.
	/// </summary>
	public void DrawShipGhost(Vector2 location, Direction rotation, Color color, float scale = 1f, Vector2? customCenterOffset = null, Shader? shaderOverride = null)
	{
		if (Ship.Parts.Count == 0)
		{
			return;
		}
		Vector2 centerOffset = customCenterOffset ?? Ship.LocalCenter;
		using (App.Graphics.PushTransformMultiply(Matrix.Translation(in location) * Matrix.RotationZ(rotation) * Matrix.Scaling(Ship.Scale * scale) * Matrix.Translation(-centerOffset)))
		{
			DrawLocalShipGhost(color, shaderOverride);
		}
	}

	/// <summary>
	/// Draws the ship in local space as a single "ghost" color.
	/// </summary>
	public void DrawLocalShipGhost(Color color, Shader? shaderOverride = null, TargetBlendMode? blendModeOverride = null)
	{
		if (Ship.Parts.Count != 0)
		{
			RefreshGeometry();
			int count = Rules.LowestRenderLayers.Count;
			for (int i = 0; i < count; i++)
			{
				DrawGhostLayer(color, Rules.LowestRenderLayers[i], shaderOverride, blendModeOverride);
			}
			count = Rules.LowRenderLayers.Count;
			for (int j = 0; j < count; j++)
			{
				DrawGhostLayer(color, Rules.LowRenderLayers[j], shaderOverride, blendModeOverride);
			}
			count = Rules.MiddleRenderLayers.Count;
			for (int k = 0; k < count; k++)
			{
				DrawGhostLayer(color, Rules.MiddleRenderLayers[k], shaderOverride, blendModeOverride);
			}
			count = Rules.HighRenderLayers.Count;
			for (int l = 0; l < count; l++)
			{
				DrawGhostLayer(color, Rules.HighRenderLayers[l], shaderOverride, blendModeOverride);
			}
			count = Rules.HighestRenderLayers.Count;
			for (int m = 0; m < count; m++)
			{
				DrawGhostLayer(color, Rules.HighestRenderLayers[m], shaderOverride, blendModeOverride);
			}
		}
	}

	/// <summary>
	/// Captures a screenshot of this ship into the specified render target.
	/// </summary>
	public void CaptureScreenShot(RenderTarget rt, bool showRoof)
	{
		if (rt == null)
		{
			throw new ArgumentNullException("rt");
		}
		RefreshGeometry();
		int targetWidth = rt.SourceSize.X;
		int targetHeight = rt.SourceSize.Y;
		Rect rect = ((Rect)(Ship.Parts.BoundingRect ?? IntRect.Zero)).Inflate(3f, 3f);
		float viewScale = Mathx.Min((float)targetWidth / rect.Width, (float)targetHeight / rect.Height);
		using (App.Graphics.BeginDraw())
		{
			IntRect? oldViewport = App.Graphics.Viewport;
			using (App.Graphics.PushTransform())
			{
				using (App.Graphics.PushClipper())
				{
					using (App.Graphics.PushRenderTarget())
					{
						App.Graphics.Transform = Matrix.Scaling(2f / (float)targetWidth * viewScale, -2f / (float)targetHeight * viewScale) * Matrix.Translation(-rect.Center);
						App.Graphics.Viewport = new IntRect(0, 0, targetWidth, targetHeight);
						App.Graphics.Clipper = null;
						App.Graphics.SetMatrix(ShaderConstantIDs.InvShipRotMatrix, Matrix.Identity);
						using RenderTarget stencilTarget = App.Graphics.CreateRenderTarget(rt.SourceSize);
						App.Graphics.RenderTarget = stencilTarget;
						App.Graphics.Clear(Color.Zero, 1f, 0);
						using RenderTarget normalsTarget = App.Graphics.CreateRenderTarget(rt.SourceSize);
						App.Graphics.RenderTarget = normalsTarget;
						App.Graphics.Clear(new Color(0.5f, 0.5f, 0.5f, 0f), 1f, 0);
						using RenderTarget diffuseTarget = App.Graphics.CreateRenderTarget(rt.SourceSize);
						App.Graphics.RenderTarget = diffuseTarget;
						App.Graphics.Clear();
						using RenderTarget lightBuffer = App.Graphics.CreateRenderTarget(rt.SourceSize);
						App.Graphics.RenderTarget = lightBuffer;
						App.Graphics.Clear();
						using RenderTarget roofDecalsTarget = App.Graphics.CreateRenderTarget(rt.SourceSize);
						App.Graphics.RenderTarget = roofDecalsTarget;
						App.Graphics.Clear(Color.Zero, 1f, 0);
						App.Graphics.RenderTarget = rt;
						App.Graphics.Clear(Color.Zero, 1f, 0);
						App.Graphics.SetTexture(ShaderConstantIDs.StencilTarget, stencilTarget);
						App.Graphics.SetTexture(ShaderConstantIDs.NormalsTarget, normalsTarget);
						App.Graphics.SetTexture(ShaderConstantIDs.DiffuseTarget, diffuseTarget);
						App.Graphics.SetTexture(ShaderConstantIDs.RoofDecalsTarget, roofDecalsTarget);
						float roofOpacity = (showRoof ? 1 : 0);
						DrawStage(Rules.LowestRenderLayers, stencilTarget, normalsTarget, diffuseTarget, lightBuffer, null, roofOpacity, suppressIndicators: true, Color.White);
						DrawStage(Rules.LowRenderLayers, stencilTarget, normalsTarget, diffuseTarget, lightBuffer, roofDecalsTarget, roofOpacity, suppressIndicators: true, Color.White);
						DrawStage(Rules.MiddleRenderLayers, stencilTarget, normalsTarget, diffuseTarget, lightBuffer, roofDecalsTarget, roofOpacity, suppressIndicators: true, Color.White);
						DrawCrew(Color.White);
						DrawStage(Rules.HighRenderLayers, stencilTarget, normalsTarget, diffuseTarget, lightBuffer, showRoof ? roofDecalsTarget : null, roofOpacity, suppressIndicators: true, Color.White);
						DrawStage(Rules.HighestRenderLayers, stencilTarget, normalsTarget, diffuseTarget, lightBuffer, null, roofOpacity, suppressIndicators: true, Color.White);
						App.Graphics.SetToMaterial(lightBuffer);
						App.Graphics.TargetBlendMode = new TargetBlendMode(BlendFactor.InverseDestColor, BlendFactor.One, BlendOperator.Add, BlendFactor.Zero, BlendFactor.One, BlendOperator.Add);
						App.Graphics.Shader = GameApp.Rules.LightBufferShader;
						using (App.Graphics.PushTransform(Matrix.ProjectionOrthographic(1f, 1f)))
						{
							App.Graphics.Draw<Quad>(new Quad(new Rect(0f, 0f, 1f, 1f)));
						}
						App.Graphics.Texture = null;
						App.Graphics.SetTexture(ShaderConstantIDs.StencilTarget, null);
						App.Graphics.SetTexture(ShaderConstantIDs.RoofDecalsTarget, null);
					}
				}
			}
			App.Graphics.Viewport = oldViewport;
		}
	}

	/// <summary>
	/// Captures a screenshot of this ship into a texture of the specified size and returns it.
	/// </summary>
	public Texture CaptureScreenShot(IntVector2 imageSize, bool showRoof)
	{
		RenderTarget rt = App.Graphics.CreateRenderTarget(imageSize);
		CaptureScreenShot(rt, showRoof);
		return rt;
	}

	/// <summary>
	/// Captures a full-size screenshot of this ship into a texture and returns it.
	/// </summary>
	public Texture CaptureFullSizeScreenShot(bool showRoof)
	{
		Rect rect = ((Rect)(Ship.Parts.BoundingRect ?? IntRect.Zero)).Inflate(3f, 3f);
		rect.Location *= Ship.Scale;
		rect.Size *= Ship.Scale;
		IntVector2 imageSize = (IntVector2)ILSpyHelper_AsRefReadOnly(rect.Size) * 64;
		imageSize.X = Mathx.Min(imageSize.X, App.Graphics.Capabilities.MaxTextureSize.X);
		imageSize.Y = Mathx.Min(imageSize.Y, App.Graphics.Capabilities.MaxTextureSize.Y);
		return CaptureScreenShot(imageSize, showRoof);
		static ref readonly T ILSpyHelper_AsRefReadOnly<T>(in T temp)
		{
			//ILSpy generated this function to help ensure overload resolution can pick the overload using 'in'
			return ref temp;
		}
	}

	/// <summary>
	/// Registers the specified object as one needing its render geometry refreshed before this ship renders itself.
	/// Once the object is refreshed, it will need to be re-registered.
	/// </summary>
	/// <returns>True if the object was not already registered to be refreshed.</returns>
	public bool RegisterGeometryRefresh(IGeometryRefreshable toRefresh)
	{
		return _geometryRefreshes.Add(toRefresh);
	}

	/// <summary>
	/// Unregisters the specified object so that its geometry will no longer be refreshed.
	/// </summary>
	/// <returns>True if the object was indeed registered to be refreshed.</returns>
	public bool UnregisterGeometryRefresh(IGeometryRefreshable toRefresh)
	{
		return _geometryRefreshes.Remove(toRefresh);
	}

	/// <summary>
	/// Refreshes the geometry of all objects needing a refresh.
	/// This will typically be called automatically, but there may be times when you want to call it manually for performance reasons.
	/// </summary>
	public void RefreshGeometry()
	{
		foreach (IGeometryRefreshable toRefresh in _geometryRefreshes)
		{
			toRefresh.RefreshGeometry(Ship);
		}
		_geometryRefreshes.Clear();
	}

	/// <summary>
	/// Should be called before this ship will be rendered.
	/// </summary>
	public void OnWillRender()
	{
		RefreshGeometry();
	}

	/// <summary>
	/// Allocates crew and resource quads for the specified crew, returning the index of the first allocated quad.
	/// </summary>
	public int AllocCrewQuads(ShipCrew crew)
	{
		if (crew == null)
		{
			throw new ArgumentNullException("crew");
		}
		int startIndex = CrewQuadsStatic.Count;
		_crewByStartIndex.Add(startIndex, crew);
		CrewQuadsStatic.Add(default);
		CrewQuadsStatic.Add(default);
		CrewQuadsDynamic.Add(default);
		CrewQuadsDynamic.Add(default);
		return startIndex;
	}

	/// <summary>
	/// Releases the crew and resource quads at the specified index.
	/// </summary>
	public void ReleaseCrewQuads(int startIndex)
	{
		int lastCrewStartIndex = CrewQuadsStatic.Count - 2;
		if (startIndex < lastCrewStartIndex)
		{
			for (int i = 0; i < 2; i++)
			{
				CrewQuadsStatic[startIndex + i] = CrewQuadsStatic[lastCrewStartIndex + i];
				CrewQuadsDynamic[startIndex + i] = CrewQuadsDynamic[lastCrewStartIndex + i];
			}
			ShipCrew c = _crewByStartIndex[lastCrewStartIndex];
			_crewByStartIndex[startIndex] = c;
			_crewByStartIndex.Remove(lastCrewStartIndex);
			c.OnNewQuadsStartIndex(startIndex);
		}
		else
		{
			_crewByStartIndex.Remove(startIndex);
		}
		CrewQuadsStatic.RemoveRange(lastCrewStartIndex, 2);
		CrewQuadsDynamic.RemoveRange(lastCrewStartIndex, 2);
	}

	/// <summary>
	/// Animates this ship jumping out of the current sector.
	/// </summary>
	public async Task AnimateFtlJumpOut(Direction worldJumpDirection, Ship? gateShip = null, float? forceDelay = null)
	{
		if (Sim == null)
		{
			throw new InvalidOperationException("Sim is null.");
		}
		_ftlEffect = 0f;
		_worldJumpDirection = worldJumpDirection + Angle.OneEighty;
		Time delay = (forceDelay.HasValue ? ((Time)forceDelay.Value) : App.Rand.Time(Rules.FtlEffects.JumpOutDelay));
		await Sim.Clock.UntilElapsed(delay);
		if (Sim == null)
		{
			return;
		}
		Vector2 effectsLoc = Ship.WorldBoundingCircle.ClampPoint(Sim.Camera.WorldLocation);
		MultiMediaEffectNode fx = MultiMediaEffectNode.Alloc(Rules.FtlEffects.JumpOutMediaEffects, Sim, effectsLoc, Ship.Rotation, Ship.WorldUniformScale);
		fx.Parameters.FrameOfReference = Ship.Physics.Body.LinearVelocity;
		fx.Parameters.WorldVelocity = fx.Parameters.FrameOfReference;
		fx.PlayOneShot();
		if (gateShip != null)
		{
			foreach (FtlDrive ftl in Ship.Ftl)
			{
				ftl.PlayJumpOutMediaEffects(gateShip);
			}
		}
		while (_ftlEffect < 1f)
		{
			_ftlEffect = Mathx.Min(_ftlEffect + Sim.Clock.DeltaTime / Rules.FtlEffects.TotalDuration, 1f);
			await Sim.UntilAfterUpdate();
			if (Sim == null)
			{
				_ftlEffect = 1f;
				break;
			}
		}
	}

	/// <summary>
	/// Animates this ship jumping in to the current sector.
	/// </summary>
	public async Task AnimateFtlJumpIn(Direction worldJumpDirection, Ship? gateShip = null, bool playIntroAudio = false)
	{
		if (Sim == null)
		{
			throw new InvalidOperationException("Sim is null.");
		}
		_ftlEffect = 1f;
		_worldJumpDirection = worldJumpDirection;
		Time delay = App.Rand.Time(Rules.FtlEffects.JumpInDelay);
		await Sim.Clock.UntilElapsed(delay);
		if (Sim == null)
		{
			_ftlEffect = 0f;
			return;
		}
		if (playIntroAudio)
		{
			App.Audio.Play(GameApp.Rules.Menus.LogoShipFlyInSound, AudioGroups.Interface);
		}
		Vector2 effectsLoc = Ship.WorldBoundingCircle.ClampPoint(Sim.Camera.WorldLocation);
		MultiMediaEffectNode fx = MultiMediaEffectNode.Alloc(Rules.FtlEffects.JumpInMediaEffects, Sim, effectsLoc, Ship.Rotation, Ship.WorldUniformScale);
		fx.Parameters.FrameOfReference = Ship.Physics.Body.LinearVelocity;
		fx.Parameters.WorldVelocity = fx.Parameters.FrameOfReference;
		fx.PlayOneShot();
		if (gateShip != null)
		{
			foreach (FtlDrive ftl in Ship.Ftl)
			{
				ftl.PlayJumpInMediaEffects(gateShip);
			}
		}
		while (_ftlEffect > 0f)
		{
			_ftlEffect = Mathx.Max(_ftlEffect - Sim.Clock.DeltaTime / Rules.FtlEffects.TotalDuration, 0f);
			await Sim.UntilAfterUpdate();
			if (Sim == null)
			{
				_ftlEffect = 0f;
				break;
			}
		}
	}

	/// <summary>
	/// Queues the specified callback to be called once immediately before the next crew draw operation.
	/// </summary>
	public void EnqueueOneTimePreCrewDrawCallback(Action callback)
	{
		_preCrewDrawCallbacks.Enqueue(callback);
	}

	/// <summary>
	/// Called when this SceneComponent has been activated.
	/// This method will be called before events are fired.
	/// </summary>
	protected override void OnComponentActivated()
	{
		Ship.WorldTransformChanged += OnWorldTransformChanged;
		Ship.Parts.PartAdded += OnPartsChanged;
		Ship.Parts.PartRemoved += OnPartsChanged;
		RoofOpacity = GetTargetRoofOpacity();
	}

	/// <summary>
	/// Called when this SceneComponent has been deactivated.
	/// This method will be called before events are fired.
	/// </summary>
	protected override void OnComponentDeactivated()
	{
		Ship.WorldTransformChanged -= OnWorldTransformChanged;
		Ship.Parts.PartAdded -= OnPartsChanged;
		Ship.Parts.PartRemoved -= OnPartsChanged;
	}

	/// <summary>
	/// Called when the ship's world transform has changed.
	/// </summary>
	private void OnWorldTransformChanged(object? sender, EventArgs e)
	{
		SetNeedsReBound();
	}

	/// <summary>
	/// Called when a part is added or removed from the ship.
	/// </summary>
	private void OnPartsChanged(Part part)
	{
		SetNeedsReBound();
	}

	/// <summary>
	/// Returns the target roof opacity depending on whether the player has toggled roof visibility and
	/// whether this ship is selected.
	/// </summary>
	private float GetTargetRoofOpacity()
	{
		if (Sim.Rendering.ForceShowRoofs.TryGetValue(Ship, out var force))
		{
			return force ? 1 : 0;
		}
		if (Game != null)
		{
			bool? flag = Ship.SpecialSightProvider?.ShowInterior();
			if (flag.HasValue)
			{
				bool show = flag == true;
				return (!show) ? 1 : 0;
			}
		}
		if (Game != null && !Game.Gui.ShipGui.HasOpenToolbox && Sim.PlayerInput.GetShipUnderCursor() == Ship && Inputs.View.HideShipRoofUnderCursor.IsDown)
		{
			return 0f;
		}
		if (Sim.Rendering.ShowRoofs || !Ship.IsSelected)
		{
			return 1f;
		}
		return 0f;
	}

	/// <summary>
	/// Draws the lower stage of the ship.
	/// </summary>
	private void DrawStage(List<ShipRenderLayerRules> layers, RenderTarget? stencilTarget, RenderTarget? normalsTarget, RenderTarget? diffuseTarget, RenderTarget? lightBuffer, RenderTarget? roofDecalsTarget, float roofOpacity, bool suppressIndicators, Color? overrideColorFactor = null)
	{
		Vector3 lightNormal = Sim?.Rendering.GetLightNormal(Ship.WorldCenter, useStandardLightHeight: true) ?? SimRoot.DefaultLightNormal;
		if (Sim != null)
		{
			lightNormal.XY = lightNormal.XY.RotateAroundOrigin(0f - (float)(Sim.Rendering.IsRenderingMiniview ? Game.Gui.Miniview.Camera.Node : Sim.Camera).WorldRotation);
		}
		App.Graphics.SetVector3(ShaderConstantIDs.LightNormal, lightNormal);
		App.Graphics.SetVector4(ShaderConstantIDs.ShipBounds, GetShipBoundsConstant());
		Color shipColorFactor = overrideColorFactor ?? Sim?.Overlays.GetShipColorFactor(Ship, HiddenAlpha ?? 1f) ?? Color.White;
		if (roofDecalsTarget != null)
		{
			SetupRoofRendering(roofDecalsTarget);
		}
		int count = layers.Count;
		for (int i = 0; i < count; i++)
		{
			DrawLayer(layers[i], stencilTarget, normalsTarget, diffuseTarget, lightBuffer, shipColorFactor, roofOpacity, suppressIndicators);
		}
	}

	/// <summary>
	/// Draws the ship's crew.
	/// </summary>
	private void DrawCrew(Color? overrideColorFactor = null)
	{
		while (_preCrewDrawCallbacks.Count > 0)
		{
			_preCrewDrawCallbacks.Dequeue()();
		}
		App.Graphics.SetToMaterial(GameApp.Rules.Crew.ShipCrewAtlasMaterial);
		Color shipColorFactor = overrideColorFactor ?? Sim?.Overlays.GetShipColorFactor(Ship, HiddenAlpha ?? 1f) ?? Color.White;
		GraphicsManager graphics = App.Graphics;
		graphics.Color *= shipColorFactor;
		App.Graphics.SetFloat(ShaderConstantIDs.CrewTime, (float)Ship.Crew.InterpolatedCrewTime);
		App.Graphics.DrawInterleaved(CrewQuadsStatic.InternalArray, CrewQuadsDynamic.InternalArray, 0, CrewQuadsStatic.Count);
	}

	/// <summary>
	/// Prepares for potential roof rendering.
	/// </summary>
	private void SetupRoofRendering(RenderTarget roofDecalsTarget)
	{
		App.Graphics.SetFloat(ShaderConstantIDs.RoofBaseAlpha, Ship.Metadata.RoofBaseColor.A);
		App.Graphics.SetTexture(ShaderConstantIDs.RoofBaseTexture, Ship.Metadata.RoofBaseTexture);
		GraphicsManager graphics = App.Graphics;
		ShaderConstantID roofBaseTextureScale = ShaderConstantIDs.RoofBaseTextureScale;
		IntVector2? intVector = Ship.Metadata.RoofBaseTexture?.ActualSize;
		Vector2? vector = (intVector.HasValue ? new Vector2?(intVector.GetValueOrDefault()) : ((Vector2?)null));
		Vector2 denominator = Rules.Roofs.RoofTextureSizePerTile;
		graphics.SetVector2(roofBaseTextureScale, (vector.HasValue ? new Vector2?(vector.GetValueOrDefault() / denominator) : ((Vector2?)null)) ?? Vector2.Zero);
		RenderTarget oldRenderTarget = App.Graphics.RenderTarget;
		IntRect? oldViewport = App.Graphics.Viewport;
		StencilBufferMode oldStencil = App.Graphics.StencilBufferMode;
		App.Graphics.SetTexture(ShaderConstantIDs.RoofDecalsTarget, null);
		App.Graphics.RenderTarget = roofDecalsTarget;
		App.Graphics.Viewport = null;
		Color clearColor = Ship.Metadata.RoofBaseColor;
		clearColor.A = 1f;
		App.Graphics.Clear(clearColor, 1f, 0);
		App.Graphics.StencilBufferMode = StencilBufferMode.Disabled;
		if (Rules.Roofs.AtlasTextures != null)
		{
			App.Graphics.SetToMaterial(null);
			App.Graphics.Shader = Rules.Roofs.DecalsShader;
			for (int layer = 0; layer < _decalLayerQuads.Length; layer++)
			{
				Color color = Ship.Metadata.RoofDecalColors[layer];
				if (!(color.A > 0f))
				{
					continue;
				}
				PrimitiveManager<Quad>[] quads = _decalLayerQuads[layer];
				for (int i = 0; i < quads.Length; i++)
				{
					PrimitiveManager<Quad> pm = quads[i];
					if (pm.Count > 0)
					{
						App.Graphics.Texture = Rules.Roofs.AtlasTextures[i];
						App.Graphics.Color = color;
						pm.Draw(App.Graphics);
					}
				}
			}
		}
		App.Graphics.RenderTarget = oldRenderTarget;
		App.Graphics.Viewport = oldViewport;
		App.Graphics.StencilBufferMode = oldStencil;
		App.Graphics.SetTexture(ShaderConstantIDs.RoofDecalsTarget, roofDecalsTarget);
	}

	/// <summary>
	/// Returns the Vector4 shader constant that identifies the ship's bounding rect.
	/// </summary>
	private Vector4 GetShipBoundsConstant()
	{
		Rect bounds = Ship.Parts.BoundingRect ?? IntRect.Zero;
		return new Vector4(bounds.Left, bounds.Top, bounds.Right, bounds.Bottom);
	}

	/// <summary>
	/// Draws the specified layer to the screen.
	/// </summary>
	private void DrawLayer(ShipRenderLayerRules srlr, RenderTarget? stencilTarget, RenderTarget? normalsTarget, RenderTarget? diffuseTarget, RenderTarget? lightBuffer, Color shipColorFactor, float roofOpacity, bool suppressIndicators)
	{
		if ((srlr.DrawForLocalPlayerOnly && Game != null && !Ship.IsViewableByLocalPlayer) || (srlr.DrawWithFancyLightingOnly && !Settings.FancyLighting) || (srlr.IsIndicators && (suppressIndicators || !Settings.ShowOnShipIndicators || (Game != null && !Game.Gui.RootWidget.SelfActive))) || !_layersByRules.TryGetValue(srlr, out AtlasQuadManager aqm) || aqm.Count <= 0 || shipColorFactor.A <= 0f)
		{
			return;
		}
		if (srlr.IsRoof)
		{
			if (roofOpacity <= 0f)
			{
				return;
			}
			App.Graphics.SetFloat(ShaderConstantIDs.RoofOpacity, roofOpacity);
		}
		else
		{
			App.Graphics.SetFloat(ShaderConstantIDs.RoofOpacity, 1f);
		}
		RenderTarget oldRenderTarget = App.Graphics.RenderTarget;
		IntRect? oldViewport = App.Graphics.Viewport;
		bool restoreOld = false;
		if (srlr.StencilMaterial != null && stencilTarget != null)
		{
			_DrawToTarget(srlr.StencilMaterial, stencilTarget, ShaderConstantIDs.StencilTarget);
		}
		if (srlr.DiffuseMaterial != null && diffuseTarget != null)
		{
			_DrawToTarget(srlr.DiffuseMaterial, diffuseTarget, ShaderConstantIDs.DiffuseTarget);
		}
		if (srlr.NormalsMaterial != null && normalsTarget != null)
		{
			_DrawToTarget(srlr.NormalsMaterial, normalsTarget, ShaderConstantIDs.NormalsTarget);
		}
		if (srlr.LightMaterial != null && lightBuffer != null)
		{
			_DrawToTarget(srlr.LightMaterial, lightBuffer, null);
		}
		if (restoreOld)
		{
			App.Graphics.RenderTarget = oldRenderTarget;
			App.Graphics.Viewport = oldViewport;
			if (srlr.StencilMaterial != null && stencilTarget != null)
			{
				App.Graphics.SetTexture(ShaderConstantIDs.StencilTarget, stencilTarget);
			}
			if (srlr.DiffuseMaterial != null && diffuseTarget != null)
			{
				App.Graphics.SetTexture(ShaderConstantIDs.DiffuseTarget, diffuseTarget);
			}
			if (srlr.NormalsMaterial != null && normalsTarget != null)
			{
				App.Graphics.SetTexture(ShaderConstantIDs.NormalsTarget, normalsTarget);
			}
		}
		if (srlr.Material != null)
		{
			_Draw(srlr.Material);
		}
		void _Draw(Material mat)
		{
			App.Graphics.SetToMaterial(mat);
			GraphicsManager graphics = App.Graphics;
			graphics.Color *= shipColorFactor;
			aqm.DrawForEachTexture(srlr.AtlasTextures);
		}
		void _DrawToTarget(Material mat, RenderTarget target, ShaderConstantID? scid)
		{
			if (scid.HasValue)
			{
				ShaderConstantID id = scid.GetValueOrDefault();
				App.Graphics.SetTexture(id, null);
			}
			App.Graphics.RenderTarget = target;
			App.Graphics.Viewport = null;
			restoreOld = true;
			_Draw(mat);
		}
	}

	/// <summary>
	/// Draws a ghost of the specified layer to the screen.
	/// </summary>
	private void DrawGhostLayer(Color color, ShipRenderLayerRules rules, Shader? shaderOverride, TargetBlendMode? blendModeOverride)
	{
		if (rules.GhostMaterial != null && _layersByRules.TryGetValue(rules, out AtlasQuadManager aqm) && aqm.Count > 0)
		{
			App.Graphics.SetToMaterial(rules.GhostMaterial);
			if (shaderOverride != null)
			{
				App.Graphics.Shader = shaderOverride;
			}
			if (blendModeOverride.HasValue)
			{
				App.Graphics.TargetBlendMode = blendModeOverride.Value;
			}
			App.Graphics.Color = color;
			aqm.DrawForEachTexture(rules.AtlasTextures);
		}
	}

	/// <summary>
	/// Draws this component onto the screen. By overriding this method, this component will be automatically
	/// inserted into the SceneRoot's BoundedRenderables or UnboundedRenderables containers.
	/// </summary>
	protected override void Draw(SceneViewport viewport, SceneCamera camera, SceneRoot root, RotRect viewRect)
	{
		Sim.Rendering.OnShipInView(this);
		if (Ship.IsWithinSightOfLocalPlayer)
		{
			HiddenAlpha = Mathx.MoveToward(HiddenAlpha ?? 1f, 1f, (float)App.Clock.DeltaTime * Sim.ClockScale.Confirmed / Sim.Rules.ShipHideAlphaTweenDuration);
		}
		else
		{
			HiddenAlpha = Mathx.MoveToward(HiddenAlpha.GetValueOrDefault(), 0f, (float)App.Clock.DeltaTime * Sim.ClockScale.Confirmed / Sim.Rules.ShipHideAlphaTweenDuration);
			if (HiddenAlpha <= 0f)
			{
				return;
			}
		}
		float sqrPixelRadius = viewport.TransformScreenOffsetFromWorld(new Vector2(Ship.WorldBoundingRadius, 0f)).LengthSquared;
		if (!(sqrPixelRadius < 0.0625f))
		{
			OnWillRender();
			Sim.Rendering.ShipLowestStage.QueueRender(this);
			Sim.Rendering.ShipLowerStage.QueueRender(this);
			Sim.Rendering.ShipMiddleStage.QueueRender(this);
			Sim.Rendering.ShipCrewStage.QueueRender(this);
			Sim.Rendering.ShipUpperStage.QueueRender(this);
			Sim.Rendering.ShipHighestStage.QueueRender(this);
			Sim.Rendering.ShipIndicatorsStage.QueueRender(this);
		}
	}

	/// <summary>
	/// Returns the world-relative bounding rect containing the renderable portions of this component.
	/// Returns null if this component should not be rendered.
	/// </summary>
	protected override Rect? GetRenderBounds(SceneViewport viewport, SceneCamera camera, SceneRoot root, RotRect viewRect)
	{
		if (Ship.Parts.BoundingRect.HasValue)
		{
			return Ship.TransformShapeToWorld((Rect)Ship.Parts.BoundingRect.Value).Inflate(3f);
		}
		return null;
	}

	/// <summary>
	/// If necessary, refreshes this ship's icon.
	/// </summary>
	private void RefreshIcon(IconInfo info, IntVector2 resolution)
	{
		uint totalChangeCount = 0u;
		foreach (ShipRenderLayerRules layer in Rules.RenderLayers.Values)
		{
			if (layer.GhostMaterial != null && _layersByRules.TryGetValue(layer, out AtlasQuadManager aqm))
			{
				totalChangeCount += aqm.ChangeCount;
			}
		}
		ObjectIndicatorRules oir = GameApp.Rules.Game.GameGui.ObjectIndicators;
		resolution = (IntVector2)ILSpyHelper_AsRefReadOnly((Vector2)resolution / oir.ShipIconGlowShipScale * 2f);
		if (info.Icon != null && info.Icon.ActualSize == resolution && (totalChangeCount == info.ChangeCount || App.Clock.Time < info.LastChangeTime + 1f))
		{
			return;
		}
		info.ChangeCount = totalChangeCount;
		info.LastChangeTime = App.Clock.Time;
		if (info.Icon == null || info.Icon.ActualSize != resolution)
		{
			info.Icon?.Dispose();
			info.Icon = App.Graphics.CreateRenderTarget(resolution, depthStencil: false, 0);
			info.Icon.SampleMode = TextureSampleMode.Linear;
		}
		IntRect? boundingRect = Ship.Parts.BoundingRect;
		Rect shipBounds = (boundingRect.HasValue ? ((Rect)boundingRect.GetValueOrDefault()) : Rect.Zero);
		float scale = 2f / Mathx.Max(shipBounds.Width, shipBounds.Height) * oir.ShipIconGlowShipScale;
		using (App.Graphics.PushClipper(null))
		{
			using (App.Graphics.PushRenderTarget(info.Icon))
			{
				using (App.Graphics.PushViewport(null))
				{
					StencilBufferMode oldStencil = App.Graphics.StencilBufferMode;
					App.Graphics.StencilBufferMode = StencilBufferMode.Disabled;
					ChannelMask oldChannelMask = App.Graphics.ChannelWriteMask;
					App.Graphics.ChannelWriteMask = ChannelMask.All;
					using (App.Graphics.PushTransform(Matrix.Scaling(scale, 0f - scale) * Matrix.Translation(-shipBounds.Center)))
					{
						App.Graphics.Clear(Color.TransparentWhite, 1f, 0);
						DrawLocalShipGhost(Color.White);
					}
					using (App.Graphics.PushTransform(Matrix.ProjectionOrthographic(1f, 1f)))
					{
						RenderTarget rt = RenderTargetCache.Alloc(resolution);
						App.Graphics.SetToMaterial(rt);
						App.Graphics.Shader = oir.ShipIconGlowShader;
						App.Graphics.TargetBlendMode = TargetBlendMode.ReplaceNoBlend;
						Quad quad = new Quad(new Rect(0f, 0f, 1f, 1f));
						int iterations = (int)Mathx.Ceiling(oir.ShipIconGlowIterations * (float)Mathx.Max(resolution.X, resolution.Y));
						for (int i = 0; i < iterations; i++)
						{
							info.Icon.CopyTo(rt);
							App.Graphics.SetVector2("_direction", new Vector2(oir.ShipIconGlowDisplacement / (float)resolution.X, 0f));
							App.Graphics.Draw(in quad);
							info.Icon.CopyTo(rt);
							App.Graphics.SetVector2("_direction", new Vector2(0f, oir.ShipIconGlowDisplacement / (float)resolution.Y));
							App.Graphics.Draw(in quad);
						}
						App.Graphics.Texture = null;
						RenderTargetCache.Release(rt);
					}
					using (App.Graphics.PushTransform(Matrix.Scaling(scale, 0f - scale) * Matrix.Translation(-shipBounds.Center)))
					{
						DrawLocalShipGhost(Color.White);
					}
					App.Graphics.StencilBufferMode = oldStencil;
					App.Graphics.ChannelWriteMask = oldChannelMask;
				}
			}
		}
		info.Icon.GenerateMipLevels();
		static ref readonly T ILSpyHelper_AsRefReadOnly<T>(in T temp)
		{
			//ILSpy generated this function to help ensure overload resolution can pick the overload using 'in'
			return ref temp;
		}
	}
}
