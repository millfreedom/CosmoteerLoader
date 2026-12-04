using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Linq;
using System.Reflection;
using Halfling.Geometry;
using Halfling.ObjectText;
using Halfling.PortableHashing;
using Halfling.Serialization;
using Halfling.Serialization.Base;
using Halfling.Serialization.ObjectText;
using HalflingCore.Properties;

namespace Halfling.Graphics;

/// <summary>
/// Utility class for rendering circles to the screen.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[ReflectivePortableHashing(Explicit = true)]
public class CircleRenderer : ISprite, IMaterial, IRenderable, IDisposable, IObjectTextSerializable, IBaseSerializable<ObjectTextSerializer, IOTNode>, IObjectTextContentDeserializable, IBaseContentDeserializable<ObjectTextSerializer, IOTNode>
{
	private static readonly List<CircleDashInfo> s_defaultDashes = new List<CircleDashInfo> { CircleDashInfo.Default };

	private GraphicsList<Quad>? _quads;

	[Serialize(Optional = true, Alias = "Dashes")]
	[PortableHash]
	private List<CircleDashInfo>? _dashes;

	private bool _needsRecomputeQuads = true;

	/// <summary>
	/// Gets the default shader that will be used to render a circle if no custom shader is specified.
	/// </summary>
	public static Shader DefaultCircleShader { get; } = App.Graphics.Shaders.Create(Resources.DefaultCircleShader);

	/// <summary>
	/// Gets or sets the Shader used to render the circle. This must be a special shader specifically created for rendering circles.
	/// </summary>
	[Serialize(Optional = true)]
	[PortableHash]
	public Shader? Shader { get; set; } = DefaultCircleShader;

	/// <summary>
	/// Gets or sets a collection of constant values for the Shader.
	/// This collection may be null if there is no Shader or there are no constants set.
	/// </summary>
	[Serialize(Optional = true)]
	[PortableHash]
	public ShaderConstantCollection? ShaderConstants { get; set; }

	/// <summary>
	/// Gets or sets the Texture used to render the circle.
	/// </summary>
	[Serialize(Optional = true)]
	[PortableHash]
	public Texture? Texture { get; set; }

	/// <summary>
	/// Gets or sets the shader color used to render the circle.
	/// </summary>
	[Serialize(Optional = true)]
	[PortableHash]
	public Color Color { get; set; } = Color.White;

	/// <summary>
	/// Gets or sets the TargetBlendMode used to render the circle.
	/// </summary>
	[Serialize(Optional = true)]
	[PortableHash]
	public TargetBlendMode TargetBlendMode { get; set; } = TargetBlendMode.AlphaBlend;

	/// <summary>
	/// Gets or sets the vertex colors of both the inner and outer edges of this circle.
	/// If getting this property and the inner and outer vertex colors are now equal, an exception will be thrown.
	/// Modifying this property will force the underlying circle quads to be recomputed.
	/// </summary>
	[Serialize(Optional = true)]
	[PortableHash]
	public Color VertexColor
	{
		get
		{
			Color ret = InnerVertexColor;
			if (!OuterVertexColor.Equals(in ret))
			{
				throw new InvalidOperationException("InnerVertexColor is not the same as OuterVertexColor.");
			}
			return ret;
		}
		set
		{
			InnerVertexColor = value;
			OuterVertexColor = value;
		}
	}

	/// <summary>
	/// Gets or sets vertex color of the inner edge of the circle.
	/// Modifying this property will force the underlying circle quads to be recomputed.
	/// </summary>
	[Serialize(Optional = true)]
	[PortableHash]
	public Color InnerVertexColor
	{
		get;
		set
		{
			if (!value.Equals(in field))
			{
				field = value;
				_needsRecomputeQuads = true;
			}
		}
	} = Color.White;

	/// <summary>
	/// Gets or sets vertex color of the outer edge of the circle.
	/// Modifying this property will force the underlying circle quads to be recomputed.
	/// </summary>
	public Color OuterVertexColor
	{
		get;
		set
		{
			if (!value.Equals(in field))
			{
				field = value;
				_needsRecomputeQuads = true;
			}
		}
	} = Color.White;

	/// <summary>
	/// Gets the size of the sprite.
	/// </summary>
	Vector2 ISprite.Size => new Vector2(0f, 0f);

	/// <summary>
	/// Gets the UV coordinates on Texture from which the circle is rendered.
	/// The outer edge will equal UVRect.Top and the inner edge will equal UVRect.Bottom.
	/// The circle will loop from UVRect.Left to UVRect.Right.
	/// Modifying this property will force the underlying circle quads to be recomputed.
	/// </summary>
	[Serialize(Optional = true)]
	[PortableHash]
	public Rect UVRect
	{
		get;
		set
		{
			if (!value.Equals(in field))
			{
				field = value;
				_needsRecomputeQuads = true;
			}
		}
	} = new Rect(0f, 0f, 1f, 1f);

	/// <summary>
	/// Gets or sets the distance from the center of the circle to inside edge.
	/// </summary>
	[Serialize(Optional = true)]
	[PortableHash]
	public float InnerRadius
	{
		get;
		set
		{
			if (!value.Equals(field))
			{
				field = value;
				List<CircleDashInfo> dashes = _dashes;
				if (dashes != null && dashes.Count > 0)
				{
					_needsRecomputeQuads = true;
				}
			}
		}
	}

	/// <summary>
	/// Gets or sets the thickness of the circle as measured from its inner radius to its outer radius.
	/// </summary>
	[Serialize(Optional = true)]
	[PortableHash]
	public float Thickness
	{
		get;
		set
		{
			if (!value.Equals(field))
			{
				field = value;
				List<CircleDashInfo> dashes = _dashes;
				if (dashes != null && dashes.Count > 0)
				{
					_needsRecomputeQuads = true;
				}
			}
		}
	}

	/// <summary>
	/// Gets the distance from the center of the circle to the outside edge.
	/// This property cannot be set; use the Thickness property instead.
	/// </summary>
	public float OuterRadius => InnerRadius + Thickness;

	/// <summary>
	/// Gets or sets the number of quads that will be used to form the circle.
	/// The higher this value, the smoother the circle will appear.
	/// Modifying this property will force the underlying circle quads to be recomputed.
	/// </summary>
	[Serialize(Optional = true)]
	[PortableHash]
	public int QuadCount
	{
		get;
		set
		{
			if (value != field)
			{
				field = value;
				_needsRecomputeQuads = true;
			}
		}
	} = 32;

	/// <summary>
	/// Gets or sets the angular arc of the rendered circle. Anything less than 360-degrees
	/// will result in a pie-shape.
	/// Modifying this property will force the underlying circle quads to be recomputed.
	/// </summary>
	[Serialize(Optional = true)]
	[PortableHash]
	public Arc Arc
	{
		get;
		set
		{
			if (value != field)
			{
				field = value;
				_needsRecomputeQuads = true;
			}
		}
	} = Arc.ThreeSixty;

	/// <summary>
	/// Gets or sets the Z depth value of the rendered circle.
	/// Modifying this property will force the underlying circle quads to be recomputed.
	/// </summary>
	[Serialize(Optional = true)]
	[PortableHash]
	public float Z
	{
		get;
		set
		{
			if (!value.Equals(field))
			{
				field = value;
				_needsRecomputeQuads = true;
			}
		}
	}

	/// <summary>
	/// Gets or sets the CircleDashInfo for the specified dash index.
	/// By default a CircleRenderer will have NO dashes set and thus calling this will throw an exception.
	/// Dashes can be added or removed by calling AddDash(), AddDashes(), InsertDash(), InsertDashes(), RemoveDash(), and RemoveDashes().
	/// </summary>
	public CircleDashInfo this[int i]
	{
		get
		{
			return (_dashes ?? throw new ArgumentOutOfRangeException("i"))[i];
		}
		set
		{
			if (_dashes == null)
			{
				throw new ArgumentOutOfRangeException("i");
			}
			_dashes[i] = value;
			_needsRecomputeQuads = true;
		}
	}

	/// <summary>
	/// Gets the number of custom CircleDashInfo objects defined.
	/// </summary>
	public int DashCount => _dashes?.Count ?? 0;

	/// <summary>
	/// Gets or sets the number of times that the dashes will repeat. The default is 0.
	/// </summary>
	[Serialize(Optional = true)]
	[PortableHash]
	public int DashRepeat
	{
		get;
		set
		{
			field = value;
			_needsRecomputeQuads = true;
		}
	}

	/// <summary>
	/// Creates a new CircleRenderer with all default properties.
	/// </summary>
	public CircleRenderer()
	{
	}

	/// <summary>
	/// Creates a new CircleRenderer by copying all of the properties of the specified CircleRenderer.
	/// </summary>
	public CircleRenderer(CircleRenderer other)
	{
		CopyFrom(other);
	}

	/// <summary>
	/// Creates a new CircleRenderer initialized from the specified parameters and by copy properties
	/// from the specified ISprite.
	/// </summary>
	public CircleRenderer(ISprite? copyFrom, float thickness, float innerRadius, int quadCount)
	{
		CopyFrom(copyFrom);
		Thickness = thickness;
		InnerRadius = innerRadius;
		QuadCount = quadCount;
	}

	/// <summary>
	/// Releases the graphics resources allocated by this CircleRenderer.
	/// </summary>
	public void Dispose()
	{
		_quads?.Dispose();
		GC.SuppressFinalize(this);
	}

	/// <summary>
	/// Sets the properties of this CircleRenderer to match those of the specified material.
	/// </summary>
	public void CopyFrom(IMaterial? material)
	{
		if (material != null)
		{
			Shader = material.Shader ?? DefaultCircleShader;
			ShaderConstants?.Clear();
			ShaderConstantCollection shaderConstants = material.ShaderConstants;
			if (shaderConstants != null && shaderConstants.Count > 0)
			{
				if (ShaderConstants == null)
				{
					shaderConstants = (ShaderConstants = new ShaderConstantCollection());
				}
				ShaderConstants.AddRange(material.ShaderConstants);
			}
			Texture = material.Texture;
			Color = material.Color;
			TargetBlendMode = material.TargetBlendMode;
		}
		else
		{
			Shader = DefaultCircleShader;
			ShaderConstants?.Clear();
			Texture = null;
			Color = Color.White;
			TargetBlendMode = TargetBlendMode.AlphaBlend;
		}
	}

	/// <summary>
	/// Sets the properties of this CircleRenderer to match those of the specified sprite.
	/// </summary>
	public void CopyFrom(ISprite? sprite)
	{
		CopyFrom((IMaterial?)sprite);
		if (sprite != null)
		{
			VertexColor = sprite.VertexColor;
			UVRect = sprite.UVRect;
		}
		else
		{
			VertexColor = Color.Zero;
			UVRect = Rect.Zero;
		}
	}

	/// <summary>
	/// Sets the properties of this CircleRenderer to match those of the specified CircleRenderer.
	/// </summary>
	public void CopyFrom(CircleRenderer other)
	{
		if (other == null)
		{
			throw new ArgumentNullException("other");
		}
		CopyFrom((ISprite?)other);
		Thickness = other.Thickness;
		InnerRadius = other.InnerRadius;
		QuadCount = other.QuadCount;
		Arc = other.Arc;
		Z = other.Z;
		_dashes = ((other._dashes != null) ? new List<CircleDashInfo>(other._dashes) : null);
		DashRepeat = other.DashRepeat;
		_needsRecomputeQuads = true;
	}

	/// <summary>
	/// Draws a circle to the screen according to the properties of this CircleRenderer.
	/// This will set the specified GraphicsManager's material properties and then draw the circle.
	/// </summary>
	public void Draw(GraphicsManager gfx)
	{
		if (gfx == null)
		{
			throw new ArgumentNullException("gfx");
		}
		gfx.SetToMaterial(this);
		DrawQuads(gfx);
	}

	/// <summary>
	/// Draws a circle to the screen according to the properties of this CircleRenderer.
	/// This will set the specified GraphicsManager's material properties and then draw the circle.
	/// </summary>
	public void Draw(GraphicsManager gfx, Vector2 loc, Color colorFactor)
	{
		if (gfx == null)
		{
			throw new ArgumentNullException("gfx");
		}
		using (gfx.PushTransformMultiply(Matrix.Translation(in loc)))
		{
			gfx.SetToMaterial(this);
			gfx.Color *= colorFactor;
			DrawQuads(gfx);
		}
	}

	/// <summary>
	/// Draws a circle to the screen according to the properties of this CircleRenderer.
	/// Does *not* first set any GraphicsManager material properties, except for the "_innerRadius" shader constant.
	/// </summary>
	public void DrawQuads(GraphicsManager gfx)
	{
		if (gfx == null)
		{
			throw new ArgumentNullException("gfx");
		}
		if (_needsRecomputeQuads)
		{
			RecomputeQuads(gfx);
		}
		gfx.SetFloat(BuiltinShaderConstantIDs.InnerRadius, InnerRadius);
		gfx.SetFloat(BuiltinShaderConstantIDs.Thickness, Thickness);
		gfx.Draw(_quads);
	}

	/// <summary>
	/// Adds a dash to the end of the list of dashes to be rendered by this CircleRenderer.
	/// </summary>
	public void AddDash(CircleDashInfo dashInfo)
	{
		if (_dashes == null)
		{
			_dashes = new List<CircleDashInfo>();
		}
		_dashes.Add(dashInfo);
		_needsRecomputeQuads = true;
	}

	/// <summary>
	/// Adds a collection of dashes to the end of the list of dashes to be rendered by this CircleRenderer.
	/// </summary>
	public void AddDashes(IEnumerable<CircleDashInfo> dashInfos)
	{
		if (dashInfos == null)
		{
			throw new ArgumentNullException("dashInfos");
		}
		if (_dashes == null)
		{
			_dashes = new List<CircleDashInfo>();
		}
		_dashes.AddRange(dashInfos);
		_needsRecomputeQuads = true;
	}

	/// <summary>
	/// Inserts a dash into the list of dashes to be rendered by this CircleRenderer.
	/// </summary>
	public void InsertDash(int index, CircleDashInfo dashInfo)
	{
		if (_dashes == null)
		{
			_dashes = new List<CircleDashInfo>();
		}
		_dashes.Insert(index, dashInfo);
		_needsRecomputeQuads = true;
	}

	/// <summary>
	/// Inserts a collection of dashes into the list of dashes to be rendered by this CircleRenderer.
	/// </summary>
	public void InsertDashes(int index, IEnumerable<CircleDashInfo> dashInfos)
	{
		if (dashInfos == null)
		{
			throw new ArgumentNullException("dashInfos");
		}
		if (_dashes == null)
		{
			_dashes = new List<CircleDashInfo>();
		}
		_dashes.InsertRange(index, dashInfos);
		_needsRecomputeQuads = true;
	}

	/// <summary>
	/// Removes the dash at the specified index from the list of dashes to be rendered by this CircleRenderer.
	/// </summary>
	public void RemoveDash(int index)
	{
		if (_dashes == null)
		{
			throw new ArgumentOutOfRangeException("index");
		}
		_dashes.RemoveAt(index);
		_needsRecomputeQuads = true;
	}

	/// <summary>
	/// Removes the specified range of dashes from the list of dashes to be rendered by this CircleRenderer.
	/// </summary>
	public void RemoveDashes(int startIndex, int count)
	{
		if (_dashes == null)
		{
			throw new InvalidOperationException("No dashes to remove.");
		}
		_dashes.RemoveRange(startIndex, count);
		_needsRecomputeQuads = true;
	}

	/// <summary>
	/// Writes this CircleRenderer to the specified ObjectText node.
	/// </summary>
	void IBaseSerializable<ObjectTextSerializer, IOTNode>.WriteTo(ObjectTextSerializer s, IOTNode node, ProgressTracker? progressTracker, MemberInfo? member)
	{
		OTGroupNode g = node as OTGroupNode;
		if (g == null)
		{
			g = OTGroupNode.Replace(node, Array.Empty<string>(), Array.Empty<string>());
		}
		if (Shader != DefaultCircleShader)
		{
			s.WriteToPath(g, "Shader", Shader, typeof(Shader));
			if (Shader != null && ShaderConstants != null)
			{
				foreach (var (tuple2, obj2) in ShaderConstants)
				{
					ShaderConstantID id = tuple2.Item1;
					ShaderConstantType type = tuple2.Item2;
					object value = obj2;
					if (Shader.DefinesConstant(id, type))
					{
						s.WriteToPath(g, id.GetConstantName(type), value);
					}
				}
			}
		}
		else if (s.HasPath(g, "Shader"))
		{
			g["Shader"].Parent.LocalChildren.Remove("Shader");
		}
		if (Texture != null || s.HasPath(g, "Texture"))
		{
			s.WriteToPath(g, "Texture", Texture, typeof(Texture));
		}
		if (TargetBlendMode != TargetBlendMode.AlphaBlend || s.HasPath(g, "TargetBlendMode"))
		{
			s.WriteToPath(g, "TargetBlendMode", TargetBlendMode);
		}
		if (!Color.Equals(GetDefaultColor(g)) || s.HasPath(g, "Color"))
		{
			s.WriteToPath(g, "Color", Color);
		}
		if (VertexColor != Color.White || s.HasPath(g, "VertexColor"))
		{
			s.WriteToPath(g, "VertexColor", VertexColor);
		}
		if (s.HasPath(g, "UVRect"))
		{
			s.WriteToPath(g, "UVRect", UVRect);
		}
		else if (Texture != null)
		{
			if (!UVRect.Equals(Texture.SourceUVRect) || s.HasPath(g, "Source"))
			{
				s.WriteToPath(g, "Source", Texture.GetPixelSourceRect(UVRect));
			}
		}
		else if (UVRect != Rect.Zero)
		{
			s.WriteToPath(g, "UVRect", UVRect);
		}
		if ((!Thickness.Equals(1f) && (!s.HasPath(g, "InnerRadius") || !s.HasPath(g, "OuterRadius"))) || s.HasPath(g, "Thickness"))
		{
			s.WriteToPath(g, "Thickness", Thickness);
		}
		if ((!InnerRadius.Equals(0f) && (!s.HasPath(g, "Thickness") || !s.HasPath(g, "OuterRadius"))) || s.HasPath(g, "InnerRadius"))
		{
			s.WriteToPath(g, "InnerRadius", InnerRadius);
		}
		if (s.HasPath(g, "OuterRadius"))
		{
			s.WriteToPath(g, "OuterRadius", OuterRadius);
		}
		if (QuadCount != 32 || s.HasPath(g, "QuadCount"))
		{
			s.WriteToPath(g, "QuadCount", QuadCount);
		}
		if (Arc != Arc.ThreeSixty || s.HasPath(g, "Arc"))
		{
			s.WriteToPath(g, "Arc", Arc);
		}
		if (!Z.Equals(0f) || s.HasPath(g, "Z"))
		{
			s.WriteToPath(g, "Z", Z);
		}
		List<CircleDashInfo> dashes = _dashes;
		if (dashes != null && dashes.Count > 0)
		{
			s.WriteToPath(g, "Dashes", _dashes);
		}
		if (DashRepeat != 0 || s.HasPath(g, "DashRepeat"))
		{
			s.WriteToPath(g, "DashRepeat", DashRepeat);
		}
	}

	/// <summary>
	/// Reads this object's content from the specified source object.
	/// </summary>
	void IBaseContentDeserializable<ObjectTextSerializer, IOTNode>.ReadContentFrom(ObjectTextSerializer s, IOTNode source, ProgressTracker? progressTracker, MemberInfo? member)
	{
		if (!(source is OTGroupNode g))
		{
			throw new DeserializeException("Unable to deserialize a CircleRenderer from non-Group node at path " + source.PathAndPosWithFile + ".");
		}
		if (s.TryReadFromPath<Shader>(g, "Shader", out var shader))
		{
			Shader = shader;
			foreach (ShaderConstant sc in Shader.Constants)
			{
				if (s.TryReadFromPath(g, sc.Name, sc.SystemType, out object value))
				{
					if (ShaderConstants == null)
					{
						ShaderConstantCollection shaderConstantCollection = (ShaderConstants = new ShaderConstantCollection());
					}
					ShaderConstants.Add(sc.ID, sc.Type, value);
				}
			}
		}
		if (s.TryReadFromPath<Texture>(g, "Texture", out var tex))
		{
			Texture = tex;
		}
		if (s.TryReadFromPath<TargetBlendMode>(g, "TargetBlendMode", out var tbm))
		{
			TargetBlendMode = tbm;
		}
		if (s.TryReadFromPath<Color>(g, "Color", out var color))
		{
			Color = color;
		}
		else
		{
			Color = GetDefaultColor(g);
		}
		if (s.TryReadFromPath<Rect>(g, "UVRect", out var uvRect))
		{
			UVRect = uvRect;
		}
		else if (Texture != null)
		{
			if (s.TryReadFromPath<Rect>(g, "Source", out var sourceRect))
			{
				UVRect = Texture.GetUVRect(sourceRect);
			}
			else
			{
				UVRect = Texture.SourceUVRect;
			}
		}
		else
		{
			UVRect = Rect.Zero;
		}
		if (s.TryReadFromPath<Color>(g, "VertexColor", out var vertexColor))
		{
			VertexColor = vertexColor;
		}
		if (s.TryReadFromPath<float>(g, "Thickness", out var thickness))
		{
			Thickness = thickness;
		}
		if (s.TryReadFromPath<float>(g, "InnerRadius", out var innerRadius))
		{
			InnerRadius = innerRadius;
		}
		if (s.TryReadFromPath<float>(g, "OuterRadius", out var outerRadius))
		{
			if (s.TryReadFromPath<float>(g, "InnerRadius", out innerRadius))
			{
				Thickness = outerRadius - InnerRadius;
			}
			else
			{
				InnerRadius = outerRadius - Thickness;
			}
		}
		if (s.TryReadFromPath<int>(g, "QuadCount", out var quadCount))
		{
			QuadCount = quadCount;
		}
		if (s.TryReadFromPath<Arc>(g, "Arc", out var arc))
		{
			Arc = arc;
		}
		if (s.TryReadFromPath<float>(g, "Z", out var z))
		{
			Z = z;
		}
		if (s.TryReadFromPath<List<CircleDashInfo>>(g, "Dashes", out var dashes))
		{
			_dashes = dashes;
		}
		if (s.TryReadFromPath<int>(g, "DashRepeat", out var dashRepeat))
		{
			DashRepeat = dashRepeat;
		}
	}

	/// <summary>
	/// Recomputes the quads necessary to render a circle using the current properties.
	/// </summary>
	[MemberNotNull("_quads")]
	private void RecomputeQuads(GraphicsManager gfx)
	{
		if (_quads == null)
		{
			_quads = new GraphicsList<Quad>(App.Graphics, QuadCount, PerformanceMode.Dynamic);
		}
		_quads.Clear();
		List<CircleDashInfo> dashes = _dashes;
		bool hasCustomDashes = dashes != null && dashes.Count > 0;
		List<CircleDashInfo> dashes2 = (hasCustomDashes ? _dashes : s_defaultDashes);
		float totalDashWeight = dashes2.Sum((CircleDashInfo circleDashInfo) => circleDashInfo.SizeWeight);
		float angle = Arc.NearEdge;
		float anglePerRepeat = (float)Arc.Width / (float)(DashRepeat + 1);
		float quadsPerAngle = (float)QuadCount / (float)Arc.Width;
		float outerRadius = (hasCustomDashes ? OuterRadius : 1f);
		for (int r = 0; r <= DashRepeat; r++)
		{
			for (int d = 0; d < dashes2.Count; d++)
			{
				CircleDashInfo dashInfo = dashes2[d];
				float dashFraction = dashInfo.SizeWeight / totalDashWeight;
				float dashAngularWidth = anglePerRepeat * dashFraction;
				float dashLength = dashAngularWidth * outerRadius;
				float beginCapLength = dashInfo.BeginCapLength + dashInfo.BeginCapLengthPerThickness * Thickness;
				float endCapLength = dashInfo.EndCapLength + dashInfo.EndCapLengthPerThickness * Thickness;
				float beginCapInsideFraction = 1f - dashInfo.BeginCapOverhangFraction;
				float endCapInsideFraction = 1f - dashInfo.EndCapOverhangFraction;
				float totalCapProportion = (beginCapLength * beginCapInsideFraction + endCapLength * endCapInsideFraction) / dashLength;
				if (totalCapProportion > 1f)
				{
					beginCapLength /= totalCapProportion;
					endCapLength /= totalCapProportion;
				}
				float beginCapOverhang = beginCapLength * dashInfo.BeginCapOverhangFraction;
				float endCapOverhang = endCapLength * dashInfo.EndCapOverhangFraction;
				angle -= beginCapOverhang / outerRadius;
				if (beginCapLength > 0f)
				{
					_AddQuads(beginCapLength, dashInfo.BeginCapURange);
				}
				float dashMainLength = Mathx.Max(dashLength - beginCapLength * beginCapInsideFraction - endCapLength * endCapInsideFraction, 0f);
				if (dashMainLength > 0f)
				{
					_AddQuads(dashMainLength, dashInfo.DashURange);
				}
				if (endCapLength > 0f)
				{
					_AddQuads(endCapLength, dashInfo.EndCapURange);
				}
				angle -= endCapOverhang / outerRadius;
			}
		}
		_needsRecomputeQuads = false;
		void _AddQuads(float length, Range<float> uRange)
		{
			uRange = new Range<float>(Mathx.UnclampedLerp(UVRect.XRange, uRange.Min), Mathx.UnclampedLerp(UVRect.XRange, uRange.Max));
			float angularWidth = length / outerRadius;
			int count = Mathx.Max((int)Mathx.Round(angularWidth * quadsPerAngle), 1);
			float angleIncrement = angularWidth / (float)count;
			Quad quad = default;
			_MakeVerts(out quad.V3, out quad.V1, 0f, uRange);
			for (int i = 0; i < count; i++)
			{
				angle += angleIncrement;
				_MakeVerts(out quad.V4, out quad.V2, (float)(i + 1) / (float)count, uRange);
				_quads.Add(quad);
				quad.V1 = quad.V2;
				quad.V3 = quad.V4;
			}
		}
		void _MakeVerts(out Vert innerVert, out Vert outerVert, float uT, Range<float> uRange)
		{
			Vector2 angleVec = Vector2.FromAngle(angle);
			Vector2 outerLoc = angleVec * 2f;
			float u = Mathx.UnclampedLerp(uRange, uT);
			innerVert = new Vert(new Vector3(in angleVec, Z), InnerVertexColor, new Vector2(u, UVRect.Bottom));
			outerVert = new Vert(new Vector3(in outerLoc, Z), OuterVertexColor, new Vector2(u, UVRect.Top));
		}
	}

	/// <summary>
	/// Returns the default color given the specified ObjectText group.
	/// </summary>
	private static Color GetDefaultColor(OTGroupNode group)
	{
		if (group.Count != 0)
		{
			return Color.White;
		}
		return Color.Zero;
	}
}
