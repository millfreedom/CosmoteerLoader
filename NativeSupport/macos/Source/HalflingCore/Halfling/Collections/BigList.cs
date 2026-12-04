using System;
using System.Collections.Generic;

namespace Halfling.Collections;

/// <summary>
/// BigList&lt;T&gt; provides a list of items, in order, with indices of the items ranging from 0 to one less
/// than the count of items in the collection. BigList&lt;T&gt; is optimized for efficient operations on large (&gt;100 items)
/// lists, especially for insertions, deletions, copies, and concatinations.
/// </summary>
/// <remarks>
/// <para>BigList&lt;T&gt; class is similar in functionality to the standard List&lt;T&gt; class. Both classes
/// provide a collection that stores an set of items in order, with indices of the items ranging from 0 to one less
/// than the count of items in the collection. Both classes provide the ability to add and remove items from any index,
/// and the get or set the item at any index.</para>
/// <para>BigList&lt;T&gt; differs significantly from List&lt;T&gt; in the performance of various operations,
/// especially when the lists become large (several hundred items or more). With List&lt;T&gt;, inserting or removing
/// elements from anywhere in a large list except the end is very inefficient -- every item after the point of inserting
/// or deletion has to be moved in the list. The BigList&lt;T&gt; class, however, allows for fast insertions
/// and deletions anywhere in the list. Furthermore, BigList&lt;T&gt; allows copies of a list, sub-parts
/// of a list, and concatinations of two lists to be very fast. When a copy is made of part or all of a BigList,
/// two lists shared storage for the parts of the lists that are the same. Only when one of the lists is changed is additional
/// memory allocated to store the distinct parts of the lists.</para>
/// <para>Of course, there is a small price to pay for this extra flexibility. Although still quite efficient, using an
/// index to get or change one element of a BigList, while still reasonably efficient, is significantly slower than using
/// a plain List. Because of this, if you want to process every element of a BigList, using a foreach loop is a lot
/// more efficient than using a for loop and indexing the list.</para>
/// <para>In general, use a List when the only operations you are using are Add (to the end), foreach,
/// or indexing, or you are very sure the list will always remain small (less than 100 items). For large (&gt;100 items) lists
/// that do insertions, removals, copies, concatinations, or sub-ranges, BigList will be more efficient than List.
/// In almost all cases, BigList is more efficient and easier to use than LinkedList.</para>
/// </remarks>
/// <typeparam name="T">The type of items to store in the BigList.</typeparam>
[Serializable]
public class BigList<T> : ListBase<T>, ICloneable
{
	/// <summary>
	/// The base class for the two kinds of nodes in the tree: Concat nodes
	/// and Leaf nodes.
	/// </summary>
	[Serializable]
	private abstract class Node
	{
		public int _count;

		protected volatile bool _shared;

		/// <summary>
		/// The number of items stored in the node (or below it).
		/// </summary>
		/// <value>The number of items in the node or below.</value>
		public int Count => _count;

		/// <summary>
		/// Is this node shared by more that one list (or within a single)
		/// lists. If true, indicates that this node, and any nodes below it,
		/// may never be modified. Never becomes false after being set to
		/// true.
		/// </summary>
		/// <value></value>
		public bool Shared => _shared;

		/// <summary>
		/// Gets the depth of this node. A leaf node has depth 0,
		/// a concat node with two leaf children has depth 1, etc.
		/// </summary>
		/// <value>The depth of this node.</value>
		public abstract int Depth { get; }

		/// <summary>
		/// Marks this node as shared by setting the shared variable.
		/// </summary>
		public void MarkShared()
		{
			_shared = true;
		}

		/// <summary>
		/// Returns the items at the given index in this node.
		/// </summary>
		/// <param name="index">0-based index, relative to this node.</param>
		/// <returns>Item at that index.</returns>
		public abstract T GetAt(int index);

		/// <summary>
		/// Returns a node that has a sub-range of items from this node. The
		/// sub-range may not be empty, but may extend outside the node.
		/// In other words, first might be less than zero or last might be greater
		/// than count. But, last can't be less than zero and first can't be
		/// greater than count. Also, last must be greater than or equal to last.
		/// </summary>
		/// <param name="first">Inclusive first element, relative to this node.</param>
		/// <param name="last">Inclusize last element, relative to this node.</param>
		/// <returns>Node with the given sub-range.</returns>
		public abstract Node Subrange(int first, int last);

		/// <summary>
		/// Changes the item at the given index. Never changes this node,
		/// but always returns a new node with the given item changed.
		/// </summary>
		/// <param name="index">Index, relative to this node, to change.</param>
		/// <param name="item">New item to place at the given index.</param>
		/// <returns>A new node with the given item changed.</returns>
		public abstract Node SetAt(int index, T item);

		/// <summary>
		/// Changes the item at the given index. May change this node,
		/// or return a new node with the given item changed.
		/// </summary>
		/// <param name="index">Index, relative to this node, to change.</param>
		/// <param name="item">New item to place at the given index.</param>
		/// <returns>A node with the give item changed. If it can be done in place
		/// then "this" is returned.</returns>
		public abstract Node SetAtInPlace(int index, T item);

		/// <summary>
		/// Append a node after this node. Never changes this node, but returns
		/// a new node with the given appending done.
		/// </summary>
		/// <param name="node">Node to append.</param>
		/// <param name="nodeIsUnused">If true, the given node is not used
		/// in any current list, so it may be change, overwritten, or destroyed
		/// if convenient. If false, the given node is in use. It should be marked
		/// as shared if is is used within the return value.</param>
		/// <returns>A new node with the give node appended to this node.</returns>
		public abstract Node Append(Node node, bool nodeIsUnused);

		/// <summary>
		/// Append a node after this node. May change this node, or return
		/// a new node.
		/// </summary>
		/// <param name="node">Node to append.</param>
		/// <param name="nodeIsUnused">If true, the given node is not used
		/// in any current list, so it may be change, overwritten, or destroyed
		/// if convenient. If false, the given node is in use. It should be marked
		/// as shared if is is used within the return value.</param>
		/// <returns>A node with the give node appended to this node. May be a new
		/// node or the current node.</returns>
		public abstract Node AppendInPlace(Node node, bool nodeIsUnused);

		/// <summary>
		/// Append a item after this node. May change this node, or return
		/// a new node. Equivalent to AppendInPlace(new LeafNode(item), true), but
		/// may be more efficient because a new LeafNode might not be allocated.
		/// </summary>
		/// <param name="item">Item to append.</param>
		/// <returns>A node with the given item appended to this node. May be a new
		/// node or the current node.</returns>
		public abstract Node AppendInPlace(T item);

		/// <summary>
		/// Remove a range of items from this node. Never changes this node, but returns
		/// a new node with the removing done. The
		/// sub-range may not be empty, but may extend outside the node.
		/// In other words, first might be less than zero or last might be greater
		/// than count. But, last can't be less than zero and first can't be
		/// greater than count. Also, last must be greater than or equal to last.
		/// </summary>
		/// <param name="first">Inclusive index of first item in sub-range, relative
		/// to this node.</param>
		/// <param name="last">Inclusize index of last item in sub-range, relative
		/// to this node.</param>
		/// <returns>A new node with the sub-range removed.</returns>
		public abstract Node RemoveRange(int first, int last);

		/// <summary>
		/// Remove a range of items from this node. May change this node, or returns
		/// a new node with the given appending done. The
		/// sub-range may not be empty, but may extend outside the node.
		/// In other words, first might be less than zero or last might be greater
		/// than count. But, last can't be less than zero and first can't be
		/// greater than count. Also, last must be greater than or equal to last.
		/// </summary>
		/// <param name="first">Inclusive index of first item in sub-range, relative
		/// to this node.</param>
		/// <param name="last">Inclusize index of last item in sub-range, relative
		/// to this node.</param>
		/// <returns>A node with the sub-range removed. If done in-place, returns
		/// "this".</returns>
		public abstract Node RemoveRangeInPlace(int first, int last);

		/// <summary>
		/// Inserts a node inside this node. Never changes this node, but returns
		/// a new node with the given appending done.
		/// </summary>
		/// <param name="index">Index, relative to this node, to insert at. Must
		/// be in bounds.</param>
		/// <param name="node">Node to insert.</param>
		/// <param name="nodeIsUnused">If true, the given node is not used
		/// in any current list, so it may be change, overwritten, or destroyed
		/// if convenient. If false, the given node is in use. It should be marked
		/// as shared if is is used within the return value.</param>
		/// <returns>A new node with the give node inserted.</returns>
		public abstract Node Insert(int index, Node node, bool nodeIsUnused);

		/// <summary>
		/// Inserts an item inside this node. May change this node, or return
		/// a new node with the given appending done. Equivalent to
		/// InsertInPlace(new LeafNode(item), true), but may be more efficient.
		/// </summary>
		/// <param name="index">Index, relative to this node, to insert at. Must
		/// be in bounds.</param>
		/// <param name="item">Item to insert.</param>
		/// <returns>A node with the give item inserted. If done in-place, returns
		/// "this".</returns>
		public abstract Node InsertInPlace(int index, T item);

		/// <summary>
		/// Inserts a node inside this node. May change this node, or return
		/// a new node with the given appending done.
		/// </summary>
		/// <param name="index">Index, relative to this node, to insert at. Must
		/// be in bounds.</param>
		/// <param name="node">Node to insert.</param>
		/// <param name="nodeIsUnused">If true, the given node is not used
		/// in any current list, so it may be change, overwritten, or destroyed
		/// if convenient. If false, the given node is in use. It should be marked
		/// as shared if is is used within the return value.</param>
		/// <returns>A node with the given item inserted. If done in-place, returns
		/// "this".</returns>
		public abstract Node InsertInPlace(int index, Node node, bool nodeIsUnused);

		/// <summary>
		/// Prefpend a node before this node. Never changes this node, but returns
		/// a new node with the given prepending done.
		/// </summary>
		/// <param name="node">Node to prepend.</param>
		/// <param name="nodeIsUnused">If true, the given node is not used
		/// in any current list, so it may be change, overwritten, or destroyed
		/// if convenient. If false, the given node is in use. It should be marked
		/// as shared if is is used within the return value.</param>
		/// <returns>A new node with the give node prepended to this node.</returns>
		public Node Prepend(Node node, bool nodeIsUnused)
		{
			if (nodeIsUnused)
			{
				return node.AppendInPlace(this, nodeIsUnused: false);
			}
			return node.Append(this, nodeIsUnused: false);
		}

		/// <summary>
		/// Prepend a node before this node. May change this node, or return
		/// a new node.
		/// </summary>
		/// <param name="node">Node to prepend.</param>
		/// <param name="nodeIsUnused">If true, the given node is not used
		/// in any current list, so it may be change, overwritten, or destroyed
		/// if convenient. If false, the given node is in use. It should be marked
		/// as shared if is is used within the return value.</param>
		/// <returns>A node with the give node prepended to this node. May be a new
		/// node or the current node.</returns>
		public Node PrependInPlace(Node node, bool nodeIsUnused)
		{
			if (nodeIsUnused)
			{
				return node.AppendInPlace(this, !_shared);
			}
			return node.Append(this, !_shared);
		}

		/// <summary>
		/// Prepend a item before this node. May change this node, or return
		/// a new node. Equivalent to PrependInPlace(new LeafNode(item), true), but
		/// may be more efficient because a new LeafNode might not be allocated.
		/// </summary>
		/// <param name="item">Item to prepend.</param>
		/// <returns>A node with the given item prepended to this node. May be a new
		/// node or the current node.</returns>
		public abstract Node PrependInPlace(T item);

		/// <summary>
		/// Determine if this node is balanced. A node is balanced if the number
		/// of items is greater than
		/// Fibonacci(Depth+2). Balanced nodes are never rebalanced unless
		/// they go out of balance again.
		/// </summary>
		/// <returns>True if the node is balanced by this definition.</returns>
		public bool IsBalanced()
		{
			if (Depth <= 44)
			{
				return Count >= BigList<T>.FIBONACCI[Depth];
			}
			return false;
		}

		/// <summary>
		/// Determine if this node is almost balanced. A node is almost balanced if t
		/// its depth is at most one greater than a fully balanced node with the same count.
		/// </summary>
		/// <returns>True if the node is almost balanced by this definition.</returns>
		public bool IsAlmostBalanced()
		{
			if (Depth != 0)
			{
				if (Depth - 1 <= 44)
				{
					return Count >= BigList<T>.FIBONACCI[Depth - 1];
				}
				return false;
			}
			return true;
		}
	}

	/// <summary>
	/// The LeafNode class is the type of node that lives at the leaf of a tree and holds
	/// the actual items stored in the list. Each leaf holds at least 1, and at most MAXLEAF
	/// items in the items array. The number of items stored is found in "count", which may
	/// be less than "items.Length".
	/// </summary>
	[Serializable]
	private sealed class LeafNode : Node
	{
		/// <summary>
		/// Array that stores the items in the nodes. Always has a least "count" elements,
		/// but may have more as padding.
		/// </summary>
		public T[] _items;

		public override int Depth => 0;

		/// <summary>
		/// Creates a LeafNode that holds a single item.
		/// </summary>
		/// <param name="item">Item to place into the leaf node.</param>
		public LeafNode(T item)
		{
			_count = 1;
			_items = new T[120];
			_items[0] = item;
		}

		/// <summary>
		/// Creates a new leaf node with the indicates count of item and the
		/// </summary>
		/// <param name="count">Number of items. Can't be zero.</param>
		/// <param name="newItems">The array of items. The LeafNode takes
		/// possession of this array.</param>
		public LeafNode(int count, T[] newItems)
		{
			_count = count;
			_items = newItems;
		}

		/// <summary>
		/// Returns the items at the given index in this node.
		/// </summary>
		/// <param name="index">0-based index, relative to this node.</param>
		/// <returns>Item at that index.</returns>
		public override T GetAt(int index)
		{
			return _items[index];
		}

		/// <summary>
		/// Changes the item at the given index. May change this node,
		/// or return a new node with the given item changed.
		/// </summary>
		/// <param name="index">Index, relative to this node, to change.</param>
		/// <param name="item">New item to place at the given index.</param>
		/// <returns>A node with the give item changed. If it can be done in place
		/// then "this" is returned.</returns>
		public override Node SetAtInPlace(int index, T item)
		{
			if (_shared)
			{
				return SetAt(index, item);
			}
			_items[index] = item;
			return this;
		}

		/// <summary>
		/// Changes the item at the given index. Never changes this node,
		/// but always returns a new node with the given item changed.
		/// </summary>
		/// <param name="index">Index, relative to this node, to change.</param>
		/// <param name="item">New item to place at the given index.</param>
		/// <returns>A new node with the given item changed.</returns>
		public override Node SetAt(int index, T item)
		{
			T[] newItems = (T[])_items.Clone();
			newItems[index] = item;
			return new LeafNode(_count, newItems);
		}

		/// <summary>
		/// If other is a leaf node, and the resulting size would be less than MAXLEAF, merge
		/// the other leaf node into this one (after this one) and return true.
		/// </summary>
		/// <param name="other">Other node to possible merge.</param>
		/// <returns>If <paramref name="other" /> could be merged into this node, returns
		/// true. Otherwise returns false and the current node is unchanged.</returns>
		private bool MergeLeafInPlace(Node other)
		{
			int newCount;
			if (other is LeafNode otherLeaf && (newCount = otherLeaf.Count + _count) <= 120)
			{
				if (newCount > _items.Length)
				{
					T[] newItems = new T[120];
					Array.Copy(_items, 0, newItems, 0, _count);
					_items = newItems;
				}
				Array.Copy(otherLeaf._items, 0, _items, _count, otherLeaf._count);
				_count = newCount;
				return true;
			}
			return false;
		}

		/// <summary>
		/// If other is a leaf node, and the resulting size would be less than MAXLEAF, merge
		/// the other leaf node with this one (after this one) and return a new node with
		/// the merged items. Does not modify this.
		/// If no merging, return null.
		/// </summary>
		/// <param name="other">Other node to possible merge.</param>
		/// <returns>If the nodes could be merged, returns the new node. Otherwise
		/// returns null.</returns>
		private Node MergeLeaf(Node other)
		{
			int newCount;
			if (other is LeafNode otherLeaf && (newCount = otherLeaf.Count + _count) <= 120)
			{
				T[] newItems = new T[120];
				Array.Copy(_items, 0, newItems, 0, _count);
				Array.Copy(otherLeaf._items, 0, newItems, _count, otherLeaf._count);
				return new LeafNode(newCount, newItems);
			}
			return null;
		}

		/// <summary>
		/// Prepend a item before this node. May change this node, or return
		/// a new node. Equivalent to PrependInPlace(new LeafNode(item), true), but
		/// may be more efficient because a new LeafNode might not be allocated.
		/// </summary>
		/// <param name="item">Item to prepend.</param>
		/// <returns>A node with the given item prepended to this node. May be a new
		/// node or the current node.</returns>
		public override Node PrependInPlace(T item)
		{
			if (_shared)
			{
				return Prepend(new LeafNode(item), nodeIsUnused: true);
			}
			if (_count < 120)
			{
				if (_count == _items.Length)
				{
					T[] newItems = new T[120];
					Array.Copy(_items, 0, newItems, 1, _count);
					_items = newItems;
				}
				else
				{
					Array.Copy(_items, 0, _items, 1, _count);
				}
				_items[0] = item;
				_count++;
				return this;
			}
			return new ConcatNode(new LeafNode(item), this);
		}

		/// <summary>
		/// Append a item after this node. May change this node, or return
		/// a new node. Equivalent to AppendInPlace(new LeafNode(item), true), but
		/// may be more efficient because a new LeafNode might not be allocated.
		/// </summary>
		/// <param name="item">Item to append.</param>
		/// <returns>A node with the given item appended to this node. May be a new
		/// node or the current node.</returns>
		public override Node AppendInPlace(T item)
		{
			if (_shared)
			{
				return Append(new LeafNode(item), nodeIsUnused: true);
			}
			if (_count < 120)
			{
				if (_count == _items.Length)
				{
					T[] newItems = new T[120];
					Array.Copy(_items, 0, newItems, 0, _count);
					_items = newItems;
				}
				_items[_count] = item;
				_count++;
				return this;
			}
			return new ConcatNode(this, new LeafNode(item));
		}

		/// <summary>
		/// Append a node after this node. May change this node, or return
		/// a new node.
		/// </summary>
		/// <param name="node">Node to append.</param>
		/// <param name="nodeIsUnused">If true, the given node is not used
		/// in any current list, so it may be change, overwritten, or destroyed
		/// if convenient. If false, the given node is in use. It should be marked
		/// as shared if is is used within the return value.</param>
		/// <returns>A node with the give node appended to this node. May be a new
		/// node or the current node.</returns>
		public override Node AppendInPlace(Node node, bool nodeIsUnused)
		{
			if (_shared)
			{
				return Append(node, nodeIsUnused);
			}
			if (MergeLeafInPlace(node))
			{
				return this;
			}
			if (node is ConcatNode otherConcat && MergeLeafInPlace(otherConcat._left))
			{
				if (!nodeIsUnused)
				{
					otherConcat._right.MarkShared();
				}
				return new ConcatNode(this, otherConcat._right);
			}
			if (!nodeIsUnused)
			{
				node.MarkShared();
			}
			return new ConcatNode(this, node);
		}

		public override Node Append(Node node, bool nodeIsUnused)
		{
			Node result;
			if ((result = MergeLeaf(node)) != null)
			{
				return result;
			}
			if (node is ConcatNode otherConcat && (result = MergeLeaf(otherConcat._left)) != null)
			{
				if (!nodeIsUnused)
				{
					otherConcat._right.MarkShared();
				}
				return new ConcatNode(result, otherConcat._right);
			}
			if (!nodeIsUnused)
			{
				node.MarkShared();
			}
			MarkShared();
			return new ConcatNode(this, node);
		}

		/// <summary>
		/// Inserts an item inside this node. May change this node, or return
		/// a new node with the given appending done. Equivalent to
		/// InsertInPlace(new LeafNode(item), true), but may be more efficient.
		/// </summary>
		/// <param name="index">Index, relative to this node, to insert at. Must
		/// be in bounds.</param>
		/// <param name="item">Item to insert.</param>
		/// <returns>A node with the give item inserted. If done in-place, returns
		/// "this".</returns>
		public override Node InsertInPlace(int index, T item)
		{
			if (_shared)
			{
				return Insert(index, new LeafNode(item), nodeIsUnused: true);
			}
			if (_count < 120)
			{
				if (_count == _items.Length)
				{
					T[] newItems = new T[120];
					if (index > 0)
					{
						Array.Copy(_items, 0, newItems, 0, index);
					}
					if (_count > index)
					{
						Array.Copy(_items, index, newItems, index + 1, _count - index);
					}
					_items = newItems;
				}
				else if (_count > index)
				{
					Array.Copy(_items, index, _items, index + 1, _count - index);
				}
				_items[index] = item;
				_count++;
				return this;
			}
			if (index == _count)
			{
				return new ConcatNode(this, new LeafNode(item));
			}
			if (index == 0)
			{
				return new ConcatNode(new LeafNode(item), this);
			}
			T[] leftItems = new T[120];
			Array.Copy(_items, 0, leftItems, 0, index);
			leftItems[index] = item;
			Node leftNode = new LeafNode(index + 1, leftItems);
			T[] rightItems = new T[_count - index];
			Array.Copy(_items, index, rightItems, 0, _count - index);
			Node rightNode = new LeafNode(_count - index, rightItems);
			return new ConcatNode(leftNode, rightNode);
		}

		/// <summary>
		/// Inserts a node inside this node. May change this node, or return
		/// a new node with the given appending done.
		/// </summary>
		/// <param name="index">Index, relative to this node, to insert at. Must
		/// be in bounds.</param>
		/// <param name="node">Node to insert.</param>
		/// <param name="nodeIsUnused">If true, the given node is not used
		/// in any current list, so it may be change, overwritten, or destroyed
		/// if convenient. If false, the given node is in use. It should be marked
		/// as shared if is is used within the return value.</param>
		/// <returns>A node with the given item inserted. If done in-place, returns
		/// "this".</returns>
		public override Node InsertInPlace(int index, Node node, bool nodeIsUnused)
		{
			if (_shared)
			{
				return Insert(index, node, nodeIsUnused);
			}
			int newCount;
			if (node is LeafNode otherLeaf && (newCount = otherLeaf.Count + _count) <= 120)
			{
				if (newCount > _items.Length)
				{
					T[] newItems = new T[120];
					Array.Copy(_items, 0, newItems, 0, index);
					Array.Copy(otherLeaf._items, 0, newItems, index, otherLeaf.Count);
					Array.Copy(_items, index, newItems, index + otherLeaf.Count, _count - index);
					_items = newItems;
				}
				else
				{
					Array.Copy(_items, index, _items, index + otherLeaf.Count, _count - index);
					Array.Copy(otherLeaf._items, 0, _items, index, otherLeaf._count);
				}
				_count = newCount;
				return this;
			}
			if (index == 0)
			{
				return PrependInPlace(node, nodeIsUnused);
			}
			if (index == _count)
			{
				return AppendInPlace(node, nodeIsUnused);
			}
			T[] leftItems = new T[index];
			Array.Copy(_items, 0, leftItems, 0, index);
			Node leftNode = new LeafNode(index, leftItems);
			T[] rightItems = new T[_count - index];
			Array.Copy(_items, index, rightItems, 0, _count - index);
			Node rightNode = new LeafNode(_count - index, rightItems);
			leftNode = leftNode.AppendInPlace(node, nodeIsUnused);
			return leftNode.AppendInPlace(rightNode, nodeIsUnused: true);
		}

		/// <summary>
		/// Inserts a node inside this node. Never changes this node, but returns
		/// a new node with the given appending done.
		/// </summary>
		/// <param name="index">Index, relative to this node, to insert at. Must
		/// be in bounds.</param>
		/// <param name="node">Node to insert.</param>
		/// <param name="nodeIsUnused">If true, the given node is not used
		/// in any current list, so it may be change, overwritten, or destroyed
		/// if convenient. If false, the given node is in use. It should be marked
		/// as shared if is is used within the return value.</param>
		/// <returns>A new node with the give node inserted.</returns>
		public override Node Insert(int index, Node node, bool nodeIsUnused)
		{
			int newCount;
			if (node is LeafNode otherLeaf && (newCount = otherLeaf.Count + _count) <= 120)
			{
				T[] newItems = new T[120];
				Array.Copy(_items, 0, newItems, 0, index);
				Array.Copy(otherLeaf._items, 0, newItems, index, otherLeaf.Count);
				Array.Copy(_items, index, newItems, index + otherLeaf.Count, _count - index);
				return new LeafNode(newCount, newItems);
			}
			if (index == 0)
			{
				return Prepend(node, nodeIsUnused);
			}
			if (index == _count)
			{
				return Append(node, nodeIsUnused);
			}
			T[] leftItems = new T[index];
			Array.Copy(_items, 0, leftItems, 0, index);
			Node leftNode = new LeafNode(index, leftItems);
			T[] rightItems = new T[_count - index];
			Array.Copy(_items, index, rightItems, 0, _count - index);
			Node rightNode = new LeafNode(_count - index, rightItems);
			leftNode = leftNode.AppendInPlace(node, nodeIsUnused);
			return leftNode.AppendInPlace(rightNode, nodeIsUnused: true);
		}

		/// <summary>
		/// Remove a range of items from this node. May change this node, or returns
		/// a new node with the given appending done. The
		/// sub-range may not be empty, but may extend outside the node.
		/// In other words, first might be less than zero or last might be greater
		/// than count. But, last can't be less than zero and first can't be
		/// greater than count. Also, last must be greater than or equal to last.
		/// </summary>
		/// <param name="first">Inclusive index of first item in sub-range, relative
		/// to this node.</param>
		/// <param name="last">Inclusize index of last item in sub-range, relative
		/// to this node.</param>
		/// <returns>A node with the sub-range removed. If done in-place, returns
		/// "this".</returns>
		public override Node RemoveRangeInPlace(int first, int last)
		{
			if (_shared)
			{
				return RemoveRange(first, last);
			}
			if (first <= 0 && last >= _count - 1)
			{
				return null;
			}
			if (first < 0)
			{
				first = 0;
			}
			if (last >= _count)
			{
				last = _count - 1;
			}
			int newCount = first + (_count - last - 1);
			if (_count > last + 1)
			{
				Array.Copy(_items, last + 1, _items, first, _count - last - 1);
			}
			for (int i = newCount; i < _count; i++)
			{
				_items[i] = default;
			}
			_count = newCount;
			return this;
		}

		/// <summary>
		/// Remove a range of items from this node. Never changes this node, but returns
		/// a new node with the removing done. The
		/// sub-range may not be empty, but may extend outside the node.
		/// In other words, first might be less than zero or last might be greater
		/// than count. But, last can't be less than zero and first can't be
		/// greater than count. Also, last must be greater than or equal to last.
		/// </summary>
		/// <param name="first">Inclusive index of first item in sub-range, relative
		/// to this node.</param>
		/// <param name="last">Inclusize index of last item in sub-range, relative
		/// to this node.</param>
		/// <returns>A new node with the sub-range removed.</returns>
		public override Node RemoveRange(int first, int last)
		{
			if (first <= 0 && last >= _count - 1)
			{
				return null;
			}
			if (first < 0)
			{
				first = 0;
			}
			if (last >= _count)
			{
				last = _count - 1;
			}
			int newCount = first + (_count - last - 1);
			T[] newItems = new T[newCount];
			if (first > 0)
			{
				Array.Copy(_items, 0, newItems, 0, first);
			}
			if (_count > last + 1)
			{
				Array.Copy(_items, last + 1, newItems, first, _count - last - 1);
			}
			return new LeafNode(newCount, newItems);
		}

		/// <summary>
		/// Returns a node that has a sub-range of items from this node. The
		/// sub-range may not be empty, but may extend outside the node.
		/// In other words, first might be less than zero or last might be greater
		/// than count. But, last can't be less than zero and first can't be
		/// greater than count. Also, last must be greater than or equal to last.
		/// </summary>
		/// <param name="first">Inclusive first element, relative to this node.</param>
		/// <param name="last">Inclusize last element, relative to this node.</param>
		/// <returns>Node with the given sub-range.</returns>
		public override Node Subrange(int first, int last)
		{
			if (first <= 0 && last >= _count - 1)
			{
				MarkShared();
				return this;
			}
			if (first < 0)
			{
				first = 0;
			}
			if (last >= _count)
			{
				last = _count - 1;
			}
			int n = last - first + 1;
			T[] newItems = new T[n];
			Array.Copy(_items, first, newItems, 0, n);
			return new LeafNode(n, newItems);
		}
	}

	/// <summary>
	/// A ConcatNode is an interior (non-leaf) node that represents the concatination of
	/// the left and right child nodes. Both children must always be non-null.
	/// </summary>
	[Serializable]
	private sealed class ConcatNode : Node
	{
		/// <summary>
		/// The left and right child nodes. They are never null.
		/// </summary>
		public Node _left;

		/// <summary>
		/// The left and right child nodes. They are never null.
		/// </summary>
		public Node _right;

		/// <summary>
		/// The depth of this node -- the maximum length path to
		/// a leaf. If this node has two children that are leaves, the
		/// depth in 1.
		/// </summary>
		private short _depth;

		/// <summary>
		/// The depth of this node -- the maximum length path to
		/// a leaf. If this node has two children that are leaves, the
		/// depth in 1.
		/// </summary>
		/// <value>The depth of this node.</value>
		public override int Depth => _depth;

		/// <summary>
		/// Create a new ConcatNode with the given children.
		/// </summary>
		/// <param name="left">The left child. May not be null.</param>
		/// <param name="right">The right child. May not be null.</param>
		public ConcatNode(Node left, Node right)
		{
			_left = left;
			_right = right;
			_count = left.Count + right.Count;
			if (left.Depth > right.Depth)
			{
				_depth = (short)(left.Depth + 1);
			}
			else
			{
				_depth = (short)(right.Depth + 1);
			}
		}

		/// <summary>
		/// Create a new node with the given children. Mark unchanged
		/// children as shared. There are four
		/// possible cases:
		/// 1. If one of the new children is null, the other new child is returned.
		/// 2. If neither child has changed, then this is marked as shared as returned.
		/// 3. If one child has changed, the other child is marked shared an a new node is returned.
		/// 4. If both children have changed, a new node is returned.
		/// </summary>
		/// <param name="newLeft">New left child.</param>
		/// <param name="newRight">New right child.</param>
		/// <returns>New node with the given children. Returns null if and only if both
		/// new children are null.</returns>
		private Node NewNode(Node newLeft, Node newRight)
		{
			if (_left == newLeft)
			{
				if (_right == newRight)
				{
					MarkShared();
					return this;
				}
				_left.MarkShared();
			}
			else if (_right == newRight)
			{
				_right.MarkShared();
			}
			if (newLeft == null)
			{
				return newRight;
			}
			if (newRight == null)
			{
				return newLeft;
			}
			return new ConcatNode(newLeft, newRight);
		}

		/// <summary>
		/// Updates a node with the given new children. If one of the new children is
		/// null, the other is returned. If both are null, null is returned.
		/// </summary>
		/// <param name="newLeft">New left child.</param>
		/// <param name="newRight">New right child.</param>
		/// <returns>Node with the given children. Usually, but not always, this. Returns
		/// null if and only if both new children are null.</returns>
		private Node NewNodeInPlace(Node newLeft, Node newRight)
		{
			if (newLeft == null)
			{
				return newRight;
			}
			if (newRight == null)
			{
				return newLeft;
			}
			_left = newLeft;
			_right = newRight;
			_count = _left.Count + _right.Count;
			if (_left.Depth > _right.Depth)
			{
				_depth = (short)(_left.Depth + 1);
			}
			else
			{
				_depth = (short)(_right.Depth + 1);
			}
			return this;
		}

		/// <summary>
		/// Returns the items at the given index in this node.
		/// </summary>
		/// <param name="index">0-based index, relative to this node.</param>
		/// <returns>Item at that index.</returns>
		public override T GetAt(int index)
		{
			int leftCount = _left.Count;
			if (index < leftCount)
			{
				return _left.GetAt(index);
			}
			return _right.GetAt(index - leftCount);
		}

		/// <summary>
		/// Changes the item at the given index. May change this node,
		/// or return a new node with the given item changed.
		/// </summary>
		/// <param name="index">Index, relative to this node, to change.</param>
		/// <param name="item">New item to place at the given index.</param>
		/// <returns>A node with the give item changed. If it can be done in place
		/// then "this" is returned.</returns>
		public override Node SetAtInPlace(int index, T item)
		{
			if (_shared)
			{
				return SetAt(index, item);
			}
			int leftCount = _left.Count;
			if (index < leftCount)
			{
				Node newLeft = _left.SetAtInPlace(index, item);
				if (newLeft != _left)
				{
					return NewNodeInPlace(newLeft, _right);
				}
				return this;
			}
			Node newRight = _right.SetAtInPlace(index - leftCount, item);
			if (newRight != _right)
			{
				return NewNodeInPlace(_left, newRight);
			}
			return this;
		}

		/// <summary>
		/// Changes the item at the given index. Never changes this node,
		/// but always returns a new node with the given item changed.
		/// </summary>
		/// <param name="index">Index, relative to this node, to change.</param>
		/// <param name="item">New item to place at the given index.</param>
		/// <returns>A new node with the given item changed.</returns>
		public override Node SetAt(int index, T item)
		{
			int leftCount = _left.Count;
			if (index < leftCount)
			{
				return NewNode(_left.SetAt(index, item), _right);
			}
			return NewNode(_left, _right.SetAt(index - leftCount, item));
		}

		/// <summary>
		/// Prepend a item before this node. May change this node, or return
		/// a new node. Equivalent to PrependInPlace(new LeafNode(item), true), but
		/// may be more efficient because a new LeafNode might not be allocated.
		/// </summary>
		/// <param name="item">Item to prepend.</param>
		/// <returns>A node with the given item prepended to this node. May be a new
		/// node or the current node.</returns>
		public override Node PrependInPlace(T item)
		{
			if (_shared)
			{
				return Prepend(new LeafNode(item), nodeIsUnused: true);
			}
			if (_left.Count < 120 && !_left.Shared && _left is LeafNode { Count: var c } leftLeaf)
			{
				if (c == leftLeaf._items.Length)
				{
					T[] newItems = new T[120];
					Array.Copy(leftLeaf._items, 0, newItems, 1, c);
					leftLeaf._items = newItems;
				}
				else
				{
					Array.Copy(leftLeaf._items, 0, leftLeaf._items, 1, c);
				}
				leftLeaf._items[0] = item;
				leftLeaf._count++;
				_count++;
				return this;
			}
			return new ConcatNode(new LeafNode(item), this);
		}

		/// <summary>
		/// Append a item after this node. May change this node, or return
		/// a new node. Equivalent to AppendInPlace(new LeafNode(item), true), but
		/// may be more efficient because a new LeafNode might not be allocated.
		/// </summary>
		/// <param name="item">Item to append.</param>
		/// <returns>A node with the given item appended to this node. May be a new
		/// node or the current node.</returns>
		public override Node AppendInPlace(T item)
		{
			if (_shared)
			{
				return Append(new LeafNode(item), nodeIsUnused: true);
			}
			if (_right.Count < 120 && !_right.Shared && _right is LeafNode { Count: var c } rightLeaf)
			{
				if (c == rightLeaf._items.Length)
				{
					T[] newItems = new T[120];
					Array.Copy(rightLeaf._items, 0, newItems, 0, c);
					rightLeaf._items = newItems;
				}
				rightLeaf._items[c] = item;
				rightLeaf._count++;
				_count++;
				return this;
			}
			return new ConcatNode(this, new LeafNode(item));
		}

		/// <summary>
		/// Append a node after this node. May change this node, or return
		/// a new node.
		/// </summary>
		/// <param name="node">Node to append.</param>
		/// <param name="nodeIsUnused">If true, the given node is not used
		/// in any current list, so it may be change, overwritten, or destroyed
		/// if convenient. If false, the given node is in use. It should be marked
		/// as shared if is is used within the return value.</param>
		/// <returns>A node with the give node appended to this node. May be a new
		/// node or the current node.</returns>
		public override Node AppendInPlace(Node node, bool nodeIsUnused)
		{
			if (_shared)
			{
				return Append(node, nodeIsUnused);
			}
			if (_right.Count + node.Count <= 120 && _right is LeafNode && node is LeafNode)
			{
				return NewNodeInPlace(_left, _right.AppendInPlace(node, nodeIsUnused));
			}
			if (!nodeIsUnused)
			{
				node.MarkShared();
			}
			return new ConcatNode(this, node);
		}

		public override Node Append(Node node, bool nodeIsUnused)
		{
			if (_right.Count + node.Count <= 120 && _right is LeafNode && node is LeafNode)
			{
				return NewNode(_left, _right.Append(node, nodeIsUnused));
			}
			MarkShared();
			if (!nodeIsUnused)
			{
				node.MarkShared();
			}
			return new ConcatNode(this, node);
		}

		/// <summary>
		/// Inserts an item inside this node. May change this node, or return
		/// a new node with the given appending done. Equivalent to
		/// InsertInPlace(new LeafNode(item), true), but may be more efficient.
		/// </summary>
		/// <param name="index">Index, relative to this node, to insert at. Must
		/// be in bounds.</param>
		/// <param name="item">Item to insert.</param>
		/// <returns>A node with the give item inserted. If done in-place, returns
		/// "this".</returns>
		public override Node InsertInPlace(int index, T item)
		{
			if (_shared)
			{
				return Insert(index, new LeafNode(item), nodeIsUnused: true);
			}
			int leftCount = _left.Count;
			if (index <= leftCount)
			{
				return NewNodeInPlace(_left.InsertInPlace(index, item), _right);
			}
			return NewNodeInPlace(_left, _right.InsertInPlace(index - leftCount, item));
		}

		/// <summary>
		/// Inserts a node inside this node. May change this node, or return
		/// a new node with the given appending done.
		/// </summary>
		/// <param name="index">Index, relative to this node, to insert at. Must
		/// be in bounds.</param>
		/// <param name="node">Node to insert.</param>
		/// <param name="nodeIsUnused">If true, the given node is not used
		/// in any current list, so it may be change, overwritten, or destroyed
		/// if convenient. If false, the given node is in use. It should be marked
		/// as shared if is is used within the return value.</param>
		/// <returns>A node with the given item inserted. If done in-place, returns
		/// "this".</returns>
		public override Node InsertInPlace(int index, Node node, bool nodeIsUnused)
		{
			if (_shared)
			{
				return Insert(index, node, nodeIsUnused);
			}
			int leftCount = _left.Count;
			if (index < leftCount)
			{
				return NewNodeInPlace(_left.InsertInPlace(index, node, nodeIsUnused), _right);
			}
			return NewNodeInPlace(_left, _right.InsertInPlace(index - leftCount, node, nodeIsUnused));
		}

		/// <summary>
		/// Inserts a node inside this node. Never changes this node, but returns
		/// a new node with the given appending done.
		/// </summary>
		/// <param name="index">Index, relative to this node, to insert at. Must
		/// be in bounds.</param>
		/// <param name="node">Node to insert.</param>
		/// <param name="nodeIsUnused">If true, the given node is not used
		/// in any current list, so it may be change, overwritten, or destroyed
		/// if convenient. If false, the given node is in use. It should be marked
		/// as shared if is is used within the return value.</param>
		/// <returns>A new node with the give node inserted.</returns>
		public override Node Insert(int index, Node node, bool nodeIsUnused)
		{
			int leftCount = _left.Count;
			if (index < leftCount)
			{
				return NewNode(_left.Insert(index, node, nodeIsUnused), _right);
			}
			return NewNode(_left, _right.Insert(index - leftCount, node, nodeIsUnused));
		}

		/// <summary>
		/// Remove a range of items from this node. May change this node, or returns
		/// a new node with the given appending done. The
		/// sub-range may not be empty, but may extend outside the node.
		/// In other words, first might be less than zero or last might be greater
		/// than count. But, last can't be less than zero and first can't be
		/// greater than count. Also, last must be greater than or equal to last.
		/// </summary>
		/// <param name="first">Inclusive index of first item in sub-range, relative
		/// to this node.</param>
		/// <param name="last">Inclusize index of last item in sub-range, relative
		/// to this node.</param>
		/// <returns>A node with the sub-range removed. If done in-place, returns
		/// "this".</returns>
		public override Node RemoveRangeInPlace(int first, int last)
		{
			if (_shared)
			{
				return RemoveRange(first, last);
			}
			if (first <= 0 && last >= _count - 1)
			{
				return null;
			}
			int leftCount = _left.Count;
			Node newLeft = _left;
			Node newRight = _right;
			if (first < leftCount)
			{
				newLeft = _left.RemoveRangeInPlace(first, last);
			}
			if (last >= leftCount)
			{
				newRight = _right.RemoveRangeInPlace(first - leftCount, last - leftCount);
			}
			return NewNodeInPlace(newLeft, newRight);
		}

		/// <summary>
		/// Remove a range of items from this node. Never changes this node, but returns
		/// a new node with the removing done. The
		/// sub-range may not be empty, but may extend outside the node.
		/// In other words, first might be less than zero or last might be greater
		/// than count. But, last can't be less than zero and first can't be
		/// greater than count. Also, last must be greater than or equal to last.
		/// </summary>
		/// <param name="first">Inclusive index of first item in sub-range, relative
		/// to this node.</param>
		/// <param name="last">Inclusize index of last item in sub-range, relative
		/// to this node.</param>
		/// <returns>A new node with the sub-range removed.</returns>
		public override Node RemoveRange(int first, int last)
		{
			if (first <= 0 && last >= _count - 1)
			{
				return null;
			}
			int leftCount = _left.Count;
			Node newLeft = _left;
			Node newRight = _right;
			if (first < leftCount)
			{
				newLeft = _left.RemoveRange(first, last);
			}
			if (last >= leftCount)
			{
				newRight = _right.RemoveRange(first - leftCount, last - leftCount);
			}
			return NewNode(newLeft, newRight);
		}

		/// <summary>
		/// Returns a node that has a sub-range of items from this node. The
		/// sub-range may not be empty, but may extend outside the node.
		/// In other words, first might be less than zero or last might be greater
		/// than count. But, last can't be less than zero and first can't be
		/// greater than count. Also, last must be greater than or equal to last.
		/// </summary>
		/// <param name="first">Inclusive first element, relative to this node.</param>
		/// <param name="last">Inclusize last element, relative to this node.</param>
		/// <returns>Node with the given sub-range.</returns>
		public override Node Subrange(int first, int last)
		{
			if (first <= 0 && last >= _count - 1)
			{
				MarkShared();
				return this;
			}
			int leftCount = _left.Count;
			Node leftPart = null;
			Node rightPart = null;
			if (first < leftCount)
			{
				leftPart = _left.Subrange(first, last);
			}
			if (last >= leftCount)
			{
				rightPart = _right.Subrange(first - leftCount, last - leftCount);
			}
			if (leftPart == null)
			{
				return rightPart;
			}
			if (rightPart == null)
			{
				return leftPart;
			}
			return new ConcatNode(leftPart, rightPart);
		}
	}

	/// <summary>
	/// The class that is used to implement IList&lt;T&gt; to view a sub-range
	/// of a BigList. The object stores a wrapped list, and a start/count indicating
	/// a sub-range of the list. Insertion/deletions through the sub-range view
	/// cause the count to change also; insertions and deletions directly on
	/// the wrapped list do not.
	/// </summary>
	/// <remarks>This is different from Algorithms.Range in a very few respects:
	/// it is specialized to only wrap BigList, and it is a lot more efficient in enumeration.</remarks>
	[Serializable]
	private class BigListRange : ListBase<T>
	{
		private readonly BigList<T> _wrappedList;

		private readonly int _start;

		private int _count;

		public override int Count => Math.Min(_count, _wrappedList.Count - _start);

		public override T this[int index]
		{
			get
			{
				if (index < 0 || index >= _count)
				{
					throw new ArgumentOutOfRangeException("index");
				}
				return _wrappedList[_start + index];
			}
			set
			{
				if (index < 0 || index >= _count)
				{
					throw new ArgumentOutOfRangeException("index");
				}
				_wrappedList[_start + index] = value;
			}
		}

		/// <summary>
		/// Create a sub-range view object on the indicate part
		/// of the list.
		/// </summary>
		/// <param name="wrappedList">List to wrap.</param>
		/// <param name="start">The start index of the view in the wrapped list.</param>
		/// <param name="count">The number of items in the view.</param>
		public BigListRange(BigList<T> wrappedList, int start, int count)
		{
			_wrappedList = wrappedList;
			_start = start;
			_count = count;
		}

		public override void Clear()
		{
			if (_wrappedList.Count - _start < _count)
			{
				_count = _wrappedList.Count - _start;
			}
			while (_count > 0)
			{
				_wrappedList.RemoveAt(_start + _count - 1);
				_count--;
			}
		}

		public override void Insert(int index, T item)
		{
			if (index < 0 || index > _count)
			{
				throw new ArgumentOutOfRangeException("index");
			}
			_wrappedList.Insert(_start + index, item);
			_count++;
		}

		public override void RemoveAt(int index)
		{
			if (index < 0 || index >= _count)
			{
				throw new ArgumentOutOfRangeException("index");
			}
			_wrappedList.RemoveAt(_start + index);
			_count--;
		}

		public override IEnumerator<T> GetEnumerator()
		{
			return _wrappedList.GetEnumerator(_start, _count);
		}
	}

	private const uint MAXITEMS = 2147483646u;

	private const int MAXLEAF = 120;

	private const int BALANCEFACTOR = 6;

	private static readonly int[] FIBONACCI = new int[46]
	{
		1, 2, 3, 5, 8, 13, 21, 34, 55, 89,
		144, 233, 377, 610, 987, 1597, 2584, 4181, 6765, 10946,
		17711, 28657, 46368, 75025, 121393, 196418, 317811, 514229, 832040, 1346269,
		2178309, 3524578, 5702887, 9227465, 14930352, 24157817, 39088169, 63245986, 102334155, 165580141,
		267914296, 433494437, 701408733, 1134903170, 1836311903, 2147483647
	};

	private const int MAXFIB = 44;

	private Node _root;

	private int _changeStamp;

	/// <summary>
	/// Gets the number of items stored in the BigList. The indices of the items
	/// range from 0 to Count-1.
	/// </summary>
	/// <remarks>Getting the number of items in the BigList takes constant time.</remarks>
	/// <value>The number of items in the BigList.</value>
	public sealed override int Count
	{
		get
		{
			if (_root == null)
			{
				return 0;
			}
			return _root.Count;
		}
	}

	/// <summary>
	/// Gets or sets an item in the list, by index.
	/// </summary>
	/// <remarks><para> Gettingor setting an item takes time O(log N), where N is the number of items
	/// in the list.</para>
	/// <para>To process each of the items in the list, using GetEnumerator() or a foreach loop is more efficient
	/// that accessing each of the elements by index.</para></remarks>
	/// <param name="index">The index of the item to get or set. The first item in the list
	/// has index 0, the last item has index Count-1.</param>
	/// <returns>The value of the item at the given index.</returns>
	/// <exception cref="T:System.ArgumentOutOfRangeException"><paramref name="index" /> is less than zero or
	/// greater than or equal to Count.</exception>
	public sealed override T this[int index]
	{
		get
		{
			if (_root == null || index < 0 || index >= _root.Count)
			{
				throw new ArgumentOutOfRangeException("index");
			}
			Node current = _root;
			for (ConcatNode curConcat = current as ConcatNode; curConcat != null; curConcat = current as ConcatNode)
			{
				int leftCount = curConcat._left.Count;
				if (index < leftCount)
				{
					current = curConcat._left;
				}
				else
				{
					current = curConcat._right;
					index -= leftCount;
				}
			}
			LeafNode curLeaf = (LeafNode)current;
			return curLeaf._items[index];
		}
		set
		{
			if (_root == null || index < 0 || index >= _root.Count)
			{
				throw new ArgumentOutOfRangeException("index");
			}
			StopEnumerations();
			if (_root.Shared)
			{
				_root = _root.SetAt(index, value);
			}
			Node current = _root;
			for (ConcatNode curConcat = current as ConcatNode; curConcat != null; curConcat = current as ConcatNode)
			{
				int leftCount = curConcat._left.Count;
				if (index < leftCount)
				{
					current = curConcat._left;
					if (current.Shared)
					{
						curConcat._left = current.SetAt(index, value);
						return;
					}
				}
				else
				{
					current = curConcat._right;
					index -= leftCount;
					if (current.Shared)
					{
						curConcat._right = current.SetAt(index, value);
						return;
					}
				}
			}
			LeafNode curLeaf = (LeafNode)current;
			curLeaf._items[index] = value;
		}
	}

	/// <summary>
	/// Must be called whenever there is a structural change in the tree. Causes
	/// changeStamp to be changed, which causes any in-progress enumerations
	/// to throw exceptions.
	/// </summary>
	private void StopEnumerations()
	{
		_changeStamp++;
	}

	/// <summary>
	/// Checks the given stamp against the current change stamp. If different, the
	/// collection has changed during enumeration and an InvalidOperationException
	/// must be thrown
	/// </summary>
	/// <param name="startStamp">changeStamp at the start of the enumeration.</param>
	private void CheckEnumerationStamp(int startStamp)
	{
		if (startStamp != _changeStamp)
		{
			throw new InvalidOperationException(Strings.ChangeDuringEnumeration);
		}
	}

	/// <summary>
	/// Creates a new BigList. The BigList is initially empty.
	/// </summary>
	/// <remarks>Creating a empty BigList takes constant time and consumes a very small amount of memory.</remarks>
	public BigList()
	{
		_root = null;
	}

	/// <summary>
	/// Creates a new BigList initialized with the items from <paramref name="collection" />, in order.
	/// </summary>
	/// <remarks>Initializing the tree list with the elements of collection takes time O(N), where N is the number of
	/// items in <paramref name="collection" />.</remarks>
	/// <param name="collection">The collection used to initialize the BigList. </param>
	/// <exception cref="T:System.ArgumentNullException"><paramref name="collection" /> is null.</exception>
	public BigList(IEnumerable<T> collection)
	{
		if (collection == null)
		{
			throw new ArgumentNullException("collection");
		}
		_root = NodeFromEnumerable(collection);
		CheckBalance();
	}

	/// <summary>
	/// Creates a new BigList initialized with a given number of copies of the items from <paramref name="collection" />, in order.
	/// </summary>
	/// <remarks>Initializing the tree list with the elements of collection takes time O(N + log K), where N is the number of
	/// items in <paramref name="collection" />, and K is the number of copies.</remarks>
	/// <param name="copies">Number of copies of the collection to use.</param>
	/// <param name="collection">The collection used to initialize the BigList. </param>
	/// <exception cref="T:System.ArgumentOutOfRangeException"><paramref name="copies" /> is negative.</exception>
	/// <exception cref="T:System.ArgumentNullException"><paramref name="collection" /> is null.</exception>
	public BigList(IEnumerable<T> collection, int copies)
	{
		if (collection == null)
		{
			throw new ArgumentNullException("collection");
		}
		_root = NCopiesOfNode(copies, NodeFromEnumerable(collection));
		CheckBalance();
	}

	/// <summary>
	/// Creates a new BigList that is a copy of <paramref name="list" />.
	/// </summary>
	/// <remarks>Copying a BigList takes constant time, and little
	/// additional memory, since the storage for the items of the two lists is shared. However, changing
	/// either list will take additional time and memory. Portions of the list are copied when they are changed.</remarks>
	/// <param name="list">The BigList to copy. </param>
	/// <exception cref="T:System.ArgumentNullException"><paramref name="list" /> is null.</exception>
	public BigList(BigList<T> list)
	{
		if (list == null)
		{
			throw new ArgumentNullException("list");
		}
		if (list._root == null)
		{
			_root = null;
			return;
		}
		list._root.MarkShared();
		_root = list._root;
	}

	/// <summary>
	/// Creates a new BigList that is several copies of <paramref name="list" />.
	/// </summary>
	/// <remarks>Creating K copies of a BigList takes time O(log K), and O(log K)
	/// additional memory, since the storage for the items of the two lists is shared. However, changing
	/// either list will take additional time and memory. Portions of the list are copied when they are changed.</remarks>
	/// <param name="copies">Number of copies of the collection to use.</param>
	/// <param name="list">The BigList to copy. </param>
	/// <exception cref="T:System.ArgumentNullException"><paramref name="list" /> is null.</exception>
	public BigList(BigList<T> list, int copies)
	{
		if (list == null)
		{
			throw new ArgumentNullException("list");
		}
		if (list._root == null)
		{
			_root = null;
			return;
		}
		list._root.MarkShared();
		_root = NCopiesOfNode(copies, list._root);
	}

	/// <summary>
	/// Creates a new BigList from the indicated Node.
	/// </summary>
	/// <param name="node">Node that becomes the new root. If null, the new BigList is empty.</param>
	private BigList(Node node)
	{
		_root = node;
		CheckBalance();
	}

	/// <summary>
	/// Removes all of the items from the BigList.
	/// </summary>
	/// <remarks>Clearing a BigList takes constant time.</remarks>
	public sealed override void Clear()
	{
		StopEnumerations();
		_root = null;
	}

	/// <summary>
	/// Inserts a new item at the given index in the BigList. All items at indexes
	/// equal to or greater than <paramref name="index" /> move up one index.
	/// </summary>
	/// <remarks>The amount of time to insert an item is O(log N), no matter where
	/// in the list the insertion occurs. Inserting an item at the beginning or end of the
	/// list is O(N).
	/// </remarks>
	/// <param name="index">The index to insert the item at. After the
	/// insertion, the inserted item is located at this index. The
	/// first item has index 0.</param>
	/// <param name="item">The item to insert at the given index.</param>
	/// <exception cref="T:System.ArgumentOutOfRangeException"><paramref name="index" /> is
	/// less than zero or greater than Count.</exception>
	public sealed override void Insert(int index, T item)
	{
		StopEnumerations();
		if ((uint)(Count + 1) > 2147483646u)
		{
			throw new InvalidOperationException(Strings.CollectionTooLarge);
		}
		if (index <= 0 || index >= Count)
		{
			if (index == 0)
			{
				AddToFront(item);
				return;
			}
			if (index != Count)
			{
				throw new ArgumentOutOfRangeException("index");
			}
			Add(item);
		}
		else if (_root == null)
		{
			_root = new LeafNode(item);
		}
		else
		{
			Node newRoot = _root.InsertInPlace(index, item);
			if (newRoot != _root)
			{
				_root = newRoot;
				CheckBalance();
			}
		}
	}

	/// <summary>
	/// Inserts a collection of items at the given index in the BigList. All items at indexes
	/// equal to or greater than <paramref name="index" /> increase their indices
	/// by the number of items inserted.
	/// </summary>
	/// <remarks>The amount of time to insert an arbitrary collection in the BigList is O(M + log N),
	/// where M is the number of items inserted, and N is the number of items in the list.
	/// </remarks>
	/// <param name="index">The index to insert the collection at. After the
	/// insertion, the first item of the inserted collection is located at this index. The
	/// first item has index 0.</param>
	/// <param name="collection">The collection of items to insert at the given index.</param>
	/// <exception cref="T:System.ArgumentOutOfRangeException"><paramref name="index" /> is
	/// less than zero or greater than Count.</exception>
	/// <exception cref="T:System.ArgumentNullException"><paramref name="collection" /> is null.</exception>
	public override void InsertRange(int index, IEnumerable<T> collection)
	{
		StopEnumerations();
		if (collection == null)
		{
			throw new ArgumentNullException("collection");
		}
		if (index <= 0 || index >= Count)
		{
			if (index == 0)
			{
				AddRangeToFront(collection);
				return;
			}
			if (index == Count)
			{
				AddRange(collection);
				return;
			}
			throw new ArgumentOutOfRangeException("index");
		}
		Node node = NodeFromEnumerable(collection);
		if (node == null)
		{
			return;
		}
		if (_root == null)
		{
			_root = node;
			return;
		}
		if ((uint)(Count + node.Count) > 2147483646u)
		{
			throw new InvalidOperationException(Strings.CollectionTooLarge);
		}
		Node newRoot = _root.InsertInPlace(index, node, nodeIsUnused: true);
		if (newRoot != _root)
		{
			_root = newRoot;
			CheckBalance();
		}
	}

	/// <summary>
	/// Inserts a BigList of items at the given index in the BigList. All items at indexes
	/// equal to or greater than <paramref name="index" /> increase their indices
	/// by the number of items inserted.
	/// </summary>
	/// <remarks>The amount of time to insert another BigList is O(log N),
	/// where N is the number of items in the list, regardless of the number of items in the
	/// inserted list. Storage is shared between the two lists until one of them is changed.
	/// </remarks>
	/// <param name="index">The index to insert the collection at. After the
	/// insertion, the first item of the inserted collection is located at this index. The
	/// first item has index 0.</param>
	/// <param name="list">The BigList of items to insert at the given index.</param>
	/// <exception cref="T:System.ArgumentOutOfRangeException"><paramref name="index" /> is
	/// less than zero or greater than Count.</exception>
	/// <exception cref="T:System.ArgumentNullException"><paramref name="list" /> is null.</exception>
	public void InsertRange(int index, BigList<T> list)
	{
		StopEnumerations();
		if (list == null)
		{
			throw new ArgumentNullException("list");
		}
		if ((uint)(Count + list.Count) > 2147483646u)
		{
			throw new InvalidOperationException(Strings.CollectionTooLarge);
		}
		if (index <= 0 || index >= Count)
		{
			if (index == 0)
			{
				AddRangeToFront(list);
				return;
			}
			if (index != Count)
			{
				throw new ArgumentOutOfRangeException("index");
			}
			AddRange(list);
		}
		else
		{
			if (list.Count == 0)
			{
				return;
			}
			if (_root == null)
			{
				list._root.MarkShared();
				_root = list._root;
				return;
			}
			if (list._root == _root)
			{
				_root.MarkShared();
			}
			Node newRoot = _root.InsertInPlace(index, list._root, nodeIsUnused: false);
			if (newRoot != _root)
			{
				_root = newRoot;
				CheckBalance();
			}
		}
	}

	/// <summary>
	/// Removes the item at the given index in the BigList. All items at indexes
	/// greater than <paramref name="index" /> move down one index.
	/// </summary>
	/// <remarks>The amount of time to delete an item in the BigList is O(log N),
	/// where N is the number of items in the list.
	/// </remarks>
	/// <param name="index">The index in the list to remove the item at. The
	/// first item in the list has index 0.</param>
	/// <exception cref="T:System.ArgumentOutOfRangeException"><paramref name="index" /> is
	/// less than zero or greater than or equal to Count.</exception>
	public sealed override void RemoveAt(int index)
	{
		RemoveRange(index, 1);
	}

	/// <summary>
	/// Removes a range of items at the given index in the Deque. All items at indexes
	/// greater than <paramref name="index" /> move down <paramref name="count" /> indices
	/// in the Deque.
	/// </summary>
	/// <remarks>The amount of time to delete <paramref name="count" /> items in the Deque is proportional
	/// to the distance of index from the closest end of the Deque, plus <paramref name="count" />:
	/// O(count + Min(<paramref name="index" />, Count - 1 - <paramref name="index" />)).
	/// </remarks>
	/// <param name="index">The index in the list to remove the range at. The
	/// first item in the list has index 0.</param>
	/// <param name="count">The number of items to remove.</param>
	/// <exception cref="T:System.ArgumentOutOfRangeException"><paramref name="index" /> is
	/// less than zero or greater than or equal to Count, or <paramref name="count" /> is less than zero
	/// or too large.</exception>
	public override void RemoveRange(int index, int count)
	{
		if (count != 0)
		{
			if (index < 0 || index >= Count)
			{
				throw new ArgumentOutOfRangeException("index");
			}
			if (count < 0 || count > Count - index)
			{
				throw new ArgumentOutOfRangeException("count");
			}
			StopEnumerations();
			Node newRoot = _root.RemoveRangeInPlace(index, index + count - 1);
			if (newRoot != _root)
			{
				_root = newRoot;
				CheckBalance();
			}
		}
	}

	/// <summary>
	/// Adds an item to the end of the BigList. The indices of all existing items
	/// in the Deque are unchanged.
	/// </summary>
	/// <remarks>Adding an item takes, on average, constant time.</remarks>
	/// <param name="item">The item to add.</param>
	public sealed override void Add(T item)
	{
		if ((uint)(Count + 1) > 2147483646u)
		{
			throw new InvalidOperationException(Strings.CollectionTooLarge);
		}
		StopEnumerations();
		if (_root == null)
		{
			_root = new LeafNode(item);
			return;
		}
		Node newRoot = _root.AppendInPlace(item);
		if (newRoot != _root)
		{
			_root = newRoot;
			CheckBalance();
		}
	}

	/// <summary>
	/// Adds an item to the beginning of the BigList. The indices of all existing items
	/// in the Deque are increased by one, and the new item has index zero.
	/// </summary>
	/// <remarks>Adding an item takes, on average, constant time.</remarks>
	/// <param name="item">The item to add.</param>
	public void AddToFront(T item)
	{
		if ((uint)(Count + 1) > 2147483646u)
		{
			throw new InvalidOperationException(Strings.CollectionTooLarge);
		}
		StopEnumerations();
		if (_root == null)
		{
			_root = new LeafNode(item);
			return;
		}
		Node newRoot = _root.PrependInPlace(item);
		if (newRoot != _root)
		{
			_root = newRoot;
			CheckBalance();
		}
	}

	/// <summary>
	/// Adds a collection of items to the end of BigList. The indices of all existing items
	/// are unchanged. The last item in the added collection becomes the
	/// last item in the BigList.
	/// </summary>
	/// <remarks>This method takes time O(M + log N), where M is the number of items in the
	/// <paramref name="collection" />, and N is the size of the BigList.</remarks>
	/// <param name="collection">The collection of items to add.</param>
	/// <exception cref="T:System.ArgumentNullException"><paramref name="collection" /> is null.</exception>
	public override void AddRange(IEnumerable<T> collection)
	{
		if (collection == null)
		{
			throw new ArgumentNullException("collection");
		}
		StopEnumerations();
		Node node = NodeFromEnumerable(collection);
		if (node == null)
		{
			return;
		}
		if (_root == null)
		{
			_root = node;
			CheckBalance();
			return;
		}
		if ((uint)(Count + node._count) > 2147483646u)
		{
			throw new InvalidOperationException(Strings.CollectionTooLarge);
		}
		Node newRoot = _root.AppendInPlace(node, nodeIsUnused: true);
		if (newRoot != _root)
		{
			_root = newRoot;
			CheckBalance();
		}
	}

	/// <summary>
	/// Adds a collection of items to the front of BigList. The indices of all existing items
	/// in the are increased by the number of items in <paramref name="collection" />.
	/// The first item in the added collection becomes the first item in the BigList.
	/// </summary>
	/// <remarks>This method takes time O(M + log N), where M is the number of items in the
	/// <paramref name="collection" />, and N is the size of the BigList.</remarks>
	/// <param name="collection">The collection of items to add.</param>
	/// <exception cref="T:System.ArgumentNullException"><paramref name="collection" /> is null.</exception>
	public void AddRangeToFront(IEnumerable<T> collection)
	{
		if (collection == null)
		{
			throw new ArgumentNullException("collection");
		}
		StopEnumerations();
		Node node = NodeFromEnumerable(collection);
		if (node == null)
		{
			return;
		}
		if (_root == null)
		{
			_root = node;
			CheckBalance();
			return;
		}
		if ((uint)(Count + node.Count) > 2147483646u)
		{
			throw new InvalidOperationException(Strings.CollectionTooLarge);
		}
		Node newRoot = _root.PrependInPlace(node, nodeIsUnused: true);
		if (newRoot != _root)
		{
			_root = newRoot;
			CheckBalance();
		}
	}

	/// <summary>
	/// Creates a new BigList that is a copy of this list.
	/// </summary>
	/// <remarks>Copying a BigList takes constant time, and little
	/// additional memory, since the storage for the items of the two lists is shared. However, changing
	/// either list will take additional time and memory. Portions of the list are copied when they are changed.</remarks>
	/// <returns>A copy of the current list</returns>
	public BigList<T> Clone()
	{
		if (_root == null)
		{
			return new BigList<T>();
		}
		_root.MarkShared();
		return new BigList<T>(_root);
	}

	/// <summary>
	/// Creates a new BigList that is a copy of this list.
	/// </summary>
	/// <remarks>Copying a BigList takes constant time, and little
	/// additional memory, since the storage for the items of the two lists is shared. However, changing
	/// either list will take additional time and memory. Portions of the list are copied when they are changed.</remarks>
	/// <returns>A copy of the current list</returns>
	object ICloneable.Clone()
	{
		return Clone();
	}

	/// <summary>
	/// Makes a deep clone of this BigList. A new BigList is created with a clone of
	/// each element of this set, by calling ICloneable.Clone on each element. If T is
	/// a value type, then this method is the same as Clone.
	/// </summary>
	/// <remarks><para>If T is a reference type, it must implement
	/// ICloneable. Otherwise, an InvalidOperationException is thrown.</para>
	/// <para>If T is a reference type, cloning the list takes time approximate O(N), where N is the number of items in the list.</para></remarks>
	/// <returns>The cloned set.</returns>
	/// <exception cref="T:System.InvalidOperationException">T is a reference type that does not implement ICloneable.</exception>
	public BigList<T> CloneContents()
	{
		if (_root == null)
		{
			return new BigList<T>();
		}
		if (!Util.IsCloneableType(typeof(T), out var itemIsValueType))
		{
			throw new InvalidOperationException(string.Format(Strings.TypeNotCloneable, typeof(T).FullName));
		}
		if (itemIsValueType)
		{
			return Clone();
		}
		return new BigList<T>(Algorithms.ConvertAll(this, (T item) => (item == null) ? default(T) : ((T)((ICloneable)(object)item).Clone())));
	}

	/// <summary>
	/// Adds a BigList of items to the end of BigList. The indices of all existing items
	/// are unchanged. The last item in <paramref name="list" /> becomes the
	/// last item in this list. The added list <paramref name="list" /> is unchanged.
	/// </summary>
	/// <remarks>This method takes, on average, constant time, regardless of the size
	/// of either list. Although conceptually all of the items in <paramref name="list" /> are
	/// copied, storage is shared between the two lists until changes are made to the
	/// shared sections.</remarks>
	/// <param name="list">The list of items to add.</param>
	/// <exception cref="T:System.ArgumentNullException"><paramref name="list" /> is null.</exception>
	public void AddRange(BigList<T> list)
	{
		if (list == null)
		{
			throw new ArgumentNullException("list");
		}
		if ((uint)(Count + list.Count) > 2147483646u)
		{
			throw new InvalidOperationException(Strings.CollectionTooLarge);
		}
		if (list.Count == 0)
		{
			return;
		}
		StopEnumerations();
		if (_root == null)
		{
			list._root.MarkShared();
			_root = list._root;
			return;
		}
		Node newRoot = _root.AppendInPlace(list._root, nodeIsUnused: false);
		if (newRoot != _root)
		{
			_root = newRoot;
			CheckBalance();
		}
	}

	/// <summary>
	/// Adds a BigList of items to the front of BigList. The indices of all existing items
	/// are increased by the number of items in <paramref name="list" />. The first item in <paramref name="list" />
	/// becomes the first item in this list. The added list <paramref name="list" /> is unchanged.
	/// </summary>
	/// <remarks>This method takes, on average, constant time, regardless of the size
	/// of either list. Although conceptually all of the items in <paramref name="list" /> are
	/// copied, storage is shared between the two lists until changes are made to the
	/// shared sections.</remarks>
	/// <param name="list">The list of items to add.</param>
	/// <exception cref="T:System.ArgumentNullException"><paramref name="list" /> is null.</exception>
	public void AddRangeToFront(BigList<T> list)
	{
		if (list == null)
		{
			throw new ArgumentNullException("list");
		}
		if ((uint)(Count + list.Count) > 2147483646u)
		{
			throw new InvalidOperationException(Strings.CollectionTooLarge);
		}
		if (list.Count == 0)
		{
			return;
		}
		StopEnumerations();
		if (_root == null)
		{
			list._root.MarkShared();
			_root = list._root;
			return;
		}
		Node newRoot = _root.PrependInPlace(list._root, nodeIsUnused: false);
		if (newRoot != _root)
		{
			_root = newRoot;
			CheckBalance();
		}
	}

	/// <summary>
	/// Concatenates two lists together to create a new list. Both lists being concatenated
	/// are unchanged. The resulting list contains all the items in <paramref name="first" />, followed
	/// by all the items in <paramref name="second" />.
	/// </summary>
	/// <remarks>This method takes, on average, constant time, regardless of the size
	/// of either list. Although conceptually all of the items in both lists are
	/// copied, storage is shared until changes are made to the
	/// shared sections.</remarks>
	/// <param name="first">The first list to concatenate.</param>
	/// <param name="second">The second list to concatenate.</param>
	/// <exception cref="T:System.ArgumentNullException"><paramref name="first" /> or <paramref name="second" /> is null.</exception>
	public static BigList<T> operator +(BigList<T> first, BigList<T> second)
	{
		if (first == null)
		{
			throw new ArgumentNullException("first");
		}
		if (second == null)
		{
			throw new ArgumentNullException("second");
		}
		if ((uint)(first.Count + second.Count) > 2147483646u)
		{
			throw new InvalidOperationException(Strings.CollectionTooLarge);
		}
		if (first.Count == 0)
		{
			return second.Clone();
		}
		if (second.Count == 0)
		{
			return first.Clone();
		}
		BigList<T> result = new BigList<T>(first._root.Append(second._root, nodeIsUnused: false));
		result.CheckBalance();
		return result;
	}

	/// <summary>
	/// Creates a new list that contains a subrange of elements from this list. The
	/// current list is unchanged.
	/// </summary>
	/// <remarks>This method takes take O(log N), where N is the size of the current list. Although
	/// the sub-range is conceptually copied, storage is shared between the two lists until a change
	/// is made to the shared items.</remarks>
	/// <remarks>If a view of a sub-range is desired, instead of a copy, use the
	/// more efficient <see cref="M:Halfling.Collections.BigList`1.Range(System.Int32,System.Int32)" /> method, which provides a view onto a sub-range of items.</remarks>
	/// <param name="index">The starting index of the sub-range.</param>
	/// <param name="count">The number of items in the sub-range. If this is zero,
	/// the returned list is empty.</param>
	/// <returns>A new list with the <paramref name="count" /> items that start at <paramref name="index" />.</returns>
	public BigList<T> GetRange(int index, int count)
	{
		if (count == 0)
		{
			return new BigList<T>();
		}
		if (index < 0 || index >= Count)
		{
			throw new ArgumentOutOfRangeException("index");
		}
		if (count < 0 || count > Count - index)
		{
			throw new ArgumentOutOfRangeException("count");
		}
		return new BigList<T>(_root.Subrange(index, index + count - 1));
	}

	/// <summary>
	/// Returns a view onto a sub-range of this list. Items are not copied; the
	/// returned IList&lt;T&gt; is simply a different view onto the same underlying items. Changes to this list
	/// are reflected in the view, and vice versa. Insertions and deletions in the view change the size of the
	/// view, but insertions and deletions in the underlying list do not.
	/// </summary>
	/// <remarks>
	/// <para>If a copy of the sub-range is desired, use the <see cref="M:Halfling.Collections.BigList`1.GetRange(System.Int32,System.Int32)" /> method instead.</para>
	/// <para>This method can be used to apply an algorithm to a portion of a list. For example:</para>
	/// <code>Algorithms.ReverseInPlace(list.Range(3, 6))</code>
	/// will reverse the 6 items beginning at index 3.</remarks>
	/// <param name="index">The starting index of the view.</param>
	/// <param name="count">The number of items in the view.</param>
	/// <returns>A list that is a view onto the given sub-list. </returns>
	/// <exception cref="T:System.ArgumentOutOfRangeException"><paramref name="index" /> or <paramref name="count" /> is negative.</exception>
	/// <exception cref="T:System.ArgumentOutOfRangeException"><paramref name="index" /> + <paramref name="count" /> is greater than the
	/// size of this list.</exception>
	public sealed override IList<T> Range(int index, int count)
	{
		if (index < 0 || index > Count || (index == Count && count != 0))
		{
			throw new ArgumentOutOfRangeException("index");
		}
		if (count < 0 || count > Count || count + index > Count)
		{
			throw new ArgumentOutOfRangeException("count");
		}
		return new BigListRange(this, index, count);
	}

	/// <summary>
	/// Enumerates a range of the items in the list, in order. The item at <paramref name="start" />
	/// is enumerated first, then the next item at index 1, and so on. At most <paramref name="maxItems" />
	/// items are enumerated.
	/// </summary>
	/// <remarks>Enumerating all of the items in the list take time O(N), where
	/// N is the number of items being enumerated. Using GetEnumerator() or foreach
	/// is much more efficient than accessing all items by index.</remarks>
	/// <param name="start">Index to start enumerating at.</param>
	/// <param name="maxItems">Max number of items to enumerate.</param>
	/// <returns>An IEnumerator&lt;T&gt; that enumerates all the
	/// items in the given range.</returns>
	private IEnumerator<T> GetEnumerator(int start, int maxItems)
	{
		int startStamp = _changeStamp;
		if (_root == null || maxItems <= 0)
		{
			yield break;
		}
		ConcatNode[] stack = new ConcatNode[_root.Depth];
		bool[] leftStack = new bool[_root.Depth];
		int stackPtr = 0;
		int startIndex = 0;
		Node current = _root;
		if (start != 0)
		{
			if (start < 0 || start >= _root.Count)
			{
				throw new ArgumentOutOfRangeException("start");
			}
			ConcatNode currentConcat = current as ConcatNode;
			startIndex = start;
			while (currentConcat != null)
			{
				stack[stackPtr] = currentConcat;
				int leftCount = currentConcat._left.Count;
				if (startIndex < leftCount)
				{
					leftStack[stackPtr] = true;
					current = currentConcat._left;
				}
				else
				{
					leftStack[stackPtr] = false;
					current = currentConcat._right;
					startIndex -= leftCount;
				}
				int num = stackPtr + 1;
				stackPtr = num;
				currentConcat = current as ConcatNode;
			}
		}
		while (true)
		{
			int num;
			if (current is ConcatNode currentConcat2)
			{
				stack[stackPtr] = currentConcat2;
				leftStack[stackPtr] = true;
				num = stackPtr + 1;
				stackPtr = num;
				current = currentConcat2._left;
				continue;
			}
			LeafNode currentLeaf = (LeafNode)current;
			int limit = currentLeaf.Count;
			if (limit > startIndex + maxItems)
			{
				limit = startIndex + maxItems;
			}
			for (int i = startIndex; i < limit; i = num)
			{
				yield return currentLeaf._items[i];
				CheckEnumerationStamp(startStamp);
				num = i + 1;
			}
			maxItems -= limit - startIndex;
			if (maxItems <= 0)
			{
				break;
			}
			startIndex = 0;
			ConcatNode parent;
			do
			{
				if (stackPtr == 0)
				{
					yield break;
				}
				num = stackPtr - 1;
				stackPtr = num;
				parent = stack[num];
			}
			while (!leftStack[stackPtr]);
			leftStack[stackPtr] = false;
			num = stackPtr + 1;
			stackPtr = num;
			current = parent._right;
		}
	}

	/// <summary>
	/// Enumerates all of the items in the list, in order. The item at index 0
	/// is enumerated first, then the item at index 1, and so on. Usually, the
	/// foreach statement is used to call this method implicitly.
	/// </summary>
	/// <remarks>Enumerating all of the items in the list take time O(N), where
	/// N is the number of items in the list. Using GetEnumerator() or foreach
	/// is much more efficient than accessing all items by index.</remarks>
	/// <returns>An IEnumerator&lt;T&gt; that enumerates all the
	/// items in the list.</returns>
	public sealed override IEnumerator<T> GetEnumerator()
	{
		return GetEnumerator(0, int.MaxValue);
	}

	/// <summary>
	/// Given an IEnumerable&lt;T&gt;, create a new Node with all of the
	/// items in the enumerable. Returns null if the enumerable has no items.
	/// </summary>
	/// <param name="collection">The collection to copy.</param>
	/// <returns>Returns a Node, not shared or with any shared children,
	/// with the items from the collection. If the collection was empty,
	/// null is returned.</returns>
	private static Node NodeFromEnumerable(IEnumerable<T> collection)
	{
		Node node = null;
		IEnumerator<T> enumerator = collection.GetEnumerator();
		LeafNode leaf;
		while ((leaf = LeafFromEnumerator(enumerator)) != null)
		{
			if (node == null)
			{
				node = leaf;
				continue;
			}
			if ((uint)(node._count + leaf._count) > 2147483646u)
			{
				throw new InvalidOperationException(Strings.CollectionTooLarge);
			}
			node = node.AppendInPlace(leaf, nodeIsUnused: true);
		}
		return node;
	}

	/// <summary>
	/// Consumes up to MAXLEAF items from an Enumerator and places them in a leaf
	/// node. If the enumerator is at the end, null is returned.
	/// </summary>
	/// <param name="enumerator">The enumerator to take items from.</param>
	/// <returns>A LeafNode with items taken from the enumerator. </returns>
	private static LeafNode LeafFromEnumerator(IEnumerator<T> enumerator)
	{
		int i = 0;
		T[] items = null;
		while (i < 120 && enumerator.MoveNext())
		{
			if (i == 0)
			{
				items = new T[120];
			}
			items[i++] = enumerator.Current;
		}
		if (items != null)
		{
			return new LeafNode(i, items);
		}
		return null;
	}

	/// <summary>
	/// Create a node that has N copies of the given node.
	/// </summary>
	/// <param name="copies">Number of copies. Must be non-negative.</param>
	/// <param name="node">Node to make copies of.</param>
	/// <returns>null if node is null or copies is 0. Otherwise, a node consisting of <paramref name="copies" /> copies
	/// of node.</returns>
	/// <exception cref="T:System.ArgumentOutOfRangeException">copies is negative.</exception>
	private static Node NCopiesOfNode(int copies, Node node)
	{
		if (copies < 0)
		{
			throw new ArgumentOutOfRangeException("copies", Strings.ArgMustNotBeNegative);
		}
		if (copies == 0 || node == null)
		{
			return null;
		}
		if (copies == 1)
		{
			return node;
		}
		if ((long)copies * (long)node._count > 2147483646)
		{
			throw new InvalidOperationException(Strings.CollectionTooLarge);
		}
		int n = 1;
		Node power = node;
		Node builder = null;
		while (copies > 0)
		{
			power.MarkShared();
			if ((copies & n) != 0)
			{
				copies -= n;
				builder = ((builder == null) ? power : builder.Append(power, nodeIsUnused: false));
			}
			n *= 2;
			power = power.Append(power, nodeIsUnused: false);
		}
		return builder;
	}

	/// <summary>
	/// Check the balance of the current tree and rebalance it if it is more than BALANCEFACTOR
	/// levels away from fully balanced.
	/// Note that rebalancing a tree may leave it two levels away from fully balanced.
	/// </summary>
	private void CheckBalance()
	{
		if (_root != null && _root.Depth > 6 && (_root.Depth - 6 > 44 || Count < FIBONACCI[_root.Depth - 6]))
		{
			Rebalance();
		}
	}

	/// <summary>
	/// Rebalance the current tree. Once rebalanced, the depth of the current tree is no more than
	/// two levels from fully balanced, where fully balanced is defined as having Fibonacci(N+2) or more items
	/// in a tree of depth N.
	/// </summary>
	/// <remarks>The rebalancing algorithm is from "Ropes: an Alternative to Strings", by
	/// Boehm, Atkinson, and Plass, in SOFTWARE--PRACTICE AND EXPERIENCE, VOL. 25(12), 1315–1330 (DECEMBER 1995).
	/// </remarks>
	internal void Rebalance()
	{
		if (_root == null || _root.Depth <= 1 || (_root.Depth - 2 <= 44 && Count >= FIBONACCI[_root.Depth - 2]))
		{
			return;
		}
		int slots;
		for (slots = 0; slots <= 44 && _root.Count >= FIBONACCI[slots]; slots++)
		{
		}
		Node[] rebalanceArray = new Node[slots];
		AddNodeToRebalanceArray(rebalanceArray, _root, shared: false);
		Node result = null;
		for (int slot = 0; slot < slots; slot++)
		{
			Node n = rebalanceArray[slot];
			if (n != null)
			{
				result = ((result == null) ? n : result.PrependInPlace(n, !n.Shared));
			}
		}
		_root = result;
	}

	/// <summary>
	/// Part of the rebalancing algorithm. Adds a node to the rebalance array. If it is already balanced, add it directly, otherwise
	/// add its children.
	/// </summary>
	/// <param name="rebalanceArray">Rebalance array to insert into.</param>
	/// <param name="node">Node to add.</param>
	/// <param name="shared">If true, mark the node as shared before adding, because one
	/// of its parents was shared.</param>
	private static void AddNodeToRebalanceArray(Node[] rebalanceArray, Node node, bool shared)
	{
		if (node.Shared)
		{
			shared = true;
		}
		if (node.IsBalanced())
		{
			if (shared)
			{
				node.MarkShared();
			}
			AddBalancedNodeToRebalanceArray(rebalanceArray, node);
		}
		else
		{
			ConcatNode n = (ConcatNode)node;
			AddNodeToRebalanceArray(rebalanceArray, n._left, shared);
			AddNodeToRebalanceArray(rebalanceArray, n._right, shared);
		}
	}

	/// <summary>
	/// Part of the rebalancing algorithm. Adds a balanced node to the rebalance array.
	/// </summary>
	/// <param name="rebalanceArray">Rebalance array to insert into.</param>
	/// <param name="balancedNode">Node to add.</param>
	private static void AddBalancedNodeToRebalanceArray(Node[] rebalanceArray, Node balancedNode)
	{
		Node accum = null;
		int count = balancedNode.Count;
		int slot;
		for (slot = 0; count >= FIBONACCI[slot + 1]; slot++)
		{
			Node n = rebalanceArray[slot];
			if (n != null)
			{
				rebalanceArray[slot] = null;
				accum = ((accum == null) ? n : accum.PrependInPlace(n, !n.Shared));
			}
		}
		if (accum != null)
		{
			balancedNode = balancedNode.PrependInPlace(accum, !accum.Shared);
		}
		while (true)
		{
			Node n2 = rebalanceArray[slot];
			if (n2 != null)
			{
				rebalanceArray[slot] = null;
				balancedNode = balancedNode.PrependInPlace(n2, !n2.Shared);
			}
			if (balancedNode.Count < FIBONACCI[slot + 1])
			{
				break;
			}
			slot++;
		}
		rebalanceArray[slot] = balancedNode;
	}

	/// <summary>
	/// Convert the list to a new list by applying a delegate to each item in the collection. The resulting list
	/// contains the result of applying <paramref name="converter" /> to each item in the list, in
	/// order. The current list is unchanged.
	/// </summary>
	/// <typeparam name="TDest">The type each item is being converted to.</typeparam>
	/// <param name="converter">A delegate to the method to call, passing each item in the collection.</param>
	/// <returns>The resulting BigList from applying <paramref name="converter" /> to each item in this list.</returns>
	/// <exception cref="T:System.ArgumentNullException"><paramref name="converter" /> is null.</exception>
	public new BigList<TDest> ConvertAll<TDest>(Converter<T, TDest> converter)
	{
		return new BigList<TDest>(Algorithms.ConvertAll(this, converter));
	}

	/// <summary>
	/// Reverses the current list in place.
	/// </summary>
	public void Reverse()
	{
		Algorithms.ReverseInPlace(this);
	}

	/// <summary>
	/// Reverses the items in the range of <paramref name="count" /> items starting from <paramref name="start" />, in place.
	/// </summary>
	/// <param name="start">The starting index of the range to reverse.</param>
	/// <param name="count">The number of items in range to reverse.</param>
	public void Reverse(int start, int count)
	{
		Algorithms.ReverseInPlace(Range(start, count));
	}

	/// <summary>
	/// Sorts the list in place.
	/// </summary>
	/// <remarks><para>The Quicksort algorithm is used to sort the items. In virtually all cases,
	/// this takes time O(N log N), where N is the number of items in the list.</para>
	/// <para>Values are compared by using the IComparable or IComparable&lt;T&gt;
	/// interface implementation on the type T.</para></remarks>
	/// <exception cref="T:System.InvalidOperationException">The type T does not implement either the IComparable or
	/// IComparable&lt;T&gt; interfaces.</exception>
	public void Sort()
	{
		Sort(Comparers.DefaultComparer<T>());
	}

	/// <summary>
	/// Sorts the list in place. A supplied IComparer&lt;T&gt; is used
	/// to compare the items in the list.
	/// </summary>
	/// <remarks>The Quicksort algorithms is used to sort the items. In virtually all cases,
	/// this takes time O(N log N), where N is the number of items in the list.</remarks>
	/// <param name="comparer">The comparer instance used to compare items in the collection. Only
	/// the Compare method is used.</param>
	public void Sort(IComparer<T> comparer)
	{
		Algorithms.SortInPlace(this, comparer);
	}

	/// <summary>
	/// Sorts the list in place. A supplied Comparison&lt;T&gt; delegate is used
	/// to compare the items in the list.
	/// </summary>
	/// <remarks>The Quicksort algorithms is used to sort the items. In virtually all cases,
	/// this takes time O(N log N), where N is the number of items in the list.</remarks>
	/// <param name="comparison">The comparison delegate used to compare items in the collection.</param>
	public void Sort(Comparison<T> comparison)
	{
		Sort(Comparers.ComparerFromComparison(comparison));
	}

	/// <summary>
	/// Searches a sorted list for an item via binary search. The list must be sorted
	/// in the order defined by the default ordering of the item type; otherwise,
	/// incorrect results will be returned.
	/// </summary>
	/// <param name="item">The item to search for.</param>
	/// <returns>Returns the index of the first occurence of <paramref name="item" /> in the list. If the item does not occur
	/// in the list, the bitwise complement of the first item larger than <paramref name="item" /> in the list is returned. If no item is
	/// larger than <paramref name="item" />, the bitwise complement of Count is returned.</returns>
	/// <exception cref="T:System.InvalidOperationException">The type T does not implement either the IComparable or
	/// IComparable&lt;T&gt; interfaces.</exception>
	public int BinarySearch(T item)
	{
		return BinarySearch(item, Comparers.DefaultComparer<T>());
	}

	/// <summary>
	/// Searches a sorted list for an item via binary search. The list must be sorted
	/// by the ordering defined by the passed IComparer&lt;T&gt; interface; otherwise,
	/// incorrect results will be returned.
	/// </summary>
	/// <param name="item">The item to search for.</param>
	/// <param name="comparer">The IComparer&lt;T&gt; interface used to sort the list.</param>
	/// <returns>Returns the index of the first occurence of <paramref name="item" /> in the list. If the item does not occur
	/// in the list, the bitwise complement of the first item larger than <paramref name="item" /> in the list is returned. If no item is
	/// larger than <paramref name="item" />, the bitwise complement of Count is returned.</returns>
	public int BinarySearch(T item, IComparer<T> comparer)
	{
		if (Algorithms.BinarySearch(this, item, comparer, out var index) == 0)
		{
			return ~index;
		}
		return index;
	}

	/// <summary>
	/// Searches a sorted list for an item via binary search. The list must be sorted
	/// by the ordering defined by the passed Comparison&lt;T&gt; delegate; otherwise,
	/// incorrect results will be returned.
	/// </summary>
	/// <param name="item">The item to search for.</param>
	/// <param name="comparison">The comparison delegate used to sort the list.</param>
	/// <returns>Returns the index of the first occurence of <paramref name="item" /> in the list. If the item does not occur
	/// in the list, the bitwise complement of the first item larger than <paramref name="item" /> in the list is returned. If no item is
	/// larger than <paramref name="item" />, the bitwise complement of Count is returned.</returns>
	public int BinarySearch(T item, Comparison<T> comparison)
	{
		return BinarySearch(item, Comparers.ComparerFromComparison(comparison));
	}
}
