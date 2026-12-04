using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.IO;
using System.Text;

namespace Halfling.ObjectText;

/// <summary>
/// A OTNode which stores an ordered list of child nodes.
/// </summary>
public abstract class OTListNode : OTParentNode, IEnumerable<IOTListedNode>, IEnumerable
{
	/// <summary>
	/// A collection of nodes stored locally in a OTListNode.
	/// </summary>
	public class ChildCollection : OTChildCollection, IList<IOTListedNode>, ICollection<IOTListedNode>, IEnumerable<IOTListedNode>, IEnumerable
	{
		private readonly OTListNode _owner;

		private bool _suppressCountChanged;

		/// <summary>
		/// Gets the number of nodes in this OBChildCollection.
		/// </summary>
		public sealed override int Count => _owner._children.Count;

		/// <summary>
		/// Gets whether this OBChildCollection is read-only. (always false)
		/// </summary>
		bool ICollection<IOTListedNode>.IsReadOnly => false;

		/// <summary>
		/// Gets the OTNode at the specified string-formatted index.
		/// </summary>
		public new IOTListedNode this[string name]
		{
			get
			{
				if (TryGetNode(name, out IOTListedNode ret))
				{
					return ret;
				}
				throw new KeyNotFoundException("The specified OTListNode does not contain a OTNode by the specified name.");
			}
		}

		/// <summary>
		/// Gets or sets the OTNode at the specified index.
		/// </summary>
		IOTListedNode IList<IOTListedNode>.this[int index]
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
		/// Gets the OTNode at the specified index.
		/// </summary>
		public new IOTListedNode this[int index] => _owner._children[index];

		/// <summary>
		/// Gets the owner of this OBChildCollection.
		/// </summary>
		public new OTListNode Owner => _owner;

		/// <summary>
		/// Creates a new OBChildCollection.
		/// </summary>
		internal ChildCollection(OTListNode owner)
			: base(owner)
		{
			_owner = owner;
		}

		/// <summary>
		/// Adds a copy of the specified OTNode to the end of this OBChildCollection.
		/// </summary>
		void ICollection<IOTListedNode>.Add(IOTListedNode node)
		{
			if (node == null)
			{
				throw new ArgumentNullException("node");
			}
			Add(node.GetDefiningText());
		}

		/// <summary>
		/// Adds a new OTNode or new nodes defined by the specified text to the end of this OBChildCollection.
		/// </summary>
		/// <returns>The added OTNode or nodes.</returns>
		public new IOTListedNode[] Add(string text)
		{
			return Insert(Count, text);
		}

		/// <summary>
		/// Inserts a copy of the specified OTNode at the specified index.
		/// </summary>
		void IList<IOTListedNode>.Insert(int index, IOTListedNode node)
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
		public new IOTListedNode[] Insert(int index, string text)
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
			IOTListedNode[] ret = new IOTListedNode[Count - oldCount];
			_owner._children.CopyTo(index, ret, 0, Count - oldCount);
			return ret;
		}

		/// <summary>
		/// Removes the specified OTNode from this OBChildCollection.
		/// </summary>
		/// <returns>Whether the specified OTNode was successfully removed.</returns>
		bool ICollection<IOTListedNode>.Remove(IOTListedNode node)
		{
			return Remove(node);
		}

		/// <summary>
		/// Removes the specified OTNode from this OBChildCollection.
		/// </summary>
		/// <returns>Whether the specified OTNode was successfully removed.</returns>
		public sealed override bool Remove(IOTNode node)
		{
			if (node is IOTListedNode listedNode)
			{
				int i = _owner._children.IndexOf(listedNode);
				if (i >= 0)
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
			IOTListedNodeEx listedNode = (IOTListedNodeEx)this[index];
			listedNode.SetParent(null);
			_owner._children.RemoveAt(index);
			_owner._insignificants.RemoveAt(index);
			InvokeCountChanged();
		}

		/// <summary>
		/// Replaces the specified old OTNode with a new OTNode or nodes defined by the specified text.
		/// </summary>
		/// <returns>The new OTNode or nodes.</returns>
		public new IOTListedNode[] Replace(IOTNode oldNode, string newText)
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
				throw new InvalidOperationException("The specified OTListNode does not contain the specified OTNode.");
			}
			return ReplaceRange(IndexOf(oldNode), 1, newText);
		}

		/// <summary>
		/// Replaces the nodes in the specified range with a new OTNode or nodes defined by the specified text.
		/// </summary>
		/// <returns>The new OTNode or nodes.</returns>
		public new IOTListedNode[] ReplaceRange(int index, int count, string newText)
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
			IOTListedNode[] ret = Insert(index, newText);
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
		public void Sort(Comparison<IOTListedNode> comparison)
		{
			_owner._children.Sort(comparison);
			InvokeOrderChanged();
		}

		/// <summary>
		/// Sorts the nodes in this OBChildCollection using the specified comparer.
		/// </summary>
		public void Sort(IComparer<IOTListedNode> comparer)
		{
			_owner._children.Sort(comparer);
			InvokeOrderChanged();
		}

		/// <summary>
		/// Returns whether this OBChildCollection contains the specified OTNode.
		/// </summary>
		bool ICollection<IOTListedNode>.Contains(IOTListedNode node)
		{
			return _owner._children.Contains(node);
		}

		/// <summary>
		/// Returns whether this OBChildCollection contains the specified OTNode.
		/// </summary>
		public sealed override bool Contains(IOTNode node)
		{
			if (node is IOTListedNode listedNode)
			{
				return _owner._children.Contains(listedNode);
			}
			return false;
		}

		/// <summary>
		/// Returns whether this OBChildCollection contains a OTNode with the specified string-formatted index.
		/// </summary>
		public sealed override bool Contains(string name)
		{
			if (int.TryParse(name, out var index) && index >= 0)
			{
				return index < Count;
			}
			return false;
		}

		/// <summary>
		/// Returns the string-formatted index of the specified OTNode or null if it is not found.
		/// </summary>
		public sealed override string? NameOf(IOTNode node)
		{
			int index = IndexOf(node);
			if (index == -1)
			{
				return null;
			}
			return index.ToString(CultureInfo.InvariantCulture);
		}

		/// <summary>
		/// Returns the index of the specified OTNode or -1 if it is not found.
		/// </summary>
		int IList<IOTListedNode>.IndexOf(IOTListedNode node)
		{
			return _owner._children.IndexOf(node);
		}

		/// <summary>
		/// Returns the index of the specified OTNode or -1 if it is not found.
		/// </summary>
		public sealed override int IndexOf(IOTNode node)
		{
			if (node is IOTListedNode listedNode)
			{
				return _owner._children.IndexOf(listedNode);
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
			bool ret = TryGetNode(name, out IOTListedNode outNode);
			node = outNode;
			return ret;
		}

		/// <summary>
		/// Attempts to get a OTNode with the specified name.
		/// </summary>
		/// <param name="node">The found OTNode, or null if no OTNode was found.</param>
		/// <returns>Whether a OTNode with the specified name was found.</returns>
		public bool TryGetNode(string name, [MaybeNullWhen(false)] out IOTListedNode node)
		{
			if (int.TryParse(name, out var index) && index >= 0 && index < Count)
			{
				node = this[index];
				return true;
			}
			node = null;
			return false;
		}

		/// <summary>
		/// Attempts to get a node at the specified index.
		/// </summary>
		/// <param name="node">The found node, or null if no OTNode was found.</param>
		/// <returns>Whether a node with the specified name was found.</returns>
		public sealed override bool TryGetNode(int index, [MaybeNullWhen(false)] out IOTNode node)
		{
			bool ret = TryGetNode(index, out IOTListedNode outNode);
			node = outNode;
			return ret;
		}

		/// <summary>
		/// Attempts to get a node at the specified index.
		/// </summary>
		/// <param name="node">The found node, or null if no OTNode was found.</param>
		/// <returns>Whether a node with the specified name was found.</returns>
		public bool TryGetNode(int index, [MaybeNullWhen(false)] out IOTListedNode node)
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
		/// Copies the nodes in this OBChildCollection to an array.
		/// </summary>
		/// <param name="array">The one-dimensional array that is the destination of the nodes copied from this OTListNode.</param>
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
		/// <param name="array">The one-dimensional array that is the destination of the nodes copied from this OTListNode.</param>
		/// <param name="arrayIndex">The zero-based index in the array at which copying begins.</param>
		public void CopyTo(IOTListedNode[] array, int arrayIndex)
		{
			_owner._children.CopyTo(array, arrayIndex);
		}

		/// <summary>
		/// Gets an enumerator which iterates through the nodes in this OBChildCollection.
		/// </summary>
		public new IEnumerator<IOTListedNode> GetEnumerator()
		{
			return _owner._children.GetEnumerator();
		}

		/// <summary>
		/// Throws an exception if the specified OTNode is not compatible with this OBChildCollection.
		/// </summary>
		protected sealed override void ThrowOnNodeIncompatibility(IOTNode node)
		{
			if (!(node is IOTListedNode))
			{
				throw new InvalidOperationException("The specified OTNode is not a listed OTNode.");
			}
		}

		/// <summary>
		/// Adds a new OTNode or new nodes defined by the specified text to the end of this OBChildCollection.
		/// </summary>
		/// <param name="text">An array containing the added OTNode or nodes.</param>
		protected sealed override IOTNode[] AddNodeText(string text)
		{
			return Array.ConvertAll(Add(text), (Converter<IOTListedNode, IOTNode>)((IOTListedNode ln) => ln));
		}

		/// <summary>
		/// Inserts a new OTNode or new nodes defined by the specified text at the specified index.
		/// </summary>
		/// <returns>An array containing the inserted OTNode or nodes.</returns>
		protected sealed override IOTNode[] InsertNodeText(int index, string text)
		{
			return Array.ConvertAll(Insert(index, text), (Converter<IOTListedNode, IOTNode>)((IOTListedNode ln) => ln));
		}

		/// <summary>
		/// Replaces the specified old OTNode with a new OTNode or nodes defined by the specified text.
		/// </summary>
		protected sealed override IOTNode[] ReplaceWithNodeText(IOTNode oldNode, string newText)
		{
			return Array.ConvertAll(Replace(oldNode, newText), (Converter<IOTListedNode, IOTNode>)((IOTListedNode ln) => ln));
		}

		/// <summary>
		/// Replaces the nodes in the specified range with a new OTNode or nodes defined by the specified text.
		/// </summary>
		protected sealed override IOTNode[] ReplaceRangeWithNodeText(int index, int count, string newText)
		{
			return Array.ConvertAll(ReplaceRange(index, count, newText), (Converter<IOTListedNode, IOTNode>)((IOTListedNode ln) => ln));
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

	private readonly ChildCollection _localChildren;

	private readonly List<IOTListedNode> _children = new List<IOTListedNode>();

	private List<string> _insignificants = new List<string>();

	/// <summary>
	/// Gets the OTNode including inherited nodes at the specified string-formatted index.
	/// </summary>
	public new IOTListedNode this[string name, OTContext? currentContext = null]
	{
		get
		{
			if (TryGetNode(name, out IOTListedNode ret, currentContext))
			{
				return ret;
			}
			throw new KeyNotFoundException("The specified OTListNode does not contain a OTNode by the specified name.");
		}
	}

	/// <summary>
	/// Gets the OTNode including inherited nodes at the specified index.
	/// </summary>
	public new IOTListedNode this[int index, OTContext? currentContext = null]
	{
		get
		{
			if (TryGetNode(index, out IOTListedNode ret, currentContext))
			{
				return ret;
			}
			throw new ArgumentOutOfRangeException("index");
		}
	}

	/// <summary>
	/// Gets the collection of nodes contained locally in this OTListNode.
	/// </summary>
	public new ChildCollection LocalChildren => _localChildren;

	/// <summary>
	/// Gets all of the string-formatted indices of nodes including inherited nodes in this OTParentNode.
	/// </summary>
	public override IEnumerable<string> Names
	{
		get
		{
			for (int i = 0; i < Count; i++)
			{
				yield return i.ToString(CultureInfo.InvariantCulture);
			}
		}
	}

	/// <summary>
	/// Initializes a new OTListNode.
	/// </summary>
	internal OTListNode(OTParentNode parent, LineCharPosition filePos)
		: base(parent, filePos)
	{
		_localChildren = new ChildCollection(this);
	}

	/// <summary>
	/// Replaces the specified old OTNode with a new OTListNode that contains the specified nodes and inherits from the specified Lists.
	/// </summary>
	public static OTListNodeEx Replace(IOTNode oldNode, int childCount, OTListNode[]? inheritedLists)
	{
		string[] targets = null;
		if (inheritedLists != null)
		{
			targets = new string[inheritedLists.Length];
			for (int i = 0; i < targets.Length; i++)
			{
				targets[i] = inheritedLists[i].PathWithFile;
			}
		}
		return Replace(oldNode, childCount, targets);
	}

	/// <summary>
	/// Replaces the specified OTNode with a new OTListNode that contains the specified number of children and inherits from the specified Lists.
	/// </summary>
	public static OTListNodeEx Replace(IOTNode oldNode, int childCount, string[]? inheritedLists)
	{
		if (oldNode == null)
		{
			throw new ArgumentNullException("oldNode");
		}
		OTListNodeEx ret;
		if (!(oldNode is OTListNodeEx oldListNode))
		{
			if (oldNode is IOTGroupedNode)
			{
				ret = (OTListNodeEx)oldNode.Parent.LocalChildren.Replace(oldNode, oldNode.Name + "[]")[0];
			}
			else
			{
				if (!(oldNode is IOTListedNode))
				{
					throw new Exception("Internal error: Unable to determine type of oldNode.");
				}
				ret = (OTListNodeEx)oldNode.Parent.LocalChildren.Replace(oldNode, "[]")[0];
			}
			for (int i = 0; i < childCount; i++)
			{
				ret.LocalChildren.Add("?");
			}
			if (inheritedLists != null)
			{
				foreach (string target in inheritedLists)
				{
					ret.InheritanceList.LocalChildren.Add(target);
				}
			}
		}
		else
		{
			ret = oldListNode;
			if (childCount < ret.LocalChildren.Count)
			{
				do
				{
					ret.LocalChildren.RemoveAt(ret.LocalChildren.Count - 1);
				}
				while (childCount < ret.LocalChildren.Count);
			}
			else
			{
				while (childCount > ret.LocalChildren.Count)
				{
					ret.LocalChildren.Add("?");
				}
			}
			if (inheritedLists != null)
			{
				foreach (OTInheritanceReferenceNode ir in ret.InheritanceList.LocalChildren)
				{
					if (Array.IndexOf(inheritedLists, ir.Target) == -1)
					{
						ret.InheritanceList.LocalChildren.Remove(ir);
					}
				}
				foreach (string target2 in inheritedLists)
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
	/// Gets the text that defines this OTListNode.
	/// </summary>
	public override string GetDefiningText()
	{
		return GetBodyText();
	}

	/// <summary>
	/// Gets text that defines this OTListNode excluding superfluous whitespace and comments.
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
	/// Gets the text that defines this OTListNode's body.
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
	/// Writes the text that defines this OTListNode to the specified TextWriter.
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
	/// Formats this OTListNode using the specified formatter.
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
		foreach (IOTListedNode child in _localChildren)
		{
			child.Format(formatter);
		}
	}

	/// <summary>
	/// Gets the number of nodes in this OTParentNode including inherited nodes.
	/// </summary>
	public override int GetCount(OTContext? currentContext = null)
	{
		return GetCountIncludingInherited(currentContext, new Stack<OTListNode>());
	}

	/// <summary>
	/// Returns whether this OTListNode contains the specified OTNode including inherited nodes.
	/// </summary>
	public sealed override bool Contains(IOTNode node, OTContext? currentContext = null)
	{
		return ContainsIncludingInherited(node, currentContext, new Stack<OTListNode>());
	}

	/// <summary>
	/// Returns whether this OTListNode contains a OTNode with the specified name including inherited nodes.
	/// </summary>
	public sealed override bool Contains(string name, OTContext? currentContext = null)
	{
		return ContainsIncludingInherited(name, currentContext, new Stack<OTListNode>());
	}

	/// <summary>
	/// Returns the name or string-formatted index of the specified OTNode including inherited nodes or null if it is not found.
	/// </summary>
	public sealed override string? NameOf(IOTNode node, OTContext? currentContext = null)
	{
		if (node == GetInheritanceList())
		{
			return "^";
		}
		int index = IndexOf(node, currentContext);
		if (index == -1)
		{
			return null;
		}
		return index.ToString(CultureInfo.InvariantCulture);
	}

	/// <summary>
	/// Returns the index of the specified OTNode including inherited nodes or -1 if it is not found.
	/// </summary>
	public sealed override int IndexOf(IOTNode node, OTContext? currentContext = null)
	{
		return IndexOfIncludingInherited(node, currentContext, new Stack<OTListNode>());
	}

	/// <summary>
	/// Attempts to get a OTNode with the specified name including inherited nodes.
	/// </summary>
	/// <param name="node">The found OTNode, or null if no OTNode was found.</param>
	/// <returns>Whether a OTNode with the specified name was found.</returns>
	public sealed override bool TryGetNode(string name, [MaybeNullWhen(false)] out IOTNode node, OTContext? currentContext = null)
	{
		bool ret = TryGetNode(name, out IOTListedNode outNode, currentContext);
		node = outNode;
		return ret;
	}

	/// <summary>
	/// Attempts to get a OTNode with the specified name including inherited nodes.
	/// </summary>
	/// <param name="node">The found OTNode, or null if no OTNode was found.</param>
	/// <returns>Whether a OTNode with the specified name was found.</returns>
	public bool TryGetNode(string name, [MaybeNullWhen(false)] out IOTListedNode node, OTContext? currentContext = null)
	{
		if (int.TryParse(name, out var index) && TryGetNodeAtIncludingInherited(index, currentContext, out node, out OTContext _, new Stack<OTListNode>()))
		{
			return true;
		}
		node = null;
		return false;
	}

	/// <summary>
	/// Attempts to get a node at the specified index including inherited nodes.
	/// </summary>
	/// <param name="node">The found node, or null if no OTNode was found.</param>
	/// <returns>Whether a node with the specified name was found.</returns>
	public sealed override bool TryGetNode(int index, [MaybeNullWhen(false)] out IOTNode node, OTContext? currentContext = null)
	{
		bool ret = TryGetNode(index, out IOTListedNode outNode, currentContext);
		node = outNode;
		return ret;
	}

	/// <summary>
	/// Attempts to get a node at the specified index including inherited nodes.
	/// </summary>
	/// <param name="node">The found node, or null if no OTNode was found.</param>
	/// <returns>Whether a node with the specified name was found.</returns>
	public bool TryGetNode(int index, [MaybeNullWhen(false)] out IOTListedNode node, OTContext? currentContext = null)
	{
		OTContext newContext;
		return TryGetNodeAtIncludingInherited(index, currentContext, out node, out newContext, new Stack<OTListNode>());
	}

	/// <summary>
	/// Attempts to get a node with the specified name including inherited nodes, along with its inheritance context.
	/// </summary>
	public sealed override bool TryGetNode(string name, OTContext? currentContext, out ChildWithContext<IOTNode> childInfo)
	{
		bool ret = TryGetNode(name, currentContext, out ChildWithContext<IOTListedNode> childInfo2);
		childInfo = new ChildWithContext<IOTNode>(childInfo2.Child, childInfo2.Context);
		return ret;
	}

	/// <summary>
	/// Attempts to get a node with the specified name including inherited nodes, along with its inheritance context.
	/// </summary>
	public bool TryGetNode(string name, OTContext? currentContext, out ChildWithContext<IOTListedNode> childInfo)
	{
		if (int.TryParse(name, out var index))
		{
			return TryGetNode(index, currentContext, out childInfo);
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
		bool ret = TryGetNode(index, currentContext, out ChildWithContext<IOTListedNode> childInfo2);
		childInfo = new ChildWithContext<IOTNode>(childInfo2.Child, childInfo2.Context);
		return ret;
	}

	/// <summary>
	/// Attempts to get a node at the specified index including inherited nodes, along with its inheritance context.
	/// </summary>
	/// <param name="currentContext">The current inheritance context, which will be merged with any newly discovered inheritance.</param>
	/// <param name="childInfo">The found node and its inheritance context, or default if no node was found.</param>
	/// <returns>Whether a node with the specified name was found.</returns>
	public bool TryGetNode(int index, OTContext? currentContext, out ChildWithContext<IOTListedNode> childInfo)
	{
		if (TryGetNodeAtIncludingInherited(index, currentContext, out IOTListedNode child, out OTContext newContext, new Stack<OTListNode>()))
		{
			childInfo = new ChildWithContext<IOTListedNode>(child, newContext);
			return true;
		}
		childInfo = default;
		return false;
	}

	/// <summary>
	/// Enumerates all children including inherited nodes.
	/// </summary>
	/// <param name="currentContext">The current inheritance context, which will be merged with any newly discovered inheritance for each child.</param>
	public new IEnumerable<IOTListedNode> GetChildren(OTContext? currentContext = null)
	{
		return GetEnumerableIncludingInherited(currentContext, new Stack<OTListNode>());
	}

	/// <summary>
	/// Enumerates all children including inherited nodes, along with their inheritance contexts.
	/// </summary>
	public new IEnumerable<ChildWithContext<IOTListedNode>> GetChildrenWithContext(OTContext? currentContext)
	{
		return GetEnumerableIncludingInheritedWithContext(currentContext, new Stack<OTListNode>());
	}

	/// <summary>
	/// Copies the nodes in this OTListNode including inherited nodes to an array.
	/// </summary>
	/// <param name="array">The one-dimensional array that is the destination of the nodes copied from this OTListNode.</param>
	/// <param name="arrayIndex">The zero-based index in the array at which copying begins.</param>
	public sealed override void CopyTo(IOTNode[] array, int arrayIndex, OTContext? currentContext = null)
	{
		if (array == null)
		{
			throw new ArgumentNullException("array");
		}
		CopyToIncludingInherited(array, ref arrayIndex, currentContext, new Stack<OTListNode>());
	}

	/// <summary>
	/// Copies the nodes in this OTListNode to an array.
	/// </summary>
	/// <param name="array">The one-dimensional array that is the destination of the nodes copied from this OTListNode.</param>
	/// <param name="arrayIndex">The zero-based index in the array at which copying begins.</param>
	public void CopyTo(IOTListedNode[] array, int arrayIndex, OTContext? currentContext = null)
	{
		if (array == null)
		{
			throw new ArgumentNullException("array");
		}
		CopyToIncludingInherited(array, ref arrayIndex, currentContext, new Stack<OTListNode>());
	}

	/// <summary>
	/// Gets an enumerator which iterates through the nodes in this OTListNode including inherited nodes.
	/// </summary>
	public override IEnumerator<IOTListedNode> GetEnumerator()
	{
		foreach (IOTListedNode item in GetEnumerableIncludingInherited(null, new Stack<OTListNode>()))
		{
			yield return item;
		}
	}

	/// <summary>
	/// Returns whether this OTListNode contains the specified OTNode including inherited nodes.
	/// </summary>
	private bool ContainsIncludingInherited(IOTNode node, OTContext? context, Stack<OTListNode> visited)
	{
		if (visited.Contains(this))
		{
			throw NewSelfInheritanceException();
		}
		visited.Push(this);
		bool ret = false;
		if (_localChildren.Contains(node))
		{
			ret = true;
		}
		else
		{
			foreach (var (l, listContext) in GetInheritedLists(context))
			{
				if (l.ContainsIncludingInherited(node, listContext, visited))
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
	/// Returns whether this OTListNode including inherited nodes contains a OTNode with the specified string-formatted index.
	/// </summary>
	private bool ContainsIncludingInherited(string name, OTContext? context, Stack<OTListNode> visited)
	{
		if (visited.Contains(this))
		{
			throw NewSelfInheritanceException();
		}
		visited.Push(this);
		bool ret = false;
		if (_localChildren.Contains(name))
		{
			ret = true;
		}
		else
		{
			foreach (var (l, listContext) in GetInheritedLists(context))
			{
				if (l.ContainsIncludingInherited(name, listContext, visited))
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
	/// Returns the index of the specified OTNode including inherited nodes or -1 if it is not found.
	/// </summary>
	private int IndexOfIncludingInherited(IOTNode node, OTContext? context, Stack<OTListNode> visited)
	{
		int ret = _localChildren.IndexOf(node);
		if (ret >= 0)
		{
			ret += GetInheritedCount(context, visited);
		}
		else
		{
			if (visited.Contains(this))
			{
				throw NewSelfInheritanceException();
			}
			visited.Push(this);
			foreach (var (l, listContext) in GetInheritedLists(context))
			{
				ret = l.IndexOfIncludingInherited(node, listContext, visited);
				if (ret != -1)
				{
					break;
				}
			}
			visited.Pop();
		}
		return ret;
	}

	/// <summary>
	/// Copies the nodes in this OTListNode including inherited nodes to an array.
	/// </summary>
	/// <param name="array">The one-dimensional array that is the destination of the nodes copied from this OTListNode.</param>
	/// <param name="arrayIndex">The zero-based index in the array at which copying begins.</param>
	private void CopyToIncludingInherited(IOTNode[] array, ref int arrayIndex, OTContext? context, Stack<OTListNode> visited)
	{
		if (visited.Contains(this))
		{
			throw NewSelfInheritanceException();
		}
		visited.Push(this);
		foreach (var (l, listContext) in GetInheritedLists(context))
		{
			l.CopyToIncludingInherited(array, ref arrayIndex, listContext, visited);
		}
		_localChildren.CopyTo(array, arrayIndex);
		arrayIndex += _localChildren.Count;
		visited.Pop();
	}

	/// <summary>
	/// Copies the nodes in this OTListNode to an array.
	/// </summary>
	/// <param name="array">The one-dimensional array that is the destination of the nodes copied from this OTListNode.</param>
	/// <param name="arrayIndex">The zero-based index in the array at which copying begins.</param>
	private void CopyToIncludingInherited(IOTListedNode[] array, ref int arrayIndex, OTContext? context, Stack<OTListNode> visited)
	{
		if (visited.Contains(this))
		{
			throw NewSelfInheritanceException();
		}
		visited.Push(this);
		foreach (var (l, listContext) in GetInheritedLists(context))
		{
			l.CopyToIncludingInherited(array, ref arrayIndex, listContext, visited);
		}
		_localChildren.CopyTo(array, arrayIndex);
		arrayIndex += _localChildren.Count;
		visited.Pop();
	}

	/// <summary>
	/// Gets an enumerable which iterates through the nodes including inherited nodes in this OTListNode.
	/// </summary>
	private IEnumerable<IOTListedNode> GetEnumerableIncludingInherited(OTContext? context, Stack<OTListNode> visited)
	{
		if (visited.Contains(this))
		{
			throw NewSelfInheritanceException();
		}
		visited.Push(this);
		foreach (var (l, listContext) in GetInheritedLists(context))
		{
			foreach (IOTListedNode item in l.GetEnumerableIncludingInherited(listContext, visited))
			{
				yield return item;
			}
		}
		foreach (IOTListedNode localChild in _localChildren)
		{
			yield return localChild;
		}
		visited.Pop();
	}

	/// <summary>
	/// Returns an enumerable which iterates through the nodes including inherited nodes in this OTGroupNode, along with their inheritance contexts.
	/// </summary>
	private IEnumerable<ChildWithContext<IOTListedNode>> GetEnumerableIncludingInheritedWithContext(OTContext? currentContext, Stack<OTListNode> visited)
	{
		if (visited.Contains(this))
		{
			throw NewSelfInheritanceException();
		}
		visited.Push(this);
		foreach (var (l, listContext) in GetInheritedLists(currentContext))
		{
			foreach (ChildWithContext<IOTListedNode> item in l.GetEnumerableIncludingInheritedWithContext(listContext, visited))
			{
				yield return item;
			}
		}
		foreach (IOTListedNode ln in _localChildren)
		{
			yield return new ChildWithContext<IOTListedNode>(ln, currentContext);
		}
		visited.Pop();
	}

	/// <summary>
	/// Gets the number of nodes in this OTListNode including inherited nodes.
	/// </summary>
	private int GetCountIncludingInherited(OTContext? context, Stack<OTListNode> visited)
	{
		return GetInheritedCount(context, visited) + _localChildren.Count;
	}

	/// <summary>
	/// Gets the number of nodes inherited by this OTListNode but excluding its local nodes..
	/// </summary>
	private int GetInheritedCount(OTContext? context, Stack<OTListNode> visited)
	{
		if (visited.Contains(this))
		{
			throw NewSelfInheritanceException();
		}
		visited.Push(this);
		int ret = 0;
		foreach (var (l, listContext) in GetInheritedLists(context))
		{
			ret += l.GetCountIncludingInherited(listContext, visited);
		}
		visited.Pop();
		return ret;
	}

	/// <summary>
	/// Gets the OTNode at the specified index including inherited nodes.
	/// </summary>
	private bool TryGetNodeAtIncludingInherited(int index, OTContext? context, [MaybeNullWhen(false)] out IOTListedNode node, out OTContext? newContext, Stack<OTListNode> visited)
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
		foreach (var (l, listContext) in GetInheritedLists(context))
		{
			if (l.TryGetNodeAtIncludingInherited(index, listContext, out node, out newContext, visited))
			{
				break;
			}
			index -= l.Count;
		}
		if (node == null && index < _localChildren.Count)
		{
			node = _localChildren[index];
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
	/// Returns the collection of nodes contained locally in this OTListNode.
	/// </summary>
	protected sealed override OTChildCollection GetLocalChildrenCollection()
	{
		return _localChildren;
	}

	/// <summary>
	/// Enumerates all children including inherited nodes.
	/// </summary>
	/// <param name="currentContext">The current inheritance context, which will be merged with any newly discovered inheritance for each child.</param>
	protected override IEnumerable<IOTNode> GetChildrenImpl(OTContext? currentContext)
	{
		return GetEnumerableIncludingInherited(currentContext, new Stack<OTListNode>());
	}

	/// <summary>
	/// Enumerates all children including inherited nodes, along with their inheritance contexts.
	/// </summary>
	/// <param name="currentContext">The current inheritance context, which will be merged with any newly discovered inheritance for each child.</param>
	/// <returns>An enumeration of children with their inheritance contexts.</returns>
	protected override IEnumerable<ChildWithContext<IOTNode>> GetChildrenWithContextImpl(OTContext? currentContext)
	{
		foreach (ChildWithContext<IOTListedNode> childWithContext in GetEnumerableIncludingInheritedWithContext(currentContext, new Stack<OTListNode>()))
		{
			yield return new ChildWithContext<IOTNode>(childWithContext.Child, childWithContext.Context);
		}
	}

	/// <summary>
	/// Returns the OTInheritanceListNode associated with this OTListNode, or null if it does not have one.
	/// </summary>
	protected abstract OTInheritanceListNode? GetInheritanceList();

	/// <summary>
	/// Returns an enumerable class which iterates through the Lists inherited by this OTListNode, if any.
	/// </summary>
	private IEnumerable<ChildWithContext<OTListNode>> GetInheritedLists(OTContext? currentContext)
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
			if (node is OTListNode l)
			{
				yield return new ChildWithContext<OTListNode>(l, newContext);
				continue;
			}
			throw new OTNavigateException($"The List at path {PathAndPosWithFile} specifies that it inherits from a List at path {node.PathAndPosWithFile} but the node at that path is not a List.");
		}
	}

	/// <summary>
	/// Returns a new exception explaining that this OTListNode inherits from itself.
	/// </summary>
	private Exception NewSelfInheritanceException()
	{
		return new InvalidOperationException("The List at path " + PathAndPosWithFile + " inherits from itself.");
	}

	/// <summary>
	/// Parses this OTListNode.
	/// </summary>
	/// <param name="init">The initial token defining this OTListNode.</param>
	/// <param name="tok">OTTokenizer stream from which tokens are read.</param>
	/// <param name="stop">Rule defining when to stop reading.</param>
	/// <param name="out1">The stop token.</param>
	private protected void Parse(OTToken init, OTTokenizer tok, StopRule stop, out OTToken out1)
	{
		Parse(init, tok, stop, _localChildren.Count, out out1);
	}

	/// <summary>
	/// Parses this OTListNode.
	/// </summary>
	/// <param name="init">The initial token defining this OTListNode.</param>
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
			if (t.Text == "," || t.Text == ";" || t.IsEndOfFile)
			{
				throw new OTParseException(t, FileRoot?.FilePath);
			}
			OTToken? t2;
			OTToken? t3;
			if (t.Text == "?")
			{
				Insert(insertIndex, new OTListedVoidNode(this, t.Position, t, tok, stop, out t2, out t3));
			}
			else if (t.Text == "&")
			{
				Insert(insertIndex, new OTListedReferenceNode(this, t.Position, t, tok, stop, out t2, out t3));
			}
			else if (t.Text == "[")
			{
				OTInheritanceListNode inheritanceList = new OTInheritanceListNode(t.Position, t, tok, (OTToken token) => token.Text == "[", out t);
				Insert(insertIndex, new OTListedListNode(this, t.Position, OTToken.Empty, inheritanceList, t, tok, out t2, out t3));
			}
			else if (t.Text == "{")
			{
				OTInheritanceListNode inheritanceList2 = new OTInheritanceListNode(t.Position, t, tok, (OTToken token) => token.Text == "{", out t);
				Insert(insertIndex, new OTListedGroupNode(this, t.Position, OTToken.Empty, inheritanceList2, t, tok, out t2, out t3));
			}
			else if (t.Text == ":")
			{
				OTToken iListInit = tok.Read();
				OTInheritanceListNode inheritanceList3 = new OTInheritanceListNode(iListInit.Position, iListInit, tok, (OTToken token) => token.Text == "{" || token.Text == "[", out var temp);
				if (temp.Text == "[")
				{
					Insert(insertIndex, new OTListedListNode(this, iListInit.Position, t, inheritanceList3, temp, tok, out t2, out t3));
				}
				else
				{
					if (!(temp.Text == "{"))
					{
						throw new OTParseException(temp, FileRoot?.FilePath);
					}
					Insert(insertIndex, new OTListedGroupNode(this, iListInit.Position, t, inheritanceList3, temp, tok, out t2, out t3));
				}
			}
			else
			{
				Insert(insertIndex, new OTListedFieldNode(this, t.Position, t, tok, stop, out t2, out t3));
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
		}
		throw new Exception("Internal error: Tokens outputted from new OTNode inconsistent.");
	}

	/// <summary>
	/// Inserts a OTNode into this OTListNode.
	/// </summary>
	private void Insert(int index, IOTListedNodeEx node)
	{
		if (index == _children.Count && index > 0)
		{
			IOTListedNodeEx n = (IOTListedNodeEx)_children[index - 1];
			if (!n.HasTerminator && (n is OTListedVoidNode || n is OTListedFieldNode || n is OTListedReferenceNode) && !_insignificants[index - 1].IsUnsuppressedNewLine())
			{
				n.HasTerminator = true;
			}
		}
		_children.Insert(index, node);
		if (index < _children.Count - 1 && !node.HasTerminator && (node is OTListedVoidNode || node is OTListedFieldNode || node is OTListedReferenceNode))
		{
			node.HasTerminator = true;
		}
	}
}
