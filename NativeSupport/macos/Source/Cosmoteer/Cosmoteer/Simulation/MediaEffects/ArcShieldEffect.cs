using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using Halfling;
using Halfling.Geometry;
using Halfling.Graphics;
using Halfling.Pooling;
using Halfling.Scene2D;
using Halfling.Timing;

namespace Cosmoteer.Simulation.MediaEffects;

/// <summary>
/// Displays a curved arc shield visual effect at the location of the attached node.
/// </summary>
internal class ArcShieldEffect : MediaEffect
{
	/// <summary>
	/// Batches arc shield visual effects of the same type and parent together into a single draw call.
	/// </summary>
	private class BatchedArcShieldRenderer : SceneComponent, IDisposable
	{
		private readonly ArcShieldEffectRules _rules;

		private readonly List<ArcShieldEffect> _effects = new List<ArcShieldEffect>();

		private GraphicsArray<LocationQuad>? _locQuads;

		private GraphicsArray<UVQuad>? _uvQuads;

		private GraphicsArray<ColorQuad>? _colorQuads;

		private GraphicsArray<PowerLevelQuad>? _powerLevelQuads;

		private GraphicsArray<RandomOffsetsQuad>? _randomOffsetsQuads;

		private Rect? _cachedLocalBounds;

		private readonly EventHandler<EventArgs> _invalidateLocalBounds;

		/// <summary>
		/// Initializes a new Component.
		/// </summary>
		public BatchedArcShieldRenderer(ArcShieldEffectRules rules)
		{
			_rules = rules;
			RenderBucket = rules.Bucket.ToRenderBucket();
			RenderLayer = 8;
			UpdateBucket = 9;
			UpdatingEnabled = false;
			RenderingEnabled = false;
			_invalidateLocalBounds = delegate
			{
				_cachedLocalBounds = null;
			};
		}

		/// <summary>
		/// Releases the unmanaged resources allocated by this BatchedArcShieldRenderer.
		/// </summary>
		public void Dispose()
		{
			_locQuads?.Dispose();
			_uvQuads?.Dispose();
			_colorQuads?.Dispose();
			_powerLevelQuads?.Dispose();
			_randomOffsetsQuads?.Dispose();
		}

		/// <summary>
		/// Adds the specified effect to this batch.
		/// </summary>
		public void AddEffect(ArcShieldEffect effect)
		{
			_effects.Add(effect);
			UpdatingEnabled = true;
			RenderingEnabled = true;
			_cachedLocalBounds = null;
			effect.Node.LocalTransformChanged += _invalidateLocalBounds;
		}

		/// <summary>
		/// Removes the specified effect from this batch.
		/// </summary>
		public void RemoveEffect(ArcShieldEffect effect)
		{
			int index = _effects.IndexOf(effect);
			List<ArcShieldEffect> effects = _effects;
			List<ArcShieldEffect> effects2 = _effects;
			effects[index] = effects2[effects2.Count - 1];
			_effects.RemoveAt(_effects.Count - 1);
			effect._batchQuadIndexRange = default;
			_cachedLocalBounds = null;
			effect.Node.LocalTransformChanged -= _invalidateLocalBounds;
			if (_effects.Count == 0)
			{
				UpdatingEnabled = false;
				RenderingEnabled = false;
				Shrink(0);
			}
		}

		/// <summary>
		/// Updates this component's logic. By overriding this method, this component will be automatically
		/// inserted into the SceneRoot's Updateables collection.
		/// </summary>
		protected override void Update(SceneRoot root)
		{
			TempList<ArcShieldEffect> finishedEffects = null;
			for (int i = 0; i < _effects.Count; i++)
			{
				ArcShieldEffect effect = _effects[i];
				effect.Update(out var finished);
				if (finished)
				{
					if (finishedEffects == null)
					{
						finishedEffects = TempList<ArcShieldEffect>.Alloc();
					}
					finishedEffects.Add(effect);
				}
			}
			if (finishedEffects != null)
			{
				for (int j = 0; j < finishedEffects.Count; j++)
				{
					finishedEffects[j].OnFinished();
				}
			}
			if (_effects.Count > 0)
			{
				SetNeedsReBound();
			}
		}

		/// <summary>
		/// Draws this component onto the screen. By overriding this method, this component will be automatically
		/// inserted into the SceneRoot's BoundedRenderables or UnboundedRenderables containers.
		/// </summary>
		protected override void Draw(SceneViewport viewport, SceneCamera camera, SceneRoot root, RotRect viewRect)
		{
			UpdateQuads();
			App.Graphics.SetToMaterial(_rules.ArcSprite);
			if (root is SimRoot sim && sim.Overlays.BlueprintGraphicsMode == BlueprintGraphicsMode.Full)
			{
				GraphicsManager graphics = App.Graphics;
				graphics.Color *= 1f - sim.Overlays.BlueprintOpacity;
			}
			using (App.Graphics.PushTransformMultiply(Node.WorldTransform))
			{
				App.Graphics.DrawInterleaved(_locQuads, _uvQuads, _colorQuads, _powerLevelQuads, _randomOffsetsQuads, 0, _effects.Count * _rules.ArcSpriteSegments);
			}
		}

		/// <summary>
		/// Updates the effect quads, allocating, freeing, rearranging, and updating as necessary.
		/// </summary>
		[MemberNotNull("_locQuads")]
		[MemberNotNull("_uvQuads")]
		[MemberNotNull("_colorQuads")]
		[MemberNotNull("_powerLevelQuads")]
		[MemberNotNull("_randomOffsetsQuads")]
		private void UpdateQuads()
		{
			int totalQuadCount = _effects.Count * _rules.ArcSpriteSegments;
			EnsureCapacity(ref _locQuads, totalQuadCount);
			EnsureCapacity(ref _uvQuads, totalQuadCount);
			EnsureCapacity(ref _colorQuads, totalQuadCount);
			EnsureCapacity(ref _powerLevelQuads, totalQuadCount);
			EnsureCapacity(ref _randomOffsetsQuads, totalQuadCount);
			for (int i = 0; i < _effects.Count; i++)
			{
				ArcShieldEffect effect = _effects[i];
				float arcFactor = effect.Parameters.ArcFactor;
				Angle arcAngle = _effects[i].Rules.Arc.GetValue(_effects[i].Parameters);
				float arcRadius = _effects[i].Rules.Radius.GetValue(_effects[i].Parameters);
				float uScale = 1f;
				if (_effects[i].Rules.ArcAngleAffectsUVs)
				{
					uScale = arcAngle.ToRadians() * 0.6365f * _effects[i].Rules.UPerNinetyDegrees;
				}
				int expectedSegments = (int)Mathx.Ceiling(arcFactor * (float)_rules.ArcSpriteSegments);
				Range<int> expectedRange = new Range<int>(i * _rules.ArcSpriteSegments, i * _rules.ArcSpriteSegments + expectedSegments);
				Vector2 loc = effect.Node.Location;
				Direction rot = effect.Node.Rotation;
				float time = RootNode.Clock.Time;
				float fadeInT = Mathx.InverseLerp(effect._playingSince, effect._playingSince + _rules.FadeInTime, time);
				float fadeOutT = ((time > effect._fadingOutSince) ? Mathx.InverseLerp(effect._fadingOutSince + _rules.FadeOutTime, effect._fadingOutSince, time) : 1f);
				float powerLevel = effect.Parameters.Intensity;
				Color color = effect.Parameters.Color;
				int curSegments = effect._batchQuadIndexRange.Max - effect._batchQuadIndexRange.Min;
				if (curSegments != expectedSegments)
				{
					effect._batchQuadIndexRange = expectedRange;
					SetQuadLocations(expectedRange, loc, rot, arcFactor, fadeInT, fadeOutT, arcAngle, arcRadius);
					SetQuadUVs(expectedRange, uScale, arcFactor);
					SetQuadColors(expectedRange, fadeInT, fadeOutT, color);
					SetQuadPowerLevels(expectedRange, powerLevel);
					SetQuadRandomOffsets(expectedRange);
					if (expectedSegments < _rules.ArcSpriteSegments)
					{
						ZeroQuadsBeyond(expectedRange);
					}
					effect._prevLoc = loc;
					effect._prevRot = rot;
					effect._prevArcFactor = arcFactor;
					effect._prevArcAngle = arcAngle;
					effect._prevPowerLevel = powerLevel;
					effect._prevFadeInT = fadeInT;
					effect._prevFadeOutT = fadeOutT;
					continue;
				}
				if (expectedRange.Min != effect._batchQuadIndexRange.Min)
				{
					_locQuads.CopyTo(effect._batchQuadIndexRange.Min, _locQuads, expectedRange.Min, expectedSegments);
					_uvQuads.CopyTo(effect._batchQuadIndexRange.Min, _uvQuads, expectedRange.Min, expectedSegments);
					_colorQuads.CopyTo(effect._batchQuadIndexRange.Min, _colorQuads, expectedRange.Min, expectedSegments);
					_powerLevelQuads.CopyTo(effect._batchQuadIndexRange.Min, _powerLevelQuads, expectedRange.Min, expectedSegments);
					_randomOffsetsQuads.CopyTo(effect._batchQuadIndexRange.Min, _randomOffsetsQuads, expectedRange.Min, expectedSegments);
					if (expectedSegments < _rules.ArcSpriteSegments)
					{
						ZeroQuadsBeyond(expectedRange);
					}
					effect._batchQuadIndexRange = expectedRange;
				}
				bool fadeChanged = !fadeInT.Equals(effect._prevFadeInT) || !fadeOutT.Equals(effect._prevFadeOutT);
				bool arcAngleChanged = !arcAngle.Equals(effect._prevArcAngle);
				if ((fadeChanged || loc != effect._prevLoc || rot != effect._prevRot || !arcFactor.Equals(effect._prevArcFactor)) | arcAngleChanged)
				{
					SetQuadLocations(expectedRange, loc, rot, arcFactor, fadeInT, fadeOutT, arcAngle, arcRadius);
					effect._prevLoc = loc;
					effect._prevRot = rot;
					effect._prevArcFactor = arcFactor;
					if (arcAngleChanged && effect.Rules.ArcAngleAffectsUVs)
					{
						SetQuadUVs(expectedRange, uScale, arcFactor);
						effect._prevArcAngle = arcAngle;
					}
					if (fadeChanged)
					{
						SetQuadColors(expectedRange, fadeInT, fadeOutT, color);
						effect._prevFadeInT = fadeInT;
						effect._prevFadeOutT = fadeOutT;
					}
				}
				if (!powerLevel.Equals(effect._prevPowerLevel))
				{
					SetQuadPowerLevels(expectedRange, powerLevel);
					effect._prevPowerLevel = powerLevel;
				}
			}
			Shrink(totalQuadCount);
		}

		/// <summary>
		/// Shrinks the quad arrays as appropriate to better fit the specified number of quads.
		/// </summary>
		private void Shrink(int size)
		{
			if (_locQuads != null)
			{
				size = Mathx.Max(size, _rules.ArcSpriteSegments);
				if (size <= _locQuads.Size / 2)
				{
					_locQuads.Resize(size);
					_uvQuads.Resize(size);
					_colorQuads.Resize(size);
					_powerLevelQuads.Resize(size);
					_randomOffsetsQuads.Resize(size);
				}
			}
		}

		/// <summary>
		/// Allocates and/or ensures that the specified GraphicsArray has the desired capacity.
		/// </summary>
		private static void EnsureCapacity<T>([NotNull] ref GraphicsArray<T>? array, int size) where T : unmanaged
		{
			if (array == null)
			{
				array = App.Graphics.CreateGraphicsArray<T>(size, PerformanceMode.Dynamic);
			}
			else if (size > array.Size)
			{
				array.Resize(Mathx.Max(array.Size * 2, size));
			}
		}

		/// <summary>
		/// Sets the quad vertex locations within the specified range of quads to match the specified location and rotation.
		/// </summary>
		private unsafe void SetQuadLocations(Range<int> range, Vector2 loc, Direction rot, float arcFactor, float fadeInT, float fadeOutT, Angle arcAngle, float arcRadius)
		{
			LocationQuad* quads = _locQuads.GetUnsafeTempPointer(readOnly: false);
			float scale = 1f;
			if (fadeInT < 1f)
			{
				scale *= Mathx.Lerp(_rules.FadeFromScale, 1f, fadeInT);
			}
			if (fadeOutT < 1f)
			{
				scale *= Mathx.Lerp(_rules.FadeToScale, 1f, fadeOutT);
			}
			loc -= Vector2.FromAngle(rot) * arcRadius;
			float farRadius = arcRadius * scale;
			float nearRadius = (arcRadius - _rules.ArcSprite.Size.Y) * scale;
			float arc = (float)arcAngle * arcFactor;
			float startAngle = rot - arc / 2f;
			Vector2 startNrml = Vector2.FromAngle(startAngle);
			Vector2 farPoint = loc + startNrml * farRadius;
			Vector2 nearPoint = loc + startNrml * nearRadius;
			int count = range.Max - range.Min;
			Angle segmentAngle = arc / (float)count;
			Mathx.SinCos(segmentAngle, out var sin, out var cos);
			for (int i = 0; i < count; i++)
			{
				ref LocationQuad quad = ref quads[i + range.Min];
				quad.V1.Location = farPoint;
				quad.V3.Location = nearPoint;
				farPoint = (quad.V2.Location = farPoint.RotateAround(in loc, cos, sin));
				nearPoint = (quad.V4.Location = nearPoint.RotateAround(in loc, cos, sin));
			}
		}

		/// <summary>
		/// Sets the quad vertex UVs within the specified range of quads to interpolate from 0 to 1.
		/// </summary>
		private unsafe void SetQuadUVs(Range<int> range, float uScale, float arcFactor)
		{
			UVQuad* quads = _uvQuads.GetUnsafeTempPointer(readOnly: false);
			float uWidth = (_rules.ArcSprite.UVRect.Right - _rules.ArcSprite.UVRect.Left) * uScale;
			float u = _rules.ArcSprite.UVRect.Left + (1f - uWidth) * 0.5f * arcFactor;
			float uDelta = uWidth / (float)_rules.ArcSpriteSegments;
			float vTop = _rules.ArcSprite.UVRect.Top;
			float vBottom = _rules.ArcSprite.UVRect.Bottom;
			int count = range.Max - range.Min;
			for (int i = 0; i < count; i++)
			{
				ref UVQuad quad = ref quads[i + range.Min];
				ref Vector2 textureUV = ref quad.V1.TextureUV;
				float x = (quad.V3.TextureUV.X = u);
				textureUV.X = x;
				ref Vector2 textureUV2 = ref quad.V2.TextureUV;
				x = (quad.V4.TextureUV.X = (u += uDelta));
				textureUV2.X = x;
				ref Vector2 textureUV3 = ref quad.V1.TextureUV;
				x = (quad.V2.TextureUV.Y = vTop);
				textureUV3.Y = x;
				ref Vector2 textureUV4 = ref quad.V3.TextureUV;
				x = (quad.V4.TextureUV.Y = vBottom);
				textureUV4.Y = x;
			}
		}

		/// <summary>
		/// Sets the quad vertex colors within the specified range of quads.
		/// </summary>
		private unsafe void SetQuadColors(Range<int> range, float fadeInT, float fadeOutT, Color colorFactor)
		{
			ColorQuad* quads = _colorQuads.GetUnsafeTempPointer(readOnly: false);
			Color color = _rules.ArcSprite.VertexColor * colorFactor;
			if (fadeInT < 1f)
			{
				color *= Color.Lerp(in _rules.FadeFromColor, in Color.White, fadeInT);
			}
			if (fadeOutT < 1f)
			{
				color *= Color.Lerp(in _rules.FadeToColor, in Color.White, fadeOutT);
			}
			int count = range.Max - range.Min;
			for (int i = 0; i < count; i++)
			{
				ref ColorQuad quad = ref quads[i + range.Min];
				quad.V1.Color = color;
				quad.V2.Color = color;
				quad.V3.Color = color;
				quad.V4.Color = color;
			}
			ref ColorQuad quad2 = ref quads[range.Min];
			quad2.V1.Color.A = 0f;
			quad2.V3.Color.A = 0f;
			ref ColorQuad quad3 = ref quads[range.Max - 1];
			quad3.V2.Color.A = 0f;
			quad3.V4.Color.A = 0f;
		}

		/// <summary>
		/// Sets the quad power levels within the specified range of quads.
		/// </summary>
		private unsafe void SetQuadPowerLevels(Range<int> range, float powerLevel)
		{
			PowerLevelQuad* quads = _powerLevelQuads.GetUnsafeTempPointer(readOnly: false);
			int count = range.Max - range.Min;
			for (int i = 0; i < count; i++)
			{
				ref PowerLevelQuad quad = ref quads[i + range.Min];
				quad.V1.PowerLevel = powerLevel;
				quad.V2.PowerLevel = powerLevel;
				quad.V3.PowerLevel = powerLevel;
				quad.V4.PowerLevel = powerLevel;
			}
		}

		/// <summary>
		/// Sets the quad vertex random offsets within the specified range of quads.
		/// </summary>
		private unsafe void SetQuadRandomOffsets(Range<int> range)
		{
			RandomOffsetsQuad* quads = _randomOffsetsQuads.GetUnsafeTempPointer(readOnly: false);
			float randomWaveTimeOffset = App.Rand.Single();
			float randomWaveUOffset = App.Rand.Single();
			int count = range.Max - range.Min;
			for (int i = 0; i < count; i++)
			{
				ref RandomOffsetsQuad quad = ref quads[i + range.Min];
				quad.V1.RandomWaveTimeOffset = randomWaveTimeOffset;
				quad.V2.RandomWaveTimeOffset = randomWaveTimeOffset;
				quad.V3.RandomWaveTimeOffset = randomWaveTimeOffset;
				quad.V4.RandomWaveTimeOffset = randomWaveTimeOffset;
				quad.V1.RandomWaveUOffset = randomWaveUOffset;
				quad.V2.RandomWaveUOffset = randomWaveUOffset;
				quad.V3.RandomWaveUOffset = randomWaveUOffset;
				quad.V4.RandomWaveUOffset = randomWaveUOffset;
			}
		}

		/// <summary>
		/// Zeroes all of the quads in all arrays that are beyond the specified range but still within its page.
		/// </summary>
		private void ZeroQuadsBeyond(Range<int> beyondRange)
		{
			_ZeroQuadsBeyond<LocationQuad>(_locQuads);
			_ZeroQuadsBeyond<UVQuad>(_uvQuads);
			_ZeroQuadsBeyond<ColorQuad>(_colorQuads);
			_ZeroQuadsBeyond<PowerLevelQuad>(_powerLevelQuads);
			_ZeroQuadsBeyond<RandomOffsetsQuad>(_randomOffsetsQuads);
			unsafe void _ZeroQuadsBeyond<T>(GraphicsArray<T> array) where T : unmanaged
			{
				T* quads = array.GetUnsafeTempPointer(readOnly: false);
				int bytes = (_rules.ArcSpriteSegments + beyondRange.Min - beyondRange.Max) * sizeof(T);
				Unsafe.InitBlock(quads + beyondRange.Max, 0, (uint)bytes);
			}
		}

		/// <summary>
		/// Returns the world-relative bounding rect containing the renderable portions of this component.
		/// Returns null if this component should not be rendered.
		/// </summary>
		protected override Rect? GetRenderBounds(SceneViewport viewport, SceneCamera camera, SceneRoot root, RotRect viewRect)
		{
			Rect valueOrDefault = _cachedLocalBounds.GetValueOrDefault();
			if (!_cachedLocalBounds.HasValue)
			{
				valueOrDefault = _GetLocalRenderBounds();
				_cachedLocalBounds = valueOrDefault;
			}
			return Node.TransformShapeToWorld(_cachedLocalBounds.Value);
			Rect _GetLocalRenderBounds()
			{
				Rect? bounds = null;
				for (int i = 0; i < _effects.Count; i++)
				{
					float radius = _rules.Radius.GetValue(_effects[i].Parameters);
					Rect rect = Rect.CenteredOn(_effects[i].Node.Location, new Vector2(radius * 2f));
					bounds = ((!bounds.HasValue) ? new Rect?(rect) : new Rect?(Rect.BoundRects(bounds.GetValueOrDefault(), in rect)));
				}
				return bounds.Value;
			}
		}
	}

	[CustomPrimitive(UnderlyingPrimitiveType.Triangles, 2, typeof(LocationVert), new ushort[] { 0, 1, 2, 1, 3, 2 })]
	private struct LocationQuad
	{
		[StructLayout(LayoutKind.Sequential, Pack = 4)]
		public struct LocationVert
		{
			[VertexField(Semantic.Position, 0)]
			public Vector2 Location;
		}

		public LocationVert V1;

		public LocationVert V2;

		public LocationVert V3;

		public LocationVert V4;
	}

	[CustomPrimitive(UnderlyingPrimitiveType.Triangles, 2, typeof(UVVert), new ushort[] { 0, 1, 2, 1, 3, 2 })]
	private struct UVQuad
	{
		[StructLayout(LayoutKind.Sequential, Pack = 4)]
		public struct UVVert
		{
			[VertexField(Semantic.TextureCoordinate, 0)]
			public Vector2 TextureUV;
		}

		public UVVert V1;

		public UVVert V2;

		public UVVert V3;

		public UVVert V4;
	}

	[CustomPrimitive(UnderlyingPrimitiveType.Triangles, 2, typeof(ColorVert), new ushort[] { 0, 1, 2, 1, 3, 2 })]
	private struct ColorQuad
	{
		[StructLayout(LayoutKind.Sequential, Pack = 4)]
		public struct ColorVert
		{
			[VertexField(Semantic.Color, 0)]
			public Color Color;
		}

		public ColorVert V1;

		public ColorVert V2;

		public ColorVert V3;

		public ColorVert V4;
	}

	[CustomPrimitive(UnderlyingPrimitiveType.Triangles, 2, typeof(PowerLevelVert), new ushort[] { 0, 1, 2, 1, 3, 2 })]
	private struct PowerLevelQuad
	{
		[StructLayout(LayoutKind.Sequential, Pack = 4)]
		public struct PowerLevelVert
		{
			[VertexField(Semantic.Color, 1)]
			public float PowerLevel;
		}

		public PowerLevelVert V1;

		public PowerLevelVert V2;

		public PowerLevelVert V3;

		public PowerLevelVert V4;
	}

	[CustomPrimitive(UnderlyingPrimitiveType.Triangles, 2, typeof(RandomOffsetsVert), new ushort[] { 0, 1, 2, 1, 3, 2 })]
	private struct RandomOffsetsQuad
	{
		[StructLayout(LayoutKind.Sequential, Pack = 4)]
		public struct RandomOffsetsVert
		{
			[VertexField(Semantic.Position, 1)]
			public float RandomWaveTimeOffset;

			[VertexField(Semantic.Position, 2)]
			public float RandomWaveUOffset;
		}

		public RandomOffsetsVert V1;

		public RandomOffsetsVert V2;

		public RandomOffsetsVert V3;

		public RandomOffsetsVert V4;
	}

	private static readonly ConditionalWeakTable<SceneNode, Dictionary<ArcShieldEffectRules, BatchedArcShieldRenderer>> s_batches = new ConditionalWeakTable<SceneNode, Dictionary<ArcShieldEffectRules, BatchedArcShieldRenderer>>();

	private Time _playingSince;

	private Time _fadingOutSince;

	private BatchedArcShieldRenderer? _batch;

	private Range<int> _batchQuadIndexRange;

	private Vector2 _prevLoc;

	private Direction _prevRot;

	private float _prevArcFactor;

	private Angle _prevArcAngle;

	private float _prevFadeInT;

	private float _prevFadeOutT;

	private float _prevPowerLevel;

	/// <summary>
	/// Gets the ArcShieldEffectRules for this ArcShieldEffect.
	/// </summary>
	public ArcShieldEffectRules Rules { get; }

	/// <summary>
	/// Creates a new ArcShieldEffect2 component for the specified ArcShieldEffectRules.
	/// </summary>
	public ArcShieldEffect(ArcShieldEffectRules rules, MediaEffectParams parameters)
		: base(parameters)
	{
		if (rules == null)
		{
			throw new ArgumentNullException("rules");
		}
		Rules = rules;
	}

	/// <summary>
	/// Plays one iteration of this game effect.
	/// </summary>
	/// <param name="suppressDelay">If true, any delay specified in the rules will be suppressed.</param>
	/// <returns>True if the effect is now playing; false if it is already finished.</returns>
	public override bool PlayOneShot(bool suppressDelay = false)
	{
		if (ConfigureOneShotDelay(Rules.Delay.GetValue(Parameters), suppressDelay))
		{
			return true;
		}
		_fadingOutSince = (_playingSince = RootNode.Clock.Time) + Rules.FadeInTime + Rules.HoldTime;
		AddToBatch();
		return true;
	}

	/// <summary>
	/// Continuously plays this effect until EndContinuous() is called.
	/// </summary>
	public override void PlayContinuous(bool immediate)
	{
		_playingSince = (immediate ? Time.MinValue : RootNode.Clock.Time);
		_fadingOutSince = Time.MaxValue;
		AddToBatch();
	}

	public override void PlayContinuous(Time playingSince)
	{
		_playingSince = playingSince;
		_fadingOutSince = Time.MaxValue;
		AddToBatch();
	}

	/// <summary>
	/// Stops this effect at the end of the current iteration.
	/// </summary>
	public override void EndContinuous(bool immediate)
	{
		_fadingOutSince = (immediate ? Time.MinValue : RootNode.Clock.Time);
		if (immediate)
		{
			OnFinished();
		}
	}

	/// <summary>
	/// Adds this effect to the appropriate batch for its type and parent, possibly creating the batch if necessary.
	/// </summary>
	private void AddToBatch()
	{
		Dictionary<ArcShieldEffectRules, BatchedArcShieldRenderer> dict = s_batches.GetValue(ParentNode, (SceneNode _) => new Dictionary<ArcShieldEffectRules, BatchedArcShieldRenderer>());
		if (!dict.TryGetValue(Rules, out var batch))
		{
			batch = new BatchedArcShieldRenderer(Rules);
			Sim.EnqueueNonDeterministic(() =>
			{
				ParentNode.Components.Add(batch);
			}, force: true);
			dict.Add(Rules, batch);
		}
		batch.AddEffect(this);
		_batch = batch;
	}

	/// <summary>
	/// Removes this effect from its batch, possibly removing the entire batch if it was the last effect in it.
	/// </summary>
	private void RemoveFromBatch()
	{
		_batch.RemoveEffect(this);
		_batch = null;
	}

	/// <summary>
	/// Called by the batch to update this effect.
	/// </summary>
	private void Update(out bool finished)
	{
		Time endTime = _fadingOutSince + Rules.FadeOutTime;
		finished = RootNode.Clock.Time >= endTime;
	}

	/// <summary>
	/// Should be called when this effect has finished playing.
	/// </summary>
	protected override void OnFinished()
	{
		RemoveFromBatch();
		base.OnFinished();
	}
}
