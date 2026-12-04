using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.IO;
using System.Text;

namespace Halfling.ObjectText;

/// <summary>
/// A node which stores an ordered list of InheritanceReferences.
/// </summary>
public class OTInheritanceListNode : OTParentNode, IEnumerable<OTInheritanceReferenceNode>, IEnumerable
{
	/// <summary>
	/// A collection of InheritanceReferences stored in an OTInheritanceListNode.
	/// </summary>
	public class ChildCollection : OTChildCollection, IList<OTInheritanceReferenceNode>, ICollection<OTInheritanceReferenceNode>, IEnumerable<OTInheritanceReferenceNode>, IEnumerable
	{
		private readonly OTInheritanceListNode _owner;

		private bool _suppressCountChanged;

		/// <summary>
		/// Gets the number of nodes in this OBChildCollection.
		/// </summary>
		public sealed override int Count => _owner._children.Count;

		/// <summary>
		/// Gets whether this OBChildCollection is read-only. (always false)
		/// </summary>
		bool ICollection<OTInheritanceReferenceNode>.IsReadOnly => false;

		/// <summary>
		/// Gets the node at the specified string-formatted index.
		/// </summary>
		public new OTInheritanceReferenceNode this[string name]
		{
			get
			{
				if (TryGetNode(name, out OTInheritanceReferenceNode ir))
				{
					return ir;
				}
				throw new KeyNotFoundException("The specified OTInheritanceListNode does not contain a node by the specified name.");
			}
		}

		/// <summary>
		/// Gets or sets the node at the specified index.
		/// </summary>
		OTInheritanceReferenceNode IList<OTInheritanceReferenceNode>.this[int index]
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
		/// Gets the node at the specified index.
		/// </summary>
		public new OTInheritanceReferenceNode this[int index]
		{
			get
			{
				if (index < 0 || index > Count)
				{
					throw new ArgumentOutOfRangeException("index");
				}
				return _owner._children[index];
			}
		}

		/// <summary>
		/// Gets the owner of this OBChildCollection.
		/// </summary>
		public new OTInheritanceListNode Owner => _owner;

		/// <summary>
		/// Creates a new OBChildCollection.
		/// </summary>
		internal ChildCollection(OTInheritanceListNode owner)
			: base(owner)
		{
			_owner = owner;
		}

		/// <summary>
		/// Adds a copy of the specified node to the end of this OBChildCollection.
		/// </summary>
		void ICollection<OTInheritanceReferenceNode>.Add(OTInheritanceReferenceNode node)
		{
			Add(node.GetDefiningText());
		}

		/// <summary>
		/// Adds a new node or new nodes defined by the specified text to the end of this OBChildCollection.
		/// </summary>
		/// <returns>The added node or nodes.</returns>
		public new OTInheritanceReferenceNode[] Add(string text)
		{
			return Insert(Count, text);
		}

		/// <summary>
		/// Inserts a copy of the specified node at the specified index.
		/// </summary>
		void IList<OTInheritanceReferenceNode>.Insert(int index, OTInheritanceReferenceNode node)
		{
			Insert(index, node.GetDefiningText());
		}

		/// <summary>
		/// Inserts a new node or new nodes defined by the specified text at the specified index.
		/// </summary>
		/// <returns>The inserted node or nodes.</returns>
		public new OTInheritanceReferenceNode[] Insert(int index, string text)
		{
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
			OTInheritanceReferenceNode[] ret = new OTInheritanceReferenceNode[Count - oldCount];
			_owner._children.CopyTo(index, ret, 0, Count - oldCount);
			if (index > 0)
			{
				_owner._children[index - 1].HasTerminator = true;
			}
			return ret;
		}

		/// <summary>
		/// Removes the specified node from this OBChildCollection.
		/// </summary>
		/// <returns>Whether the specified node was successfully removed.</returns>
		bool ICollection<OTInheritanceReferenceNode>.Remove(OTInheritanceReferenceNode node)
		{
			return Remove(node);
		}

		/// <summary>
		/// Removes the specified node from this OBChildCollection.
		/// </summary>
		/// <returns>Whether the specified node was successfully removed.</returns>
		public sealed override bool Remove(IOTNode node)
		{
			if (node is OTInheritanceReferenceNode ir)
			{
				int i = _owner._children.IndexOf(ir);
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
		/// Removes the node at the specified index.
		/// </summary>
		public sealed override void RemoveAt(int index)
		{
			OTInheritanceReferenceNode ir = this[index];
			ir.SetParent(null);
			_owner._children.RemoveAt(index);
			_owner._insignificants.RemoveAt(index);
			InvokeCountChanged();
		}

		/// <summary>
		/// Replaces the specified old node with a new OTNode or nodes defined by the specified text.
		/// </summary>
		/// <returns>The new node or nodes.</returns>
		public new OTInheritanceReferenceNode[] Replace(IOTNode oldNode, string newText)
		{
			if (!Contains(oldNode))
			{
				throw new InvalidOperationException("The specified OTInheritanceListNode does not contain the specified node.");
			}
			return ReplaceRange(IndexOf(oldNode), 1, newText);
		}

		/// <summary>
		/// Replaces the nodes in the specified range with a new node or nodes defined by the specified text.
		/// </summary>
		/// <returns>The new node or nodes.</returns>
		public new OTInheritanceReferenceNode[] ReplaceRange(int index, int count, string newText)
		{
			int oldCount = Count;
			_suppressCountChanged = true;
			for (int i = 0; i < count; i++)
			{
				RemoveAt(index);
			}
			OTInheritanceReferenceNode[] ret = Insert(index, newText);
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
		public void Sort(Comparison<OTInheritanceReferenceNode> comparison)
		{
			_owner._children.Sort(comparison);
			InvokeOrderChanged();
		}

		/// <summary>
		/// Sorts the nodes in this OBChildCollection using the specified comparer.
		/// </summary>
		public void Sort(IComparer<OTInheritanceReferenceNode> comparer)
		{
			_owner._children.Sort(comparer);
			InvokeOrderChanged();
		}

		/// <summary>
		/// Returns whether this OBChildCollection contains the specified node.
		/// </summary>
		bool ICollection<OTInheritanceReferenceNode>.Contains(OTInheritanceReferenceNode node)
		{
			return Contains(node);
		}

		/// <summary>
		/// Returns whether this OBChildCollection contains the specified node.
		/// </summary>
		public sealed override bool Contains(IOTNode node)
		{
			if (node is OTInheritanceReferenceNode ir)
			{
				return _owner._children.Contains(ir);
			}
			return false;
		}

		/// <summary>
		/// Returns whether this OBChildCollection contains a node with the specified string-formatted index.
		/// </summary>
		public sealed override bool Contains(string name)
		{
			if (int.TryParse(name, out var index))
			{
				if (index >= 0)
				{
					return index < Count;
				}
				return false;
			}
			return false;
		}

		/// <summary>
		/// Returns whether this OBChildCollection contains a OTReferenceNode with the specified target.
		/// </summary>
		public bool ContainsReference(string target)
		{
			using (IEnumerator<OTInheritanceReferenceNode> enumerator = GetEnumerator())
			{
				while (enumerator.MoveNext())
				{
					OTInheritanceReferenceNode ir = enumerator.Current;
					if (ir.Target == target)
					{
						return true;
					}
				}
			}
			return false;
		}

		/// <summary>
		/// Returns the string-formatted index of the specified node or null if it is not found.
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
		/// Returns the index of the specified node or -1 if it is not found.
		/// </summary>
		int IList<OTInheritanceReferenceNode>.IndexOf(OTInheritanceReferenceNode node)
		{
			return _owner._children.IndexOf(node);
		}

		/// <summary>
		/// Returns the index of the specified node or -1 if it is not found.
		/// </summary>
		public sealed override int IndexOf(IOTNode node)
		{
			if (node is OTInheritanceReferenceNode ir)
			{
				return _owner._children.IndexOf(ir);
			}
			return -1;
		}

		/// <summary>
		/// Attempts to get a node with the specified name.
		/// </summary>
		/// <param name="node">The found node, or null if no OTNode was found.</param>
		/// <returns>Whether a node with the specified name was found.</returns>
		public sealed override bool TryGetNode(string name, [MaybeNullWhen(false)] out IOTNode node)
		{
			bool ret = TryGetNode(name, out OTInheritanceReferenceNode outNode);
			node = outNode;
			return ret;
		}

		/// <summary>
		/// Attempts to get a node with the specified name.
		/// </summary>
		/// <param name="node">The found node, or null if no OTNode was found.</param>
		/// <returns>Whether a node with the specified name was found.</returns>
		public bool TryGetNode(string name, [MaybeNullWhen(false)] out OTInheritanceReferenceNode node)
		{
			if (int.TryParse(name, out var i) && i >= 0 && i < Count)
			{
				node = this[i];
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
			bool ret = TryGetNode(index, out OTInheritanceReferenceNode outNode);
			node = outNode;
			return ret;
		}

		/// <summary>
		/// Attempts to get a node at the specified index.
		/// </summary>
		/// <param name="node">The found node, or null if no OTNode was found.</param>
		/// <returns>Whether a node with the specified name was found.</returns>
		public bool TryGetNode(int index, [MaybeNullWhen(false)] out OTInheritanceReferenceNode node)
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
		/// <param name="array">The one-dimensional array that is the destination of the nodes copied from this OTInheritanceListNode.</param>
		/// <param name="arrayIndex">The zero-based index in the array at which copying begins.</param>
		public sealed override void CopyTo(IOTNode[] array, int arrayIndex)
		{
			for (int i = 0; i < Count; i++)
			{
				array[i + arrayIndex] = this[i];
			}
		}

		/// <summary>
		/// Copies the nodes in this OBChildCollection to an array.
		/// </summary>
		/// <param name="array">The one-dimensional array that is the destination of the nodes copied from this OTInheritanceListNode.</param>
		/// <param name="arrayIndex">The zero-based index in the array at which copying begins.</param>
		public void CopyTo(OTInheritanceReferenceNode[] array, int arrayIndex)
		{
			_owner._children.CopyTo(array, arrayIndex);
		}

		/// <summary>
		/// Returns an enumerator that iterates through the nodes in this OBChildCollection.
		/// </summary>
		public new IEnumerator<OTInheritanceReferenceNode> GetEnumerator()
		{
			return _owner._children.GetEnumerator();
		}

		/// <summary>
		/// Throws an exception if the specified node is not compatible with this OBChildCollection.
		/// </summary>
		protected sealed override void ThrowOnNodeIncompatibility(IOTNode node)
		{
			if (!(node is OTInheritanceReferenceNode))
			{
				throw new InvalidOperationException("The specified node is not an OTInheritanceListNode.");
			}
		}

		/// <summary>
		/// Adds a new node or new nodes defined by the specified text to the end of this OBChildCollection.
		/// </summary>
		/// <param name="text">The added node or nodes.</param>
		protected sealed override IOTNode[] AddNodeText(string text)
		{
			return Array.ConvertAll(Add(text), (Converter<OTInheritanceReferenceNode, IOTNode>)((OTInheritanceReferenceNode ir) => ir));
		}

		/// <summary>
		/// Inserts a new node or new nodes defined by the specified text at the specified index.
		/// </summary>
		/// <returns>The inserted node or nodes.</returns>
		protected sealed override IOTNode[] InsertNodeText(int index, string text)
		{
			return Array.ConvertAll(Insert(index, text), (Converter<OTInheritanceReferenceNode, IOTNode>)((OTInheritanceReferenceNode ir) => ir));
		}

		/// <summary>
		/// Replaces the specified old node with a new OTNode or nodes defined by the specified text.
		/// </summary>
		/// <returns>The new node or nodes.</returns>
		protected sealed override IOTNode[] ReplaceWithNodeText(IOTNode oldNode, string newText)
		{
			return Array.ConvertAll(Replace(oldNode, newText), (Converter<OTInheritanceReferenceNode, IOTNode>)((OTInheritanceReferenceNode ir) => ir));
		}

		/// <summary>
		/// Replaces the nodes in the specified range with a new node or nodes defined by the specified text.
		/// </summary>
		/// <returns>The new node or nodes.</returns>
		protected sealed override IOTNode[] ReplaceRangeWithNodeText(int index, int count, string newText)
		{
			return Array.ConvertAll(ReplaceRange(index, count, newText), (Converter<OTInheritanceReferenceNode, IOTNode>)((OTInheritanceReferenceNode ir) => ir));
		}

		/// <summary>
		/// Gets an enumerator which iterates through the nodes in this OBChildCollection.
		/// </summary>
		protected sealed override IEnumerator<IOTNode> GetINodeEnumerator()
		{
			return _owner._children.GetEnumerator();
		}

		/// <summary>
		/// Gets the node with the specified name.
		/// </summary>
		protected sealed override IOTNode GetNodeNamed(string name)
		{
			return this[name];
		}

		/// <summary>
		/// Gets the node at the specified index.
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

	private string _insignificant1;

	private readonly List<OTInheritanceReferenceNode> _children = new List<OTInheritanceReferenceNode>();

	private List<string> _insignificants = new List<string>();

	/// <summary>
	/// Gets the node at the specified string-formatted index.
	/// </summary>
	public new OTInheritanceReferenceNode this[string name, OTContext? currentContext = null] => _localChildren[name];

	/// <summary>
	/// Gets the node at the specified index.
	/// </summary>
	public new OTInheritanceReferenceNode this[int index, OTContext? currentContext = null] => _localChildren[index];

	/// <summary>
	/// Gets the collection of nodes contained in this OTInheritanceListNode.
	/// </summary>
	public new ChildCollection LocalChildren => _localChildren;

	/// <summary>
	/// Gets all of the string-formatted indices of this OTInheritanceListNode's nodes.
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
	/// Parses a new OTInheritanceListNode.
	/// </summary>
	/// <param name="init">The initial token defining this OTListNode.</param>
	/// <param name="tok">OTTokenizer stream from which tokens are read.</param>
	/// <param name="stop">Rule defining when to stop reading.</param>
	/// <param name="out1">The stop token.</param>
	internal OTInheritanceListNode(LineCharPosition filePos, OTToken init, OTTokenizer tok, StopRule stop, out OTToken out1)
		: base(null, filePos)
	{
		if (init.IsInsignificant())
		{
			_insignificant1 = init.Text;
			Parse(tok.Read(), tok, stop, 0, out out1);
		}
		else
		{
			_insignificant1 = "";
			Parse(init, tok, stop, 0, out out1);
		}
		_localChildren = new ChildCollection(this);
	}

	/// <summary>
	/// Gets the text that defines this OTInheritanceListNode.
	/// </summary>
	public override string GetDefiningText()
	{
		return GetBodyText();
	}

	/// <summary>
	/// Gets text that defines this OTInheritanceListNode excluding superfluous whitespace and comments.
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
	/// Gets the text that defines this OTInheritanceListNode's body.
	/// </summary>
	public override string GetBodyText()
	{
		StringBuilder ret = new StringBuilder();
		ret.Append(_insignificant1);
		for (int i = 0; i < _children.Count; i++)
		{
			ret.Append(_children[i].GetDefiningText() + _insignificants[i]);
		}
		return ret.ToString();
	}

	/// <summary>
	/// Writes the text that defines this OTInheritanceListNode to the specified TextWriter.
	/// </summary>
	public override void WriteTo(TextWriter writer)
	{
		if (writer == null)
		{
			throw new ArgumentNullException("writer");
		}
		writer.Write(_insignificant1);
		for (int i = 0; i < _children.Count; i++)
		{
			_children[i].WriteTo(writer);
			writer.Write(_insignificants[i]);
		}
	}

	/// <summary>
	/// Formats this OTInheritanceListNode using the specified formatter.
	/// </summary>
	public override void Format(IOTFormatter formatter)
	{
		if (formatter == null)
		{
			throw new ArgumentNullException("formatter");
		}
		string[] bodyInsignificants = _insignificants.ToArray();
		formatter.Format(this, ref _insignificant1, bodyInsignificants);
		_insignificants = new List<string>(bodyInsignificants);
		foreach (OTInheritanceReferenceNode child in _localChildren)
		{
			((IOTNode)child).Format(formatter);
		}
	}

	/// <summary>
	/// Gets the number of nodes in this OTParentNode including inherited nodes.
	/// </summary>
	public override int GetCount(OTContext? currentContext = null)
	{
		return _localChildren.Count;
	}

	/// <summary>
	/// Returns whether this OTInheritanceListNode contains the specified node.
	/// </summary>
	public sealed override bool Contains(IOTNode node, OTContext? currentContext = null)
	{
		return _localChildren.Contains(node);
	}

	/// <summary>
	/// Returns whether this OTInheritanceListNode contains a node with the specified string-formatted index.
	/// </summary>
	public sealed override bool Contains(string name, OTContext? currentContext = null)
	{
		return _localChildren.Contains(name);
	}

	/// <summary>
	/// Returns whether this OTInheritanceListNode contains a OTInheritanceReferenceNode with the specified target.
	/// </summary>
	public bool ContainsReference(string target)
	{
		return _localChildren.ContainsReference(target);
	}

	/// <summary>
	/// Returns the string-formatted index of the specified node or null if it is not found.
	/// </summary>
	public sealed override string? NameOf(IOTNode node, OTContext? currentContext = null)
	{
		return _localChildren.NameOf(node);
	}

	/// <summary>
	/// Returns the index of the specified node or -1 if it is not found.
	/// </summary>
	public sealed override int IndexOf(IOTNode node, OTContext? currentContext = null)
	{
		return _localChildren.IndexOf(node);
	}

	/// <summary>
	/// Attempts to get a node with the specified name.
	/// </summary>
	/// <param name="node">The found node, or null if no OTNode was found.</param>
	/// <returns>Whether a node with the specified name was found.</returns>
	public sealed override bool TryGetNode(string name, [MaybeNullWhen(false)] out IOTNode node, OTContext? currentContext = null)
	{
		return _localChildren.TryGetNode(name, out node);
	}

	/// <summary>
	/// Attempts to get a node with the specified name.
	/// </summary>
	/// <param name="node">The found node, or null if no OTNode was found.</param>
	/// <returns>Whether a node with the specified name was found.</returns>
	public bool TryGetNode(string name, [MaybeNullWhen(false)] out OTInheritanceReferenceNode node, OTContext? currentContext = null)
	{
		return _localChildren.TryGetNode(name, out node);
	}

	/// <summary>
	/// Attempts to get a node at the specified index including inherited nodes.
	/// </summary>
	/// <param name="node">The found node, or null if no OTNode was found.</param>
	/// <returns>Whether a node with the specified name was found.</returns>
	public sealed override bool TryGetNode(int index, [MaybeNullWhen(false)] out IOTNode node, OTContext? currentContext = null)
	{
		bool ret = TryGetNode(index, out OTInheritanceReferenceNode outNode, currentContext);
		node = outNode;
		return ret;
	}

	/// <summary>
	/// Attempts to get a node at the specified index including inherited nodes.
	/// </summary>
	/// <param name="node">The found node, or null if no OTNode was found.</param>
	/// <returns>Whether a node with the specified name was found.</returns>
	public bool TryGetNode(int index, [MaybeNullWhen(false)] out OTInheritanceReferenceNode node, OTContext? currentContext = null)
	{
		return _localChildren.TryGetNode(index, out node);
	}

	/// <summary>
	/// Attempts to get a node with the specified name, along with its inheritance context.
	/// </summary>
	public sealed override bool TryGetNode(string name, OTContext? currentContext, out ChildWithContext<IOTNode> childInfo)
	{
		bool ret = TryGetNode(name, currentContext, out ChildWithContext<OTInheritanceReferenceNode> childInfo2);
		childInfo = new ChildWithContext<IOTNode>(childInfo2.Child, childInfo2.Context);
		return ret;
	}

	/// <summary>
	/// Attempts to get a node with the specified name, along with its inheritance context.
	/// </summary>
	public bool TryGetNode(string name, OTContext? currentContext, out ChildWithContext<OTInheritanceReferenceNode> childInfo)
	{
		if (_localChildren.TryGetNode(name, out OTInheritanceReferenceNode child))
		{
			childInfo = new ChildWithContext<OTInheritanceReferenceNode>(child, currentContext);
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
		bool ret = TryGetNode(index, currentContext, out ChildWithContext<OTInheritanceReferenceNode> childInfo2);
		childInfo = new ChildWithContext<IOTNode>(childInfo2.Child, childInfo2.Context);
		return ret;
	}

	/// <summary>
	/// Attempts to get a node at the specified index including inherited nodes, along with its inheritance context.
	/// </summary>
	/// <param name="currentContext">The current inheritance context, which will be merged with any newly discovered inheritance.</param>
	/// <param name="childInfo">The found node and its inheritance context, or default if no node was found.</param>
	/// <returns>Whether a node with the specified name was found.</returns>
	public bool TryGetNode(int index, OTContext? currentContext, out ChildWithContext<OTInheritanceReferenceNode> childInfo)
	{
		if (_localChildren.TryGetNode(index, out OTInheritanceReferenceNode child))
		{
			childInfo = new ChildWithContext<OTInheritanceReferenceNode>(child, currentContext);
			return true;
		}
		childInfo = default;
		return false;
	}

	/// <summary>
	/// Enumerates all children including inherited nodes.
	/// </summary>
	/// <param name="currentContext">The current inheritance context, which will be merged with any newly discovered inheritance for each child.</param>
	public new IEnumerable<OTInheritanceReferenceNode> GetChildren(OTContext? currentContext = null)
	{
		return _localChildren;
	}

	/// <summary>
	/// Enumerates all children, along with their inheritance contexts.
	/// </summary>
	public new IEnumerable<ChildWithContext<OTInheritanceReferenceNode>> GetChildrenWithContext(OTContext? currentContext)
	{
		foreach (OTInheritanceReferenceNode child in _localChildren)
		{
			yield return new ChildWithContext<OTInheritanceReferenceNode>(child, currentContext);
		}
	}

	/// <summary>
	/// Copies the nodes in this OTInheritanceListNode to an array.
	/// </summary>
	/// <param name="array">The one-dimensional array that is the destination of the nodes copied from this OTInheritanceListNode.</param>
	/// <param name="arrayIndex">The zero-based index in the array at which copying begins.</param>
	public sealed override void CopyTo(IOTNode[] array, int arrayIndex, OTContext? currentContext = null)
	{
		_localChildren.CopyTo(array, arrayIndex);
	}

	/// <summary>
	/// Copies the nodes in this OTInheritanceListNode to an array.
	/// </summary>
	/// <param name="array">The one-dimensional array that is the destination of the nodes copied from this OTInheritanceListNode.</param>
	/// <param name="arrayIndex">The zero-based index in the array at which copying begins.</param>
	public void CopyTo(OTInheritanceReferenceNode[] array, int arrayIndex, OTContext? currentContext = null)
	{
		_localChildren.CopyTo(array, arrayIndex);
	}

	/// <summary>
	/// Returns an enumerator which iterates through the nodes in this OTInheritanceListNode.
	/// </summary>
	public override IEnumerator<OTInheritanceReferenceNode> GetEnumerator()
	{
		return _localChildren.GetEnumerator();
	}

	/// <summary>
	/// Appends the specified text to the initial insignificant body text.
	/// </summary>
	private void AppendBodyInsignificant(string text)
	{
		_insignificant1 += text;
	}

	/// <summary>
	/// Gets the collection of nodes contained in this OTInheritanceListNode.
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
		return _children;
	}

	/// <summary>
	/// Enumerates all children including inherited nodes, along with their inheritance contexts.
	/// </summary>
	/// <param name="currentContext">The current inheritance context, which will be merged with any newly discovered inheritance for each child.</param>
	/// <returns>An enumeration of children with their inheritance contexts.</returns>
	protected override IEnumerable<ChildWithContext<IOTNode>> GetChildrenWithContextImpl(OTContext? currentContext)
	{
		foreach (OTInheritanceReferenceNode child in _localChildren)
		{
			yield return new ChildWithContext<IOTNode>(child, currentContext);
		}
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
			insert(insertIndex, new OTInheritanceReferenceNode(this, t.Position, t, tok, stop, out var t2, out var t3));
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
		throw new Exception("Internal error: Tokens outputted from new node inconsistent.");
	}

	/// <summary>
	/// Inserts a node into the _children list.
	/// </summary>
	private void insert(int index, OTInheritanceReferenceNode node)
	{
		_children.Insert(index, node);
	}
}
