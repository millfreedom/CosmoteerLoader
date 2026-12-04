using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using Halfling;
using Halfling.Geometry;
using Halfling.Graphics;
using Halfling.Scene2D;
using Halfling.Timing;

namespace Cosmoteer.Simulation.MediaEffects;

/// <summary>
/// Displays a straight beam effect from the effect location until a given length.
/// </summary>
internal class BeamEffect : BaseQuadEffect<BeamEffect.BeamQuad>
{
	/// <summary>
	/// Stores data for a single beam effect vertex.
	/// </summary>
	[StructLayout(LayoutKind.Sequential, Pack = 4)]
	public struct BeamVert
	{
		[VertexField(Semantic.Position, 0)]
		public Vector3 BeamStart;

		[VertexField(Semantic.Position, 1)]
		public Vector2 VertexOffset;

		[VertexField(Semantic.Position, 2)]
		public float Direction;

		[VertexField(Semantic.Position, 3)]
		public float Length;

		[VertexField(Semantic.Color, 0)]
		public Color Color;

		[VertexField(Semantic.Color, 1)]
		public float Intensity;

		[VertexField(Semantic.Color, 2)]
		public float FadeAlpha;

		[VertexField(Semantic.TextureCoordinate, 0)]
		public Vector2 TextureUV;

		[VertexField(Semantic.TextureCoordinate, 1)]
		public float BeamTime;
	}

	/// <summary>
	/// Stores vertex data for a beam quad.
	/// </summary>
	[StructLayout(LayoutKind.Sequential, Pack = 4)]
	[CustomPrimitive(UnderlyingPrimitiveType.Triangles, 2, typeof(BeamVert), new ushort[] { 0, 1, 2, 1, 3, 2 })]
	public struct BeamQuad
	{
		public BeamVert V1;

		public BeamVert V2;

		public BeamVert V3;

		public BeamVert V4;
	}

	private float _smoothedLength;

	private Direction _smoothedRot;

	private Time _beamTime;

	/// <summary>
	/// Gets the BeamEffectRules for this BeamEffect.
	/// </summary>
	public new BeamEffectRules Rules
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return Unsafe.As<BeamEffectRules>(base.Rules);
		}
	}

	/// <summary>
	/// Displays a straight beam effect from the effect location until a given length.
	/// </summary>
	public BeamEffect(BeamEffectRules rules, MediaEffectParams parameters)
		: base((BaseQuadEffectRules)rules, parameters)
	{
	}

	/// <summary>
	/// Plays one iteration of this effect.
	/// </summary>
	/// <param name="suppressDelay">If true, any delay specified in the rules will be suppressed.</param>
	/// <returns>True if the effect is now playing; false if it is already finished.</returns>
	public override bool PlayOneShot(bool suppressDelay = false)
	{
		if ((!Settings.FancyParticles && Rules.IsFancy) || (Settings.FancyParticles && Rules.IsSimple))
		{
			return false;
		}
		EffectFilter? filter = Rules.Filter;
		if (filter != null && !filter.ValidateMediaEffect(Parameters))
		{
			return false;
		}
		if (ConfigureOneShotDelay(Rules.Delay.GetValue(Parameters), suppressDelay))
		{
			return true;
		}
		_playingSince = RootNode.Clock.Time;
		_fadingOutSince = RootNode.Clock.Time + Rules.FadeInTime + Rules.HoldTime;
		_smoothedLength = 0f;
		_smoothedIntensity = 0f;
		_smoothedRot = Node.WorldRotation;
		_beamTime = App.Rand.Time(Rules.RandomTimeOffset);
		UpdatingEnabled = true;
		return true;
	}

	public override void PlayContinuous(Time playingSince)
	{
		base.PlayContinuous(playingSince);
		_smoothedLength = 0f;
		_smoothedRot = Node.WorldRotation;
		_beamTime = App.Rand.Time(Rules.RandomTimeOffset);
	}

	/// <summary>
	/// Should be called when this effect has finished playing.
	/// </summary>
	protected override void OnFinished()
	{
		if (_onIntensityChanged != null)
		{
			Parameters.IntensityChanged -= _onIntensityChanged;
		}
		base.OnFinished();
	}

	protected override void UpdateValues(float deltaTime)
	{
		float baseLength = Mathx.UnclampedLerp(Rules.LengthOverIntensity, Parameters.Intensity) * Parameters.BeamLength;
		float? lengthSmoothSpeed = Rules.LengthSmoothSpeed;
		if (lengthSmoothSpeed.HasValue)
		{
			float lengthSmoothSpeed2 = lengthSmoothSpeed.GetValueOrDefault();
			_smoothedLength = Mathx.Lerp(_smoothedLength, baseLength, lengthSmoothSpeed2 * deltaTime);
		}
		else
		{
			_smoothedLength = baseLength;
		}
	}

	protected override void FinaliseValues(float deltaTime)
	{
		float? rotationSmoothSpeed = Rules.RotationSmoothSpeed;
		if (rotationSmoothSpeed.HasValue)
		{
			float rotationSmoothSpeed2 = rotationSmoothSpeed.GetValueOrDefault();
			Direction baseRot = Node.WorldRotation;
			_smoothedRot = Direction.Lerp(_smoothedRot, baseRot, rotationSmoothSpeed2 * deltaTime);
			if ((float)Rules.MaxRotationSmoothDelta < (float)Angle.ThreeSixty)
			{
				Angle delta = baseRot.AngularDistanceTo(_smoothedRot);
				delta = Mathx.Min(delta, Rules.MaxRotationSmoothDelta);
				_smoothedRot = baseRot + (float)baseRot.AngularSignTo(_smoothedRot) * (float)delta;
			}
		}
		else
		{
			_smoothedRot = Node.WorldRotation;
		}
		_beamTime += (Time)(deltaTime * Mathx.Lerp(Rules.SpeedOverIntensity, Mathx.Abs(_smoothedIntensity)) * (float)Mathx.Sign(_smoothedIntensity));
	}

	protected override float GetDesiredIntensity()
	{
		float desiredIntensity = Parameters.Intensity;
		Range<float>? intensityOverZoom = Rules.IntensityOverZoom;
		if (intensityOverZoom.HasValue)
		{
			Range<float> intensityOverZoom2 = intensityOverZoom.GetValueOrDefault();
			float camScale = Sim.Camera.UniformScale;
			float? num = Game?.Gui.Miniview.CameraScale;
			if (num.HasValue)
			{
				float miniviewScale = num.GetValueOrDefault();
				camScale = Mathx.Min(miniviewScale, camScale);
			}
			desiredIntensity *= Mathx.InverseLerp(intensityOverZoom2, camScale);
		}
		return desiredIntensity;
	}

	protected override void GenerateQuadVertexData(ref BeamQuad quad, SceneViewport viewport, SceneCamera camera, SceneRoot root, RotRect viewRect)
	{
		Vector3 beamStart = new Vector3(Node.WorldLocation, Rules.Z);
		quad.V1.BeamStart = beamStart;
		quad.V2.BeamStart = beamStart;
		quad.V3.BeamStart = beamStart;
		quad.V4.BeamStart = beamStart;
		float halfHeight = Rules.Sprite.Size.Y / 2f;
		quad.V1.VertexOffset = new Vector2(-1f, 0f - halfHeight);
		quad.V2.VertexOffset = new Vector2(1f, 0f - halfHeight);
		quad.V3.VertexOffset = new Vector2(-1f, halfHeight);
		quad.V4.VertexOffset = new Vector2(1f, halfHeight);
		float smoothedRot = _smoothedRot;
		float unsmoothedRot = (Rules.RotationSmoothSkewMode ? ((float)Node.WorldRotation) : smoothedRot);
		quad.V1.Direction = unsmoothedRot;
		quad.V2.Direction = smoothedRot;
		quad.V3.Direction = unsmoothedRot;
		quad.V4.Direction = smoothedRot;
		float length = _smoothedLength * Rules.Sprite.Size.X;
		quad.V1.Length = length;
		quad.V2.Length = length;
		quad.V3.Length = length;
		quad.V4.Length = length;
		Color color = Rules.Sprite.VertexColor * Parameters.Color;
		quad.V1.Color = color;
		quad.V2.Color = color;
		quad.V3.Color = color;
		quad.V4.Color = color;
		float intensity = _smoothedIntensity;
		quad.V1.Intensity = intensity;
		quad.V2.Intensity = intensity;
		quad.V3.Intensity = intensity;
		quad.V4.Intensity = intensity;
		float time = root.Clock.Time;
		float fadeAlpha = ((time > _fadingOutSince.Value) ? Mathx.InverseLerp(_fadingOutSince.Value + Rules.FadeOutTime, _fadingOutSince.Value, time) : Mathx.InverseLerp(_playingSince.Value, _playingSince.Value + Rules.FadeInTime, time));
		quad.V1.FadeAlpha = fadeAlpha;
		quad.V2.FadeAlpha = fadeAlpha;
		quad.V3.FadeAlpha = fadeAlpha;
		quad.V4.FadeAlpha = fadeAlpha;
		Rect uvRect = Rules.Sprite.UVRect;
		quad.V1.TextureUV = uvRect.TopLeftCorner;
		quad.V2.TextureUV = uvRect.TopRightCorner;
		quad.V3.TextureUV = uvRect.BottomLeftCorner;
		quad.V4.TextureUV = uvRect.BottomRightCorner;
		float beamTime = _beamTime;
		quad.V1.BeamTime = beamTime;
		quad.V2.BeamTime = beamTime;
		quad.V3.BeamTime = beamTime;
		quad.V4.BeamTime = beamTime;
	}

	/// <summary>
	/// Returns the world-relative bounding rect containing the renderable portions of this component.
	/// Returns null if this component should not be rendered.
	/// </summary>
	protected override Rect? GetRenderBounds(SceneViewport viewport, SceneCamera camera, SceneRoot root, RotRect viewRect)
	{
		Vector2 start = Node.WorldLocation;
		float length = (Rules.LengthMultipliedByIntensity ? (_smoothedLength * Rules.Sprite.Size.X * Mathx.Max(1f, _smoothedIntensity)) : (_smoothedLength * Rules.Sprite.Size.X));
		Rect r = Rect.BoundPoints(in start, start + Vector2.FromAngle(_smoothedRot) * _smoothedLength * Rules.Sprite.Size.X * length);
		float inflate = Rules.Sprite.Size.Y / 2f;
		return r.Inflate(inflate);
	}
}
