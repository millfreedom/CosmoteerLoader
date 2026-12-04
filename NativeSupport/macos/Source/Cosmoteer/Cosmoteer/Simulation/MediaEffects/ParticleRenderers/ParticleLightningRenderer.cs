using System;
using Halfling;
using Halfling.Developer.Editing;
using Halfling.Generation;
using Halfling.Geometry;
using Halfling.Graphics;
using Halfling.Particles;
using Halfling.Particles.Renderers;
using Halfling.Serialization;

namespace Cosmoteer.Simulation.MediaEffects.ParticleRenderers;

/// <summary>
/// Renders particles as lightning bolts.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[ReflectiveEditing(Explicit = true)]
[SerialDerivedType(TypeName = "LightningRenderer")]
internal class ParticleLightningRenderer : BaseParticleRenderer<object>
{
	[Serialize(Optional = true)]
	public ISprite? LineSprite;

	[Serialize(Optional = true)]
	public Range<float> LineThickness;

	/// <summary>
	/// Enables animating the vertex color along the entire bolt for use by the lightning shader.
	/// </summary>
	[Serialize(Optional = true)]
	public bool EnableLightningShaderAnimation;

	/// <summary>
	/// If lightning shader animation is enabled, enables blending between it and the original vertex color over the lifetime of the bolt.
	/// </summary>
	[Serialize(Optional = true)]
	public bool BlendLightningShaderAnimation;

	/// <summary>
	/// When not enabled (the default behavior), changes the noise seed per bolt segment so each segments motion is more random.
	/// </summary>
	[Serialize(Optional = true)]
	public bool UseSameSeedForEntireBolt;

	/// <summary>
	/// If lightning shader animation is enabled, disables the default behavior of overriding the animation for the bolts ending segment with values to make
	/// the bolts ending fade smoothly.
	/// </summary>
	[Serialize(Optional = true)]
	public bool IgnoreBoltEndingOverride;

	/// <summary>
	/// If lightning shader animation is enabled, disables the default behavior of overriding the animation for the bolts starting segment with values to make
	/// the bolts start fade smoothly.
	/// </summary>
	[Serialize(Optional = true)]
	public bool IgnoreBoltStartOverride;

	/// <summary>
	/// If lightning shader animation is enabled, controls the number of animated slices (bright sections) the bolt should have.
	/// </summary>
	[Serialize(Optional = true)]
	public float LightningShaderAnimationSegments = 1f;

	/// <summary>
	/// Shifts the perlin noise sample forward or backwards in time incrementally for each bolt segment.
	/// </summary>
	[Serialize(Optional = true)]
	public float TimeShiftPerSegment;

	/// <summary>
	/// If lightning shader animation and blending are enabled, controls the intensity of the lightning shader animation.
	/// </summary>
	[Serialize(Optional = true)]
	public float AnimationIntensity = 1f;

	/// <summary>
	/// Shifts the endpoint of each segment forward by this amount.
	/// </summary>
	[Serialize(Optional = true)]
	public float SegmentOverlap;

	/// <summary>
	/// Gets or sets the data that stores the particle source locations.
	/// </summary>
	[Serialize(Optional = true)]
	[Editable(Name = "Source Location (In, Vector2)")]
	public ParticleDataID SourceLocationIn { get; set; } = ParticleDataID.Allocate("source_location");

	/// <summary>
	/// Gets or sets the data that stores the particle destination locations.
	/// </summary>
	[Serialize(Optional = true)]
	[Editable(Name = "Dest Location (In, Vector2)")]
	public ParticleDataID DestLocationIn { get; set; } = ParticleDataID.Allocate("dest_location");

	/// <summary>
	/// Gets or sets the data, if any, that stores the particle scale factors.
	/// </summary>
	[Serialize(Optional = true)]
	[Editable(Name = "Scale (In, Float)", Nullable = true)]
	public ParticleDataID? ScaleIn { get; set; }

	/// <summary>
	/// Gets or sets the data, if any, that stores the particle colors.
	/// </summary>
	[Serialize(Optional = true)]
	[Editable(Name = "Color (In, Color)", Nullable = true)]
	public ParticleDataID? ColorIn { get; set; }

	/// <summary>
	/// Gets or sets the data, if any, that stores the particle UVs.
	/// </summary>
	[Serialize(Optional = true)]
	[Editable(Name = "UV Rect (In, Vector4)", Nullable = true)]
	public ParticleDataID? UVRectIn { get; set; }

	/// <summary>
	/// Gets or sets the data that stores the particle time.
	/// </summary>
	[Serialize(Optional = true)]
	[Editable(Name = "Time (In, Float)")]
	public ParticleDataID? TimeIn { get; set; }

	/// <summary>
	/// Gets or sets the data that stores the particle seed.
	/// </summary>
	[Serialize(Optional = true)]
	[Editable(Name = "Seed (In, Int)")]
	public ParticleDataID? SeedIn { get; set; }

	/// <summary>
	/// Gets or sets the approximate distance per segment which will determine how many segments to use.
	/// </summary>
	[Serialize(Optional = true)]
	[Editable(Name = "Distance Per Segment")]
	public float DistPerSegment { get; set; } = 1f;

	/// <summary>
	/// Gets or sets the perlin noise to add to the lightning's point X offsets.
	/// </summary>
	[Serialize(Optional = true)]
	[Editable(Name = "X Offset Perlin Noise")]
	public PerlinNoise1D XOffsetPerlin { get; set; } = new PerlinNoise1D();

	/// <summary>
	/// Gets or sets the perlin noise to add to the lightning's point Y offsets.
	/// </summary>
	[Serialize(Optional = true)]
	[Editable(Name = "Y Offset Perlin Noise")]
	public PerlinNoise1D YOffsetPerlin { get; set; } = new PerlinNoise1D();

	/// <summary>
	/// Gets or sets the amount that the lightning bolt will "bulge" near its center.
	/// </summary>
	[Serialize(Optional = true)]
	[Editable(Name = "Bulge Exponent")]
	public float BulgeExponent { get; set; } = 1f;

	/// <summary>
	/// Will be called when an object that stores and rendered particle geometry needs to be created.
	/// </summary>
	/// <param name="count">The initial number of particles needing geometry.</param>
	protected override object CreateGeometry(GraphicsManager gfx, int count)
	{
		return new object();
	}

	/// <summary>
	/// Will be called when new particles have been allocated and particle geometry should be created for them.
	/// </summary>
	/// <param name="geometry">The object that stores and renders the particle geometry.</param>
	/// <param name="count">The number of particles that were allocated. The particle data will have been appended to the end of the data arrays.</param>
	protected override void AllocateGeometry(object geometry, int count)
	{
	}

	/// <summary>
	/// Will be called when existing particles have been deallocated and their particle geometry should be deleted.
	/// </summary>
	/// <param name="geometry">The object that stores and renders the particle geometry.</param>
	/// <param name="startIndex">The index of the first particle that was deleted.</param>
	/// <param name="count">The number of particles that were deleted.</param>
	/// <param name="deleteMode">The method that was used to delete the particles.</param>
	protected override void DeleteGeometry(object geometry, int startIndex, int count, ParticleDeleteMode deleteMode)
	{
	}

	/// <summary>
	/// Will be called when the particle geometry should be updated.
	/// </summary>
	/// <param name="state">The ParticleSystemState object containing the particle data.</param>
	/// <param name="geometry">The object that stores and renders the particle geometry.</param>
	/// <param name="startIndex">The index of the first particle geometry to update.</param>
	/// <param name="count">The number of particles geometries to update.</param>
	protected override void UpdateGeometry(GraphicsManager gfx, ParticleSystemState state, object geometry, int startIndex, int count)
	{
	}

	/// <summary>
	/// Will be called when the particle geometry should be rendered.
	/// </summary>
	/// <param name="state">The ParticleSystemState object containing the particle data.</param>
	/// <param name="geometry">The object that stores and renders the particle geometry.</param>
	/// <param name="count">The number of particles in the system to be rendered.</param>
	protected unsafe override void DrawGeometry(GraphicsManager gfx, ParticleSystemState state, object geometry, int count)
	{
		Vector2* sourceLocData = (Vector2*)state.GetParticleData(SourceLocationIn, ParticleDataType.Vector2);
		Vector2* destLocData = (Vector2*)state.GetParticleData(DestLocationIn, ParticleDataType.Vector2);
		Rect* uvData = (Rect*)(UVRectIn.HasValue ? state.GetParticleData(UVRectIn.Value, ParticleDataType.Vector4) : null);
		float* scaleData = (float*)(ScaleIn.HasValue ? state.GetParticleData(ScaleIn.Value, ParticleDataType.Float) : null);
		Color* colorData = (Color*)(ColorIn.HasValue ? state.GetParticleData(ColorIn.Value, ParticleDataType.Color) : null);
		float* timeData = (float*)(TimeIn.HasValue ? state.GetParticleData(TimeIn.Value, ParticleDataType.Float) : null);
		uint* seedData = (uint*)(SeedIn.HasValue ? state.GetParticleData(SeedIn.Value, ParticleDataType.Int) : null);
		for (int i = 0; i < count; i++)
		{
			float scale = ((scaleData != null) ? scaleData[i] : 1f);
			Color color = ((colorData != null) ? colorData[i] : Color.White);
			Rect uv = ((uvData != null) ? uvData[i] : new Rect(0f, 0f, 1f, 1f));
			float time = ((timeData != null) ? timeData[i] : 0f);
			uint seed = ((seedData != null) ? seedData[i] : 0u);
			DrawBolt(gfx, sourceLocData[i], destLocData[i], scale, color, uv, time, seed);
		}
	}

	/// <summary>
	/// Draws a single lightning bolt.
	/// </summary>
	private void DrawBolt(GraphicsManager gfx, Vector2 fromLoc, Vector2 toLoc, float scale, Color color, Rect uv, float time, uint seed)
	{
		float length = fromLoc.DistanceTo(in toLoc);
		int segments = Mathx.Max((int)Mathx.Ceiling(length / DistPerSegment), 2);
		Vector2 offsetPerSegment = (toLoc - fromLoc) / segments;
		Vector2 normal = offsetPerSegment.Normalize();
		Vector2 perpNormal = normal.Perp();
		Vector2 startPoint = fromLoc;
		Rect newUVs = uv;
		for (int i = 0; i < segments; i++)
		{
			Vector2 endPoint = fromLoc + offsetPerSegment * (float)(i + 1);
			if (i < segments - 1)
			{
				float bulge = Mathx.Sin((float)(i + 1) / (float)segments * (float)Math.PI);
				bulge = Mathx.Pow(bulge, BulgeExponent);
				if (UseSameSeedForEntireBolt)
				{
					endPoint += perpNormal * XOffsetPerlin.GetValue(time + (float)i * TimeShiftPerSegment, seed) * bulge;
					endPoint += normal * YOffsetPerlin.GetValue(time + (float)i * TimeShiftPerSegment, seed + 1);
				}
				else
				{
					endPoint += perpNormal * XOffsetPerlin.GetValue(time, seed ^ (uint)(i * 2)) * bulge;
					endPoint += normal * YOffsetPerlin.GetValue(time, seed ^ (uint)(i * 2 + 1));
				}
			}
			Vector2 center = (startPoint + endPoint) / 2f;
			float segLength = startPoint.DistanceTo(in endPoint) + SegmentOverlap;
			Direction dir = startPoint.DirectionTo(in endPoint);
			float thickness = Mathx.Lerp(LineThickness.Min, LineThickness.Max, 1f - 1f / (float)segments * (float)i);
			RotRect rotated = Rect.CenteredOn(in center, new Vector2(segLength, thickness * scale)).RotateAround(in center, dir);
			if (LineSprite != null)
			{
				App.Graphics.SetToMaterial(LineSprite);
				Quad quad = new Quad(rotated, LineSprite.VertexColor * color, newUVs);
				if (EnableLightningShaderAnimation)
				{
					UpdateVertexColors(ref quad, 1f - time, i, segments);
				}
				quad.SetZ(0f);
				App.Graphics.Draw(in quad);
			}
			else
			{
				Quad quad2 = new Quad(rotated, color);
				quad2.SetZ(0f);
				App.Graphics.Draw(in quad2);
			}
			startPoint = endPoint;
			newUVs.Y += uv.Height;
		}
	}

	private void UpdateVertexColors(ref Quad quad, float life, int index, int segments)
	{
		float start = (1f / (float)segments * (float)(index + 1) + life * LightningShaderAnimationSegments) % 1f;
		float end = (1f / (float)segments * (float)index + life * LightningShaderAnimationSegments) % 1f;
		float startR = (Mathx.Sin(start * (float)Math.PI) + 1f) * 1f / LightningShaderAnimationSegments;
		float endR = (Mathx.Sin(end * (float)Math.PI) + 1f) * 1f / LightningShaderAnimationSegments;
		Vector3 startCol = (startR, start, start);
		Vector3 endCol = (endR, end, end);
		if (index == segments - 1 && !IgnoreBoltStartOverride)
		{
			quad.V2.Color.R *= startR;
			quad.V2.Color.G = 0f;
			quad.V2.Color.B = 0f;
			quad.V4.Color.R *= startR;
			quad.V4.Color.G = 0f;
			quad.V4.Color.B = 0f;
		}
		else if (BlendLightningShaderAnimation)
		{
			ref Color color = ref quad.V2.Color;
			color.RGB += (startCol * quad.V2.Color.RGB - quad.V2.Color.RGB) * AnimationIntensity * (1f - life);
			ref Color color2 = ref quad.V4.Color;
			color2.RGB += (startCol * quad.V4.Color.RGB - quad.V4.Color.RGB) * AnimationIntensity * (1f - life);
		}
		else
		{
			ref Color color3 = ref quad.V2.Color;
			color3.RGB *= startCol;
			ref Color color4 = ref quad.V4.Color;
			color4.RGB *= startCol;
		}
		if (index == 0 && !IgnoreBoltEndingOverride)
		{
			quad.V1.Color.R *= endR;
			quad.V1.Color.G = 0f;
			quad.V1.Color.B = 0f;
			quad.V3.Color.R *= endR;
			quad.V3.Color.G = 0f;
			quad.V3.Color.B = 0f;
		}
		else if (BlendLightningShaderAnimation)
		{
			ref Color color5 = ref quad.V1.Color;
			color5.RGB += (endCol * quad.V1.Color.RGB - quad.V1.Color.RGB) * AnimationIntensity * (1f - life);
			ref Color color6 = ref quad.V3.Color;
			color6.RGB += (endCol * quad.V3.Color.RGB - quad.V3.Color.RGB) * AnimationIntensity * (1f - life);
		}
		else
		{
			ref Color color7 = ref quad.V1.Color;
			color7.RGB *= endCol;
			ref Color color8 = ref quad.V3.Color;
			color8.RGB *= endCol;
		}
	}

	/// <summary>
	/// Will be called to calculate the bounding rectangle around the specified range of particles.
	/// </summary>
	protected unsafe override Rect CalculateBoundingRect(ParticleSystemState state, int startIndex, int count)
	{
		Vector2* sourceLocData = (Vector2*)state.GetParticleData(SourceLocationIn, ParticleDataType.Vector2) + startIndex;
		Vector2* destLocData = (Vector2*)state.GetParticleData(DestLocationIn, ParticleDataType.Vector2) + startIndex;
		Rect r = Rect.BoundPoints(in *sourceLocData, in *destLocData);
		for (int i = 1; i < count; i++)
		{
			r = Rect.BoundRects(in r, Rect.BoundPoints(in sourceLocData[i], in destLocData[i]));
		}
		return r;
	}
}
