using Halfling.Developer.Editing;
using Halfling.Geometry;
using Halfling.Graphics;
using Halfling.Serialization;
using HalflingCore.Properties;

namespace Halfling.Particles.Renderers;

/// <summary>
/// Renders particles as simple quads.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[ReflectiveEditing(Explicit = true)]
[SerialDerivedType(TypeName = "StandardQuadRenderer")]
public class StandardParticleQuadRenderer : StandardParticleQuadRenderer<StandardParticleGeometry>
{
	/// <summary>
	/// Will be called when an object that stores and rendered particle geometry needs to be created.
	/// </summary>
	/// <param name="count">The initial number of particles needing geometry.</param>
	protected override StandardParticleGeometry CreateGeometry(GraphicsManager gfx, int count)
	{
		return new StandardParticleGeometry();
	}

	/// <summary>
	/// Will be called when the particle geometry should be rendered.
	/// </summary>
	/// <param name="state">The ParticleSystemState object containing the particle data.</param>
	/// <param name="geometry">The object that stores and renders the particle geometry.</param>
	/// <param name="count">The number of particles in the system to be rendered.</param>
	protected override void DrawGeometryImpl(GraphicsManager gfx, ParticleSystemState state, StandardParticleGeometry geometry, int count)
	{
		gfx.DrawInterleaved(geometry.CenterQuads, geometry.ScaleQuads, geometry.RotQuads, geometry.ColorQuads, geometry.UvQuads, geometry.OffsetQuads, 0, count);
	}
}
/// <summary>
/// Renders particles as simple quads. Subclasses can extend the rendered geometry with additional vertex data.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[ReflectiveEditing(Explicit = true)]
public abstract class StandardParticleQuadRenderer<TGeometry> : BaseParticleRenderer<TGeometry> where TGeometry : StandardParticleGeometry
{
	private Vector2 _oldOffset;

	/// <summary>
	/// Gets the default shader that will be used to render particles if no custom shader is specified.
	/// </summary>
	public static Shader DefaultParticleShader { get; } = App.Graphics.Shaders.Create(Resources.DefaultParticleShader);

	/// <summary>
	/// Gets or sets the data that stores the particle locations.
	/// </summary>
	[Serialize(Optional = true)]
	[Editable(Name = "Location (In, Vector2)")]
	public ParticleDataID LocationIn { get; set; } = ParticleDataID.Allocate("location");

	/// <summary>
	/// Gets or sets the data, if any, that stores the particle scale factors.
	/// </summary>
	[Serialize(Optional = true)]
	[Editable(Name = "Scale (In, Float)", Nullable = true)]
	public ParticleDataID? ScaleIn { get; set; }

	/// <summary>
	/// Gets or sets the data, if any, that stores the particle scale factors.
	/// </summary>
	[Serialize(Optional = true)]
	[Editable(Name = "Scale2 (In, Vector2)", Nullable = true)]
	public ParticleDataID? Scale2In { get; set; }

	/// <summary>
	/// Gets or sets the data, if any, that stores the particle rotations.
	/// </summary>
	[Serialize(Optional = true)]
	[Editable(Name = "Rotation (In, Angle)", Nullable = true)]
	public ParticleDataID? RotationIn { get; set; }

	/// <summary>
	/// Gets or sets the data, if any, that stores the particle colors.
	/// </summary>
	[Serialize(Optional = true)]
	[Editable(Name = "Color (In, Color)", Nullable = true)]
	public ParticleDataID? ColorIn { get; set; }

	/// <summary>
	/// Gets or sets the data, if any, that stores the UV rects.
	/// </summary>
	[Serialize(Optional = true)]
	[Editable(Name = "UV Rect (In, Vector4)", Nullable = true)]
	public ParticleDataID? UvRectIn { get; set; }

	/// <summary>
	/// Gets or sets the base size of the particle quads.
	/// </summary>
	[Serialize(Optional = true)]
	[Editable(Name = "Base Size")]
	public Vector2 BaseSize { get; set; } = new Vector2(1f, 1f);

	/// <summary>
	/// Gets or sets the how much the quad is offset relative to its size.
	/// The quad will scale and rotate around the quad's *original* center, not its post-offset center.
	/// </summary>
	[Serialize(Optional = true)]
	[Editable(Name = "Offset")]
	public Vector2 Offset { get; set; } = Vector2.Zero;

	/// <summary>
	/// Will be called when new particles have been allocated and particle geometry should be created for them.
	/// </summary>
	/// <param name="geometry">The object that stores and renders the particle geometry.</param>
	/// <param name="count">The number of particles that were allocated. The particle data will have been appended to the end of the data arrays.</param>
	protected override void AllocateGeometry(TGeometry geometry, int count)
	{
	}

	/// <summary>
	/// Will be called when existing particles have been deallocated and their particle geometry should be deleted.
	/// </summary>
	/// <param name="geometry">The object that stores and renders the particle geometry.</param>
	/// <param name="startIndex">The index of the first particle that was deleted.</param>
	/// <param name="count">The number of particles that were deleted.</param>
	/// <param name="deleteMode">The method that was used to delete the particles.</param>
	protected override void DeleteGeometry(TGeometry geometry, int startIndex, int count, ParticleDeleteMode deleteMode)
	{
	}

	/// <summary>
	/// Will be called before the particle geometry is updated. Unlike UpdateGeometry(),
	/// PreUpdateGeometry() will not be multithreaded.
	/// </summary>
	/// <param name="state">The ParticleSystemState object containing the particle data.</param>
	/// <param name="geometry">The object that stores and renders the particle geometry.</param>
	protected override void PreUpdateGeometry(GraphicsManager gfx, ParticleSystemState state, TGeometry geometry)
	{
		int count = state.ParticleCount;
		UpdateGraphicsArray(gfx, ref geometry.CenterQuads, count, dynamicDiscard: true, default);
		UpdateGraphicsArray(gfx, ref geometry.ScaleQuads, count, ScaleIn.HasValue, new StandardParticleGeometry.ScaleQuad(Vector2.One));
		UpdateGraphicsArray(gfx, ref geometry.RotQuads, count, RotationIn.HasValue, new StandardParticleGeometry.RotQuad(0f));
		UpdateGraphicsArray(gfx, ref geometry.ColorQuads, count, ColorIn.HasValue, new StandardParticleGeometry.ColorQuad(Color.White));
		UpdateGraphicsArray(gfx, ref geometry.UvQuads, count, UvRectIn.HasValue, new StandardParticleGeometry.UvQuad(Quad.DefaultUVRect));
		bool forceOffsetReInit = _oldOffset != Offset;
		_oldOffset = Offset;
		StandardParticleGeometry.OffsetQuad offsetQuad = new StandardParticleGeometry.OffsetQuad(new Vector2(-0.5f, -0.5f) + Offset, new Vector2(0.5f, -0.5f) + Offset, new Vector2(-0.5f, 0.5f) + Offset, new Vector2(0.5f, 0.5f) + Offset);
		UpdateGraphicsArray(gfx, ref geometry.OffsetQuads, count, dynamicDiscard: false, offsetQuad, forceOffsetReInit);
	}

	/// <summary>
	/// Will be called when the particle geometry should be updated.
	/// </summary>
	/// <param name="state">The ParticleSystemState object containing the particle data.</param>
	/// <param name="geometry">The object that stores and renders the particle geometry.</param>
	/// <param name="startIndex">The index of the first particle geometry to update.</param>
	/// <param name="count">The number of particles geometries to update.</param>
	protected unsafe override void UpdateGeometry(GraphicsManager gfx, ParticleSystemState state, TGeometry geometry, int startIndex, int count)
	{
		Vector2* locData = (Vector2*)state.GetParticleData(LocationIn, ParticleDataType.Vector2) + startIndex;
		StandardParticleGeometry.CenterQuad* centerQuads = geometry.CenterQuads.GetUnsafeTempPointer(readOnly: false) + startIndex;
		for (int i = 0; i < count; i++)
		{
			ref StandardParticleGeometry.CenterQuad q = ref centerQuads[i];
			Vector2 c = locData[i];
			q.V1.Center = c;
			q.V2.Center = c;
			q.V3.Center = c;
			q.V4.Center = c;
		}
		if (ScaleIn.HasValue)
		{
			float* scaleData = (float*)state.GetParticleData(ScaleIn.Value, ParticleDataType.Float) + startIndex;
			StandardParticleGeometry.ScaleQuad* scaleQuads = geometry.ScaleQuads.GetUnsafeTempPointer(readOnly: false) + startIndex;
			if (Scale2In.HasValue)
			{
				Vector2* scale2Data = (Vector2*)state.GetParticleData(Scale2In.Value, ParticleDataType.Vector2) + startIndex;
				for (int j = 0; j < count; j++)
				{
					ref StandardParticleGeometry.ScaleQuad q2 = ref scaleQuads[j];
					Vector2 s = scaleData[j] * scale2Data[j];
					q2.V1.Scale = s;
					q2.V2.Scale = s;
					q2.V3.Scale = s;
					q2.V4.Scale = s;
				}
			}
			else
			{
				for (int k = 0; k < count; k++)
				{
					ref StandardParticleGeometry.ScaleQuad q3 = ref scaleQuads[k];
					Vector2 s2 = new Vector2(scaleData[k]);
					q3.V1.Scale = s2;
					q3.V2.Scale = s2;
					q3.V3.Scale = s2;
					q3.V4.Scale = s2;
				}
			}
		}
		else if (Scale2In.HasValue)
		{
			Vector2* scale2Data2 = (Vector2*)state.GetParticleData(Scale2In.Value, ParticleDataType.Vector2) + startIndex;
			StandardParticleGeometry.ScaleQuad* scaleQuads2 = geometry.ScaleQuads.GetUnsafeTempPointer(readOnly: false) + startIndex;
			for (int l = 0; l < count; l++)
			{
				ref StandardParticleGeometry.ScaleQuad q4 = ref scaleQuads2[l];
				Vector2 s3 = scale2Data2[l];
				q4.V1.Scale = s3;
				q4.V2.Scale = s3;
				q4.V3.Scale = s3;
				q4.V4.Scale = s3;
			}
		}
		if (RotationIn.HasValue)
		{
			float* rotData = (float*)state.GetParticleData(RotationIn.Value, ParticleDataType.Angle) + startIndex;
			StandardParticleGeometry.RotQuad* rotQuads = geometry.RotQuads.GetUnsafeTempPointer(readOnly: false) + startIndex;
			for (int m = 0; m < count; m++)
			{
				ref StandardParticleGeometry.RotQuad q5 = ref rotQuads[m];
				float r = rotData[m];
				q5.V1.Rotation = r;
				q5.V2.Rotation = r;
				q5.V3.Rotation = r;
				q5.V4.Rotation = r;
			}
		}
		if (ColorIn.HasValue)
		{
			Color* colorData = (Color*)state.GetParticleData(ColorIn.Value, ParticleDataType.Color) + startIndex;
			StandardParticleGeometry.ColorQuad* colorQuads = geometry.ColorQuads.GetUnsafeTempPointer(readOnly: false) + startIndex;
			for (int n = 0; n < count; n++)
			{
				ref StandardParticleGeometry.ColorQuad q6 = ref colorQuads[n];
				Color c2 = colorData[n];
				q6.V1.Color = c2;
				q6.V2.Color = c2;
				q6.V3.Color = c2;
				q6.V4.Color = c2;
			}
		}
		if (UvRectIn.HasValue)
		{
			Rect* uvRectData = (Rect*)state.GetParticleData(UvRectIn.Value, ParticleDataType.Vector4) + startIndex;
			StandardParticleGeometry.UvQuad* uvQuads = geometry.UvQuads.GetUnsafeTempPointer(readOnly: false) + startIndex;
			for (int num = 0; num < count; num++)
			{
				Rect uvRect = uvRectData[num];
				float uvRectLeft = uvRect.Left;
				float uvRectTop = uvRect.Top;
				float uvRectRight = uvRect.Right;
				float uvRectBottom = uvRect.Bottom;
				ref StandardParticleGeometry.UvQuad q7 = ref uvQuads[num];
				q7.V1.TextureUV.X = uvRectLeft;
				q7.V1.TextureUV.Y = uvRectTop;
				q7.V2.TextureUV.X = uvRectRight;
				q7.V2.TextureUV.Y = uvRectTop;
				q7.V3.TextureUV.X = uvRectLeft;
				q7.V3.TextureUV.Y = uvRectBottom;
				q7.V4.TextureUV.X = uvRectRight;
				q7.V4.TextureUV.Y = uvRectBottom;
			}
		}
	}

	/// <summary>
	/// Will be called when the particle geometry should be rendered.
	/// </summary>
	/// <param name="state">The ParticleSystemState object containing the particle data.</param>
	/// <param name="geometry">The object that stores and renders the particle geometry.</param>
	/// <param name="count">The number of particles in the system to be rendered.</param>
	protected override void DrawGeometry(GraphicsManager gfx, ParticleSystemState state, TGeometry geometry, int count)
	{
		if (gfx.Shader == null)
		{
			Shader shader = (gfx.Shader = DefaultParticleShader);
		}
		gfx.SetVector2(BuiltinShaderConstantIDs.BaseSize, BaseSize);
		DrawGeometryImpl(gfx, state, geometry, count);
	}

	/// <summary>
	/// Will be called when the particle geometry should be rendered.
	/// </summary>
	/// <param name="state">The ParticleSystemState object containing the particle data.</param>
	/// <param name="geometry">The object that stores and renders the particle geometry.</param>
	/// <param name="count">The number of particles in the system to be rendered.</param>
	protected abstract void DrawGeometryImpl(GraphicsManager gfx, ParticleSystemState state, TGeometry geometry, int count);

	/// <summary>
	/// Will be called to calculate the bounding rectangle around the specified range of particles.
	/// </summary>
	protected unsafe override Rect CalculateBoundingRect(ParticleSystemState state, int startIndex, int count)
	{
		Vector2* locData = (Vector2*)state.GetParticleData(LocationIn, ParticleDataType.Vector2) + startIndex;
		Rect r = new Rect(in *locData, in Vector2.Zero);
		for (int i = 1; i < count; i++)
		{
			Vector2 loc = locData[i];
			if (r.Left > loc.X)
			{
				r.Left = loc.X;
			}
			if (r.Right < loc.X)
			{
				r.Right = loc.X;
			}
			if (r.Top > loc.Y)
			{
				r.Top = loc.Y;
			}
			if (r.Bottom < loc.Y)
			{
				r.Bottom = loc.Y;
			}
		}
		float maxScale;
		if (ScaleIn.HasValue)
		{
			float* scaleData = (float*)state.GetParticleData(ScaleIn.Value, ParticleDataType.Float) + startIndex;
			maxScale = 0f;
			for (int j = 0; j < count; j++)
			{
				maxScale = Mathx.Max(maxScale, scaleData[j]);
			}
		}
		else
		{
			maxScale = 1f;
		}
		float inflate = Mathx.Max(BaseSize.X, BaseSize.Y) * 0.75f * maxScale;
		return r.Inflate(inflate, inflate);
	}

	/// <summary>
	/// Updates the size and DynamicStreaming state of the specified graphics array, initializing its elements if needed.
	/// </summary>
	protected static void UpdateGraphicsArray<T>(GraphicsManager gfx, ref GraphicsArray<T>? ga, int requiredSize, bool dynamicDiscard, T initWith, bool forceReInit = false) where T : unmanaged
	{
		requiredSize = Mathx.Max(requiredSize, 32);
		if (ga == null || dynamicDiscard != (ga.PerformanceMode == PerformanceMode.DynamicStreaming))
		{
			ga?.Dispose();
			if (dynamicDiscard)
			{
				ga = gfx.CreateGraphicsArray<T>(requiredSize, PerformanceMode.DynamicStreaming);
				return;
			}
			ga = gfx.CreateGraphicsArray<T>(requiredSize, PerformanceMode.Static);
			for (int i = 0; i < requiredSize; i++)
			{
				ga[i] = initWith;
			}
		}
		else if (ga.Size < requiredSize)
		{
			if (dynamicDiscard)
			{
				ga.Resize(requiredSize * 2, keepData: false);
				return;
			}
			int oldSize = ga.Size;
			ga.Resize(requiredSize);
			for (int j = ((!forceReInit) ? oldSize : 0); j < requiredSize; j++)
			{
				ga[j] = initWith;
			}
		}
		else if (forceReInit)
		{
			for (int k = 0; k < requiredSize; k++)
			{
				ga[k] = initWith;
			}
		}
	}
}
