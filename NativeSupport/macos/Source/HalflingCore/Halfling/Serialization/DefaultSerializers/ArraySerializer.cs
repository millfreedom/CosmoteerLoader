using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using Halfling.IO;
using Halfling.ObjectBits;
using Halfling.ObjectText;
using Halfling.Serialization.Base;
using Halfling.Serialization.Binary;
using Halfling.Serialization.ObjectBits;
using Halfling.Serialization.ObjectText;

namespace Halfling.Serialization.DefaultSerializers;

/// <summary>
/// Serializes and deserializes arrays.
/// </summary>
[DefaultSerializer]
public class ArraySerializer : IBinarySerializer, IBaseSerializer<BinarySerializer, BinaryWriter>, IObjectTextSerializer, IBaseSerializer<ObjectTextSerializer, IOTNode>, IObjectBitsSerializer, IBaseSerializer<ObjectBitsSerializer, OBNode>, IBinaryDeserializer, IBaseDeserializer<BinarySerializer, BinaryReader>, IObjectTextDeserializer, IBaseDeserializer<ObjectTextSerializer, IOTNode>, IObjectBitsDeserializer, IBaseDeserializer<ObjectBitsSerializer, OBNode>, IObjectTextContentDeserializer, IBaseContentDeserializer<ObjectTextSerializer, IOTNode>, IObjectBitsContentDeserializer, IBaseContentDeserializer<ObjectBitsSerializer, OBNode>
{
	public bool CanWrite(Type type)
	{
		return type.IsSubclassOf(typeof(Array));
	}

	public void Write(BinarySerializer s, BinaryWriter writer, object? obj, Type type, ProgressTracker? progressTracker, MemberInfo? member)
	{
		Array a = (Array)obj;
		for (int i = 0; i < a.Rank; i++)
		{
			writer.WriteVariableLength((uint)a.GetLength(i));
		}
		DumpArray(writer, a, type.GetElementType(), member, s, new List<int>(), a.Rank, progressTracker);
	}

	public void Write(ObjectTextSerializer s, IOTNode node, object? obj, Type type, ProgressTracker? progressTracker, MemberInfo? member)
	{
		Array a = (Array)obj;
		using SerialState state = SerialState.BeginOperation();
		DumpArray(node, state.GetOTContext(), a, type.GetElementType(), member, s, new List<int>(), a.Rank, progressTracker);
	}

	public void Write(ObjectBitsSerializer s, OBNode node, object? obj, Type type, ProgressTracker? progressTracker, MemberInfo? member)
	{
		Array a = (Array)obj;
		DumpArray(node, a, type.GetElementType(), member, s, new List<int>(), a.Rank, progressTracker);
	}

	public bool CanRead(Type type)
	{
		return type.IsSubclassOf(typeof(Array));
	}

	public object? Read(BinarySerializer s, BinaryReader reader, Type type, ProgressTracker? progressTracker, MemberInfo? member)
	{
		int numRanks = type.GetArrayRank();
		int[] sizes = new int[numRanks];
		for (int i = 0; i < numRanks; i++)
		{
			sizes[i] = (int)reader.ReadVariableLengthUInt32();
		}
		Type elementType = type.GetElementType();
		Array a = Array.CreateInstance(elementType, sizes);
		FillArrayRanks(a, elementType, member, s, reader, new List<int>(), sizes, progressTracker);
		return a;
	}

	public object? Read(ObjectTextSerializer s, IOTNode node, Type type, ProgressTracker? progressTracker, MemberInfo? member)
	{
		if (!(node is OTListNode list))
		{
			throw new DeserializeException("Cannot read array from non-List node at path " + node.PathAndPosWithFile + ".");
		}
		int numRanks = type.GetArrayRank();
		int[] sizes = new int[numRanks];
		for (int i = 0; i < numRanks; i++)
		{
			sizes[i] = -1;
		}
		GetArrayRankSizes(list, 0, numRanks, sizes);
		List<Task> parallelTasks = null;
		ParallelDeserializeAttribute pAttr = (((object)member != null) ? member.GetCustomAttribute<ParallelDeserializeAttribute>() : null);
		if (pAttr != null && pAttr.AppliesToSerializer(s.GetType()))
		{
			parallelTasks = new List<Task>();
		}
		Type elementType = type.GetElementType();
		Array a = Array.CreateInstance(elementType, sizes);
		using (SerialState state = SerialState.BeginOperation())
		{
			FillArrayRanks(a, elementType, member, s, list, state.GetOTContext(), new List<int>(), numRanks, (parallelTasks == null) ? progressTracker : null, parallelTasks);
		}
		if (parallelTasks != null)
		{
			if (progressTracker != null)
			{
				using (progressTracker.BeginSubOperation(parallelTasks.Count))
				{
					while (parallelTasks.Count > 0)
					{
						int i2 = Task.WaitAny(parallelTasks.ToArray());
						parallelTasks[i2].Wait();
						parallelTasks.RemoveAt(i2);
						progressTracker.IncreaseProgress(1f);
					}
				}
			}
			else
			{
				Task.WaitAll(parallelTasks.ToArray());
			}
		}
		return a;
	}

	public object? Read(ObjectBitsSerializer s, OBNode node, Type type, ProgressTracker? progressTracker, MemberInfo? member)
	{
		if (node.NodeType != OBNodeType.ChildList && node.NodeType != OBNodeType.Unset)
		{
			throw new DeserializeException("Cannot read array from non-List/Unset node.");
		}
		int numRanks = type.GetArrayRank();
		int[] sizes = new int[numRanks];
		for (int i = 0; i < numRanks; i++)
		{
			sizes[i] = -1;
		}
		GetArrayRankSizes(node, 0, numRanks, sizes);
		List<Task> parallelTasks = null;
		ParallelDeserializeAttribute pAttr = (((object)member != null) ? member.GetCustomAttribute<ParallelDeserializeAttribute>() : null);
		if (pAttr != null && pAttr.AppliesToSerializer(s.GetType()))
		{
			parallelTasks = new List<Task>();
		}
		Type elementType = type.GetElementType();
		Array a = Array.CreateInstance(elementType, sizes);
		FillArrayRanks(a, elementType, member, s, node, new List<int>(), numRanks, (parallelTasks == null) ? progressTracker : null, parallelTasks);
		if (parallelTasks != null)
		{
			if (progressTracker != null)
			{
				using (progressTracker.BeginSubOperation(parallelTasks.Count))
				{
					while (parallelTasks.Count > 0)
					{
						int i2 = Task.WaitAny(parallelTasks.ToArray());
						parallelTasks[i2].Wait();
						parallelTasks.RemoveAt(i2);
						progressTracker.IncreaseProgress(1f);
					}
				}
			}
			else
			{
				Task.WaitAll(parallelTasks.ToArray());
			}
		}
		return a;
	}

	public bool CanReadContent(Type type)
	{
		return type.IsSubclassOf(typeof(Array));
	}

	public void ReadContent(ObjectTextSerializer s, IOTNode node, object obj, Type type, ProgressTracker? progressTracker, MemberInfo? member)
	{
		if (!(node is OTListNode list))
		{
			throw new DeserializeException("Cannot read array from non-List node at path " + node.PathAndPosWithFile + ".");
		}
		List<Task> parallelTasks = null;
		ParallelDeserializeAttribute pAttr = (((object)member != null) ? member.GetCustomAttribute<ParallelDeserializeAttribute>() : null);
		if (pAttr != null && pAttr.AppliesToSerializer(s.GetType()))
		{
			parallelTasks = new List<Task>();
		}
		Array a = (Array)obj;
		using (SerialState state = SerialState.BeginOperation())
		{
			FillArrayRanks(a, type.GetElementType(), member, s, list, state.GetOTContext(), new List<int>(), a.Rank, (parallelTasks == null) ? progressTracker : null, parallelTasks);
		}
		if (parallelTasks == null)
		{
			return;
		}
		if (progressTracker != null)
		{
			using (progressTracker.BeginSubOperation(parallelTasks.Count))
			{
				while (parallelTasks.Count > 0)
				{
					int i = Task.WaitAny(parallelTasks.ToArray());
					parallelTasks[i].Wait();
					parallelTasks.RemoveAt(i);
					progressTracker.IncreaseProgress(1f);
				}
				return;
			}
		}
		Task.WaitAll(parallelTasks.ToArray());
	}

	public void ReadContent(ObjectBitsSerializer s, OBNode node, object obj, Type type, ProgressTracker? progressTracker, MemberInfo? member)
	{
		if (node.NodeType != OBNodeType.ChildList && node.NodeType != OBNodeType.Unset)
		{
			throw new DeserializeException("Cannot read array from non-List/Unset node.");
		}
		List<Task> parallelTasks = null;
		ParallelDeserializeAttribute pAttr = (((object)member != null) ? member.GetCustomAttribute<ParallelDeserializeAttribute>() : null);
		if (pAttr != null && pAttr.AppliesToSerializer(s.GetType()))
		{
			parallelTasks = new List<Task>();
		}
		Array a = (Array)obj;
		FillArrayRanks(a, type.GetElementType(), member, s, node, new List<int>(), a.Rank, (parallelTasks == null) ? progressTracker : null, parallelTasks);
		if (parallelTasks == null)
		{
			return;
		}
		if (progressTracker != null)
		{
			using (progressTracker.BeginSubOperation(parallelTasks.Count))
			{
				while (parallelTasks.Count > 0)
				{
					int i = Task.WaitAny(parallelTasks.ToArray());
					parallelTasks[i].Wait();
					parallelTasks.RemoveAt(i);
					progressTracker.IncreaseProgress(1f);
				}
				return;
			}
		}
		Task.WaitAll(parallelTasks.ToArray());
	}

	/// <summary>
	/// Dumps a multi-dimensional Array to a ObjectText node.
	/// </summary>
	private static void DumpArray(IOTNode curNode, OTContext? context, Array a, Type elementType, MemberInfo? member, ObjectTextSerializer serializer, List<int> curIndices, int numRanks, ProgressTracker? pt)
	{
		if (curIndices.Count == numRanks)
		{
			SerialState.CurrentOperation.SetOTContext(context);
			serializer.Write(curNode, a.GetValue(curIndices.ToArray()), elementType, WriteFlags.None, pt, member);
			return;
		}
		OTListNode l = OTListNode.Replace(curNode, a.GetLength(curIndices.Count), (string[]?)null);
		using (pt?.BeginSubOperation(curIndices.Count))
		{
			curIndices.Add(0);
			int i = 0;
			OTParentNode.ChildWithContext<IOTListedNode>[] array = l.GetChildrenWithContext(context).ToArray();
			for (int j = 0; j < array.Length; j++)
			{
				IOTNode newNode;
				OTContext newContext;
				(newNode, newContext) = array[j];
				curIndices[curIndices.Count - 1] = i++;
				DumpArray(newNode, newContext, a, elementType, member, serializer, curIndices, numRanks, pt);
			}
			curIndices.RemoveAt(curIndices.Count - 1);
		}
	}

	/// <summary>
	/// Dumps a multi-dimensional Array to a ObjectBits node.
	/// </summary>
	private static void DumpArray(OBNode curNode, Array a, Type elementType, MemberInfo? member, ObjectBitsSerializer serializer, List<int> curIndices, int numRanks, ProgressTracker? pt)
	{
		if (curIndices.Count == numRanks)
		{
			serializer.Write(curNode, a.GetValue(curIndices.ToArray()), elementType, WriteFlags.None, pt, member);
			return;
		}
		using (pt?.BeginSubOperation(curIndices.Count))
		{
			curIndices.Add(0);
			for (int i = 0; i < a.GetLength(curIndices.Count - 1); i++)
			{
				OBNode newNode = new OBNode();
				curNode.AddChild(newNode);
				curIndices[curIndices.Count - 1] = i;
				DumpArray(newNode, a, elementType, member, serializer, curIndices, numRanks, pt);
			}
			curIndices.RemoveAt(curIndices.Count - 1);
		}
	}

	/// <summary>
	/// Dumps a multi-dimensional Array to a BinaryWriter.
	/// </summary>
	private static void DumpArray(BinaryWriter writer, Array a, Type elementType, MemberInfo? member, BinarySerializer serializer, List<int> curIndices, int numRanks, ProgressTracker? pt)
	{
		if (curIndices.Count == numRanks)
		{
			serializer.Write(writer, a.GetValue(curIndices.ToArray()), elementType, WriteFlags.None, pt, member);
			return;
		}
		using (pt?.BeginSubOperation(curIndices.Count))
		{
			curIndices.Add(0);
			for (int i = 0; i < a.GetLength(curIndices.Count - 1); i++)
			{
				curIndices[curIndices.Count - 1] = i;
				DumpArray(writer, a, elementType, member, serializer, curIndices, numRanks, pt);
			}
			curIndices.RemoveAt(curIndices.Count - 1);
		}
	}

	/// <summary>
	/// Retrieves the size of each rank in the array defined in the ObjectText node and throws an exception if the sizes for a rank are not equal.
	/// </summary>
	private static void GetArrayRankSizes(OTListNode curNode, int curRank, int numRanks, int[] curSizes)
	{
		if (curSizes[curRank] != -1 && curNode.Count != curSizes[curRank])
		{
			throw new DeserializeException($"Array size mismatch at node at path {curNode.PathAndPosWithFile} for rank {curRank}.");
		}
		curSizes[curRank] = curNode.Count;
		if (curRank >= numRanks - 1)
		{
			return;
		}
		foreach (IOTListedNode tn in curNode)
		{
			if (!(tn is OTListNode list))
			{
				throw new DeserializeException("Cannot read array from non-List node at path " + curNode.PathAndPosWithFile + ".");
			}
			GetArrayRankSizes(list, curRank + 1, numRanks, curSizes);
		}
	}

	/// <summary>
	/// Retrieves the size of each rank in the array defined in the ObjectBits node and throws an exception if the sizes for a rank are not equal.
	/// </summary>
	private static void GetArrayRankSizes(OBNode curNode, int curRank, int numRanks, int[] curSizes)
	{
		if (curSizes[curRank] != -1 && curNode.ChildCount != curSizes[curRank])
		{
			throw new DeserializeException($"Array size mismatch for rank {curRank}.");
		}
		curSizes[curRank] = curNode.ChildCount;
		if (curRank >= numRanks - 1)
		{
			return;
		}
		foreach (OBNode child in curNode)
		{
			if (child.NodeType != OBNodeType.ChildList)
			{
				throw new DeserializeException("Cannot read array from non-List node.");
			}
			GetArrayRankSizes(child, curRank + 1, numRanks, curSizes);
		}
	}

	/// <summary>
	/// Fills the passed multi-dimensional array with the contents of the passed ObjectText node.
	/// GetArrayRankSizes() should be called before this function to make sure that the sizes are equal and to initialize the passed array to the proper sizes.
	/// </summary>
	private static void FillArrayRanks(Array a, Type elementType, MemberInfo? member, ObjectTextSerializer serializer, IOTNode curNode, OTContext? context, List<int> curIndices, int numRanks, ProgressTracker? pt, List<Task>? tasks)
	{
		if (curIndices.Count == numRanks)
		{
			if (tasks != null)
			{
				int[] indices = curIndices.ToArray();
				SerialState parentState = new SerialState(SerialState.CurrentOperation);
				tasks.Add(Task.Run(() =>
				{
					using SerialState state = SerialState.BeginOperation(parentState);
					state.SetOTContext(context);
					a.SetValue(serializer.Read(curNode, elementType, ReadFlags.None, null, member), indices);
				}));
			}
			else
			{
				SerialState.CurrentOperation.SetOTContext(context);
				a.SetValue(serializer.Read(curNode, elementType, ReadFlags.None, pt, member), curIndices.ToArray());
			}
			return;
		}
		if (!(curNode is OTListNode list))
		{
			throw new DeserializeException("Cannot read array from non-List node at path " + curNode.PathAndPosWithFile + ".");
		}
		if (list.Count != a.GetLength(curIndices.Count))
		{
			throw new DeserializeException($"List length {list.Count} at path {list.PathAndPosWithFile} does not match expected array dimension size {a.GetLength(curIndices.Count)}.");
		}
		using (pt?.BeginSubOperation(list.Count))
		{
			curIndices.Add(0);
			int i = 0;
			foreach (var (child, childContext) in list.GetChildrenWithContext(context))
			{
				curIndices[curIndices.Count - 1] = i++;
				FillArrayRanks(a, elementType, member, serializer, child, childContext, curIndices, numRanks, pt, tasks);
			}
			curIndices.RemoveAt(curIndices.Count - 1);
		}
	}

	/// <summary>
	/// Fills the passed multi-dimensional array with the contents of the passed ObjectBits node.
	/// GetArrayRankSizes() should be called before this function to make sure that the sizes are equal and to initialize the passed array to the proper sizes.
	/// </summary>
	private static void FillArrayRanks(Array a, Type elementType, MemberInfo? member, ObjectBitsSerializer serializer, OBNode curNode, List<int> curIndices, int numRanks, ProgressTracker? pt, List<Task>? tasks)
	{
		if (curIndices.Count == numRanks)
		{
			if (tasks != null)
			{
				int[] indices = curIndices.ToArray();
				SerialState parentState = new SerialState(SerialState.CurrentOperation);
				tasks.Add(Task.Run(() =>
				{
					using (SerialState.BeginOperation(parentState))
					{
						a.SetValue(serializer.Read(curNode, elementType, ReadFlags.None, null, member), indices);
					}
				}));
			}
			else
			{
				a.SetValue(serializer.Read(curNode, elementType, ReadFlags.None, pt, member), curIndices.ToArray());
			}
			return;
		}
		if (curNode.NodeType != OBNodeType.ChildList && curNode.NodeType != OBNodeType.Unset)
		{
			throw new DeserializeException("Cannot read array from non-List/Unset node.");
		}
		if (curNode.ChildCount != a.GetLength(curIndices.Count))
		{
			throw new DeserializeException($"ChildList length {curNode.ChildCount} does not match expected array dimension size {a.GetLength(curIndices.Count)}.");
		}
		using (pt?.BeginSubOperation(curNode.ChildCount))
		{
			curIndices.Add(0);
			for (int i = 0; i < curNode.ChildCount; i++)
			{
				curIndices[curIndices.Count - 1] = i;
				FillArrayRanks(a, elementType, member, serializer, curNode[i], curIndices, numRanks, pt, tasks);
			}
			curIndices.RemoveAt(curIndices.Count - 1);
		}
	}

	/// <summary>
	/// Fills the passed multi-dimensional array with the contents of the passed BinaryReader.
	/// </summary>
	private static void FillArrayRanks(Array a, Type elementType, MemberInfo? member, BinarySerializer serializer, BinaryReader reader, List<int> curIndices, int[] dimensions, ProgressTracker? pt)
	{
		if (curIndices.Count == dimensions.Length)
		{
			a.SetValue(serializer.Read(reader, elementType, ReadFlags.None, pt, member), curIndices.ToArray());
			return;
		}
		using (pt?.BeginSubOperation(curIndices.Count))
		{
			curIndices.Add(0);
			for (int i = 0; i < dimensions[curIndices.Count - 1]; i++)
			{
				curIndices[curIndices.Count - 1] = i;
				FillArrayRanks(a, elementType, member, serializer, reader, curIndices, dimensions, pt);
			}
			curIndices.RemoveAt(curIndices.Count - 1);
		}
	}
}
