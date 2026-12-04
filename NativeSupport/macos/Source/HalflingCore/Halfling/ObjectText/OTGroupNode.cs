using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.IO;
using System.Text;

namespace Halfling.ObjectText;

/// <summary>
/// A OTNode which stores an ordered list of child nodes which are also uniquely accessible by name.
/// </summary>
public abstract class OTGroupNode : OTParentNode, IEnumerable<IOTGroupedNode>, IEnumerable
{
	/// <summary>
	/// A collection of nodes stored locally in a OTGroupNode.
	/// </summary>
	public class ChildCollection : OTChildCollection, IList<IOTGroupedNode>, ICollection<IOTGroupedNode>, IEnumerable<IOTGroupedNode>, IEnumerable, IDictionary<string, IOTGroupedNode>, ICollection<KeyValuePair<string, IOTGroupedNode>>, IEnumerable<KeyValuePair<string, IOTGroupedNode>>
	{
		private readonly OTGroupNode _owner;

		private bool _suppressCountChanged;

		/// <summary>
		/// Gets the number of nodes in this OBChildCollection.
		/// </summary>
		public sealed override int Count => _owner._children.Count;

		/// <summary>
		/// Gets whether this OBChildCollection is read-only. (always false)
		/// </summary>
		bool ICollection<IOTGroupedNode>.IsReadOnly => false;

		/// <summary>
		/// Gets whether this OBChildCollection is read-only. (always false)
		/// </summary>
		bool ICollection<KeyValuePair<string, IOTGroupedNode>>.IsReadOnly => false;

		/// <summary>
		/// Gets the OTNode at the specified index.
		/// </summary>
		public new IOTGroupedNode this[int index] => _owner._children[index];

		/// <summary>
		/// Gets or sets the OTNode at the specified index.
		/// </summary>
		IOTGroupedNode IList<IOTGroupedNode>.this[int index]
		{
			get
			{
				return this[index];
			}
			set
			{
				ReplaceAt(index, value.GetDefiningText());
			}
		}

		/// <summary>
		/// Gets or sets the OTNode of the specified name.
		/// </summary>
		IOTGroupedNode IDictionary<string, IOTGroupedNode>.this[string name]
		{
			get
			{
				return this[name];
			}
			set
			{
				if (value.Name != name)
				{
					throw new KeyNotFoundException("The name of the specified OTNode must match the specified name.");
				}
				int index = IndexOf(this[name]);
				ReplaceAt(index, value.GetDefiningText());
			}
		}

		/// <summary>
		/// Gets the OTNode with the specified name.
		/// </summary>
		public new IOTGroupedNode this[string name] => _owner._childrenByName[name];

		/// <summary>
		/// Gets a collection containing all of the names used by nodes in this OBChildCollection.
		/// </summary>
		ICollection<string> IDictionary<string, IOTGroupedNode>.Keys => Names;

		/// <summary>
		/// Gets a collection containing all of the names used by the nodes in this OBChildCollection.
		/// </summary>
		public ICollection<string> Names => _owner._childrenByName.Keys;

		/// <summary>
		/// Gets a collection containing all of the nodes in this OBChildCollection.
		/// </summary>
		ICollection<IOTGroupedNode> IDictionary<string, IOTGroupedNode>.Values => this;

		/// <summary>
		/// Gets the OTGroupNode that owns this OBChildCollection.
		/// </summary>
		public new OTGroupNode Owner => _owner;

		/// <summary>
		/// Creates a new OBChildCollection.
		/// </summary>
		internal ChildCollection(OTGroupNode owner)
			: base(owner)
		{
			if (owner == null)
			{
				throw new ArgumentNullException("owner");
			}
			_owner = owner;
		}

		/// <summary>
		/// Adds a copy of the specified OTNode to the end of this OBChildCollection.
		/// </summary>
		void ICollection<IOTGroupedNode>.Add(IOTGroupedNode node)
		{
			if (node == null)
			{
				throw new ArgumentNullException("node");
			}
			Add(node.GetDefiningText());
		}

		/// <summary>
		/// Adds a copy of the specified OTNode to the end of this OBChildCollection.
		/// </summary>
		void IDictionary<string, IOTGroupedNode>.Add(string name, IOTGroupedNode node)
		{
			if (name == null)
			{
				throw new ArgumentNullException("name");
			}
			if (node == null)
			{
				throw new ArgumentNullException("node");
			}
			if (node.Name != name)
			{
				throw new ArgumentException("The name of the specified OTNode and the specified name do not match.");
			}
			Add(node.GetDefiningText());
		}

		/// <summary>
		/// Adds a copy of the specified OTNode to the end of this OBChildCollection.
		/// </summary>
		void ICollection<KeyValuePair<string, IOTGroupedNode>>.Add(KeyValuePair<string, IOTGroupedNode> item)
		{
			((IDictionary<string, IOTGroupedNode>)this).Add(item.Key, item.Value);
		}

		/// <summary>
		/// Adds a new OTNode or new nodes defined by the specified text to the end of this OBChildCollection.
		/// </summary>
		/// <returns>The added OTNode or nodes.</returns>
		public new IOTGroupedNode[] Add(string text)
		{
			return Insert(Count, text);
		}

		/// <summary>
		/// Inserts a copy of the specified OTNode at the specified index.
		/// </summary>
		void IList<IOTGroupedNode>.Insert(int index, IOTGroupedNode node)
		{
			if (node == null)
			{
				throw new ArgumentNullException("node");
			}
			Insert(index, node.GetDefiningText());
		}

		/// <summary>
		/// Inserts a new OTNode or new nodes defined by the specified text at the specified index.
		/// </summary>
		/// <returns>The inserted OTNode or nodes.</returns>
		public new IOTGroupedNode[] Insert(int index, string text)
		{
			if (text == null)
			{
				throw new ArgumentNullException("text");
			}
			OTTokenizer tok = OTTokenizer.TokenizeFile(new StringReader(text));
			OTToken t = tok.Read();
			if (t.IsInsignificant())
			{
				if (index == 0)
				{
					_owner.AppendBodyInsignificant(t.Text);
				}
				else
				{
					_owner._insignificants[index - 1] = _owner._insignificants[index - 1] + t.Text;
				}
				t = tok.Read();
			}
			int oldCount = Count;
			_owner.Parse(t, tok, (OTToken token) => token.IsEndOfFile, index, out var _);
			if (oldCount != Count)
			{
				InvokeCountChanged();
			}
			IOTGroupedNode[] ret = new IOTGroupedNode[Count - oldCount];
			_owner._children.CopyTo(index, ret, 0, Count - oldCount);
			return ret;
		}

		/// <summary>
		/// Removes the specified OTNode from this OBChildCollection.
		/// </summary>
		/// <returns>Whether the specified OTNode was successfully removed.</returns>
		bool ICollection<IOTGroupedNode>.Remove(IOTGroupedNode node)
		{
			return Remove(node);
		}

		/// <summary>
		/// Removes the specified OTNode from this OBChildCollection.
		/// </summary>
		bool ICollection<KeyValuePair<string, IOTGroupedNode>>.Remove(KeyValuePair<string, IOTGroupedNode> item)
		{
			if (Contains(item.Key) && Contains(item.Value) && this[item.Key] == item.Value)
			{
				return Remove(item.Value);
			}
			return false;
		}

		/// <summary>
		/// Removes the specified OTNode from this OBChildCollection.
		/// </summary>
		/// <returns>Whether the specified OTNode was successfully removed.</returns>
		public sealed override bool Remove(IOTNode node)
		{
			if (node is IOTGroupedNode groupedNode)
			{
				int i = _owner._children.IndexOf(groupedNode);
				if (i != -1)
				{
					RemoveAt(i);
					return true;
				}
				return false;
			}
			return false;
		}

		/// <summary>
		/// Removes the OTNode at the specified index.
		/// </summary>
		public sealed override void RemoveAt(int index)
		{
			IOTGroupedNodeEx groupedNode = (IOTGroupedNodeEx)this[index];
			groupedNode.SetParent(null);
			_owner._children.RemoveAt(index);
			_owner._childrenByName.Remove(groupedNode.Name);
			_owner._insignificants.RemoveAt(index);
			InvokeCountChanged();
		}

		/// <summary>
		/// Replaces the specified old OTNode with a new OTNode or nodes defined by the specified text.
		/// </summary>
		/// <returns>The new OTNode or nodes.</returns>
		public new IOTGroupedNode[] Replace(IOTNode oldNode, string newText)
		{
			if (oldNode == null)
			{
				throw new ArgumentNullException("oldNode");
			}
			if (newText == null)
			{
				throw new ArgumentNullException("newText");
			}
			if (!Contains(oldNode))
			{
				throw new InvalidOperationException("The specified OTGroupNode does not contain the specified OTNode.");
			}
			return ReplaceRange(IndexOf(oldNode), 1, newText);
		}

		/// <summary>
		/// Replaces the nodes in the specified range with a new OTNode or nodes defined by the specified text.
		/// </summary>
		/// <returns>The new OTNode or nodes.</returns>
		public new IOTGroupedNode[] ReplaceRange(int index, int count, string newText)
		{
			if (newText == null)
			{
				throw new ArgumentNullException("newText");
			}
			int oldCount = Count;
			_suppressCountChanged = true;
			string oldInsignificantTexts = _owner._insignificants[index + count - 1];
			for (int i = 0; i < count; i++)
			{
				RemoveAt(index);
			}
			IOTGroupedNode[] ret = Insert(index, newText);
			_owner._insignificants[index + count - 1] = oldInsignificantTexts;
			_suppressCountChanged = false;
			if (oldCount != Count)
			{
				InvokeCountChanged();
			}
			InvokeOrderChanged();
			return ret;
		}

		/// <summary>
		/// Removes all nodes from this OBChildCollection.
		/// </summary>
		public sealed override void Clear()
		{
			if (Count > 0)
			{
				_owner._children.Clear();
				_owner._childrenByName.Clear();
				_owner._insignificants.Clear();
				InvokeCountChanged();
			}
		}

		/// <summary>
		/// Reverses the order of all the nodes in this OBChildCollection.
		/// </summary>
		public sealed override void Reverse()
		{
			Reverse(0, Count);
		}

		/// <summary>
		/// Reverses the order of the nodes in the specified range.
		/// </summary>
		public sealed override void Reverse(int index, int count)
		{
			if (count > 1)
			{
				_owner._children.Reverse(index, count);
				InvokeOrderChanged();
			}
		}

		/// <summary>
		/// Sorts the nodes in this OBChildCollection using the specified comparison.
		/// </summary>
		public sealed override void Sort(Comparison<IOTNode> comparison)
		{
			_owner._children.Sort(comparison);
			InvokeOrderChanged();
		}

		/// <summary>
		/// Sorts the nodes in this OBChildCollection using the specified comparer.
		/// </summary>
		public sealed override void Sort(Comparer<IOTNode> comparer)
		{
			_owner._children.Sort(comparer);
			InvokeOrderChanged();
		}

		/// <summary>
		/// Sorts the nodes in this OBChildCollection using the specified comparison.
		/// </summary>
		public void Sort(Comparison<IOTGroupedNode> comparison)
		{
			_owner._children.Sort(comparison);
			InvokeOrderChanged();
		}

		/// <summary>
		/// Sorts the nodes in this OBChildCollection using the specified comparer.
		/// </summary>
		public void Sort(IComparer<IOTGroupedNode> comparer)
		{
			_owner._children.Sort(comparer);
			InvokeOrderChanged();
		}

		/// <summary>
		/// Returns whether this OBChildCollection contains the specified OTNode.
		/// </summary>
		bool ICollection<IOTGroupedNode>.Contains(IOTGroupedNode node)
		{
			return _owner._children.Contains(node);
		}

		/// <summary>
		/// Returns whether this OBChildCollection contains a OTNode by the specified name.
		/// </summary>
		bool ICollection<KeyValuePair<string, IOTGroupedNode>>.Contains(KeyValuePair<string, IOTGroupedNode> item)
		{
			if (_owner._childrenByName.TryGetValue(item.Key, out IOTGroupedNode found))
			{
				return found == item.Value;
			}
			return false;
		}

		/// <summary>
		/// Returns whether this OBChildCollection contains the specified OTNode.
		/// </summary>
		public sealed override bool Contains(IOTNode node)
		{
			if (node is IOTGroupedNode groupedNode)
			{
				return _owner._children.Contains(groupedNode);
			}
			return false;
		}

		/// <summary>
		/// Returns whether this OBChildCollection contains a OTNode with the specified name.
		/// </summary>
		bool IDictionary<string, IOTGroupedNode>.ContainsKey(string name)
		{
			return Contains(name);
		}

		/// <summary>
		/// Returns whether this OBChildCollection contains a OTNode with the specified name.
		/// </summary>
		public sealed override bool Contains(string name)
		{
			return _owner._childrenByName.ContainsKey(name);
		}

		/// <summary>
		/// Returns the name of the specified OTNode or null if this OBChildCollection does not contain the specified OTNode.
		/// </summary>
		public sealed override string? NameOf(IOTNode node)
		{
			if (!Contains(node))
			{
				return null;
			}
			return node.Name;
		}

		/// <summary>
		/// Returns the index of the specified OTNode or -1 if it is not found.
		/// </summary>
		int IList<IOTGroupedNode>.IndexOf(IOTGroupedNode node)
		{
			return _owner._children.IndexOf(node);
		}

		/// <summary>
		/// Returns the index of the specified OTNode or -1 if it is not found.
		/// </summary>
		public sealed override int IndexOf(IOTNode node)
		{
			if (node is IOTGroupedNode groupedNode)
			{
				return _owner._children.IndexOf(groupedNode);
			}
			return -1;
		}

		/// <summary>
		/// Attempts to get a OTNode with the specified name.
		/// </summary>
		/// <param name="node">The found OTNode, or null if no OTNode was found.</param>
		/// <returns>Whether a OTNode with the specified name was found.</returns>
		public sealed override bool TryGetNode(string name, [MaybeNullWhen(false)] out IOTNode node)
		{
			bool ret = TryGetNode(name, out IOTGroupedNode outNode);
			node = outNode;
			return ret;
		}

		/// <summary>
		/// Attempts to get a OTNode with the specified name.
		/// </summary>
		/// <param name="node">The found OTNode, or null if no OTNode was found.</param>
		/// <returns>Whether a OTNode with the specified name was found.</returns>
		public bool TryGetNode(string name, [MaybeNullWhen(false)] out IOTGroupedNode node)
		{
			return _owner._childrenByName.TryGetValue(name, out node);
		}

		/// <summary>
		/// Attempts to get a node at the specified index.
		/// </summary>
		/// <param name="node">The found node, or null if no OTNode was found.</param>
		/// <returns>Whether a node with the specified name was found.</returns>
		public sealed override bool TryGetNode(int index, [MaybeNullWhen(false)] out IOTNode node)
		{
			bool ret = TryGetNode(index, out IOTGroupedNode outNode);
			node = outNode;
			return ret;
		}

		/// <summary>
		/// Attempts to get a node at the specified index.
		/// </summary>
		/// <param name="node">The found node, or null if no OTNode was found.</param>
		/// <returns>Whether a node with the specified name was found.</returns>
		public bool TryGetNode(int index, [MaybeNullWhen(false)] out IOTGroupedNode node)
		{
			if (index >= 0 && index < Count)
			{
				node = this[index];
				return true;
			}
			node = null;
			return false;
		}

		/// <summary>
		/// Returns whether the whitespace after the specified child node is considered "terminating" (has a newline).
		/// </summary>
		public override bool ChildHasTerminatingWhitespace(IOTNode node)
		{
			int index = IndexOf(node);
			if (index >= 0)
			{
				return _owner._insignificants[index].IsUnsuppressedNewLine();
			}
			throw new ArgumentException("The specified node is not a child of this ChildCollection.");
		}

		/// <summary>
		/// Copies the nodes and names in this OBChildCollection to an array.
		/// </summary>
		/// <param name="array">The one-dimensional array that is the destination of the nodes copied from this OBChildCollection.</param>
		/// <param name="arrayIndex">The zero-based index in the array at which copying begins.</param>
		void ICollection<KeyValuePair<string, IOTGroupedNode>>.CopyTo(KeyValuePair<string, IOTGroupedNode>[] array, int arrayIndex)
		{
			((ICollection<KeyValuePair<string, IOTGroupedNode>>)_owner._childrenByName).CopyTo(array, arrayIndex);
		}

		/// <summary>
		/// Copies the nodes in this OBChildCollection to an array.
		/// </summary>
		/// <param name="array">The one-dimensional array that is the destination of the nodes copied from this OBChildCollection.</param>
		/// <param name="arrayIndex">The zero-based index in the array at which copying begins.</param>
		public sealed override void CopyTo(IOTNode[] array, int arrayIndex)
		{
			if (array == null)
			{
				throw new ArgumentNullException("array");
			}
			for (int i = 0; i < Count; i++)
			{
				array[i + arrayIndex] = this[i];
			}
		}

		/// <summary>
		/// Copies the nodes in this OBChildCollection to an array.
		/// </summary>
		/// <param name="array">The one-dimensional array that is the destination of the nodes copied from this OBChildCollection.</param>
		/// <param name="arrayIndex">The zero-based index in the array at which copying begins.</param>
		public void CopyTo(IOTGroupedNode[] array, int arrayIndex)
		{
			_owner._children.CopyTo(array, arrayIndex);
		}

		/// <summary>
		/// Attempts to retrieve a OTNode with the specified name.
		/// </summary>
		/// <returns>Whether a OTNode of the specified name was found.</returns>
		bool IDictionary<string, IOTGroupedNode>.TryGetValue(string name, [MaybeNullWhen(false)] out IOTGroupedNode node)
		{
			return TryGetNode(name, out node);
		}

		/// <summary>
		/// Gets an enumerator which iterates through the nodes and names in this OBChildCollection.
		/// </summary>
		IEnumerator<KeyValuePair<string, IOTGroupedNode>> IEnumerable<KeyValuePair<string, IOTGroupedNode>>.GetEnumerator()
		{
			return _owner._childrenByName.GetEnumerator();
		}

		/// <summary>
		/// Gets an enumerator which iterates through the nodes in this OBChildCollection.
		/// </summary>
		public new IEnumerator<IOTGroupedNode> GetEnumerator()
		{
			return _owner._children.GetEnumerator();
		}

		/// <summary>
		/// Throws an exception if the specified OTNode is not compatible with this OBChildCollection.
		/// </summary>
		protected sealed override void ThrowOnNodeIncompatibility(IOTNode node)
		{
			if (!(node is IOTGroupedNode))
			{
				throw new InvalidOperationException("The specified OTNode is not a grouped OTNode.");
			}
		}

		/// <summary>
		/// Adds a new OTNode or new nodes defined by the specified text to the end of this OBChildCollection.
		/// </summary>
		/// <param name="text">An array containing the added OTNode or nodes.</param>
		protected sealed override IOTNode[] AddNodeText(string text)
		{
			return Array.ConvertAll(Add(text), (Converter<IOTGroupedNode, IOTNode>)((IOTGroupedNode gn) => gn));
		}

		/// <summary>
		/// Inserts a new OTNode or new nodes defined by the specified text at the specified index.
		/// </summary>
		/// <returns>An array containing the inserted OTNode or nodes.</returns>
		protected sealed override IOTNode[] InsertNodeText(int index, string text)
		{
			return Array.ConvertAll(Insert(index, text), (Converter<IOTGroupedNode, IOTNode>)((IOTGroupedNode gn) => gn));
		}

		/// <summary>
		/// Replaces the specified old OTNode with a new OTNode or nodes defined by the specified text.
		/// </summary>
		protected sealed override IOTNode[] ReplaceWithNodeText(IOTNode oldNode, string newText)
		{
			return Array.ConvertAll(Replace(oldNode, newText), (Converter<IOTGroupedNode, IOTNode>)((IOTGroupedNode gn) => gn));
		}

		/// <summary>
		/// Replaces the nodes in the specified range with a new OTNode or nodes defined by the specified text.
		/// </summary>
		protected sealed override IOTNode[] ReplaceRangeWithNodeText(int index, int count, string newText)
		{
			return Array.ConvertAll(ReplaceRange(index, count, newText), (Converter<IOTGroupedNode, IOTNode>)((IOTGroupedNode gn) => gn));
		}

		/// <summary>
		/// Gets an enumerator which iterates through the nodes in this OBChildCollection.
		/// </summary>
		protected sealed override IEnumerator<IOTNode> GetINodeEnumerator()
		{
			return _owner._children.GetEnumerator();
		}

		/// <summary>
		/// Gets the OTNode with the specified name.
		/// </summary>
		protected sealed override IOTNode GetNodeNamed(string name)
		{
			return this[name];
		}

		/// <summary>
		/// Gets the OTNode at the specified index.
		/// </summary>
		protected sealed override IOTNode GetNodeAt(int index)
		{
			return this[index];
		}

		/// <summary>
		/// Invokes the CountChanged event.
		/// </summary>
		private new void InvokeCountChanged()
		{
			if (!_suppressCountChanged)
			{
				base.InvokeCountChanged();
			}
		}
	}

	private readonly ChildCollection _localChildrenCollection;

	private readonly List<IOTGroupedNode> _children = new List<IOTGroupedNode>();

	private readonly Dictionary<string, IOTGroupedNode> _childrenByName = new Dictionary<string, IOTGroupedNode>(StringComparer.InvariantCultureIgnoreCase);

	private List<string> _insignificants = new List<string>();

	/// <summary>
	/// Gets the OTNode with the specified name.
	/// </summary>
	public new IOTGroupedNode this[string name, OTContext? currentContext = null]
	{
		get
		{
			if (TryGetNode(name, out IOTGroupedNode ret, currentContext))
			{
				return ret;
			}
			throw new KeyNotFoundException("The specified OTGroupNode does not contain an OTNode by the specified name.");
		}
	}

	/// <summary>
	/// Gets the OTNode at the specified index.
	/// </summary>
	public new IOTGroupedNode this[int index, OTContext? currentContext = null]
	{
		get
		{
			if (TryGetNode(index, out IOTGroupedNode ret, currentContext))
			{
				return ret;
			}
			throw new ArgumentOutOfRangeException("index");
		}
	}

	/// <summary>
	/// Gets the collection of nodes contained locally by this OTGroupNode.
	/// </summary>
	public new ChildCollection LocalChildren => _localChildrenCollection;

	/// <summary>
	/// Gets all of the names used by nodes including inherited nodes in this OTGroupNode.
	/// The returned names will not necessarily be unique if nodes in a child OTGroupNode have the same names as nodes in an inherited OTGroupNode.
	/// </summary>
	public override IEnumerable<string> Names
	{
		get
		{
			using IEnumerator<IOTGroupedNode> enumerator = GetEnumerator();
			while (enumerator.MoveNext())
			{
				IOTGroupedNode gn = enumerator.Current;
				yield return gn.Name;
			}
		}
	}

	/// <summary>
	/// Initializes a new OTGroupNode.
	/// </summary>
	internal OTGroupNode(OTParentNode? parent, LineCharPosition filePos)
		: base(parent, filePos)
	{
		_localChildrenCollection = new ChildCollection(this);
	}

	/// <summary>
	/// Replaces the specified old OTNode with a new OTGroupNode that contains the specified nodes and inherits from the specified Groups.
	/// </summary>
	public static OTGroupNodeEx Replace(IOTNode oldNode, string[]? childNames, OTGroupNode[]? inheritedGroups)
	{
		string[] targets = null;
		if (inheritedGroups != null)
		{
			targets = new string[inheritedGroups.Length];
			for (int i = 0; i < targets.Length; i++)
			{
				targets[i] = inheritedGroups[i].PathWithFile;
			}
		}
		return Replace(oldNode, childNames, targets);
	}

	/// <summary>
	/// Replaces the specified old OTNode with a new OTGroupNode that contains the specified nodes and inherits from the specified Groups.
	/// </summary>
	public static OTGroupNodeEx Replace(IOTNode oldNode, string[]? childNames, string[]? inheritedGroups)
	{
		if (oldNode == null)
		{
			throw new ArgumentNullException("oldNode");
		}
		OTGroupNodeEx ret;
		if (!(oldNode is OTGroupNodeEx oldGroupNode))
		{
			if (oldNode is IOTGroupedNode)
			{
				ret = (OTGroupNodeEx)oldNode.Parent.LocalChildren.Replace(oldNode, oldNode.Name + "{}")[0];
			}
			else
			{
				if (!(oldNode is IOTListedNode))
				{
					throw new Exception("Internal error: Unable to determine type of oldNode.");
				}
				ret = (OTGroupNodeEx)oldNode.Parent.LocalChildren.Replace(oldNode, "{}")[0];
			}
			if (childNames != null)
			{
				foreach (string name in childNames)
				{
					ret.LocalChildren.Add(name + ";");
				}
			}
			if (inheritedGroups != null)
			{
				foreach (string target in inheritedGroups)
				{
					ret.InheritanceList.LocalChildren.Add(target);
				}
			}
		}
		else
		{
			ret = oldGroupNode;
			if (childNames != null)
			{
				foreach (IOTGroupedNode node in ret.LocalChildren)
				{
					if (Array.IndexOf(childNames, node.Name) == -1)
					{
						ret.LocalChildren.Remove(node);
					}
				}
				foreach (string name2 in childNames)
				{
					if (!ret.LocalChildren.Contains(name2))
					{
						ret.LocalChildren.Add(name2 + ";");
					}
				}
			}
			else
			{
				ret.LocalChildren.Clear();
			}
			if (inheritedGroups != null)
			{
				foreach (OTInheritanceReferenceNode ir in ret.InheritanceList.LocalChildren)
				{
					if (Array.IndexOf(inheritedGroups, ir.Target) == -1)
					{
						ret.InheritanceList.LocalChildren.Remove(ir);
					}
				}
				foreach (string target2 in inheritedGroups)
				{
					if (!ret.InheritanceList.LocalChildren.ContainsReference(target2))
					{
						ret.InheritanceList.LocalChildren.Add(target2);
					}
				}
			}
			else
			{
				ret.InheritanceList.LocalChildren.Clear();
			}
		}
		return ret;
	}

	/// <summary>
	/// Gets the text that defines this OTGroupNode.
	/// </summary>
	public override string GetDefiningText()
	{
		return GetBodyText();
	}

	/// <summary>
	/// Gets text that defines this OTGroupNode excluding superfluous whitespace and comments.
	/// </summary>
	public override string GetSignificantText()
	{
		StringBuilder ret = new StringBuilder();
		for (int i = 0; i < _children.Count; i++)
		{
			ret.Append(_children[i].GetSignificantText());
		}
		return ret.ToString();
	}

	/// <summary>
	/// Gets the text that defines this OTGroupNode's body.
	/// </summary>
	public override string GetBodyText()
	{
		StringBuilder ret = new StringBuilder();
		for (int i = 0; i < _children.Count; i++)
		{
			ret.Append(_children[i].GetDefiningText() + _insignificants[i]);
		}
		return ret.ToString();
	}

	/// <summary>
	/// Writes the text that defines this OTGroupNode to the specified TextWriter.
	/// </summary>
	public override void WriteTo(TextWriter writer)
	{
		if (writer == null)
		{
			throw new ArgumentNullException("writer");
		}
		for (int i = 0; i < _children.Count; i++)
		{
			_children[i].WriteTo(writer);
			writer.Write(_insignificants[i]);
		}
	}

	/// <summary>
	/// Formats this OTGroupNode using the specified formatter.
	/// </summary>
	public override void Format(IOTFormatter formatter)
	{
		if (formatter == null)
		{
			throw new ArgumentNullException("formatter");
		}
		string[] bodyInsignificants = _insignificants.ToArray();
		formatter.Format(this, bodyInsignificants);
		_insignificants = new List<string>(bodyInsignificants);
		foreach (IOTGroupedNode child in _localChildrenCollection)
		{
			child.Format(formatter);
		}
	}

	/// <summary>
	/// Gets the number of nodes in this OTParentNode including inherited nodes.
	/// </summary>
	public override int GetCount(OTContext? currentContext = null)
	{
		return GetCountIncludingInherited(currentContext, new Stack<OTGroupNode>());
	}

	/// <summary>
	/// Returns whether this OTGroupNode contains the specified OTNode including inherited nodes.
	/// </summary>
	public sealed override bool Contains(IOTNode node, OTContext? currentContext = null)
	{
		return ContainsIncludingInherited(node, currentContext, new Stack<OTGroupNode>());
	}

	/// <summary>
	/// Returns whether this OTGroupNode contains a OTNode including inherited nodes with the specified name.
	/// </summary>
	public sealed override bool Contains(string name, OTContext? currentContext = null)
	{
		return ContainsIncludingInherited(name, currentContext, new Stack<OTGroupNode>());
	}

	/// <summary>
	/// Returns the name of the specified OTNode including inherited nodes or null if this OTGroupNode does not contain the specified OTNode.
	/// </summary>
	public sealed override string? NameOf(IOTNode node, OTContext? currentContext = null)
	{
		return NameOfIncludingInherited(node, currentContext, new Stack<OTGroupNode>());
	}

	/// <summary>
	/// Returns the index of the specified OTNode including inherited nodes or -1 if it is not found.
	/// </summary>
	public sealed override int IndexOf(IOTNode node, OTContext? currentContext = null)
	{
		return IndexOfIncludingInherited(node, currentContext, new Stack<OTGroupNode>());
	}

	/// <summary>
	/// Attempts to get a OTNode including inherited nodes with the specified name.
	/// </summary>
	/// <param name="node">The found OTNode, or null if no OTNode was found.</param>
	/// <returns>Whether a OTNode with the specified name was found.</returns>
	public sealed override bool TryGetNode(string name, [MaybeNullWhen(false)] out IOTNode node, OTContext? currentContext = null)
	{
		bool ret = TryGetNode(name, out IOTGroupedNode outNode, currentContext);
		node = outNode;
		return ret;
	}

	/// <summary>
	/// Attempts to get a OTNode including inherited nodes with the specified name.
	/// </summary>
	/// <param name="node">The found OTNode, or null if no OTNode was found.</param>
	/// <returns>Whether a OTNode with the specified name was found.</returns>
	public bool TryGetNode(string name, [MaybeNullWhen(false)] out IOTGroupedNode node, OTContext? currentContext = null)
	{
		OTContext newContext;
		return TryGetNodeIncludingInherited(name, currentContext, out node, out newContext, new Stack<OTGroupNode>());
	}

	/// <summary>
	/// Attempts to get a node at the specified index including inherited nodes.
	/// </summary>
	/// <param name="node">The found node, or null if no OTNode was found.</param>
	/// <returns>Whether a node with the specified name was found.</returns>
	public sealed override bool TryGetNode(int index, [MaybeNullWhen(false)] out IOTNode node, OTContext? currentContext = null)
	{
		bool ret = TryGetNode(index, out IOTGroupedNode outNode, currentContext);
		node = outNode;
		return ret;
	}

	/// <summary>
	/// Attempts to get a node at the specified index including inherited nodes.
	/// </summary>
	/// <param name="node">The found node, or null if no OTNode was found.</param>
	/// <returns>Whether a node with the specified name was found.</returns>
	public bool TryGetNode(int index, [MaybeNullWhen(false)] out IOTGroupedNode node, OTContext? currentContext = null)
	{
		OTContext newContext;
		return TryGetNodeAtIncludingInherited(index, currentContext, out node, out newContext, new Stack<OTGroupNode>());
	}

	/// <summary>
	/// Attempts to get a node with the specified name including inherited nodes, along with its inheritance context.
	/// </summary>
	public sealed override bool TryGetNode(string name, OTContext? currentContext, out ChildWithContext<IOTNode> childInfo)
	{
		bool ret = TryGetNode(name, currentContext, out ChildWithContext<IOTGroupedNode> childInfo2);
		childInfo = new ChildWithContext<IOTNode>(childInfo2.Child, childInfo2.Context);
		return ret;
	}

	/// <summary>
	/// Attempts to get a node with the specified name including inherited nodes, along with its inheritance context.
	/// </summary>
	public bool TryGetNode(string name, OTContext? currentContext, out ChildWithContext<IOTGroupedNode> childInfo)
	{
		if (TryGetNodeIncludingInherited(name, currentContext, out IOTGroupedNode child, out OTContext newContext, new Stack<OTGroupNode>()))
		{
			childInfo = new ChildWithContext<IOTGroupedNode>(child, newContext);
			return true;
		}
		childInfo = default;
		return false;
	}

	/// <summary>
	/// Attempts to get a node at the specified index including inherited nodes, along with its inheritance context.
	/// </summary>
	/// <param name="currentContext">The current inheritance context, which will be merged with any newly discovered inheritance.</param>
	/// <param name="childInfo">The found node and its inheritance context, or default if no node was found.</param>
	/// <returns>Whether a node with the specified name was found.</returns>
	public sealed override bool TryGetNode(int index, OTContext? currentContext, out ChildWithContext<IOTNode> childInfo)
	{
		bool ret = TryGetNode(index, currentContext, out ChildWithContext<IOTGroupedNode> childInfo2);
		childInfo = new ChildWithContext<IOTNode>(childInfo2.Child, childInfo2.Context);
		return ret;
	}

	/// <summary>
	/// Attempts to get a node at the specified index including inherited nodes, along with its inheritance context.
	/// </summary>
	/// <param name="currentContext">The current inheritance context, which will be merged with any newly discovered inheritance.</param>
	/// <param name="childInfo">The found node and its inheritance context, or default if no node was found.</param>
	/// <returns>Whether a node with the specified name was found.</returns>
	public bool TryGetNode(int index, OTContext? currentContext, out ChildWithContext<IOTGroupedNode> childInfo)
	{
		if (TryGetNodeAtIncludingInherited(index, currentContext, out IOTGroupedNode child, out OTContext newContext, new Stack<OTGroupNode>()))
		{
			childInfo = new ChildWithContext<IOTGroupedNode>(child, newContext);
			return true;
		}
		childInfo = default;
		return false;
	}

	/// <summary>
	/// Enumerates all children including inherited nodes.
	/// </summary>
	/// <param name="currentContext">The current inheritance context, which will be merged with any newly discovered inheritance for each child.</param>
	public new IEnumerable<IOTGroupedNode> GetChildren(OTContext? currentContext = null)
	{
		return GetEnumerableIncludingInherited(currentContext, new Stack<OTGroupNode>());
	}

	/// <summary>
	/// Enumerates all children including inherited nodes, along with their inheritance contexts.
	/// </summary>
	public new IEnumerable<ChildWithContext<IOTGroupedNode>> GetChildrenWithContext(OTContext? currentContext)
	{
		return GetEnumerableIncludingInheritedWithContext(currentContext, new Stack<OTGroupNode>());
	}

	/// <summary>
	/// Copies the nodes including inherited nodes in this OTGroupNode to an array.
	/// </summary>
	/// <param name="array">The one-dimensional array that is the destination of the nodes copied from this OTListNode.</param>
	/// <param name="arrayIndex">The zero-based index in the array at which copying begins.</param>
	public sealed override void CopyTo(IOTNode[] array, int arrayIndex, OTContext? currentContext = null)
	{
		if (array == null)
		{
			throw new ArgumentNullException("array");
		}
		CopyToIncludingInherited(array, ref arrayIndex, currentContext, new Stack<OTGroupNode>());
	}

	/// <summary>
	/// Copies the nodes in this OTGroupNode to an array.
	/// </summary>
	/// <param name="array">The one-dimensional array that is the destination of the nodes copied from this OTListNode.</param>
	/// <param name="arrayIndex">The zero-based index in the array at which copying begins.</param>
	public void CopyTo(IOTGroupedNode[] array, int arrayIndex, OTContext? currentContext = null)
	{
		if (array == null)
		{
			throw new ArgumentNullException("array");
		}
		CopyToIncludingInherited(array, ref arrayIndex, currentContext, new Stack<OTGroupNode>());
	}

	/// <summary>
	/// Gets an enumerator which iterates through the nodes in this OTGroupNode.
	/// </summary>
	public override IEnumerator<IOTGroupedNode> GetEnumerator()
	{
		foreach (IOTGroupedNode item in GetEnumerableIncludingInherited(null, new Stack<OTGroupNode>()))
		{
			yield return item;
		}
	}

	/// <summary>
	/// Returns whether this OTGroupNode contains the specified OTNode including inherited nodes.
	/// </summary>
	private bool ContainsIncludingInherited(IOTNode node, OTContext? context, Stack<OTGroupNode> visited)
	{
		if (visited.Contains(this))
		{
			throw NewSelfInheritanceException();
		}
		visited.Push(this);
		bool ret = false;
		if (_localChildrenCollection.Contains(node))
		{
			ret = true;
		}
		else
		{
			foreach (var (g, groupContext) in GetInheritedGroups(context))
			{
				if (g.ContainsIncludingInherited(node, groupContext, visited))
				{
					ret = true;
					break;
				}
			}
		}
		visited.Pop();
		return ret;
	}

	/// <summary>
	/// Returns whether this OTGroupNode contains a OTNode with the specified name including inherited nodes.
	/// </summary>
	private bool ContainsIncludingInherited(string name, OTContext? context, Stack<OTGroupNode> visited)
	{
		if (visited.Contains(this))
		{
			throw NewSelfInheritanceException();
		}
		visited.Push(this);
		bool ret = false;
		if (_localChildrenCollection.Contains(name))
		{
			ret = true;
		}
		else
		{
			foreach (var (g, groupContext) in GetInheritedGroups(context))
			{
				if (g.ContainsIncludingInherited(name, groupContext, visited))
				{
					ret = true;
					break;
				}
			}
		}
		visited.Pop();
		return ret;
	}

	/// <summary>
	/// Returns the string-formatted index of the specified OTNode including inherited nodes or null if it is not found.
	/// </summary>
	private string? NameOfIncludingInherited(IOTNode node, OTContext? context, Stack<OTGroupNode> visited)
	{
		if (visited.Contains(this))
		{
			throw NewSelfInheritanceException();
		}
		visited.Push(this);
		if (node == GetInheritanceList())
		{
			return "^";
		}
		string ret = _localChildrenCollection.NameOf(node);
		if (ret == null)
		{
			foreach (var (g, groupContext) in GetInheritedGroups(context))
			{
				ret = g.NameOfIncludingInherited(node, groupContext, visited);
				if (ret != null)
				{
					break;
				}
			}
		}
		visited.Pop();
		return ret;
	}

	/// <summary>
	/// Returns the index of the specified OTNode including inherited nodes or -1 if it is not found.
	/// </summary>
	private int IndexOfIncludingInherited(IOTNode node, OTContext? context, Stack<OTGroupNode> visited)
	{
		if (visited.Contains(this))
		{
			throw NewSelfInheritanceException();
		}
		visited.Push(this);
		int ret = _localChildrenCollection.IndexOf(node);
		if (ret == -1)
		{
			foreach (var (g, groupContext) in GetInheritedGroups(context))
			{
				ret = g.IndexOfIncludingInherited(node, groupContext, visited);
				if (ret != -1)
				{
					break;
				}
			}
		}
		visited.Pop();
		return ret;
	}

	/// <summary>
	/// Attempts to get a OTNode including inherited nodes with the specified name.
	/// </summary>
	/// <param name="node">The found OTNode, or null if no OTNode was found.</param>
	/// <returns>Whether a OTNode with the specified name was found.</returns>
	internal bool TryGetNodeIncludingInherited(string name, OTContext? context, [MaybeNullWhen(false)] out IOTGroupedNode node, out OTContext? newContext, Stack<OTGroupNode> visited)
	{
		if (visited.Contains(this))
		{
			throw NewSelfInheritanceException();
		}
		visited.Push(this);
		if (_localChildrenCollection.TryGetNode(name, out node))
		{
			newContext = context;
		}
		else
		{
			newContext = null;
			foreach (var (g, groupContext) in GetInheritedGroups(context))
			{
				if (g.TryGetNodeIncludingInherited(name, groupContext, out node, out newContext, visited))
				{
					break;
				}
			}
		}
		visited.Pop();
		return node != null;
	}

	/// <summary>
	/// Copies the nodes in this OTGroupNode to an array.
	/// </summary>
	/// <param name="array">The one-dimensional array that is the destination of the nodes copied from this OTGroupNode.</param>
	/// <param name="arrayIndex">The zero-based index in the array at which copying begins.</param>
	private void CopyToIncludingInherited(IOTNode[] array, ref int arrayIndex, OTContext? context, Stack<OTGroupNode> visited)
	{
		if (visited.Contains(this))
		{
			throw NewSelfInheritanceException();
		}
		visited.Push(this);
		foreach (var (g, groupContext) in GetInheritedGroups(context))
		{
			g.CopyToIncludingInherited(array, ref arrayIndex, groupContext, visited);
		}
		_localChildrenCollection.CopyTo(array, arrayIndex);
		arrayIndex += _localChildrenCollection.Count;
		visited.Pop();
	}

	/// <summary>
	/// Copies the nodes in this OTGroupNode including inherited nodes to an array.
	/// </summary>
	/// <param name="array">The one-dimensional array that is the destination of the nodes copied from this OTGroupNode.</param>
	/// <param name="arrayIndex">The zero-based index in the array at which copying begins.</param>
	private void CopyToIncludingInherited(IOTGroupedNode[] array, ref int arrayIndex, OTContext? context, Stack<OTGroupNode> visited)
	{
		if (visited.Contains(this))
		{
			throw NewSelfInheritanceException();
		}
		visited.Push(this);
		foreach (var (g, groupContext) in GetInheritedGroups(context))
		{
			g.CopyToIncludingInherited(array, ref arrayIndex, groupContext, visited);
		}
		_localChildrenCollection.CopyTo(array, arrayIndex);
		arrayIndex += _localChildrenCollection.Count;
		visited.Pop();
	}

	/// <summary>
	/// Returns an enumerable which iterates through the nodes including inherited nodes in this OTGroupNode.
	/// </summary>
	private IEnumerable<IOTGroupedNode> GetEnumerableIncludingInherited(OTContext? context, Stack<OTGroupNode> visited)
	{
		if (visited.Contains(this))
		{
			throw NewSelfInheritanceException();
		}
		visited.Push(this);
		foreach (var (g, groupContext) in GetInheritedGroups(context))
		{
			foreach (IOTGroupedNode gn in g.GetEnumerableIncludingInherited(groupContext, visited))
			{
				if (!_localChildrenCollection.Contains(gn.Name))
				{
					yield return gn;
				}
			}
		}
		foreach (IOTGroupedNode item in _localChildrenCollection)
		{
			yield return item;
		}
		visited.Pop();
	}

	/// <summary>
	/// Returns an enumerable which iterates through the nodes including inherited nodes in this OTGroupNode, along with their inheritance contexts.
	/// </summary>
	private IEnumerable<ChildWithContext<IOTGroupedNode>> GetEnumerableIncludingInheritedWithContext(OTContext? currentContext, Stack<OTGroupNode> visited)
	{
		if (visited.Contains(this))
		{
			throw NewSelfInheritanceException();
		}
		visited.Push(this);
		foreach (var (g, groupContext) in GetInheritedGroups(currentContext))
		{
			foreach (ChildWithContext<IOTGroupedNode> childWithContext2 in g.GetEnumerableIncludingInheritedWithContext(groupContext, visited))
			{
				if (!_localChildrenCollection.Contains(childWithContext2.Child.Name))
				{
					yield return childWithContext2;
				}
			}
		}
		foreach (IOTGroupedNode gn in _localChildrenCollection)
		{
			yield return new ChildWithContext<IOTGroupedNode>(gn, currentContext);
		}
		visited.Pop();
	}

	/// <summary>
	/// Returns the number of nodes in this OTGroupNode including inherited nodes.
	/// </summary>
	private int GetCountIncludingInherited(OTContext? context, Stack<OTGroupNode> visited)
	{
		if (visited.Contains(this))
		{
			throw NewSelfInheritanceException();
		}
		visited.Push(this);
		int ret = _localChildrenCollection.Count;
		foreach (var (g, groupContext) in GetInheritedGroups(context))
		{
			ret += g.GetCountIncludingInherited(groupContext, visited);
		}
		visited.Pop();
		return ret;
	}

	/// <summary>
	/// Gets the OTNode at the specified index including inherited nodes.
	/// </summary>
	private bool TryGetNodeAtIncludingInherited(int index, OTContext? context, [MaybeNullWhen(false)] out IOTGroupedNode node, out OTContext? newContext, Stack<OTGroupNode> visited)
	{
		if (index < 0)
		{
			node = null;
			newContext = null;
			return false;
		}
		if (visited.Contains(this))
		{
			throw NewSelfInheritanceException();
		}
		visited.Push(this);
		node = null;
		newContext = null;
		foreach (var (g, groupContext) in GetInheritedGroups(context))
		{
			if (g.TryGetNodeAtIncludingInherited(index, groupContext, out node, out newContext, visited))
			{
				break;
			}
			index -= g.Count;
		}
		if (node == null && index < _localChildrenCollection.Count)
		{
			node = _localChildrenCollection[index];
			newContext = context;
		}
		visited.Pop();
		return node != null;
	}

	/// <summary>
	/// Appends the specified text to the initial insignificant body text.
	/// </summary>
	protected abstract void AppendBodyInsignificant(string text);

	/// <summary>
	/// Returns the collection of nodes contained locally by this OTGroupNode.
	/// </summary>
	protected sealed override OTChildCollection GetLocalChildrenCollection()
	{
		return _localChildrenCollection;
	}

	/// <summary>
	/// Enumerates all children including inherited nodes.
	/// </summary>
	/// <param name="currentContext">The current inheritance context, which will be merged with any newly discovered inheritance for each child.</param>
	protected override IEnumerable<IOTNode> GetChildrenImpl(OTContext? currentContext)
	{
		return GetEnumerableIncludingInherited(currentContext, new Stack<OTGroupNode>());
	}

	/// <summary>
	/// Enumerates all children including inherited nodes, along with their inheritance contexts.
	/// </summary>
	/// <param name="currentContext">The current inheritance context, which will be merged with any newly discovered inheritance for each child.</param>
	/// <returns>An enumeration of children with their inheritance contexts.</returns>
	protected sealed override IEnumerable<ChildWithContext<IOTNode>> GetChildrenWithContextImpl(OTContext? currentContext)
	{
		foreach (ChildWithContext<IOTGroupedNode> childWithContext in GetEnumerableIncludingInheritedWithContext(currentContext, new Stack<OTGroupNode>()))
		{
			yield return new ChildWithContext<IOTNode>(childWithContext.Child, childWithContext.Context);
		}
	}

	/// <summary>
	/// Returns the OTInheritanceListNode associated with this OTGroupNode, or null if it does not have one.
	/// </summary>
	protected abstract OTInheritanceListNode? GetInheritanceList();

	/// <summary>
	/// Returns an enumerable class which iterates through the Groups inherited by this OTGroupNode, if any.
	/// </summary>
	private IEnumerable<ChildWithContext<OTGroupNode>> GetInheritedGroups(OTContext? currentContext)
	{
		OTInheritanceListNode il = GetInheritanceList();
		if (il == null)
		{
			yield break;
		}
		foreach (OTInheritanceReferenceNode ir in il)
		{
			if (!ir.TryFindFinalTarget(out IOTNode node, currentContext, out OTContext newContext))
			{
				throw new OTNavigateException($"Unable to find final target \"{ir.Target}\" of inheritance reference at path {PathAndPosWithFile}.");
			}
			if (node is OTGroupNode g)
			{
				yield return new ChildWithContext<OTGroupNode>(g, newContext);
				continue;
			}
			throw new OTNavigateException($"The Group at path {PathAndPosWithFile} specifies that it inherits from a Group at path {node.PathAndPosWithFile} but the node at that path is not a Group.");
		}
	}

	/// <summary>
	/// Returns a new exception explaining that this OTGroupNode inherits from itself.
	/// </summary>
	private Exception NewSelfInheritanceException()
	{
		return new InvalidOperationException("The Group at path " + PathAndPosWithFile + " inherits from itself.");
	}

	/// <summary>
	/// Changes the internal record of the name of the specified OTNode.
	/// </summary>
	internal void RenameChild(string oldName, string newName)
	{
		if (_childrenByName.ContainsKey(newName))
		{
			throw new InvalidOperationException("The specified OTGroupNode already contains a OTNode with the specified name.");
		}
		IOTGroupedNode node = _childrenByName[oldName];
		_childrenByName.Remove(oldName);
		_childrenByName.Add(newName, node);
	}

	/// <summary>
	/// Parses this OTGroupNode.
	/// </summary>
	/// <param name="init">The initial token defining this OTGroupNode.</param>
	/// <param name="tok">OTTokenizer stream from which tokens are read.</param>
	/// <param name="stop">Token at which to stop reading.</param>
	/// <param name="out1">The stop token.</param>
	private protected void Parse(OTToken init, OTTokenizer tok, StopRule stop, out OTToken out1)
	{
		Parse(init, tok, stop, _localChildrenCollection.Count, out out1);
	}

	/// <summary>
	/// Parses this OTGroupNode.
	/// </summary>
	/// <param name="init">The initial token defining this OTGroupNode.</param>
	/// <param name="tok">OTTokenizer stream from which tokens are read.</param>
	/// <param name="stop">Rule defining when to stop reading.</param>
	/// <param name="insertIndex">Index at which new nodes will be inserted.</param>
	/// <param name="out1">The stop token.</param>
	private void Parse(OTToken init, OTTokenizer tok, StopRule stop, int insertIndex, out OTToken out1)
	{
		OTToken t = init;
		while (true)
		{
			if (stop(t))
			{
				out1 = t;
				return;
			}
			if (t.IsIdentifier())
			{
				OTToken _name = t;
				t = tok.Read();
				OTToken _insignificant1;
				if (t.IsInsignificant())
				{
					_insignificant1 = t;
					t = tok.Read();
				}
				else
				{
					_insignificant1 = OTToken.Empty;
				}
				OTToken _equals;
				OTToken _insignificant2;
				OTToken _init;
				if (t.Text == "=")
				{
					_equals = t;
					t = tok.Read();
					if (t.IsInsignificant())
					{
						_insignificant2 = t;
						t = tok.Read();
						_init = t;
					}
					else
					{
						_insignificant2 = OTToken.Empty;
						_init = t;
					}
				}
				else
				{
					_equals = OTToken.Empty;
					_insignificant2 = OTToken.Empty;
					_init = t;
				}
				OTToken? t2;
				OTToken? t3;
				if (_init.Text == "[")
				{
					OTInheritanceListNode inheritanceList = new OTInheritanceListNode(_init.Position, _init, tok, (OTToken token) => token.Text == "[", out _init);
					Insert(insertIndex, new OTGroupedListNode(this, _name.Position, _name, _insignificant1, _equals, _insignificant2, OTToken.Empty, inheritanceList, _init, tok, out t2, out t3));
				}
				else if (_init.Text == "{")
				{
					OTInheritanceListNode inheritanceList2 = new OTInheritanceListNode(_init.Position, _init, tok, (OTToken token) => token.Text == "{", out _init);
					Insert(insertIndex, new OTGroupedGroupNode(this, _name.Position, _name, _insignificant1, _equals, _insignificant2, OTToken.Empty, inheritanceList2, _init, tok, out t2, out t3));
				}
				else if (_init.Text == ":")
				{
					OTToken iListInit = tok.Read();
					OTInheritanceListNode inheritanceList3 = new OTInheritanceListNode(iListInit.Position, iListInit, tok, (OTToken token) => token.Text == "{" || token.Text == "[", out var temp);
					if (temp.Text == "[")
					{
						Insert(insertIndex, new OTGroupedListNode(this, _name.Position, _name, _insignificant1, _equals, _insignificant2, _init, inheritanceList3, temp, tok, out t2, out t3));
					}
					else
					{
						if (!(temp.Text == "{"))
						{
							throw new OTParseException(temp, FileRoot?.FilePath);
						}
						Insert(insertIndex, new OTGroupedGroupNode(this, _name.Position, _name, _insignificant1, _equals, _insignificant2, _init, inheritanceList3, temp, tok, out t2, out t3));
					}
				}
				else if (_equals.Text == "=" && _init.Text == "&")
				{
					Insert(insertIndex, new OTGroupedReferenceNode(this, _name.Position, _name, _insignificant1, _equals, _insignificant2, _init, tok, stop, out t2, out t3));
				}
				else if (_equals.Text == "=")
				{
					Insert(insertIndex, new OTGroupedFieldNode(this, _name.Position, _name, _insignificant1, _equals, _insignificant2, _init, tok, stop, out t2, out t3));
				}
				else
				{
					if (!(_equals.Text == "") || (!_insignificant1.IsEndOfFile && !_insignificant1.IsUnsuppressedNewLine() && !(_init.Text == ";") && !(_init.Text == ",")))
					{
						throw new OTParseException(_init, FileRoot?.FilePath);
					}
					bool hasInsignificantTerminator = _insignificant1.IsEndOfFile || _insignificant1.IsUnsuppressedNewLine();
					Insert(insertIndex, new OTGroupedVoidNode(this, _name.Position, _name, _insignificant1, hasInsignificantTerminator ? OTToken.Empty : _init));
					if (hasInsignificantTerminator)
					{
						t2 = _insignificant1;
						t3 = _init;
					}
					else
					{
						t2 = null;
						t3 = null;
					}
				}
				if (t2.HasValue && t3.HasValue)
				{
					_insignificants.Insert(insertIndex, t2.Value.Text);
					t = t3.Value;
				}
				else if (t2.HasValue)
				{
					_insignificants.Insert(insertIndex, t2.Value.Text);
					t = tok.Read();
				}
				else
				{
					if (t3.HasValue)
					{
						break;
					}
					t = tok.Read();
					if (t.IsInsignificant())
					{
						_insignificants.Insert(insertIndex, t.Text);
						t = tok.Read();
					}
					else
					{
						_insignificants.Insert(insertIndex, "");
					}
				}
				insertIndex++;
				continue;
			}
			throw new OTParseException(t, FileRoot?.FilePath);
		}
		throw new Exception("Internal error: Tokens outputted from new OTNode inconsistent.");
	}

	/// <summary>
	/// Adds a OTNode to the child list and the child dictionary.
	/// </summary>
	private void Insert(int index, IOTGroupedNodeEx node)
	{
		string name = node.Name;
		if (_childrenByName.ContainsKey(name))
		{
			throw new OTParseException($"Group at path {PathAndPosWithFile} already contains a node named '{node.Name}'.", OTToken.Empty, FileRoot?.FilePath);
		}
		if (index == _children.Count && index > 0)
		{
			IOTGroupedNodeEx n = (IOTGroupedNodeEx)_children[index - 1];
			if (!n.HasTerminator && (n is OTGroupedVoidNode || n is OTGroupedFieldNode || n is OTGroupedReferenceNode) && !_insignificants[index - 1].IsUnsuppressedNewLine())
			{
				n.HasTerminator = true;
			}
		}
		_children.Insert(index, node);
		_childrenByName.Add(name, node);
		if (index < _children.Count - 1 && !node.HasTerminator && (node is OTGroupedVoidNode || node is OTGroupedFieldNode || node is OTGroupedReferenceNode))
		{
			node.HasTerminator = true;
		}
	}
}
