using System;
using System.Collections;
using System.Collections.Generic;

namespace Halfling.Collections;

/// <summary>
/// The base implementation for various collections classes that use Red-Black trees
/// as part of their implementation. This class should not (and can not) be
/// used directly by end users; it's only for internal use by the collections package.
/// </summary>
/// <remarks>
/// The Red-Black tree manages items of type T, and uses a IComparer&lt;T&gt; that
/// compares items to sort the tree. Multiple items can compare equal and be stored
/// in the tree. Insert, Delete, and Find operations are provided in their full generality;
/// all operations allow dealing with either the first or last of items that compare equal.
///             </remarks>
[Serializable]
internal class RedBlackTree<T> : IEnumerable<T>, IEnumerable where T : notnull
{
	/// <summary>
	/// The class that is each node in the red-black tree.
	/// </summary>
	[Serializable]
	private class Node
	{
		public Node left;

		public Node _right;

		public T _item;

		private const uint REDMASK = 2147483648u;

		private uint _count;

		/// <summary>
		/// Is this a red node?
		/// </summary>
		public bool IsRed
		{
			get
			{
				return (_count & 0x80000000u) != 0;
			}
			set
			{
				if (value)
				{
					_count |= 2147483648u;
				}
				else
				{
					_count &= 2147483647u;
				}
			}
		}

		/// <summary>
		/// Get or set the Count field -- a 31-bit field
		/// that holds the number of nodes at or below this
		/// level.
		/// </summary>
		public int Count
		{
			get
			{
				return (int)(_count & 0x7FFFFFFF);
			}
			set
			{
				_count = (_count & 0x80000000u) | (uint)value;
			}
		}

		/// <summary>
		/// Add one to the Count.
		/// </summary>
		public void IncrementCount()
		{
			_count++;
		}

		/// <summary>
		/// Subtract one from the Count. The current
		/// Count must be non-zero.
		/// </summary>
		public void DecrementCount()
		{
			_count--;
		}

		/// <summary>
		/// Clones a node and all its descendants.
		/// </summary>
		/// <returns>The cloned node.</returns>
		public Node Clone()
		{
			Node newNode = new Node
			{
				_item = _item,
				_count = _count
			};
			if (left != null)
			{
				newNode.left = left.Clone();
			}
			if (_right != null)
			{
				newNode._right = _right.Clone();
			}
			return newNode;
		}
	}

	/// <summary>
	/// A delegate that tests if an item is within a custom range. The range must be a contiguous
	/// range of items with the ordering of this tree. The range test function must test
	/// if an item is before, withing, or after the range.
	/// </summary>
	/// <param name="item">Item to test against the range.</param>
	/// <returns>Returns negative if item is before the range, zero if item is withing the range,
	/// and positive if item is after the range.</returns>
	public delegate int RangeTester(T item);

	private readonly IComparer<T> _comparer;

	private Node _root;

	private int _count;

	private int _changeStamp;

	private Node[] _stack;

	/// <summary>
	/// Returns the number of elements in the tree.
	/// </summary>
	public int ElementCount => _count;

	/// <summary>
	/// Create an array of Nodes big enough for any path from top
	/// to bottom. This is cached, and reused from call-to-call, so only one
	/// can be around at a time per tree.
	/// </summary>
	/// <returns>The node stack.</returns>
	private Node[] GetNodeStack()
	{
		int maxDepth;
		if (_count < 1024)
		{
			maxDepth = 21;
		}
		else
		{
			maxDepth = ((_count >= 65536) ? 65 : 41);
		}
		if (_stack == null || _stack.Length < maxDepth)
		{
			_stack = new Node[maxDepth];
		}
		return _stack;
	}

	/// <summary>
	/// Must be called whenever there is a structural change in the tree. Causes
	/// changeStamp to be changed, which causes any in-progress enumerations
	/// to throw exceptions.
	/// </summary>
	internal void StopEnumerations()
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
	/// Initialize a red-black tree, using the given interface instance to compare elements. Only
	/// Compare is used on the IComparer interface.
	/// </summary>
	/// <param name="comparer">The IComparer&lt;T&gt; used to sort keys.</param>
	public RedBlackTree(IComparer<T> comparer)
	{
		_comparer = comparer;
		_count = 0;
		_root = null;
	}

	/// <summary>
	/// Clone the tree, returning a new tree containing the same items. Should
	/// take O(N) take.
	/// </summary>
	/// <returns>Clone version of this tree.</returns>
	public RedBlackTree<T> Clone()
	{
		RedBlackTree<T> newTree = new RedBlackTree<T>(_comparer)
		{
			_count = _count
		};
		if (_root != null)
		{
			newTree._root = _root.Clone();
		}
		return newTree;
	}

	/// <summary>
	/// Finds the key in the tree. If multiple items in the tree have
	/// compare equal to the key, finds the first or last one. Optionally replaces the item
	/// with the one searched for.
	/// </summary>
	/// <param name="key">Key to search for.</param>
	/// <param name="findFirst">If true, find the first of duplicates, else finds the last of duplicates.</param>
	/// <param name="replace">If true, replaces the item with key (if function returns true)</param>
	/// <param name="item">Returns the found item, before replacing (if function returns true).</param>
	/// <returns>True if the key was found.</returns>
	public bool Find(T key, bool findFirst, bool replace, out T item)
	{
		Node current = _root;
		Node found = null;
		while (current != null)
		{
			int compare = _comparer.Compare(key, current._item);
			if (compare < 0)
			{
				current = current.left;
				continue;
			}
			if (compare > 0)
			{
				current = current._right;
				continue;
			}
			found = current;
			current = (findFirst ? current.left : current._right);
		}
		if (found != null)
		{
			item = found._item;
			if (replace)
			{
				found._item = key;
			}
			return true;
		}
		item = default;
		return false;
	}

	/// <summary>
	/// Finds the index of the key in the tree. If multiple items in the tree have
	/// compare equal to the key, finds the first or last one.
	/// </summary>
	/// <param name="key">Key to search for.</param>
	/// <param name="findFirst">If true, find the first of duplicates, else finds the last of duplicates.</param>
	/// <returns>Index of the item found if the key was found, -1 if not found.</returns>
	public int FindIndex(T key, bool findFirst)
	{
		T dummy;
		if (findFirst)
		{
			return FirstItemInRange(EqualRangeTester(key), out dummy);
		}
		return LastItemInRange(EqualRangeTester(key), out dummy);
	}

	/// <summary>
	/// Find the item at a particular index in the tree.
	/// </summary>
	/// <param name="index">The zero-based index of the item. Must be &gt;= 0 and &lt; Count.</param>
	/// <returns>The item at the particular index.</returns>
	public T GetItemByIndex(int index)
	{
		if (index < 0 || index >= _count)
		{
			throw new ArgumentOutOfRangeException("index");
		}
		Node current = _root;
		while (true)
		{
			int leftCount = ((current.left != null) ? current.left.Count : 0);
			if (leftCount > index)
			{
				current = current.left;
				continue;
			}
			if (leftCount == index)
			{
				break;
			}
			index -= leftCount + 1;
			current = current._right;
		}
		return current._item;
	}

	/// <summary>
	/// Insert a new node into the tree, maintaining the red-black invariants.
	/// </summary>
	/// <remarks>Algorithm from Sedgewick, "Algorithms".</remarks>
	/// <param name="item">The new item to insert</param>
	/// <param name="dupPolicy">What to do if equal item is already present.</param>
	/// <param name="previous">If false, returned, the previous item.</param>
	/// <returns>false if duplicate exists, otherwise true.</returns>
	public bool Insert(T item, DuplicatePolicy dupPolicy, out T previous)
	{
		Node node = _root;
		Node parent = null;
		Node gparent = null;
		Node ggparent = null;
		bool wentLeft = false;
		bool wentRight = false;
		Node duplicateFound = null;
		StopEnumerations();
		bool needStack = dupPolicy != DuplicatePolicy.InsertFirst && dupPolicy != DuplicatePolicy.InsertLast;
		Node[] nodeStack = null;
		int nodeStackPtr = 0;
		if (needStack)
		{
			nodeStack = GetNodeStack();
		}
		bool rotated;
		while (node != null)
		{
			if (node.left != null && node.left.IsRed && node._right != null && node._right.IsRed)
			{
				node = InsertSplit(ggparent, gparent, parent, node, out rotated);
				if (needStack & rotated)
				{
					nodeStackPtr -= 2;
					if (nodeStackPtr < 0)
					{
						nodeStackPtr = 0;
					}
				}
			}
			ggparent = gparent;
			gparent = parent;
			parent = node;
			int compare = _comparer.Compare(item, node._item);
			if (compare == 0)
			{
				switch (dupPolicy)
				{
				case DuplicatePolicy.DoNothing:
				{
					previous = node._item;
					for (int i = 0; i < nodeStackPtr; i++)
					{
						nodeStack[i].DecrementCount();
					}
					return false;
				}
				case DuplicatePolicy.InsertFirst:
				case DuplicatePolicy.ReplaceFirst:
					duplicateFound = node;
					compare = -1;
					break;
				default:
					duplicateFound = node;
					compare = 1;
					break;
				}
			}
			node.IncrementCount();
			if (needStack)
			{
				nodeStack[nodeStackPtr++] = node;
			}
			if (compare < 0)
			{
				node = node.left;
				wentLeft = true;
				wentRight = false;
			}
			else
			{
				node = node._right;
				wentRight = true;
				wentLeft = false;
			}
		}
		if (duplicateFound != null)
		{
			previous = duplicateFound._item;
			if (dupPolicy == DuplicatePolicy.ReplaceFirst || dupPolicy == DuplicatePolicy.ReplaceLast)
			{
				duplicateFound._item = item;
				for (int j = 0; j < nodeStackPtr; j++)
				{
					nodeStack[j].DecrementCount();
				}
				return false;
			}
		}
		else
		{
			previous = default;
		}
		node = new Node
		{
			_item = item,
			Count = 1
		};
		if (wentLeft)
		{
			parent.left = node;
		}
		else if (wentRight)
		{
			parent._right = node;
		}
		else
		{
			_root = node;
		}
		InsertSplit(ggparent, gparent, parent, node, out rotated);
		_count++;
		return duplicateFound == null;
	}

	/// <summary>
	/// Split a node with two red children (a 4-node in the 2-3-4 tree formalism), as
	/// part of an insert operation.
	/// </summary>
	/// <param name="ggparent">great grand-parent of "node", can be null near root</param>
	/// <param name="gparent">grand-parent of "node", can be null near root</param>
	/// <param name="parent">parent of "node", can be null near root</param>
	/// <param name="node">Node to split, can't be null</param>
	/// <param name="rotated">Indicates that rotation(s) occurred in the tree.</param>
	/// <returns>Node to continue searching from.</returns>
	private Node InsertSplit(Node ggparent, Node gparent, Node parent, Node node, out bool rotated)
	{
		if (node != _root)
		{
			node.IsRed = true;
		}
		if (node.left != null)
		{
			node.left.IsRed = false;
		}
		if (node._right != null)
		{
			node._right.IsRed = false;
		}
		if (parent != null && parent.IsRed)
		{
			if (gparent.left == parent != (parent.left == node))
			{
				Rotate(gparent, parent, node);
				parent = node;
			}
			gparent.IsRed = true;
			Rotate(ggparent, gparent, parent);
			parent.IsRed = false;
			rotated = true;
			return parent;
		}
		rotated = false;
		return node;
	}

	/// <summary>
	/// Performs a rotation involving the node, it's child and grandchild. The counts of
	/// childs and grand-child are set the correct values from their children; this is important
	/// if they have been adjusted on the way down the try as part of an insert/delete.
	/// </summary>
	/// <param name="node">Top node of the rotation. Can be null if child==root.</param>
	/// <param name="child">One child of "node". Not null.</param>
	/// <param name="gchild">One child of "child". Not null.</param>
	private void Rotate(Node node, Node child, Node gchild)
	{
		if (gchild == child.left)
		{
			child.left = gchild._right;
			gchild._right = child;
		}
		else
		{
			child._right = gchild.left;
			gchild.left = child;
		}
		child.Count = ((child.left != null) ? child.left.Count : 0) + ((child._right != null) ? child._right.Count : 0) + 1;
		gchild.Count = ((gchild.left != null) ? gchild.left.Count : 0) + ((gchild._right != null) ? gchild._right.Count : 0) + 1;
		if (node == null)
		{
			_root = gchild;
		}
		else if (child == node.left)
		{
			node.left = gchild;
		}
		else
		{
			node._right = gchild;
		}
	}

	/// <summary>
	/// Deletes a key from the tree. If multiple elements are equal to key,
	/// deletes the first or last. If no element is equal to the key,
	/// returns false.
	/// </summary>
	/// <remarks>Top-down algorithm from Weiss. Basic plan is to move down in the tree,
	/// rotating and recoloring along the way to always keep the current node red, which
	/// ensures that the node we delete is red. The details are quite complex, however! </remarks>
	/// <param name="key">Key to delete.</param>
	/// <param name="deleteFirst">Which item to delete if multiple are equal to key. True to delete the first, false to delete last.</param>
	/// <param name="item">Returns the item that was deleted, if true returned.</param>
	/// <returns>True if an element was deleted, false if no element had
	/// specified key.</returns>
	public bool Delete(T key, bool deleteFirst, out T item)
	{
		return DeleteItemFromRange(EqualRangeTester(key), deleteFirst, out item);
	}

	/// <summary>
	/// Enumerate all the items in-order
	/// </summary>
	/// <returns>An enumerator for all the items, in order.</returns>
	/// <exception cref="T:System.InvalidOperationException">The tree has an item added or deleted during the enumeration.</exception>
	public IEnumerator<T> GetEnumerator()
	{
		return EnumerateRange(EntireRangeTester).GetEnumerator();
	}

	/// <summary>
	/// Enumerate all the items in-order
	/// </summary>
	/// <returns>An enumerator for all the items, in order.</returns>
	/// <exception cref="T:System.InvalidOperationException">The tree has an item added or deleted during the enumeration.</exception>
	IEnumerator IEnumerable.GetEnumerator()
	{
		return GetEnumerator();
	}

	/// <summary>
	/// Gets a range tester that defines a range by first and last items.
	/// </summary>
	/// <param name="useFirst">If true, bound the range on the bottom by first.</param>
	/// <param name="first">If useFirst is true, the inclusive lower bound.</param>
	/// <param name="useLast">If true, bound the range on the top by last.</param>
	/// <param name="last">If useLast is true, the exclusive upper bound.</param>
	/// <returns>A RangeTester delegate that tests for an item in the given range.</returns>
	public RangeTester BoundedRangeTester(bool useFirst, T first, bool useLast, T last)
	{
		return (T item) =>
		{
			if (useFirst && _comparer.Compare(first, item) > 0)
			{
				return -1;
			}
			return (useLast && _comparer.Compare(last, item) <= 0) ? 1 : 0;
		};
	}

	/// <summary>
	/// Gets a range tester that defines a range by first and last items.
	/// </summary>
	/// <param name="first">The lower bound.</param>
	/// <param name="firstInclusive">True if the lower bound is inclusive, false if exclusive.</param>
	/// <param name="last">The upper bound.</param>
	/// <param name="lastInclusive">True if the upper bound is inclusive, false if exclusive.</param>
	/// <returns>A RangeTester delegate that tests for an item in the given range.</returns>
	public RangeTester DoubleBoundedRangeTester(T first, bool firstInclusive, T last, bool lastInclusive)
	{
		return (T item) =>
		{
			if (firstInclusive)
			{
				if (_comparer.Compare(first, item) > 0)
				{
					return -1;
				}
			}
			else if (_comparer.Compare(first, item) >= 0)
			{
				return -1;
			}
			if (lastInclusive)
			{
				if (_comparer.Compare(last, item) < 0)
				{
					return 1;
				}
			}
			else if (_comparer.Compare(last, item) <= 0)
			{
				return 1;
			}
			return 0;
		};
	}

	/// <summary>
	/// Gets a range tester that defines a range by a lower bound.
	/// </summary>
	/// <param name="first">The lower bound.</param>
	/// <param name="inclusive">True if the lower bound is inclusive, false if exclusive.</param>
	/// <returns>A RangeTester delegate that tests for an item in the given range.</returns>
	public RangeTester LowerBoundedRangeTester(T first, bool inclusive)
	{
		return (T item) =>
		{
			if (inclusive)
			{
				if (_comparer.Compare(first, item) > 0)
				{
					return -1;
				}
				return 0;
			}
			return (_comparer.Compare(first, item) >= 0) ? (-1) : 0;
		};
	}

	/// <summary>
	/// Gets a range tester that defines a range by upper bound.
	/// </summary>
	/// <param name="last">The upper bound.</param>
	/// <param name="inclusive">True if the upper bound is inclusive, false if exclusive.</param>
	/// <returns>A RangeTester delegate that tests for an item in the given range.</returns>
	public RangeTester UpperBoundedRangeTester(T last, bool inclusive)
	{
		return (T item) =>
		{
			if (inclusive)
			{
				if (_comparer.Compare(last, item) < 0)
				{
					return 1;
				}
				return 0;
			}
			return (_comparer.Compare(last, item) <= 0) ? 1 : 0;
		};
	}

	/// <summary>
	/// Gets a range tester that defines a range by all items equal to an item.
	/// </summary>
	/// <param name="equalTo">The item that is contained in the range.</param>
	/// <returns>A RangeTester delegate that tests for an item equal to <paramref name="equalTo" />.</returns>
	public RangeTester EqualRangeTester(T equalTo)
	{
		return (T item) => _comparer.Compare(item, equalTo);
	}

	/// <summary>
	/// A range tester that defines a range that is the entire tree.
	/// </summary>
	/// <param name="item">Item to test.</param>
	/// <returns>Always returns 0.</returns>
	public int EntireRangeTester(T item)
	{
		return 0;
	}

	/// <summary>
	/// Enumerate the items in a custom range in the tree. The range is determined by
	/// a RangeTest delegate.
	/// </summary>
	/// <param name="rangeTester">Tests an item against the custom range.</param>
	/// <returns>An IEnumerable&lt;T&gt; that enumerates the custom range in order.</returns>
	/// <exception cref="T:System.InvalidOperationException">The tree has an item added or deleted during the enumeration.</exception>
	public IEnumerable<T> EnumerateRange(RangeTester rangeTester)
	{
		return EnumerateRangeInOrder(rangeTester, _root);
	}

	/// <summary>
	/// Enumerate all the items in a custom range, under and including node, in-order.
	/// </summary>
	/// <param name="rangeTester">Tests an item against the custom range.</param>
	/// <param name="node">Node to begin enumeration. May be null.</param>
	/// <returns>An enumerable of the items.</returns>
	/// <exception cref="T:System.InvalidOperationException">The tree has an item added or deleted during the enumeration.</exception>
	private IEnumerable<T> EnumerateRangeInOrder(RangeTester rangeTester, Node node)
	{
		int startStamp = _changeStamp;
		if (node == null)
		{
			yield break;
		}
		int compare = rangeTester(node._item);
		if (compare >= 0)
		{
			foreach (T item in EnumerateRangeInOrder(rangeTester, node.left))
			{
				yield return item;
				CheckEnumerationStamp(startStamp);
			}
		}
		if (compare == 0)
		{
			yield return node._item;
			CheckEnumerationStamp(startStamp);
		}
		if (compare > 0)
		{
			yield break;
		}
		foreach (T item2 in EnumerateRangeInOrder(rangeTester, node._right))
		{
			yield return item2;
			CheckEnumerationStamp(startStamp);
		}
	}

	/// <summary>
	/// Enumerate the items in a custom range in the tree, in reversed order. The range is determined by
	/// a RangeTest delegate.
	/// </summary>
	/// <param name="rangeTester">Tests an item against the custom range.</param>
	/// <returns>An IEnumerable&lt;T&gt; that enumerates the custom range in reversed order.</returns>
	/// <exception cref="T:System.InvalidOperationException">The tree has an item added or deleted during the enumeration.</exception>
	public IEnumerable<T> EnumerateRangeReversed(RangeTester rangeTester)
	{
		return EnumerateRangeInReversedOrder(rangeTester, _root);
	}

	/// <summary>
	/// Enumerate all the items in a custom range, under and including node, in reversed order.
	/// </summary>
	/// <param name="rangeTester">Tests an item against the custom range.</param>
	/// <param name="node">Node to begin enumeration. May be null.</param>
	/// <returns>An enumerable of the items, in reversed oreder.</returns>
	/// <exception cref="T:System.InvalidOperationException">The tree has an item added or deleted during the enumeration.</exception>
	private IEnumerable<T> EnumerateRangeInReversedOrder(RangeTester rangeTester, Node node)
	{
		int startStamp = _changeStamp;
		if (node == null)
		{
			yield break;
		}
		int compare = rangeTester(node._item);
		if (compare <= 0)
		{
			foreach (T item in EnumerateRangeInReversedOrder(rangeTester, node._right))
			{
				yield return item;
				CheckEnumerationStamp(startStamp);
			}
		}
		if (compare == 0)
		{
			yield return node._item;
			CheckEnumerationStamp(startStamp);
		}
		if (compare < 0)
		{
			yield break;
		}
		foreach (T item2 in EnumerateRangeInReversedOrder(rangeTester, node.left))
		{
			yield return item2;
			CheckEnumerationStamp(startStamp);
		}
	}

	/// <summary>
	/// Deletes either the first or last item from a range, as identified by a RangeTester
	/// delegate. If the range is empty, returns false.
	/// </summary>
	/// <remarks>Top-down algorithm from Weiss. Basic plan is to move down in the tree,
	/// rotating and recoloring along the way to always keep the current node red, which
	/// ensures that the node we delete is red. The details are quite complex, however! </remarks>
	/// <param name="rangeTester">Range to delete from.</param>
	/// <param name="deleteFirst">If true, delete the first item from the range, else the last.</param>
	/// <param name="item">Returns the item that was deleted, if true returned.</param>
	/// <returns>True if an element was deleted, false if the range is empty.</returns>
	public bool DeleteItemFromRange(RangeTester rangeTester, bool deleteFirst, out T item)
	{
		StopEnumerations();
		if (_root == null)
		{
			item = default;
			return false;
		}
		Node[] nodeStack = GetNodeStack();
		int nodeStackPtr = 0;
		Node node = _root;
		Node parent;
		Node gparent;
		Node sib = (parent = (gparent = null));
		Node keyNode = null;
		while (true)
		{
			if ((node.left == null || !node.left.IsRed) && (node._right == null || !node._right.IsRed))
			{
				if (parent == null)
				{
					node.IsRed = true;
				}
				else if ((sib.left == null || !sib.left.IsRed) && (sib._right == null || !sib._right.IsRed))
				{
					node.IsRed = true;
					sib.IsRed = true;
					parent.IsRed = false;
				}
				else
				{
					if (parent.left == node && (sib._right == null || !sib._right.IsRed))
					{
						Node tleft = sib.left;
						Rotate(parent, sib, tleft);
						sib = tleft;
					}
					else if (parent._right == node && (sib.left == null || !sib.left.IsRed))
					{
						Node tright = sib._right;
						Rotate(parent, sib, tright);
						sib = tright;
					}
					Rotate(gparent, parent, sib);
					node.IsRed = true;
					sib.IsRed = true;
					sib.left.IsRed = false;
					sib._right.IsRed = false;
					sib.DecrementCount();
					nodeStack[nodeStackPtr - 1] = sib;
					parent.DecrementCount();
					nodeStack[nodeStackPtr++] = parent;
				}
			}
			do
			{
				node.DecrementCount();
				nodeStack[nodeStackPtr++] = node;
				int compare = rangeTester(node._item);
				Node nextNode;
				Node nextSib;
				if (compare == 0)
				{
					keyNode = node;
					if (deleteFirst)
					{
						nextNode = node.left;
						nextSib = node._right;
					}
					else
					{
						nextNode = node._right;
						nextSib = node.left;
					}
				}
				else if (compare > 0)
				{
					nextNode = node.left;
					nextSib = node._right;
				}
				else
				{
					nextNode = node._right;
					nextSib = node.left;
				}
				if (nextNode != null)
				{
					gparent = parent;
					parent = node;
					node = nextNode;
					sib = nextSib;
					continue;
				}
				if (keyNode == null)
				{
					for (int i = 0; i < nodeStackPtr; i++)
					{
						nodeStack[i].IncrementCount();
					}
					if (_root != null)
					{
						_root.IsRed = false;
					}
					item = default;
					return false;
				}
				item = keyNode._item;
				if (keyNode != node)
				{
					keyNode._item = node._item;
				}
				Node replacement;
				if (node.left != null)
				{
					replacement = node.left;
					replacement.IsRed = false;
				}
				else if (node._right != null)
				{
					replacement = node._right;
					replacement.IsRed = false;
				}
				else
				{
					replacement = null;
				}
				if (parent == null)
				{
					_root = replacement;
				}
				else if (parent.left == node)
				{
					parent.left = replacement;
				}
				else
				{
					parent._right = replacement;
				}
				if (_root != null)
				{
					_root.IsRed = false;
				}
				_count--;
				return true;
			}
			while (!parent.IsRed && node.IsRed);
			if (!parent.IsRed)
			{
				Rotate(gparent, parent, sib);
				sib.DecrementCount();
				nodeStack[nodeStackPtr - 1] = sib;
				parent.DecrementCount();
				nodeStack[nodeStackPtr++] = parent;
				sib.IsRed = false;
				parent.IsRed = true;
				gparent = sib;
				sib = ((parent.left == node) ? parent._right : parent.left);
			}
		}
	}

	/// <summary>
	/// Delete all the items in a range, identified by a RangeTester delegate.
	/// </summary>
	/// <param name="rangeTester">The delegate that defines the range to delete.</param>
	/// <returns>The number of items deleted.</returns>
	public int DeleteRange(RangeTester rangeTester)
	{
		int count = 0;
		bool deleted;
		do
		{
			deleted = DeleteItemFromRange(rangeTester, deleteFirst: true, out var _);
			if (deleted)
			{
				count++;
			}
		}
		while (deleted);
		return count;
	}

	/// <summary>
	/// Count the items in a custom range in the tree. The range is determined by
	/// a RangeTester delegate.
	/// </summary>
	/// <param name="rangeTester">The delegate that defines the range.</param>
	/// <returns>The number of items in the range.</returns>
	public int CountRange(RangeTester rangeTester)
	{
		return CountRangeUnderNode(rangeTester, _root, belowRangeTop: false, aboveRangeBottom: false);
	}

	/// <summary>
	/// Count all the items in a custom range, under and including node.
	/// </summary>
	/// <param name="rangeTester">The delegate that defines the range.</param>
	/// <param name="node">Node to begin enumeration. May be null.</param>
	/// <param name="belowRangeTop">This node and all under it are either in the range or below it.</param>
	/// <param name="aboveRangeBottom">This node and all under it are either in the range or above it.</param>
	/// <returns>The number of items in the range, under and include node.</returns>
	private static int CountRangeUnderNode(RangeTester rangeTester, Node node, bool belowRangeTop, bool aboveRangeBottom)
	{
		if (node != null)
		{
			if (belowRangeTop & aboveRangeBottom)
			{
				return node.Count;
			}
			int compare = rangeTester(node._item);
			if (compare == 0)
			{
				int count = 1;
				count += CountRangeUnderNode(rangeTester, node.left, belowRangeTop: true, aboveRangeBottom);
				return count + CountRangeUnderNode(rangeTester, node._right, belowRangeTop, aboveRangeBottom: true);
			}
			if (compare < 0)
			{
				return CountRangeUnderNode(rangeTester, node._right, belowRangeTop, aboveRangeBottom);
			}
			return CountRangeUnderNode(rangeTester, node.left, belowRangeTop, aboveRangeBottom);
		}
		return 0;
	}

	/// <summary>
	/// Find the first item in a custom range in the tree, and it's index. The range is determined
	/// by a RangeTester delegate.
	/// </summary>
	/// <param name="rangeTester">The delegate that defines the range.</param>
	/// <param name="item">Returns the item found, if true was returned.</param>
	/// <returns>Index of first item in range if range is non-empty, -1 otherwise.</returns>
	public int FirstItemInRange(RangeTester rangeTester, out T item)
	{
		Node node = _root;
		Node found = null;
		int curCount = 0;
		int foundIndex = -1;
		while (node != null)
		{
			int compare = rangeTester(node._item);
			if (compare == 0)
			{
				found = node;
				foundIndex = ((node.left == null) ? curCount : (curCount + node.left.Count));
			}
			if (compare >= 0)
			{
				node = node.left;
				continue;
			}
			curCount = ((node.left == null) ? (curCount + 1) : (curCount + (node.left.Count + 1)));
			node = node._right;
		}
		if (found != null)
		{
			item = found._item;
			return foundIndex;
		}
		item = default;
		return -1;
	}

	/// <summary>
	/// Find the last item in a custom range in the tree, and it's index. The range is determined
	/// by a RangeTester delegate.
	/// </summary>
	/// <param name="rangeTester">The delegate that defines the range.</param>
	/// <param name="item">Returns the item found, if true was returned.</param>
	/// <returns>Index of the item if range is non-empty, -1 otherwise.</returns>
	public int LastItemInRange(RangeTester rangeTester, out T item)
	{
		Node node = _root;
		Node found = null;
		int curCount = 0;
		int foundIndex = -1;
		while (node != null)
		{
			int compare = rangeTester(node._item);
			if (compare == 0)
			{
				found = node;
				foundIndex = ((node.left == null) ? curCount : (curCount + node.left.Count));
			}
			if (compare <= 0)
			{
				curCount = ((node.left == null) ? (curCount + 1) : (curCount + (node.left.Count + 1)));
				node = node._right;
			}
			else
			{
				node = node.left;
			}
		}
		if (found != null)
		{
			item = found._item;
			return foundIndex;
		}
		item = default;
		return foundIndex;
	}
}
