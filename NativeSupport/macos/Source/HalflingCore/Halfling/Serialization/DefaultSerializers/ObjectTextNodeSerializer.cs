using System;
using System.Reflection;
using Halfling.ObjectText;
using Halfling.Serialization.Base;
using Halfling.Serialization.ObjectText;

namespace Halfling.Serialization.DefaultSerializers;

/// <summary>
/// Serializes and deserializes ObjectText nodes.
/// </summary>
[DefaultSerializer]
public class ObjectTextNodeSerializer : IObjectTextSerializer, IBaseSerializer<ObjectTextSerializer, IOTNode>, IObjectTextDeserializer, IBaseDeserializer<ObjectTextSerializer, IOTNode>
{
	public bool CanWrite(Type type)
	{
		return typeof(IOTNode).IsAssignableFrom(type);
	}

	public void Write(ObjectTextSerializer s, IOTNode node, object? obj, Type type, ProgressTracker? progressTracker, MemberInfo? member)
	{
		node.Parent.LocalChildren.Replace(node, ((IOTNode)obj).GetDefiningText());
	}

	public bool CanRead(Type type)
	{
		return typeof(IOTNode).IsAssignableFrom(type);
	}

	public object? Read(ObjectTextSerializer s, IOTNode node, Type type, ProgressTracker? progressTracker, MemberInfo? member)
	{
		return node;
	}
}
