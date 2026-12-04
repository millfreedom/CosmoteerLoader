using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading;
using Halfling.Geometry;
using Halfling.IO;
using Halfling.Pooling;

namespace Halfling.ObjectBits;

/// <summary>
/// A single node in an ObjectBits tree. A node can contain binary data, a list of child nodes,
/// or a string map of child nodes.
/// </summary>
public class OBNode : IEnumerable<OBNode>, IEnumerable, IEnumerable<KeyValuePair<string, OBNode>>
{
	/// <summary>
	/// A BinaryWriter that, when closed, commits the written data to an OBNode.
	/// </summary>
	private class OBNodeWriter : BinaryWriter
	{
		private readonly OBNode _node;

		/// <summary>
		/// Creates a new OBNodeWriter for the specified OBNode.
		/// </summary>
		public OBNodeWriter(OBNode node)
			: base(TempMemoryStream.Alloc())
		{
			_node = node;
		}

		/// <summary>
		/// Closes this OBNodeWriter, committing the written data to the OBNode.
		/// </summary>
		protected override void Dispose(bool disposing)
		{
			TempMemoryStream ms = (TempMemoryStream)BaseStream;
			_node.Data = ms.ToArray();
			ms.Dispose();
		}
	}

	/// <summary>
	/// Assists subtree string generation in parsing data.
	/// </summary>
	private class SubtreeStringBinaryReader : BinaryReader
	{
		/// <summary>
		/// Assists subtree string generation in parsing data.
		/// </summary>
		public SubtreeStringBinaryReader(Stream input)
			: base(input)
		{
		}

		/// <summary>
		/// Attempts to read a string, returning true if successful.
		/// </summary>
		public bool TryReadString([MaybeNullWhen(false)] out string str)
		{
			str = null;
			int num = 0;
			if (!TryRead7BitEncodedInt(out var capacity))
			{
				return false;
			}
			if (capacity < 0)
			{
				return false;
			}
			if (capacity == 0)
			{
				str = "";
				return true;
			}
			Encoding encoding = new UTF8Encoding();
			Decoder decoder = encoding.GetDecoder();
			byte[] charBytes = new byte[128];
			char[] charBuffer = new char[encoding.GetMaxCharCount(128)];
			StringBuilder sb = null;
			do
			{
				int byteCount = BaseStream.Read(charBytes, 0, (capacity - num > 128) ? 128 : (capacity - num));
				if (byteCount == 0)
				{
					return false;
				}
				int chars = decoder.GetChars(charBytes, 0, byteCount, charBuffer, 0);
				if (num == 0 && byteCount == capacity)
				{
					str = new string(charBuffer, 0, chars);
					return true;
				}
				if (sb == null)
				{
					sb = new StringBuilder();
				}
				sb.Append(charBuffer, 0, chars);
				num += byteCount;
			}
			while (num < capacity);
			str = sb.ToString();
			return true;
		}

		private bool TryRead7BitEncodedInt(out int value)
		{
			value = 0;
			int value2 = 0;
			while (value2 != 35)
			{
				if (BaseStream.Position >= BaseStream.Length)
				{
					return false;
				}
				byte num3 = ReadByte();
				value |= (num3 & 0x7F) << value2;
				value2 += 7;
				if ((num3 & 0x80) == 0)
				{
					return true;
				}
			}
			return false;
		}
	}

	private const byte REFERENCE = byte.MaxValue;

	private const byte NULL = 254;

	private OBNodeType _type;

	private object? _contents;

	private byte[]? __data => (byte[])_contents;

	private List<OBNode>? __childList => (List<OBNode>)_contents;

	private Dictionary<string, OBNode>? __childMap => (Dictionary<string, OBNode>)_contents;

	private OBNode? __linkedNode => (OBNode)_contents;

	/// <summary>
	/// Gets the current type of data or children stored by this OBNode.
	/// To change the current type, use one of the ChangeTo*() methods.
	/// </summary>
	public OBNodeType NodeType => _type;

	/// <summary>
	/// Gets or sets this OBNode's byte data array. Modifying the returned array will modify the stored data.
	/// Getting this property is only legal if this OBNode's type is Data.
	/// Setting this property is only legal if this OBNode's type is Data or Unset.
	/// Setting this property when its type is Unset will automatically change its type to Data.
	/// </summary>
	public byte[] Data
	{
		get
		{
			if (_type != OBNodeType.Data)
			{
				throw new InvalidOperationException("The specified OBNode must be of type Data in order to retrieve its data.");
			}
			return __data;
		}
		set
		{
			if (value == null)
			{
				throw new ArgumentNullException("value");
			}
			if (_type == OBNodeType.Unset)
			{
				ChangeToData(value);
				return;
			}
			if (_type == OBNodeType.Data)
			{
				_contents = value;
				return;
			}
			throw new InvalidOperationException("The specified OBNode must be of type Data or Unset in order to set its data.");
		}
	}

	/// <summary>
	/// Gets the number of children contained by this OBNode.
	/// This will always return 0 if this OBNode's type is not ChildList or ChildMap.
	/// </summary>
	public int ChildCount => _type switch
	{
		OBNodeType.ChildList => __childList.Count, 
		OBNodeType.ChildMap => __childMap.Count, 
		_ => 0, 
	};

	/// <summary>
	/// Gets or sets the child OBNode at the specified index.
	/// Getting or setting this property is only legal if this OBNode's type is ChildList.
	/// When setting this property, there must already be a child at the existing index to replace.
	/// </summary>
	public OBNode this[int index]
	{
		get
		{
			if (_type != OBNodeType.ChildList)
			{
				throw new InvalidOperationException("The specified OBNode must be of type ChildList in order to retrieve a child node by index.");
			}
			return __childList[index];
		}
		set
		{
			if (value == null)
			{
				throw new ArgumentNullException("value");
			}
			if (_type != OBNodeType.ChildList)
			{
				throw new InvalidOperationException("The specified OBNode must be of type ChildList in order to set a child node by index.");
			}
			__childList[index] = value;
		}
	}

	/// <summary>
	/// Gets or sets the child OBNode associated with the specified string key.
	/// Getting this property is only legal if this OBNode's type is ChildMap.
	/// Setting this property is only legal if this OBNode's type if ChildMap or Unset.
	/// Setting this property when its type is Unset will automatically change its type to ChildMap.
	/// </summary>
	public OBNode this[string key]
	{
		get
		{
			if (_type != OBNodeType.ChildMap)
			{
				throw new InvalidOperationException("The specified OBNode must be of type ChildMap in order to retrieve a child node by key string.");
			}
			return __childMap[key];
		}
		set
		{
			if (value == null)
			{
				throw new ArgumentNullException("value");
			}
			if (_type == OBNodeType.Unset)
			{
				ChangeToChildMap();
			}
			else if (_type != OBNodeType.ChildMap)
			{
				throw new InvalidOperationException("The specified OBNode must be of type ChildMap or Unset in order to set a child node by key string.");
			}
			__childMap[key] = value;
		}
	}

	/// <summary>
	/// Gets or sets the node to which this OBNode is linked, or null if it is not linked to a node.
	/// Getting this property is only legal if this OBNode's type is Link.
	/// Setting this property is only legal if this OBNode's type is Link or Unset.
	/// Setting this property when its type is Unset will automatically change its type to Link.
	/// </summary>
	public OBNode? LinkTarget
	{
		get
		{
			if (_type != OBNodeType.Link)
			{
				throw new InvalidOperationException("The specified OBNode must be of type Link in order to retrieve its linked node.");
			}
			return __linkedNode;
		}
		set
		{
			if (_type == OBNodeType.Unset)
			{
				ChangeToLink(value);
				return;
			}
			if (_type == OBNodeType.Link)
			{
				_contents = value;
				return;
			}
			throw new InvalidOperationException("The specified OBNode must be of type Link in order to set the linked node.");
		}
	}

	/// <summary>
	/// Gets the final non-Link node in the linked node chain starting with this node.
	/// If the final link node in the chain links is null, returns null.
	/// If this node is not a Link node, simply returns this node.
	/// This method will *not* detect circular references; any circular references in the link chain will cause an infinite loop.
	/// </summary>
	public OBNode? FinalLinkTarget
	{
		get
		{
			OBNode cur = this;
			while (cur != null && cur._type == OBNodeType.Link)
			{
				cur = cur.LinkTarget;
			}
			return cur;
		}
	}

	/// <summary>
	/// Creates a new OBNode that does not yet have a type.
	/// </summary>
	public OBNode()
	{
		_type = OBNodeType.Unset;
	}

	/// <summary>
	/// Creates a new OBNode that contains the specified binary data.
	/// This node will directly reference the passed array, and so the array must not be re-used elsewhere.
	/// </summary>
	public OBNode(byte[] data)
	{
		if (data == null)
		{
			throw new ArgumentNullException("data");
		}
		_type = OBNodeType.Data;
		_contents = data;
	}

	/// <summary>
	/// Creates a new OBNode that contains the specified sequential list of children.
	/// </summary>
	public OBNode(IEnumerable<OBNode> children)
	{
		if (children == null)
		{
			throw new ArgumentNullException("children");
		}
		_type = OBNodeType.ChildList;
		List<OBNode> list = ((children is ICollection<OBNode> collection) ? new List<OBNode>(collection.Count) : new List<OBNode>());
		int index = 0;
		foreach (OBNode child in children)
		{
			if (child == null)
			{
				throw new ArgumentException($"The specified child at index {index} is null.");
			}
			list.Add(child);
			index++;
		}
		_contents = list;
	}

	/// <summary>
	/// Creates a new OBNode that contains the specified map of string keys to children.
	/// </summary>
	public OBNode(IEnumerable<KeyValuePair<string, OBNode>> children)
	{
		if (children == null)
		{
			throw new ArgumentNullException("children");
		}
		_type = OBNodeType.ChildMap;
		Dictionary<string, OBNode> map = ((children is ICollection<KeyValuePair<string, OBNode>> collection) ? new Dictionary<string, OBNode>(collection.Count, StringComparer.InvariantCultureIgnoreCase) : new Dictionary<string, OBNode>(StringComparer.InvariantCultureIgnoreCase));
		foreach (var (name, child) in children)
		{
			if (name == null)
			{
				throw new ArgumentException("One of the specified key-names is null.");
			}
			if (child == null)
			{
				throw new ArgumentException("The specified child corresponding to key-name '" + name + "' is null.");
			}
			map.Add(name, child);
		}
		_contents = map;
	}

	/// <summary>
	/// Creates a new OBNode that links to the specified other OBNode.
	/// </summary>
	public OBNode(OBNode linkTarget)
	{
		_type = OBNodeType.Link;
		_contents = linkTarget;
	}

	/// <summary>
	/// Creates a new OBNode by reading it (and its sub-tree, if any) from the specified BinaryReader.
	/// </summary>
	/// <param name="closeReader">If true, the specified BinaryReader's close method will be called after reading.</param>
	public OBNode(BinaryReader reader, bool closeReader = false)
	{
		if (reader == null)
		{
			throw new ArgumentNullException("reader");
		}
		List<OBNode> nodesById = new List<OBNode>();
		try
		{
			OBNodeType type = (OBNodeType)reader.ReadByte();
			ReadFrom(type, reader, nodesById);
		}
		catch (Exception ex) when (!(ex is OBReadException) && !(ex is ThreadAbortException))
		{
			throw new OBReadException(ex);
		}
		finally
		{
			if (closeReader)
			{
				reader.Close();
			}
		}
	}

	/// <summary>
	/// Creates a new OBNode by reading it (and its sub-tree, if any) from the specified Stream.
	/// </summary>
	/// <param name="closeStream">If true, the specified Stream will be closed after reading.</param>
	public OBNode(Stream stream, bool closeStream = false)
		: this(new BinaryReader(stream), closeStream)
	{
	}

	/// <summary>
	/// Creates a new OBNode by reading it (and its sub-tree, if any) from the file at the specified path.
	/// </summary>
	public OBNode(string filepath)
		: this(new FileStream(filepath, FileMode.Open, FileAccess.Read), closeStream: true)
	{
	}

	/// <summary>
	/// Changes this OBNode's type from its current type to Unset.
	/// </summary>
	public void ChangeToUnset()
	{
		_type = OBNodeType.Unset;
		_contents = null;
	}

	/// <summary>
	/// Changes this OBNode's type from its current type to Data.
	/// </summary>
	/// <param name="data">
	/// If not null, the initial data to set for the node. If null, the initial data will be zero bytes.
	/// This node will directly reference the passed array, and so the array must not be re-used elsewhere.
	/// </param>
	public void ChangeToData(byte[]? data = null)
	{
		_type = OBNodeType.Data;
		_contents = data ?? Array.Empty<byte>();
	}

	/// <summary>
	/// Changes this OBNode's type from its current type to ChildList.
	/// </summary>
	/// <param name="children">If not null, the initial children to add to this node. If null, this node will have no children.</param>
	public void ChangeToChildList(IEnumerable<OBNode>? children = null)
	{
		_type = OBNodeType.ChildList;
		List<OBNode> list = ((children is ICollection<OBNode> collection) ? new List<OBNode>(collection.Count) : new List<OBNode>());
		if (children != null)
		{
			int index = 0;
			foreach (OBNode child in children)
			{
				if (child == null)
				{
					throw new ArgumentException($"The specified child at index {index} is null.");
				}
				list.Add(child);
				index++;
			}
		}
		_contents = list;
	}

	/// <summary>
	/// Changes this OBNode's type from its current type to ChildMap.
	/// </summary>
	/// <param name="children">If not null, the initial children to add to this node. If null, this node will have no children.</param>
	public void ChangeToChildMap(IEnumerable<KeyValuePair<string, OBNode>>? children = null)
	{
		_type = OBNodeType.ChildMap;
		Dictionary<string, OBNode> map = ((children is ICollection<KeyValuePair<string, OBNode>> collection) ? new Dictionary<string, OBNode>(collection.Count, StringComparer.InvariantCultureIgnoreCase) : new Dictionary<string, OBNode>(StringComparer.InvariantCultureIgnoreCase));
		if (children != null)
		{
			foreach (var (name, child) in children)
			{
				if (name == null)
				{
					throw new ArgumentException("One of the specified key-names is null.");
				}
				if (child == null)
				{
					throw new ArgumentException("The specified child corresponding to key-name '" + name + "' is null.");
				}
				map.Add(name, child);
			}
		}
		_contents = map;
	}

	/// <summary>
	/// Changes this OBNode's type from its current type to Link.
	/// </summary>
	/// <param name="linkTarget">The node to which this OBNode should link, or null if it should not initially link to a node.</param>
	public void ChangeToLink(OBNode? linkTarget = null)
	{
		_type = OBNodeType.Link;
		_contents = linkTarget;
	}

	/// <summary>
	/// Changes this OBNode's type from its current type to Null.
	/// </summary>
	public void ChangeToNull()
	{
		_type = OBNodeType.Null;
		_contents = null;
	}

	/// <summary>
	/// Adds a new child to the end of this OBNode's list of children.
	/// Calling this method is only legal if this OBNode's type is ChildList or Unset.
	/// If this OBNode's type if Unset, it will be automatically changed to ChildList.
	/// </summary>
	public void AddChild(OBNode child)
	{
		if (child == null)
		{
			throw new ArgumentNullException("child");
		}
		if (_type == OBNodeType.Unset)
		{
			ChangeToChildList();
		}
		else if (_type != OBNodeType.ChildList)
		{
			throw new InvalidOperationException("The specified OBNode must be of type ChildList or Unset.");
		}
		__childList.Add(child);
	}

	/// <summary>
	/// Adds a new child associated with the specified key string to this OBNode's map of children.
	/// Calling this method is only legal if this OBNode's type is ChildMap or Unset.
	/// If this OBNode's type is Unset, it will be automatically changed to ChildMap.
	/// </summary>
	public void AddChild(string key, OBNode child)
	{
		if (key == null)
		{
			throw new ArgumentNullException("key");
		}
		if (child == null)
		{
			throw new ArgumentNullException("child");
		}
		if (_type == OBNodeType.Unset)
		{
			ChangeToChildMap();
		}
		else if (_type != OBNodeType.ChildMap)
		{
			throw new InvalidOperationException("The specified OBNode must be of type ChildMap or Unset.");
		}
		__childMap.Add(key, child);
	}

	/// <summary>
	/// Inserts a new child into this OBNode's list of children at the specified index.
	/// Calling this method is only legal if this OBNode's type is ChildList or Unset.
	/// If this OBNode's type if Unset, it will be automatically changed to ChildList.
	/// </summary>
	public void InsertChild(int index, OBNode child)
	{
		if (child == null)
		{
			throw new ArgumentNullException("child");
		}
		if (_type == OBNodeType.Unset)
		{
			ChangeToChildList();
		}
		else if (_type != OBNodeType.ChildList)
		{
			throw new InvalidOperationException("The specified OBNode must be of type ChildList or Unset.");
		}
		__childList.Insert(index, child);
	}

	/// <summary>
	/// Removes the specified child from this OBNode's list or map of children.
	/// </summary>
	/// <returns>
	/// True if the specified child was removed; otherwise false.
	/// If this OBNode's type is not ChildList or ChildMap, this method always returns false.
	/// </returns>
	public bool RemoveChild(OBNode child)
	{
		if (child == null)
		{
			throw new ArgumentNullException("child");
		}
		switch (_type)
		{
		case OBNodeType.ChildList:
			return __childList.Remove(child);
		case OBNodeType.ChildMap:
		{
			Dictionary<string, OBNode> map = __childMap;
			foreach (var (name, node) in map)
			{
				if (node == child)
				{
					map.Remove(name);
					return true;
				}
			}
			return false;
		}
		default:
			return false;
		}
	}

	/// <summary>
	/// Removes the child at the specified index from this OBNode's list of children.
	/// Calling this method is only legal if this OBNode's type is ChildList.
	/// </summary>
	public void RemoveChild(int index)
	{
		if (_type != OBNodeType.ChildList)
		{
			throw new InvalidOperationException("The specified OBNode must be of type ChildList.");
		}
		__childList.RemoveAt(index);
	}

	/// <summary>
	/// Removes the child associated with the specified key string from this OBNode's map of children.
	/// </summary>
	/// <returns>
	/// True if there was a child found associated with the specified key; otherwise false.
	/// If this OBNode's type is not ChildMap, this method will always return false.
	/// </returns>
	public bool RemoveChild(string key)
	{
		if (key == null)
		{
			throw new ArgumentNullException("key");
		}
		if (_type == OBNodeType.ChildMap)
		{
			return __childMap.Remove(key);
		}
		return false;
	}

	/// <summary>
	/// Removes all children from this OBNode. If this OBNode's type is not ChildList or ChildMap,
	/// this method has no effect.
	/// </summary>
	public void ClearChildren()
	{
		switch (_type)
		{
		case OBNodeType.ChildList:
			__childList.Clear();
			break;
		case OBNodeType.ChildMap:
			__childMap.Clear();
			break;
		}
	}

	/// <summary>
	/// Returns whether this OBNode contains the specified child node.
	/// If this OBNode's type is not ChildList or ChildMap, this method will always return false.
	/// </summary>
	public bool ContainsChild(OBNode child)
	{
		if (child == null)
		{
			throw new ArgumentNullException("child");
		}
		return _type switch
		{
			OBNodeType.ChildList => __childList.Contains(child), 
			OBNodeType.ChildMap => __childMap.ContainsValue(child), 
			_ => false, 
		};
	}

	/// <summary>
	/// Returns whether this OBNode contains a child associated with the specified key string.
	/// If this OBNode's type is not ChildMap, this method will always return false.
	/// </summary>
	public bool ContainsChild(string key)
	{
		if (key == null)
		{
			throw new ArgumentNullException("key");
		}
		if (_type == OBNodeType.ChildMap)
		{
			return __childMap.ContainsKey(key);
		}
		return false;
	}

	/// <summary>
	/// Attempts to retrieve the child node associated with the specified key string.
	/// Returns true and outputs the child if there is a matching child.
	/// If this OBNode's type is not ChildMap, this method will always return false.
	/// </summary>
	public bool TryGetChild(string key, [MaybeNullWhen(false)] out OBNode child)
	{
		if (key == null)
		{
			throw new ArgumentNullException("key");
		}
		if (_type == OBNodeType.ChildMap)
		{
			return __childMap.TryGetValue(key, out child);
		}
		child = null;
		return false;
	}

	/// <summary>
	/// Returns the index of the specified child in this OBNode's list of children.
	/// Returns -1 if this OBNode's list of children doesn't contain the specified OBNode
	/// or if this OBNode's type is not ChildList.
	/// </summary>
	public int IndexOfChild(OBNode child)
	{
		if (child == null)
		{
			throw new ArgumentNullException("child");
		}
		if (_type == OBNodeType.ChildList)
		{
			return __childList.IndexOf(child);
		}
		return -1;
	}

	/// <summary>
	/// Returns an enumerator that iterates through all of the children of this OBNode.
	/// No children will be enumerated if this OBNode's type is not ChildList or ChildMap.
	/// </summary>
	IEnumerator IEnumerable.GetEnumerator()
	{
		return GetEnumerator();
	}

	/// <summary>
	/// Returns an enumerator that iterates through all of the children of this OBNode.
	/// No children will be enumerated if this OBNode's type is not ChildList or ChildMap.
	/// </summary>
	public IEnumerator<OBNode> GetEnumerator()
	{
		return _type switch
		{
			OBNodeType.ChildList => __childList.GetEnumerator(), 
			OBNodeType.ChildMap => __childMap.Values.GetEnumerator(), 
			_ => Enumerable.Empty<OBNode>().GetEnumerator(), 
		};
	}

	/// <summary>
	/// Returns an enumerator that iterates through all of the key/child pairs of this OBNode.
	/// No pairs will be enumerated if this OBNode's type is not ChildMap.
	/// </summary>
	IEnumerator<KeyValuePair<string, OBNode>> IEnumerable<KeyValuePair<string, OBNode>>.GetEnumerator()
	{
		if (_type == OBNodeType.ChildMap)
		{
			return __childMap.GetEnumerator();
		}
		return Enumerable.Empty<KeyValuePair<string, OBNode>>().GetEnumerator();
	}

	/// <summary>
	/// Returns an enumerable that iterates through all of the key/child pairs of this OBNode.
	/// No pairs will be enumerated if this OBNode's type is not ChildMap.
	/// </summary>
	public IEnumerable<KeyValuePair<string, OBNode>> EnumerateChildrenByName()
	{
		if (_type != OBNodeType.ChildMap)
		{
			yield break;
		}
		foreach (KeyValuePair<string, OBNode> item in __childMap)
		{
			yield return item;
		}
	}

	/// <summary>
	/// Returns the child node associated with the specified key string. If the child doesn't exist, it will be created.
	/// Calling this method is only legal if this OBNode's type is ChildMap or Unset.
	/// If this OBNode's type is Unset, it will be automatically converted to ChildMap.
	/// </summary>
	public OBNode GetOrMakeChild(string key)
	{
		if (key == null)
		{
			throw new ArgumentNullException("key");
		}
		if (_type == OBNodeType.Unset)
		{
			ChangeToChildMap();
			OBNode ret = new OBNode();
			__childMap.Add(key, ret);
			return ret;
		}
		if (_type == OBNodeType.ChildMap)
		{
			Dictionary<string, OBNode> map = __childMap;
			if (!map.TryGetValue(key, out var ret2))
			{
				map.Add(key, ret2 = new OBNode());
			}
			return ret2;
		}
		throw new InvalidOperationException("The specified OBNode must be of type ChildMap or Unset.");
	}

	/// <summary>
	/// Writes this node and its entire sub-tree (if any) to the specified BinaryWriter.
	/// </summary>
	public void WriteTo(BinaryWriter writer)
	{
		if (writer == null)
		{
			throw new ArgumentNullException("writer");
		}
		Dictionary<OBNode, uint> nodeIds = new Dictionary<OBNode, uint>();
		WriteTo(writer, nodeIds);
	}

	/// <summary>
	/// Writs this node and its entire sub-tree (if any) to the specified Stream.
	/// </summary>
	public void WriteTo(Stream stream)
	{
		if (stream == null)
		{
			throw new ArgumentNullException("stream");
		}
		BinaryWriter bw = new BinaryWriter(stream);
		WriteTo(bw);
	}

	/// <summary>
	/// Writes this node and its entire sub-tree (if any) to the file at the specified path.
	/// </summary>
	public void WriteTo(string filepath)
	{
		using FileStream fs = new FileStream(filepath, FileMode.Create, FileAccess.Write);
		using BinaryWriter writer = new BinaryWriter(fs);
		WriteTo(writer);
	}

	/// <summary>
	/// Returns a new BinaryReader that can be used to read from this OBNode's Data.
	/// Calling this method is only legal if this OBNode's type is Data.
	/// </summary>
	public BinaryReader GetDataReader()
	{
		return new BinaryReader(new MemoryStream(Data));
	}

	/// <summary>
	/// Returns a new BinaryWriter that can be used to write to this OBNode's Data.
	/// This OBNode's Data will not be modified until the returned BinaryWriter is closed or disposed.
	/// Closing or disposing the returned BinaryWriter is only legal if this OBNode's type is Data or Unset.
	/// Closing the returned BinaryWriter when this OBNode's type is Unset will automatically convert it to type Data.
	/// </summary>
	public BinaryWriter GetDataWriter()
	{
		return new OBNodeWriter(this);
	}

	/// <summary>
	/// Returns a short string describing the type of this OBNode.
	/// </summary>
	public override string ToString()
	{
		return $"OBNode({NodeType})";
	}

	/// <summary>
	/// Returns a string describing the sub-tree rooted at this OBNode.
	/// </summary>
	public string GetSubtreeString()
	{
		StringBuilder sb = new StringBuilder();
		Dictionary<OBNode, uint> nodeIds = new Dictionary<OBNode, uint>();
		GetSubtreeString(sb, nodeIds, 1, null);
		return sb.ToString();
	}

	/// <summary>
	/// Generates a string describing the sub-tree rooted at this OBNode.
	/// </summary>
	/// <param name="sb">The StringBuilder in which the string will be built.</param>
	/// <param name="nodeIds">A dictionary mapping nodes to node IDs for the purposes of handling circular references.</param>
	/// <param name="indent">The number of tabs by which to indent this sub-tree.</param>
	/// <param name="name">The name of this node, or null if it has no name.</param>
	private void GetSubtreeString(StringBuilder sb, Dictionary<OBNode, uint> nodeIds, int indent, string? name)
	{
		if (nodeIds.TryGetValue(this, out var id))
		{
			sb.Append(">>>>>>>>");
			sb.Append(new string('\t', indent));
			if (name != null)
			{
				sb.Append(name + ": ");
			}
			sb.Append("-> ");
			sb.AppendLine(id.ToString("00000000"));
			return;
		}
		id = (uint)nodeIds.Count;
		nodeIds.Add(this, id);
		sb.Append(id.ToString("00000000"));
		sb.Append(new string('\t', indent));
		if (name != null)
		{
			sb.Append(name + ": ");
		}
		StringBuilder stringBuilder = sb;
		StringBuilder stringBuilder2 = stringBuilder;
		StringBuilder.AppendInterpolatedStringHandler handler = new StringBuilder.AppendInterpolatedStringHandler(3, 1, stringBuilder);
		handler.AppendLiteral("(");
		handler.AppendFormatted(_type);
		handler.AppendLiteral(") ");
		stringBuilder2.Append(ref handler);
		switch (_type)
		{
		case OBNodeType.Unset:
		case OBNodeType.Null:
			sb.AppendLine();
			break;
		case OBNodeType.Data:
		{
			byte[] data = __data;
			stringBuilder = sb;
			StringBuilder stringBuilder5 = stringBuilder;
			handler = new StringBuilder.AppendInterpolatedStringHandler(9, 1, stringBuilder);
			handler.AppendLiteral("[");
			handler.AppendFormatted(data.Length);
			handler.AppendLiteral(" bytes] ");
			stringBuilder5.Append(ref handler);
			string hex = BitConverter.ToString(data).Replace("-", "");
			sb.Append(hex);
			using SubtreeStringBinaryReader reader = new SubtreeStringBinaryReader(new MemoryStream(data));
			reader.BaseStream.Position = 0L;
			if (reader.TryReadString(out string str))
			{
				sb.Append(" String:" + StringTools.FormatString(str, forceFormat: true));
			}
			if (data.Length == 1)
			{
				reader.BaseStream.Position = 0L;
				byte val = reader.ReadByte();
				stringBuilder = sb;
				StringBuilder stringBuilder6 = stringBuilder;
				handler = new StringBuilder.AppendInterpolatedStringHandler(6, 1, stringBuilder);
				handler.AppendLiteral(" Byte:");
				handler.AppendFormatted(val);
				stringBuilder6.Append(ref handler);
			}
			if (data.Length == 1)
			{
				reader.BaseStream.Position = 0L;
				sbyte val2 = reader.ReadSByte();
				stringBuilder = sb;
				StringBuilder stringBuilder7 = stringBuilder;
				handler = new StringBuilder.AppendInterpolatedStringHandler(7, 1, stringBuilder);
				handler.AppendLiteral(" SByte:");
				handler.AppendFormatted(val2);
				stringBuilder7.Append(ref handler);
			}
			if (data.Length == 1)
			{
				reader.BaseStream.Position = 0L;
				bool b = reader.ReadBoolean();
				stringBuilder = sb;
				StringBuilder stringBuilder8 = stringBuilder;
				handler = new StringBuilder.AppendInterpolatedStringHandler(6, 1, stringBuilder);
				handler.AppendLiteral(" Bool:");
				handler.AppendFormatted(b);
				stringBuilder8.Append(ref handler);
			}
			if (data.Length == 2)
			{
				reader.BaseStream.Position = 0L;
				short val3 = reader.ReadInt16();
				stringBuilder = sb;
				StringBuilder stringBuilder9 = stringBuilder;
				handler = new StringBuilder.AppendInterpolatedStringHandler(7, 1, stringBuilder);
				handler.AppendLiteral(" Int16:");
				handler.AppendFormatted(val3);
				stringBuilder9.Append(ref handler);
			}
			if (data.Length == 2)
			{
				reader.BaseStream.Position = 0L;
				ushort val4 = reader.ReadUInt16();
				stringBuilder = sb;
				StringBuilder stringBuilder10 = stringBuilder;
				handler = new StringBuilder.AppendInterpolatedStringHandler(8, 1, stringBuilder);
				handler.AppendLiteral(" UInt16:");
				handler.AppendFormatted(val4);
				stringBuilder10.Append(ref handler);
			}
			if (data.Length == 2)
			{
				reader.BaseStream.Position = 0L;
				char c = reader.ReadChar();
				stringBuilder = sb;
				StringBuilder stringBuilder11 = stringBuilder;
				handler = new StringBuilder.AppendInterpolatedStringHandler(6, 1, stringBuilder);
				handler.AppendLiteral(" Char:");
				handler.AppendFormatted(c);
				stringBuilder11.Append(ref handler);
			}
			if (data.Length == 4)
			{
				reader.BaseStream.Position = 0L;
				int val5 = reader.ReadInt32();
				stringBuilder = sb;
				StringBuilder stringBuilder12 = stringBuilder;
				handler = new StringBuilder.AppendInterpolatedStringHandler(7, 1, stringBuilder);
				handler.AppendLiteral(" Int32:");
				handler.AppendFormatted(val5);
				stringBuilder12.Append(ref handler);
			}
			if (data.Length == 4)
			{
				reader.BaseStream.Position = 0L;
				uint val6 = reader.ReadUInt32();
				stringBuilder = sb;
				StringBuilder stringBuilder13 = stringBuilder;
				handler = new StringBuilder.AppendInterpolatedStringHandler(8, 1, stringBuilder);
				handler.AppendLiteral(" UInt32:");
				handler.AppendFormatted(val6);
				stringBuilder13.Append(ref handler);
			}
			if (data.Length == 4)
			{
				reader.BaseStream.Position = 0L;
				float val7 = reader.ReadSingle();
				stringBuilder = sb;
				StringBuilder stringBuilder14 = stringBuilder;
				handler = new StringBuilder.AppendInterpolatedStringHandler(8, 1, stringBuilder);
				handler.AppendLiteral(" Single:");
				handler.AppendFormatted(val7);
				stringBuilder14.Append(ref handler);
			}
			if (data.Length == 8)
			{
				reader.BaseStream.Position = 0L;
				long val8 = reader.ReadInt64();
				stringBuilder = sb;
				StringBuilder stringBuilder15 = stringBuilder;
				handler = new StringBuilder.AppendInterpolatedStringHandler(7, 1, stringBuilder);
				handler.AppendLiteral(" Int64:");
				handler.AppendFormatted(val8);
				stringBuilder15.Append(ref handler);
			}
			if (data.Length == 8)
			{
				reader.BaseStream.Position = 0L;
				ulong val9 = reader.ReadUInt64();
				stringBuilder = sb;
				StringBuilder stringBuilder16 = stringBuilder;
				handler = new StringBuilder.AppendInterpolatedStringHandler(8, 1, stringBuilder);
				handler.AppendLiteral(" UInt64:");
				handler.AppendFormatted(val9);
				stringBuilder16.Append(ref handler);
			}
			if (data.Length == 8)
			{
				reader.BaseStream.Position = 0L;
				double val10 = reader.ReadDouble();
				stringBuilder = sb;
				StringBuilder stringBuilder17 = stringBuilder;
				handler = new StringBuilder.AppendInterpolatedStringHandler(8, 1, stringBuilder);
				handler.AppendLiteral(" Double:");
				handler.AppendFormatted(val10);
				stringBuilder17.Append(ref handler);
			}
			if (data.Length == 8)
			{
				reader.BaseStream.Position = 0L;
				Vector2 val11 = reader.ReadVector2();
				stringBuilder = sb;
				StringBuilder stringBuilder18 = stringBuilder;
				handler = new StringBuilder.AppendInterpolatedStringHandler(9, 1, stringBuilder);
				handler.AppendLiteral(" Vector2:");
				handler.AppendFormatted(val11);
				stringBuilder18.Append(ref handler);
			}
			if (data.Length == 12)
			{
				reader.BaseStream.Position = 0L;
				Vector3 val12 = reader.ReadVector3();
				stringBuilder = sb;
				StringBuilder stringBuilder19 = stringBuilder;
				handler = new StringBuilder.AppendInterpolatedStringHandler(9, 1, stringBuilder);
				handler.AppendLiteral(" Vector3:");
				handler.AppendFormatted(val12);
				stringBuilder19.Append(ref handler);
			}
			if (data.Length == 16)
			{
				reader.BaseStream.Position = 0L;
				Vector4 val13 = reader.ReadVector4();
				stringBuilder = sb;
				StringBuilder stringBuilder20 = stringBuilder;
				handler = new StringBuilder.AppendInterpolatedStringHandler(9, 1, stringBuilder);
				handler.AppendLiteral(" Vector4:");
				handler.AppendFormatted(val13);
				stringBuilder20.Append(ref handler);
			}
			if (data.Length == 8)
			{
				reader.BaseStream.Position = 0L;
				IntVector2 val14 = reader.ReadIntVector2();
				stringBuilder = sb;
				StringBuilder stringBuilder21 = stringBuilder;
				handler = new StringBuilder.AppendInterpolatedStringHandler(12, 1, stringBuilder);
				handler.AppendLiteral(" IntVector2:");
				handler.AppendFormatted(val14);
				stringBuilder21.Append(ref handler);
			}
			if (data.Length == 12)
			{
				reader.BaseStream.Position = 0L;
				IntVector3 val15 = reader.ReadIntVector3();
				stringBuilder = sb;
				StringBuilder stringBuilder22 = stringBuilder;
				handler = new StringBuilder.AppendInterpolatedStringHandler(12, 1, stringBuilder);
				handler.AppendLiteral(" IntVector3:");
				handler.AppendFormatted(val15);
				stringBuilder22.Append(ref handler);
			}
			if (data.Length == 16)
			{
				reader.BaseStream.Position = 0L;
				IntVector4 val16 = reader.ReadIntVector4();
				stringBuilder = sb;
				StringBuilder stringBuilder23 = stringBuilder;
				handler = new StringBuilder.AppendInterpolatedStringHandler(12, 1, stringBuilder);
				handler.AppendLiteral(" IntVector4:");
				handler.AppendFormatted(val16);
				stringBuilder23.Append(ref handler);
			}
			sb.AppendLine();
			break;
		}
		case OBNodeType.ChildList:
		{
			List<OBNode> list = __childList;
			int count = list.Count;
			stringBuilder = sb;
			StringBuilder stringBuilder3 = stringBuilder;
			handler = new StringBuilder.AppendInterpolatedStringHandler(11, 1, stringBuilder);
			handler.AppendLiteral("[");
			handler.AppendFormatted(count);
			handler.AppendLiteral(" children]");
			stringBuilder3.AppendLine(ref handler);
			for (int i = 0; i < count; i++)
			{
				list[i].GetSubtreeString(sb, nodeIds, indent + 1, $"[{i}]");
			}
			break;
		}
		case OBNodeType.ChildMap:
		{
			Dictionary<string, OBNode> map = __childMap;
			stringBuilder = sb;
			StringBuilder stringBuilder4 = stringBuilder;
			handler = new StringBuilder.AppendInterpolatedStringHandler(11, 1, stringBuilder);
			handler.AppendLiteral("[");
			handler.AppendFormatted(map.Count);
			handler.AppendLiteral(" children]");
			stringBuilder4.AppendLine(ref handler);
			{
				foreach (var (childName, child) in map.OrderBy((KeyValuePair<string, OBNode> pair) => pair.Key))
				{
					child.GetSubtreeString(sb, nodeIds, indent + 1, "\"" + childName + "\"");
				}
				break;
			}
		}
		case OBNodeType.Link:
		{
			OBNode linked = __linkedNode;
			if (linked == null)
			{
				sb.AppendLine("NULL");
				break;
			}
			sb.AppendLine();
			linked.GetSubtreeString(sb, nodeIds, indent + 1, null);
			break;
		}
		default:
			throw new Exception("Internal error.");
		}
	}

	/// <summary>
	/// Writes this node and its entire sub-tree (if any) to the specified BinaryWriter.
	/// </summary>
	/// <param name="nodeIds">A dictionary mapping nodes to node IDs for the purposes of handling circular references.</param>
	private void WriteTo(BinaryWriter writer, Dictionary<OBNode, uint> nodeIds)
	{
		if (nodeIds.TryGetValue(this, out var id))
		{
			writer.Write(byte.MaxValue);
			writer.WriteVariableLength(id);
			return;
		}
		id = (uint)nodeIds.Count;
		nodeIds.Add(this, id);
		writer.Write((byte)_type);
		switch (_type)
		{
		case OBNodeType.Data:
		{
			byte[] data = __data;
			writer.WriteVariableLength((uint)data.Length);
			writer.Write(data);
			break;
		}
		case OBNodeType.ChildList:
		{
			List<OBNode> list = __childList;
			int count = list.Count;
			writer.WriteVariableLength((uint)count);
			for (int i = 0; i < count; i++)
			{
				list[i].WriteTo(writer, nodeIds);
			}
			break;
		}
		case OBNodeType.ChildMap:
		{
			Dictionary<string, OBNode> map = __childMap;
			writer.WriteVariableLength((uint)map.Count);
			{
				foreach (var (name, child) in map.OrderBy((KeyValuePair<string, OBNode> pair) => pair.Key))
				{
					writer.Write(name);
					child.WriteTo(writer, nodeIds);
				}
				break;
			}
		}
		case OBNodeType.Link:
		{
			OBNode linked = __linkedNode;
			if (linked == null)
			{
				writer.Write((byte)254);
			}
			else
			{
				linked.WriteTo(writer, nodeIds);
			}
			break;
		}
		default:
			throw new Exception("Internal error.");
		case OBNodeType.Unset:
		case OBNodeType.Null:
			break;
		}
	}

	/// <summary>
	/// Reads the contents of the specified type of this OBNode from the specified BinaryReader.
	/// </summary>
	/// <param name="nodesById">A list mapping node IDs (sequential indexes) to already-read nodes for the purposes of handling circular references.</param>
	private void ReadFrom(OBNodeType type, BinaryReader reader, List<OBNode> nodesById)
	{
		nodesById.Add(this);
		_type = type;
		switch (type)
		{
		case OBNodeType.Data:
		{
			int bytes = (int)reader.ReadVariableLengthUInt32();
			byte[] data = reader.ReadBytes(bytes);
			if (data.Length != bytes)
			{
				throw new OBReadException($"Unexpected end of stream reached. Read {data.Length} bytes but expected {bytes} bytes.");
			}
			_contents = data;
			break;
		}
		case OBNodeType.ChildList:
		{
			int count2 = (int)reader.ReadVariableLengthUInt32();
			List<OBNode> list = new List<OBNode>(count2);
			for (int j = 0; j < count2; j++)
			{
				OBNode child2 = ReadNewNodeFrom(reader, nodesById) ?? throw new OBReadException("Unexpected NULL-typed node.");
				list.Add(child2);
			}
			_contents = list;
			break;
		}
		case OBNodeType.ChildMap:
		{
			int count = (int)reader.ReadVariableLengthUInt32();
			Dictionary<string, OBNode> map = new Dictionary<string, OBNode>(count, StringComparer.InvariantCultureIgnoreCase);
			for (int i = 0; i < count; i++)
			{
				string key = reader.ReadString();
				OBNode child = ReadNewNodeFrom(reader, nodesById) ?? throw new OBReadException("Unexpected NULL-typed node.");
				map.Add(key, child);
			}
			_contents = map;
			break;
		}
		case OBNodeType.Link:
			_contents = ReadNewNodeFrom(reader, nodesById);
			break;
		default:
			throw new OBReadException($"Invalid OBNodeType '{type}'");
		case OBNodeType.Unset:
		case OBNodeType.Null:
			break;
		}
	}

	/// <summary>
	/// Reads a new OBNode and its entire sub-tree (if any) from the specified BinaryReader.
	/// </summary>
	/// <param name="nodesById">A list mapping node IDs (sequential indexes) to already-read nodes for the purposes of handling circular references.</param>
	private static OBNode? ReadNewNodeFrom(BinaryReader reader, List<OBNode> nodesById)
	{
		byte type = reader.ReadByte();
		switch (type)
		{
		case byte.MaxValue:
		{
			uint id = reader.ReadVariableLengthUInt32();
			if (id >= nodesById.Count)
			{
				throw new OBReadException($"Invalid OBNode reference ID '{id}'.");
			}
			return nodesById[(int)id];
		}
		case 254:
			return null;
		default:
		{
			OBNode ret = new OBNode();
			ret.ReadFrom((OBNodeType)type, reader, nodesById);
			return ret;
		}
		}
	}
}
