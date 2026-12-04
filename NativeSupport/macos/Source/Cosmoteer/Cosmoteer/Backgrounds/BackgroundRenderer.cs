using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using Halfling;
using Halfling.Geometry;
using Halfling.Graphics;
using Halfling.Pooling;
using Halfling.Random;
using Halfling.Scene2D;

namespace Cosmoteer.Backgrounds;

/// <summary>
/// Renders the background to the screen.
/// </summary>
internal class BackgroundRenderer : SceneComponent, IDisposable
{
	/// <summary>
	/// Caches state information for a particular background view.
	/// </summary>
	private class StateCache : IDisposable
	{
		public readonly GraphicsArray<BGQuad>?[] Quads;

		public readonly IntRect?[] CurCells;

		public RenderTarget? StaticBackground;

		public StateCache(int objectCount)
		{
			Quads = new GraphicsArray<BGQuad>[objectCount];
			CurCells = new IntRect?[objectCount];
		}

		public void Dispose()
		{
			for (int i = 0; i < Quads.Length; i++)
			{
				Quads[i]?.Dispose();
			}
			StaticBackground?.Dispose();
		}
	}

	private readonly IBackgroundScene? _scene;

	private readonly Dictionary<IntVector2, BackgroundRegion>[] _regions;

	private readonly Texture? _bgTexture;

	private readonly Direction _bgTextureRot;

	private readonly FastRand _rand = new FastRand();

	private readonly ulong _randSeed;

	private StateCache? _mainState;

	private StateCache? _miniviewState;

	/// <summary>
	/// Gets the rules for this BackgroundRenderer.
	/// </summary>
	public BackgroundStyleRules Rules { get; }

	/// <summary>
	/// Gets the BackgroundKey that can be used to recreate this exact background.
	/// </summary>
	public BackgroundKey Key => new BackgroundKey(Rules.ID, _randSeed);

	/// <summary>
	/// Gets or sets the position offset of the background (measured in near-plane coordinates).
	/// </summary>
	public Vector2 Offset { get; set; }

	/// <summary>
	/// Creates a new background renderer component.
	/// </summary>
	public BackgroundRenderer(IBackgroundScene? scene, BackgroundStyleRules rules, ulong seed, int bucket)
	{
		if (rules == null)
		{
			throw new ArgumentNullException("rules");
		}
		_scene = scene;
		_randSeed = seed;
		Rules = rules;
		RenderBucket = bucket;
		RenderLayer = 3;
		_regions = new Dictionary<IntVector2, BackgroundRegion>[rules.Objects.Length];
		for (int i = 0; i < _regions.Length; i++)
		{
			_regions[i] = new Dictionary<IntVector2, BackgroundRegion>();
		}
		if (rules.StaticBackgroundTexture != null)
		{
			_bgTexture = rules.StaticBackgroundTexture.Generate(GameApp.Rules.Game.Backgrounds.StaticBackgroundTextureSize, (uint)seed);
			_bgTexture.UVMode = TextureUVMode.Wrap;
			_bgTextureRot = new FastRand(seed).Direction();
		}
	}

	/// <summary>
	/// Releases the unmanaged video memory allocated by this BackgroundRenderer.
	/// </summary>
	public void Dispose()
	{
		_mainState?.Dispose();
		_miniviewState?.Dispose();
		_bgTexture?.Dispose();
	}

	/// <summary>
	/// Draws this component onto the screen. By overriding this method, this component will be automatically
	/// inserted into the SceneRoot's BoundedRenderables or UnboundedRenderables containers.
	/// </summary>
	protected override void Draw(SceneViewport viewport, SceneCamera camera, SceneRoot root, RotRect viewRect)
	{
		IBackgroundScene scene = _scene;
		StateCache state = ((scene == null || !scene.IsRenderingMiniview) ? InitStateCache(ref _mainState, camera) : InitStateCache(ref _miniviewState, camera));
		if (Settings.AnimateBackgrounds)
		{
			if (state.StaticBackground != null)
			{
				state.StaticBackground.Dispose();
				state.StaticBackground = null;
			}
			DrawBackground(state, viewport, camera, viewRect);
			return;
		}
		if (App.Graphics.UpdateOrCreateFullViewportRenderTarget(ref state.StaticBackground))
		{
			using (App.Graphics.PushRenderTarget(state.StaticBackground))
			{
				using (App.Graphics.PushViewport(null))
				{
					DrawBackground(state, viewport, camera, viewRect);
				}
			}
		}
		using (App.Graphics.PushTransform(Matrix.YFlip))
		{
			App.Graphics.SetToMaterial(state.StaticBackground);
			App.Graphics.Draw<Quad>(new Quad(new Rect(-1f, -1f, 2f, 2f)));
		}
	}

	/// <summary>
	/// Initializes the specified StateCache object.
	/// </summary>
	private StateCache InitStateCache([NotNull] ref StateCache? state, SceneCamera camera)
	{
		return state ?? (state = new StateCache(Rules.Objects.Length));
	}

	/// <summary>
	/// Draws the game background to the current render target.
	/// </summary>
	private void DrawBackground(StateCache state, SceneViewport viewport, SceneCamera camera, RotRect viewRect)
	{
		float camHeight = camera.Node.WorldUniformScale;
		float minScale = _scene?.MinCameraScale ?? 1f;
		float scale = (camHeight + Rules.NearPlaneDistance) / (minScale + Rules.NearPlaneDistance) * minScale;
		Vector2 baseSize = viewport.EffectiveCameraLensSize * scale;
		Direction cameraRot = viewRect.Rotation;
		Vector2 parallaxLoc = camera.Node.WorldLocation / (camHeight + Rules.NearPlaneDistance) + Offset;
		float additionalParallax = Rules.FarPlaneDistance / Rules.NearPlaneDistance;
		for (int objIndex = 0; objIndex < Rules.Objects.Length; objIndex++)
		{
			BackgroundObjectRules objRules = Rules.Objects[objIndex];
			Vector2 rectSize = baseSize * additionalParallax + new Vector2(objRules.MaxSize, objRules.MaxSize);
			float cellsRectSize = Mathx.Max(rectSize.X, rectSize.Y) * 1.5f;
			Rect cellsRect = Rect.CenteredOn(in parallaxLoc, new Vector2(cellsRectSize, cellsRectSize));
			IntRect cells = IntRect.FromEdges((int)Mathx.Floor(cellsRect.Left / Rules.RegionSize.X), (int)Mathx.Floor(cellsRect.Top / Rules.RegionSize.Y), (int)Mathx.Floor(cellsRect.Right / Rules.RegionSize.X), (int)Mathx.Floor(cellsRect.Bottom / Rules.RegionSize.Y));
			IntRect a = cells;
			IntRect? intRect = state.CurCells[objIndex];
			if (intRect.HasValue && !(a != intRect.GetValueOrDefault()))
			{
				continue;
			}
			state.CurCells[objIndex] = cells;
			state.Quads[objIndex]?.Dispose();
			using TempList<BackgroundRegion> regions = TempList<BackgroundRegion>.Alloc();
			int totalQuads = 0;
			for (int y = cells.Top; y <= cells.Bottom; y++)
			{
				for (int x = cells.Left; x <= cells.Right; x++)
				{
					IntVector2 key = new IntVector2(x, y);
					if (!_regions[objIndex].TryGetValue(key, out BackgroundRegion region))
					{
						ulong seed = (ulong)((long)_randSeed + (long)(x + objIndex) * 2147483647L + y);
						_rand.Reseed(seed);
						Rect r = new Rect((float)x * Rules.RegionSize.X, (float)y * Rules.RegionSize.Y, Rules.RegionSize.X, Rules.RegionSize.Y);
						_regions[objIndex].Add(key, region = new BackgroundRegion(objRules, r, _rand, (uint)_randSeed));
					}
					regions.Add(region);
					totalQuads += region.Quads.Length;
				}
			}
			BGQuad[] quads;
			using (TempArray<BGQuad>.AllocMin(Mathx.Pow2Ceiling(totalQuads), out quads))
			{
				int copyIndex = 0;
				for (int i = 0; i < regions.Count; i++)
				{
					BackgroundRegion region2 = regions[i];
					region2.Quads.CopyTo(quads, copyIndex);
					copyIndex += region2.Quads.Length;
				}
				state.Quads[objIndex] = App.Graphics.CreateGraphicsArray(quads, PerformanceMode.Immutable);
				using TempList<IntVector2> toRemove = TempList<IntVector2>.Alloc();
				foreach (IntVector2 cell in _regions[objIndex].Keys)
				{
					if (cell.X < cells.Left - 1 || cell.X > cells.Right + 1 || cell.Y < cells.Top - 1 || cell.Y > cells.Bottom + 1)
					{
						toRemove.Add(cell);
					}
				}
				foreach (IntVector2 cell2 in toRemove)
				{
					_regions[objIndex].Remove(cell2);
				}
			}
		}
		if (Rules.BaseColor.HasValue)
		{
			App.Graphics.Clear(Rules.BaseColor.Value, 1f, 0);
		}
		using (App.Graphics.PushTransform())
		{
			float x2 = 2f / baseSize.X;
			float y2 = -2f / baseSize.Y;
			float p = additionalParallax - 1f;
			Matrix proj = new Matrix(x2, 0f, 0f, 0f, 0f, y2, 0f, 0f, 0f, 0f, 1f, 0f, 0f, 0f, p, 1f);
			App.Graphics.Transform = proj * Matrix.RotationZ(0f - (float)cameraRot) * Matrix.Translation(-parallaxLoc);
			if (_bgTexture != null)
			{
				App.Graphics.SetToMaterial(_bgTexture);
				float size = Mathx.Max(baseSize.X, baseSize.Y) * 2f;
				RotRect r2 = RotRect.CenteredOn(in parallaxLoc, new Vector2(size, size), _bgTextureRot);
				Vector2 uvLoc = parallaxLoc.RotateAroundOrigin(0f - (float)_bgTextureRot) / size * scale;
				float uvSize = 2f * scale;
				Rect uv = Rect.CenteredOn(in uvLoc, new Vector2(uvSize, uvSize));
				App.Graphics.Draw<Quad>(new Quad(r2, uv));
			}
			App.Graphics.SetToMaterial(Rules.Material);
			for (int j = 0; j < Rules.Objects.Length; j++)
			{
				App.Graphics.Draw(state.Quads[j]);
			}
		}
		float dimOpacity = _scene?.BackgroundDimOpacity ?? 0f;
		if (dimOpacity > 0f)
		{
			using (App.Graphics.PushTransform(Matrix.ProjectionOrthographic(1f, 1f)))
			{
				App.Graphics.SetToMaterial(null);
				App.Graphics.Draw<Quad>(new Quad(new Rect(0f, 0f, 1f, 1f), new Color(0f, 0f, 0f, dimOpacity)));
			}
		}
	}
}
