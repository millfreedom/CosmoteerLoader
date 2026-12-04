using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using System.Threading.Tasks;
using Halfling.ObjectText;
using Halfling.Pooling;
using Halfling.Serialization;
using Halfling.Serialization.Base;
using Halfling.Serialization.DefaultSerializers;
using Halfling.Serialization.Generic;
using Halfling.Serialization.ObjectText;

namespace Cosmoteer.Data;

/// <summary>
/// Serializes and deserializes string-keyed dictionary objects to and from ObjectText.
/// </summary>
[DefaultSerializer(Order = -1)]
public class IDDictionarySerializer : IObjectTextSerializer, IBaseSerializer<ObjectTextSerializer, IOTNode>, IObjectTextDeserializer, IBaseDeserializer<ObjectTextSerializer, IOTNode>, IObjectTextContentDeserializer, IBaseContentDeserializer<ObjectTextSerializer, IOTNode>
{
	private static readonly GenericDictionarySerializer s_genericSerializer = SerializerCache.Get<GenericDictionarySerializer>();

	public bool CanWrite(Type type)
	{
		if (type.IsGenericType && !type.ContainsGenericParameters && !type.IsGenericTypeDefinition && (type.GetGenericTypeDefinition() == typeof(Dictionary<, >) || type.GetGenericTypeDefinition() == typeof(TempDictionary<, >) || type.GetGenericTypeDefinition() == typeof(IDictionary<, >)) && type.GetGenericArguments()[0].IsGenericType)
		{
			return type.GetGenericArguments()[0].GetGenericTypeDefinition() == typeof(ID<>);
		}
		return false;
	}

	public void Write(ObjectTextSerializer s, IOTNode node, object? obj, Type type, ProgressTracker? progressTracker, MemberInfo? member)
	{
		if (!(node is OTGroupNode g))
		{
			GenericSerialWriter writer = s.CreateGenericSerialWriter(node);
			s_genericSerializer.Write(writer, obj, type, progressTracker, member);
			return;
		}
		Type[] genArgs = type.GetGenericArguments();
		Type keyType = genArgs[0];
		List<IOTNode> toRemove = new List<IOTNode>();
		MethodInfo containsKeyMethod = type.GetMethod("ContainsKey", new Type[1] { keyType });
		foreach (IOTGroupedNode child in g.LocalChildren)
		{
			object id = Activator.CreateInstance(keyType, ((IOTNode)child).Name);
			if (!(bool)containsKeyMethod.Invoke(obj, new object[1] { id }))
			{
				toRemove.Add(child);
			}
		}
		foreach (IOTNode child2 in toRemove)
		{
			g.LocalChildren.Remove(child2);
		}
		Type kvpType = typeof(KeyValuePair<, >).MakeGenericType(genArgs);
		PropertyInfo kvpKey = kvpType.GetProperty("Key");
		PropertyInfo kvpValue = kvpType.GetProperty("Value");
		IEnumerable enumerable = (IEnumerable)obj;
		int count = (int)type.GetProperty("Count").GetValue(obj, null);
		using (progressTracker?.BeginSubOperation(count))
		{
			foreach (object kvp in enumerable)
			{
				string key = kvpKey.GetValue(kvp).ToString();
				object value = kvpValue.GetValue(kvp);
				s.WriteToPath(g, key, value, kvpValue.PropertyType, WriteFlags.None, null, member);
				progressTracker?.IncreaseProgress(1f);
			}
		}
	}

	public bool CanRead(Type type)
	{
		if (type.IsGenericType && !type.ContainsGenericParameters && !type.IsGenericTypeDefinition && (type.GetGenericTypeDefinition() == typeof(Dictionary<, >) || type.GetGenericTypeDefinition() == typeof(IDictionary<, >)) && type.GetGenericArguments()[0].IsGenericType)
		{
			return type.GetGenericArguments()[0].GetGenericTypeDefinition() == typeof(ID<>);
		}
		return false;
	}

	public object? Read(ObjectTextSerializer s, IOTNode node, Type type, ProgressTracker? progressTracker, MemberInfo? member)
	{
		if (!(node is OTGroupNode g))
		{
			GenericSerialReader reader = s.CreateGenericSerialReader(node);
			return s_genericSerializer.Read(reader, type, progressTracker, member);
		}
		bool isParallel = false;
		MemberInfo? memberInfo = member;
		ParallelDeserializeAttribute pAttr = (((object)memberInfo != null) ? memberInfo.GetCustomAttribute<ParallelDeserializeAttribute>() : null);
		if (pAttr != null && pAttr.AppliesToSerializer(s.GetType()))
		{
			isParallel = true;
			progressTracker = null;
		}
		Type[] genArgs = type.GetGenericArguments();
		if (type.GetGenericTypeDefinition() == typeof(IDictionary<, >))
		{
			type = typeof(Dictionary<, >).MakeGenericType(genArgs);
		}
		Type keyType = genArgs[0];
		Type valueType = genArgs[1];
		ConstructorInfo constructor = type.GetConstructor(Type.EmptyTypes);
		object ret = constructor.Invoke(Array.Empty<object>());
		MethodInfo addMethod = type.GetMethod("Add", new Type[2] { keyType, valueType });
		using (progressTracker?.BeginSubOperation(g.Count))
		{
			if (isParallel)
			{
				SerialState parentState = SerialState.CurrentOperation;
				Parallel.ForEach(g.GetChildrenWithContext(parentState?.GetOTContext()), (OTParentNode.ChildWithContext<IOTGroupedNode> childInfo) =>
				{
					using SerialState state2 = SerialState.BeginOperation(parentState);
					_ReadValue(childInfo.Child, childInfo.Context, state2);
				});
			}
			else
			{
				using SerialState state = SerialState.BeginOperation();
				foreach (var (childNode, childContext) in g.GetChildrenWithContext(SerialState.CurrentOperation?.GetOTContext()))
				{
					_ReadValue(childNode, childContext, state);
				}
			}
		}
		return ret;
		void _ReadValue(IOTGroupedNode iOTGroupedNode2, OTContext? context, SerialState serialState)
		{
			object key = Activator.CreateInstance(keyType, iOTGroupedNode2.Name);
			serialState.SetOTContext(context);
			serialState.SetCustomObject("Key", key);
			object value = s.ReadFromPath(node, iOTGroupedNode2.Name, valueType, ReadFlags.None, null, member);
			lock (ret)
			{
				addMethod.Invoke(ret, new object[2] { key, value });
			}
			progressTracker?.IncreaseProgress(1f);
		}
	}

	public bool CanReadContent(Type type)
	{
		if (type.IsGenericType && !type.ContainsGenericParameters && !type.IsGenericTypeDefinition && (type.GetGenericTypeDefinition() == typeof(Dictionary<, >) || type.GetGenericTypeDefinition() == typeof(TempDictionary<, >) || type.GetGenericTypeDefinition() == typeof(IDictionary<, >)) && type.GetGenericArguments()[0].IsGenericType)
		{
			return type.GetGenericArguments()[0].GetGenericTypeDefinition() == typeof(ID<>);
		}
		return false;
	}

	public void ReadContent(ObjectTextSerializer s, IOTNode node, object obj, Type type, ProgressTracker? progressTracker, MemberInfo? member)
	{
		if (!(node is OTGroupNode g))
		{
			GenericSerialReader reader = s.CreateGenericSerialReader(node);
			s_genericSerializer.ReadContent(reader, obj, type, progressTracker, member);
			return;
		}
		Type[] genArgs = type.GetGenericArguments();
		Type keyType = genArgs[0];
		Type valueType = genArgs[1];
		MethodInfo addMethod = type.GetMethod("Add", new Type[2] { keyType, valueType });
		using (progressTracker?.BeginSubOperation(g.Count))
		{
			using SerialState state = SerialState.BeginOperation();
			type.InvokeMember("Clear", BindingFlags.Instance | BindingFlags.Public | BindingFlags.InvokeMethod, null, obj, null);
			foreach (var (childNode, childContext) in g.GetChildrenWithContext(state.GetOTContext()))
			{
				object key = Activator.CreateInstance(keyType, childNode.Name);
				state.SetOTContext(childContext);
				state.SetCustomObject("Key", key);
				object value = s.ReadFromPath(node, childNode.Name, valueType, ReadFlags.None, null, member);
				addMethod.Invoke(obj, new object[2] { key, value });
				progressTracker?.IncreaseProgress(1f);
			}
		}
	}
}
