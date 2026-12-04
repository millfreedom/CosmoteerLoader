using System;
using System.Collections.Generic;
using System.Reflection;
using Halfling.Geometry;
using Halfling.Graphics;
using Halfling.Graphics.RenderTrees;
using Halfling.Gui.Components.Rects;
using Halfling.ObjectText;
using Halfling.Serialization;
using Halfling.Serialization.Base;
using Halfling.Serialization.ObjectText;

namespace Halfling.Gui.Components.Graphics;

/// <summary>
/// A sprite displayed by a GUI widget.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
public class GuiSprite : ISprite, IMaterial, IObjectTextSerializable, IBaseSerializable<ObjectTextSerializer, IOTNode>, IWidgetSprite, IObjectTextContentDeserializable, IBaseContentDeserializable<ObjectTextSerializer, IOTNode>
{
	private readonly QuadNode _quadNode = new QuadNode();

	/// <summary>
	/// Gets the IRectProvider that provides the rect for this sprite.
	/// </summary>
	public IRectProvider RectProvider { get; }

	/// <summary>
	/// Gets or sets the Shader property value.
	/// This property will be copied by the CopySettingsFrom() method.
	/// </summary>
	[Serialize(Optional = true)]
	public Shader? Shader
	{
		get
		{
			return _quadNode.Shader;
		}
		set
		{
			_quadNode.Shader = value;
		}
	}

	/// <summary>
	/// Gets or sets a collection of constant values for the Shader.
	/// This collection may be null if there is no Shader or there are no constants set.
	/// This property will be copied by the CopySettingsFrom() method.
	/// </summary>
	[Serialize(Optional = true)]
	public ShaderConstantCollection? ShaderConstants
	{
		get
		{
			return _quadNode.ShaderConstants;
		}
		set
		{
			_quadNode.ShaderConstants = value;
		}
	}

	/// <summary>
	/// Gets or sets the Texture property value.
	/// This property will be copied by the CopySettingsFrom() method.
	/// </summary>
	[Serialize(Optional = true)]
	public Texture? Texture
	{
		get
		{
			return _quadNode.Texture;
		}
		set
		{
			_quadNode.Texture = value;
		}
	}

	/// <summary>
	/// Gets or sets the Color property value.
	/// This property will be copied by the CopySettingsFrom() method.
	/// </summary>
	[Serialize(Optional = true)]
	public Color Color
	{
		get
		{
			return _quadNode.Color;
		}
		set
		{
			_quadNode.Color = value;
		}
	}

	/// <summary>
	/// Gets or sets the TargetBlendMode property value.
	/// This property will be copied by the CopySettingsFrom() method.
	/// </summary>
	[Serialize(Optional = true)]
	public TargetBlendMode TargetBlendMode
	{
		get
		{
			return _quadNode.TargetBlendMode;
		}
		set
		{
			_quadNode.TargetBlendMode = value;
		}
	}

	/// <summary>
	/// Gets or sets the vertex color of the sprite.
	/// This property will be copied by the CopySettingsFrom() method.
	/// </summary>
	[Serialize(Optional = true)]
	public Color VertexColor
	{
		get
		{
			return _quadNode.GetQuadRef().V1.Color;
		}
		set
		{
			ref Quad quad = ref _quadNode.GetQuadRef();
			if (value != quad.V1.Color)
			{
				quad.SetColor(value);
				_quadNode.QuadRefModified();
			}
		}
	}

	/// <summary>
	/// Gets or sets the UV coordinates on Texture of the sprite.
	/// This property will be copied by the CopySettingsFrom() method.
	/// </summary>
	[Serialize(Optional = true)]
	public Rect UVRect
	{
		get
		{
			ref Quad quad = ref _quadNode.GetQuadRef();
			Vector2 tl = quad.V1.TextureUV;
			Vector2 br = quad.V4.TextureUV;
			return Rect.FromEdges(tl.X, tl.Y, br.X, br.Y);
		}
		set
		{
			_quadNode.GetQuadRef().SetUVs(value);
			_quadNode.QuadRefModified();
		}
	}

	/// <summary>
	/// Gets or sets the rotation of the sprite.
	/// This property will be copied by the CopySettingsFrom() method.
	/// </summary>
	[Serialize(Optional = true)]
	public Direction Rotation
	{
		get;
		set
		{
			if (field != value)
			{
				field = value;
				OnScreenRectChanged(null, null);
			}
		}
	}

	/// <summary>
	/// Gets or sets the amount by which the sprite will extend passed its rect.
	/// This property will be copied by the CopySettingsFrom() method.
	/// </summary>
	[Serialize(Optional = true)]
	public Borders Bleed
	{
		get;
		set
		{
			if (field != value)
			{
				field = value;
				OnScreenRectChanged(null, null);
			}
		}
	}

	/// <summary>
	/// Gets the size of the sprite.
	/// </summary>
	Vector2 ISprite.Size => RectProvider.ScreenRect.Size;

	/// <summary>
	/// Gets the underlying render tree leaf node for this GuiSprite.
	/// </summary>
	public IRenderTreeLeafNode LeafNode => _quadNode;

	/// <summary>
	/// Creates a new GuiSprite that renders a sprite to the rect provided by the specified IRectProvider.
	/// </summary>
	public GuiSprite(IRectProvider rectProvider)
	{
		if (rectProvider == null)
		{
			throw new ArgumentNullException("rectProvider");
		}
		_quadNode.Name = "GuiSprite";
		RectProvider = rectProvider;
		RectProvider.ScreenRectChanged += OnScreenRectChanged;
		OnScreenRectChanged(null, null);
	}

	/// <summary>
	/// Creates a new GuiSprite that renders a sprite to the rect provided by the specified IRectProvider,
	/// and initializes the GuiSprite to the specified sprite object.
	/// The size of the specified sprite will be ignored.
	/// </summary>
	public GuiSprite(IRectProvider rectProvider, ISprite sprite)
		: this(rectProvider)
	{
		CopyFrom(sprite);
	}

	/// <summary>
	/// Sets the properties of this GuiSprite to match those of the specified material.
	/// </summary>
	public void CopyFrom(IMaterial? material)
	{
		if (material != null)
		{
			Shader = material.Shader;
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
			Shader = null;
			ShaderConstants?.Clear();
			Texture = null;
			Color = Color.White;
			TargetBlendMode = TargetBlendMode.AlphaBlend;
		}
	}

	/// <summary>
	/// Sets the properties of this GuiSprite to match those of the specified material.
	/// The size of the specified sprite will be ignored.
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
	/// Copies settings from the specified GuiSprite.
	/// All properties that will be copied are documented as such; any other properties will not be copied.
	/// </summary>
	public void CopySettingsFrom(GuiSprite other)
	{
		if (other == null)
		{
			throw new ArgumentNullException("other");
		}
		CopyFrom(other);
		Rotation = other.Rotation;
		Bleed = other.Bleed;
	}

	/// <summary>
	/// Writes this object to the specified ObjectText node.
	/// </summary>
	void IBaseSerializable<ObjectTextSerializer, IOTNode>.WriteTo(ObjectTextSerializer s, IOTNode node, ProgressTracker? progressTracker, MemberInfo? member)
	{
		OTGroupNode g = node as OTGroupNode;
		if (g == null)
		{
			g = OTGroupNode.Replace(node, Array.Empty<string>(), Array.Empty<string>());
		}
		if (Shader != null)
		{
			s.WriteToPath(g, "Shader", Shader);
			if (ShaderConstants != null)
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
			s.WriteToPath(g, "Texture", Texture);
		}
		if (TargetBlendMode != TargetBlendMode.AlphaBlend || s.HasPath(g, "TargetBlendMode"))
		{
			s.WriteToPath(g, "TargetBlendMode", TargetBlendMode);
		}
		if (!Color.Equals(Material.GetDefaultColor(g)) || s.HasPath(g, "Color"))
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
	}

	/// <summary>
	/// Reads this object's content from the specified source object.
	/// </summary>
	void IBaseContentDeserializable<ObjectTextSerializer, IOTNode>.ReadContentFrom(ObjectTextSerializer s, IOTNode source, ProgressTracker? pt, MemberInfo? member)
	{
		if (!(source is OTGroupNode g))
		{
			throw new DeserializeException("Unable to read Material from non-Group node at path " + source.PathAndPosWithFile + ".");
		}
		using (pt?.BeginSubOperation(2.1f))
		{
			using (pt?.BeginSubOperation(1f, "Shader"))
			{
				if (s.TryReadFromPath<Shader>(g, "Shader", out var shader, ReadFlags.None, pt))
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
							ShaderConstants[sc.ID, sc.Type] = value;
						}
					}
				}
			}
			using (pt?.BeginSubOperation(1f, "Texture"))
			{
				Texture = s.ReadOptionalFromPath<Texture>(g, "Texture", null, ReadFlags.None, pt);
			}
			TargetBlendMode = s.ReadOptionalFromPath(g, "TargetBlendMode", TargetBlendMode.AlphaBlend);
			if (s.TryReadFromPath<Color>(g, "Color", out var color))
			{
				Color = color;
			}
			else
			{
				Color = Material.GetDefaultColor(g);
			}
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
		VertexColor = s.ReadOptionalFromPath(g, "VertexColor", Color.White);
		Bleed = s.ReadOptionalFromPath(g, "Bleed", Borders.Zero);
	}

	/// <summary>
	/// Called when the screen-relative rect of this GuiSprite has changed.
	/// </summary>
	private void OnScreenRectChanged(object? sender, RectEventArgs? e)
	{
		ref Quad quad = ref _quadNode.GetQuadRef();
		Rect r = Bleed.ExtendRect(RectProvider.ScreenRect);
		quad.SetPosition(r, Rotation);
		_quadNode.QuadRefModified();
	}
}
