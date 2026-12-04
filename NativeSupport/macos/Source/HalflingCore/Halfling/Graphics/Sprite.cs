using System;
using System.Reflection;
using Halfling.Geometry;
using Halfling.ObjectText;
using Halfling.PortableHashing;
using Halfling.Serialization;
using Halfling.Serialization.ObjectText;

namespace Halfling.Graphics;

/// <summary>
/// Extends the Material class to provide color, size, and uv rectangle properties.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[ReflectivePortableHashing(Explicit = true)]
public class Sprite : Material, ISprite, IMaterial
{
	/// <summary>
	/// Gets or sets the vertex color of the Sprite.
	/// </summary>
	[Serialize(Optional = true)]
	[PortableHash]
	public Color VertexColor { get; set; }

	/// <summary>
	/// Gets or sets the size of the Sprite.
	/// </summary>
	[Serialize(Optional = true)]
	[PortableHash]
	public Vector2 Size { get; set; }

	/// <summary>
	/// Gets or sets the UV rect on Texture of the Sprite.
	/// </summary>
	[Serialize(Optional = true)]
	[PortableHash]
	public Rect UVRect { get; set; }

	/// <summary>
	/// Creates a new Sprite initialized with the default values.
	/// </summary>
	public Sprite()
	{
	}

	/// <summary>
	/// Creates a new Sprite initialized with the specified values.
	/// </summary>
	public Sprite(Texture? texture, Color vertexColor, Vector2 size, Rect uvRect)
		: base(texture)
	{
		VertexColor = vertexColor;
		Size = size;
		UVRect = uvRect;
	}

	/// <summary>
	/// Creates a new Sprite initialized with the specified values.
	/// </summary>
	public Sprite(Texture? texture)
		: base(texture)
	{
		VertexColor = Color.White;
		if (Texture != null)
		{
			Size = Texture.SourceSize;
			UVRect = Texture.SourceUVRect;
		}
		else
		{
			Size = Vector2.Zero;
			UVRect = Quad.DefaultUVRect;
		}
	}

	/// <summary>
	/// Creates a new Sprite initialized with the specified values.
	/// </summary>
	public Sprite(Shader? shader, Color vertexColor, Vector2 size, Rect uvRect, ShaderConstantCollection? shaderConstants = null)
		: base(shader, shaderConstants)
	{
		VertexColor = vertexColor;
		Size = size;
		UVRect = uvRect;
	}

	/// <summary>
	/// Creates a new Sprite initialized with the specified values.
	/// </summary>
	public Sprite(Shader? shader, Texture? texture, Color vertexColor, Vector2 size, Rect uvRect, ShaderConstantCollection? shaderConstants = null)
		: base(shader, texture, shaderConstants)
	{
		VertexColor = vertexColor;
		Size = size;
		UVRect = uvRect;
	}

	/// <summary>
	/// Creates a new Sprite initialized with the specified values.
	/// </summary>
	public Sprite(Shader? shader, Texture? texture, ShaderConstantCollection? shaderConstants = null)
		: base(shader, texture, shaderConstants)
	{
		VertexColor = Color.White;
		if (Texture != null)
		{
			Size = Texture.SourceSize;
			UVRect = Texture.SourceUVRect;
		}
		else
		{
			Size = Vector2.Zero;
			UVRect = Quad.DefaultUVRect;
		}
	}

	/// <summary>
	/// Creates a new Sprite initialized from the specified material plus the specified values.
	/// </summary>
	public Sprite(IMaterial material, Color vertexColor, Vector2 size, Rect uvRect)
		: base(material)
	{
		VertexColor = vertexColor;
		Size = size;
		UVRect = uvRect;
	}

	/// <summary>
	/// Creates a new Sprite initialized from the specified material.
	/// </summary>
	public Sprite(IMaterial material)
		: base(material)
	{
		VertexColor = Color.White;
		if (Texture != null)
		{
			Size = Texture.SourceSize;
			UVRect = Texture.SourceUVRect;
		}
		else
		{
			Size = Vector2.Zero;
			UVRect = Quad.DefaultUVRect;
		}
	}

	/// <summary>
	/// Creates a new Sprite initialized from the specified sprite.
	/// </summary>
	public Sprite(ISprite sprite)
		: base(sprite)
	{
		if (sprite == null)
		{
			throw new ArgumentNullException("sprite");
		}
		VertexColor = sprite.VertexColor;
		Size = sprite.Size;
		UVRect = sprite.UVRect;
	}

	/// <summary>
	/// Writes this Sprite to the specified ObjectText node.
	/// </summary>
	protected override void WriteTo(ObjectTextSerializer s, IOTNode node, MemberInfo? member)
	{
		OTGroupNode g = node as OTGroupNode;
		if (g == null)
		{
			g = OTGroupNode.Replace(node, Array.Empty<string>(), Array.Empty<string>());
		}
		base.WriteTo(s, g, member);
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
		else if (UVRect != Quad.DefaultUVRect)
		{
			s.WriteToPath(g, "UVRect", UVRect);
		}
		if (!Size.Equals(GetDefaultSize(Texture, UVRect)) || s.HasPath(g, "Size"))
		{
			s.WriteToPath(g, "Size", Size);
		}
		if (VertexColor != Color.White || s.HasPath(g, "VertexColor"))
		{
			s.WriteToPath(g, "VertexColor", VertexColor);
		}
	}

	/// <summary>
	/// Reads the content of this Material from the specified ObjectText node.
	/// </summary>
	protected override void ReadContentFrom(ObjectTextSerializer s, IOTNode source, MemberInfo? member, ProgressTracker? pt)
	{
		base.ReadContentFrom(s, source, member, pt);
		if (!(source is OTGroupNode g))
		{
			throw new DeserializeException("Unable to deserialize a Sprite from non-Group node at path " + source.PathAndPosWithFile + ".");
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
			UVRect = Quad.DefaultUVRect;
		}
		if (s.TryReadFromPath<Vector2>(g, "Size", out var size))
		{
			Size = size;
		}
		else
		{
			Size = GetDefaultSize(Texture, UVRect);
		}
		VertexColor = s.ReadOptionalFromPath(g, "VertexColor", Color.White);
	}

	/// <summary>
	/// Returns the default size given this Sprite's textures.
	/// </summary>
	private static Vector2 GetDefaultSize(Texture? tex, Rect uvRect)
	{
		IntVector2? intVector = tex?.ActualSize;
		Vector2? vector = (intVector.HasValue ? new Vector2?(intVector.GetValueOrDefault()) : ((Vector2?)null));
		Vector2 v = uvRect.Size;
		return (vector.HasValue ? new Vector2?(vector.GetValueOrDefault() * v) : ((Vector2?)null)) ?? Vector2.Zero;
	}
}
