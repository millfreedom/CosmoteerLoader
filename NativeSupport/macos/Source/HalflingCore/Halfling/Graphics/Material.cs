using System;
using System.Collections.Generic;
using System.Reflection;
using Halfling.ObjectText;
using Halfling.Serialization;
using Halfling.Serialization.Base;
using Halfling.Serialization.ObjectText;

namespace Halfling.Graphics;

/// <summary>
/// Stores Texture and other material property values.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
public class Material : IMaterial, IObjectTextSerializable, IBaseSerializable<ObjectTextSerializer, IOTNode>, IObjectTextContentDeserializable, IBaseContentDeserializable<ObjectTextSerializer, IOTNode>
{
	/// <summary>
	/// Gets or sets the Shader property value.
	/// </summary>
	[Serialize(Optional = true)]
	public Shader? Shader { get; set; }

	/// <summary>
	/// Gets or sets a collection of constant values for the Shader.
	/// This collection may be null if there is no Shader or there are no constants set.
	/// </summary>
	[Serialize(Optional = true)]
	public ShaderConstantCollection? ShaderConstants { get; set; }

	/// <summary>
	/// Gets or sets the Texture property value.
	/// </summary>
	[Serialize(Optional = true)]
	public Texture? Texture { get; set; }

	/// <summary>
	/// Gets or sets the Color property value.
	/// </summary>
	[Serialize(Optional = true)]
	public Color Color { get; set; }

	/// <summary>
	/// Gets or sets the TargetBlendMode property value.
	/// </summary>
	[Serialize(Optional = true)]
	public TargetBlendMode TargetBlendMode { get; set; } = TargetBlendMode.AlphaBlend;

	/// <summary>
	/// Creates a new Material initialized with the default values.
	/// </summary>
	public Material()
	{
	}

	/// <summary>
	/// Creates a new Material initialized with the specified values.
	/// </summary>
	public Material(Texture? texture)
	{
		Texture = texture;
		Color = Color.White;
	}

	/// <summary>
	/// Creates a new Material initialized with the specified values.
	/// </summary>
	public Material(Texture? texture, Color color)
	{
		Texture = texture;
		Color = color;
	}

	/// <summary>
	/// Creates a new Material initialized with the specified values.
	/// </summary>
	public Material(Shader? shader, ShaderConstantCollection? shaderConstants = null)
	{
		Shader = shader;
		ShaderConstants = shaderConstants;
		Color = Color.White;
	}

	/// <summary>
	/// Creates a new Material initialized with the specified values.
	/// </summary>
	public Material(Shader? shader, Texture? texture, ShaderConstantCollection? shaderConstants = null)
	{
		Shader = shader;
		ShaderConstants = shaderConstants;
		Texture = texture;
		Color = Color.White;
	}

	/// <summary>
	/// Creates a new Material initialized with the specified values.
	/// </summary>
	public Material(Shader? shader, Texture? texture, Color color, ShaderConstantCollection? shaderConstants = null)
	{
		Shader = shader;
		ShaderConstants = shaderConstants;
		Texture = texture;
		Color = color;
	}

	/// <summary>
	/// Creates a new Material initialized from the specified properties.
	/// </summary>
	public Material(IMaterial material)
	{
		if (material == null)
		{
			throw new ArgumentNullException("material");
		}
		Shader = material.Shader;
		ShaderConstantCollection shaderConstants = material.ShaderConstants;
		if (shaderConstants != null && shaderConstants.Count > 0)
		{
			ShaderConstants = new ShaderConstantCollection(material.ShaderConstants);
		}
		Texture = material.Texture;
		Color = material.Color;
		TargetBlendMode = material.TargetBlendMode;
	}

	/// <summary>
	/// Writes this object to the specified ObjectText node.
	/// </summary>
	void IBaseSerializable<ObjectTextSerializer, IOTNode>.WriteTo(ObjectTextSerializer s, IOTNode node, ProgressTracker? progressTracker, MemberInfo? member)
	{
		WriteTo(s, node, member);
	}

	/// <summary>
	/// Reads this object's content from the specified source object.
	/// </summary>
	void IBaseContentDeserializable<ObjectTextSerializer, IOTNode>.ReadContentFrom(ObjectTextSerializer s, IOTNode source, ProgressTracker? progressTracker, MemberInfo? member)
	{
		ReadContentFrom(s, source, member, progressTracker);
	}

	/// <summary>
	/// Returns the default color given the specified ObjectText group.
	/// </summary>
	public static Color GetDefaultColor(OTGroupNode group)
	{
		if (group.Count != 0)
		{
			return Color.White;
		}
		return Color.Zero;
	}

	/// <summary>
	/// Writes this Material to the specified ObjectText node.
	/// </summary>
	protected virtual void WriteTo(ObjectTextSerializer s, IOTNode node, MemberInfo? member)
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
		if (!Color.Equals(GetDefaultColor(g)) || s.HasPath(g, "Color"))
		{
			s.WriteToPath(g, "Color", Color);
		}
	}

	/// <summary>
	/// Reads the content of this Material from the specified ObjectText node.
	/// </summary>
	protected virtual void ReadContentFrom(ObjectTextSerializer s, IOTNode source, MemberInfo? member, ProgressTracker? pt)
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
							ShaderConstants.Add(sc.ID, sc.Type, value);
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
				Color = GetDefaultColor(g);
			}
		}
	}
}
