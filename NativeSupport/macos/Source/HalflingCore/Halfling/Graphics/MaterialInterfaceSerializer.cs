using System;
using System.Collections.Generic;
using System.Reflection;
using Halfling.ObjectText;
using Halfling.Serialization;
using Halfling.Serialization.Base;
using Halfling.Serialization.ObjectText;

namespace Halfling.Graphics;

/// <summary>
/// Serializes IMaterial objects to ObjectText nodes.
/// </summary>
[DefaultSerializer]
public class MaterialInterfaceSerializer : IObjectTextSerializer, IBaseSerializer<ObjectTextSerializer, IOTNode>
{
	public virtual bool CanWrite(Type type)
	{
		return type == typeof(IMaterial);
	}

	public virtual void Write(ObjectTextSerializer s, IOTNode node, object? obj, Type type, ProgressTracker? progressTracker, MemberInfo? member)
	{
		OTGroupNode g = node as OTGroupNode;
		if (g == null)
		{
			g = OTGroupNode.Replace(node, Array.Empty<string>(), Array.Empty<string>());
		}
		IMaterial m = (IMaterial)obj;
		if (m.Shader != null)
		{
			s.WriteToPath(g, "Shader", m.Shader);
			if (m.ShaderConstants != null)
			{
				foreach (var (tuple2, obj3) in m.ShaderConstants)
				{
					ShaderConstantID id = tuple2.Item1;
					ShaderConstantType cType = tuple2.Item2;
					object value = obj3;
					if (m.Shader.DefinesConstant(id, cType))
					{
						s.WriteToPath(g, id.GetConstantName(cType), value);
					}
				}
			}
		}
		else if (s.HasPath(g, "Shader"))
		{
			g["Shader"].Parent.LocalChildren.Remove("Shader");
		}
		if (m.Texture != null || s.HasPath(g, "Texture"))
		{
			s.WriteToPath(g, "Texture", m.Texture, typeof(Texture));
		}
		if (m.TargetBlendMode != TargetBlendMode.AlphaBlend || s.HasPath(g, "TargetBlendMode"))
		{
			s.WriteToPath(g, "TargetBlendMode", m.TargetBlendMode);
		}
		if (!m.Color.Equals(GetDefaultColor(g)) || s.HasPath(g, "Color"))
		{
			s.WriteToPath(g, "Color", m.Color);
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
