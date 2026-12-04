using System;
using System.IO;
using System.Linq;
using System.Reflection;
using Halfling.ObjectBits;
using Halfling.ObjectText;
using Halfling.Serialization.Base;
using Halfling.Serialization.Binary;
using Halfling.Serialization.ObjectBits;
using Halfling.Serialization.ObjectText;

namespace Halfling.Serialization.DefaultSerializers;

/// <summary>
/// Serializes and deserializes tuples.
/// </summary>
[DefaultSerializer]
public class TupleSerializer : IBinarySerializer, IBaseSerializer<BinarySerializer, BinaryWriter>, IObjectTextSerializer, IBaseSerializer<ObjectTextSerializer, IOTNode>, IObjectBitsSerializer, IBaseSerializer<ObjectBitsSerializer, OBNode>, IBinaryDeserializer, IBaseDeserializer<BinarySerializer, BinaryReader>, IObjectTextDeserializer, IBaseDeserializer<ObjectTextSerializer, IOTNode>, IObjectBitsDeserializer, IBaseDeserializer<ObjectBitsSerializer, OBNode>
{
	public bool CanWrite(Type type)
	{
		if (!type.IsGenericType || type.ContainsGenericParameters || type.IsGenericTypeDefinition)
		{
			return false;
		}
		Type genType = type.GetGenericTypeDefinition();
		if (!(genType == typeof(ValueTuple<>)) && !(genType == typeof(ValueTuple<, >)) && !(genType == typeof(ValueTuple<, , >)) && !(genType == typeof(ValueTuple<, , , >)) && !(genType == typeof(ValueTuple<, , , , >)) && !(genType == typeof(ValueTuple<, , , , , >)) && !(genType == typeof(ValueTuple<, , , , , , >)))
		{
			if (genType == typeof(ValueTuple<, , , , , , , >))
			{
				return CanWrite(type.GetGenericArguments()[7]);
			}
			return false;
		}
		return true;
	}

	public void Write(BinarySerializer s, BinaryWriter writer, object? obj, Type type, ProgressTracker? progressTracker, MemberInfo? member)
	{
		int count = CountItems(type);
		using (progressTracker?.BeginSubOperation(count))
		{
			for (int i = 0; i < count; i++)
			{
				var (itemValue, itemType) = GetItem(obj, type, i);
				s.Write(writer, itemValue, itemType, WriteFlags.None, progressTracker, member);
				progressTracker?.IncreaseProgress(1f);
			}
		}
	}

	public void Write(ObjectTextSerializer s, IOTNode node, object? obj, Type type, ProgressTracker? progressTracker, MemberInfo? member)
	{
		int count = CountItems(type);
		OTListNode l = OTListNode.Replace(node, count, (string[]?)null);
		using (progressTracker?.BeginSubOperation(count))
		{
			using SerialState state = SerialState.BeginOperation();
			int i = 0;
			OTParentNode.ChildWithContext<IOTListedNode>[] array = l.GetChildrenWithContext(state.GetOTContext()).ToArray();
			for (int j = 0; j < array.Length; j++)
			{
				var (child, childContext) = array[j];
				var (itemValue, itemType) = GetItem(obj, type, i++);
				state.SetOTContext(childContext);
				s.Write(child, itemValue, itemType, WriteFlags.None, progressTracker, member);
				progressTracker?.IncreaseProgress(1f);
			}
		}
	}

	public void Write(ObjectBitsSerializer s, OBNode node, object? obj, Type type, ProgressTracker? progressTracker, MemberInfo? member)
	{
		int count = CountItems(type);
		using (progressTracker?.BeginSubOperation(count))
		{
			for (int i = 0; i < count; i++)
			{
				(object? Value, Type Type) item = GetItem(obj, type, i);
				object itemValue = item.Value;
				Type itemType = item.Type;
				OBNode child = new OBNode();
				node.AddChild(child);
				s.Write(child, itemValue, itemType, WriteFlags.None, progressTracker, member);
				progressTracker?.IncreaseProgress(1f);
			}
		}
	}

	public bool CanRead(Type type)
	{
		return CanWrite(type);
	}

	public object? Read(BinarySerializer s, BinaryReader reader, Type type, ProgressTracker? progressTracker, MemberInfo? member)
	{
		int count = CountItems(type);
		object ret = Activator.CreateInstance(type);
		using (progressTracker?.BeginSubOperation(count))
		{
			for (int i = 0; i < count; i++)
			{
				Type itemType = GetItemType(type, i);
				object itemValue = s.Read(reader, itemType, ReadFlags.None, progressTracker, member);
				SetItem(ret, type, i, itemValue);
				progressTracker?.IncreaseProgress(1f);
			}
			return ret;
		}
	}

	public object? Read(ObjectTextSerializer s, IOTNode node, Type type, ProgressTracker? progressTracker, MemberInfo? member)
	{
		if (!(node is OTListNode list))
		{
			throw new DeserializeException("Cannot read array from non-List node at path " + node.PathAndPosWithFile + ".");
		}
		int count = CountItems(type);
		if (list.Count != count)
		{
			throw new DeserializeException($"Expected {count} items for tuple '{type}' but actually found {list.Count}.");
		}
		object ret = Activator.CreateInstance(type);
		using (progressTracker?.BeginSubOperation(count))
		{
			using SerialState state = SerialState.BeginOperation();
			int i = 0;
			foreach (var (child, childContext) in list.GetChildrenWithContext(state.GetOTContext()))
			{
				Type itemType = GetItemType(type, i);
				state.SetOTContext(childContext);
				object itemValue = s.Read(child, itemType, ReadFlags.None, progressTracker, member);
				SetItem(ret, type, i, itemValue);
				i++;
				progressTracker?.IncreaseProgress(1f);
			}
			return ret;
		}
	}

	public object? Read(ObjectBitsSerializer s, OBNode node, Type type, ProgressTracker? progressTracker, MemberInfo? member)
	{
		if (node.NodeType != OBNodeType.ChildList && node.NodeType != OBNodeType.Unset)
		{
			throw new DeserializeException("Cannot read array from non-List/Unset node.");
		}
		int count = CountItems(type);
		if (node.ChildCount != count)
		{
			throw new DeserializeException($"Expected {count} items for tuple '{type}' but actually found {node.ChildCount}.");
		}
		object ret = Activator.CreateInstance(type);
		using (progressTracker?.BeginSubOperation(count))
		{
			for (int i = 0; i < count; i++)
			{
				Type itemType = GetItemType(type, i);
				object itemValue = s.Read(node[i], itemType, ReadFlags.None, progressTracker, member);
				SetItem(ret, type, i, itemValue);
				progressTracker?.IncreaseProgress(1f);
			}
			return ret;
		}
	}

	/// <summary>
	/// Counts the number of items that are in the specified tuple type.
	/// </summary>
	private static int CountItems(Type type)
	{
		Type[] genArgs = type.GetGenericArguments();
		if (genArgs.Length < 8)
		{
			return genArgs.Length;
		}
		return 7 + CountItems(genArgs[7]);
	}

	/// <summary>
	/// Returns the i'th item in the specified tuple object.
	/// </summary>
	private static (object? Value, Type Type) GetItem(object obj, Type type, int i)
	{
		if (i >= 7)
		{
			FieldInfo restField = type.GetField("Rest");
			return GetItem(restField.GetValue(obj), restField.FieldType, i - 7);
		}
		FieldInfo itemField = type.GetField("Item" + (i + 1));
		return (Value: itemField.GetValue(obj), Type: itemField.FieldType);
	}

	/// <summary>
	/// Returns the type of the i'th item in the specified tuple object.
	/// </summary>
	private static Type GetItemType(Type type, int i)
	{
		if (i >= 7)
		{
			FieldInfo restField = type.GetField("Rest");
			return GetItemType(restField.FieldType, i - 7);
		}
		FieldInfo itemField = type.GetField("Item" + (i + 1));
		return itemField.FieldType;
	}

	/// <summary>
	/// Sets the i'th item in the specified tuple object.
	/// </summary>
	private static void SetItem(object obj, Type type, int i, object? value)
	{
		if (i >= 7)
		{
			FieldInfo restField = type.GetField("Rest");
			object restObj = restField.GetValue(obj);
			SetItem(restObj, restField.FieldType, i - 7, value);
			restField.SetValue(obj, restObj);
		}
		else
		{
			FieldInfo itemField = type.GetField("Item" + (i + 1));
			itemField.SetValue(obj, value);
		}
	}
}
