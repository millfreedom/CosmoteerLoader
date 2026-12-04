using System;
using System.Reflection;
using Halfling.Geometry;
using Halfling.ObjectText;
using Halfling.Serialization;
using Halfling.Serialization.ObjectText;

namespace Halfling.Graphics;

/// <summary>
/// Serializes ISprite objects to ObjectText nodes.
/// </summary>
[DefaultSerializer]
public class SpriteInterfaceSerializer : MaterialInterfaceSerializer
{
	public override bool CanWrite(Type type)
	{
		return type == typeof(ISprite);
	}

	public override void Write(ObjectTextSerializer s, IOTNode node, object? obj, Type type, ProgressTracker? progressTracker, MemberInfo? member)
	{
		OTGroupNode g = node as OTGroupNode;
		if (g == null)
		{
			g = OTGroupNode.Replace(node, Array.Empty<string>(), Array.Empty<string>());
		}
		ISprite sprite = (ISprite)obj;
		if (sprite.VertexColor != Color.White || s.HasPath(g, "VertexColor"))
		{
			s.WriteToPath(g, "VertexColor", sprite.VertexColor);
		}
		if (!sprite.Size.Equals(GetDefaultSize(sprite)) || s.HasPath(g, "Size"))
		{
			s.WriteToPath(g, "Size", sprite.Size);
		}
		if (s.HasPath(g, "UVRect"))
		{
			s.WriteToPath(g, "UVRect", sprite.UVRect);
		}
		else if (sprite.Texture != null)
		{
			if (!sprite.UVRect.Equals(sprite.Texture.SourceUVRect) || s.HasPath(g, "Source"))
			{
				s.WriteToPath(g, "Source", sprite.Texture.GetPixelSourceRect(sprite.UVRect));
			}
		}
		else if (sprite.UVRect != Quad.DefaultUVRect)
		{
			s.WriteToPath(g, "UVRect", sprite.UVRect);
		}
		base.Write(s, g, obj, type, progressTracker, member);
	}

	/// <summary>
	/// Returns the default size given this Sprite's textures.
	/// </summary>
	private static Vector2 GetDefaultSize(ISprite sprite)
	{
		IntVector2? intVector = sprite.Texture?.ActualSize;
		Vector2? vector = (intVector.HasValue ? new Vector2?(intVector.GetValueOrDefault()) : ((Vector2?)null));
		Vector2 v = sprite.UVRect.Size;
		return (vector.HasValue ? new Vector2?(vector.GetValueOrDefault() * v) : ((Vector2?)null)) ?? Vector2.Zero;
	}
}
