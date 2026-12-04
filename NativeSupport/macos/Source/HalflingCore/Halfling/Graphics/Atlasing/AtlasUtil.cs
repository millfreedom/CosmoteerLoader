using System;
using System.Collections.Generic;
using Halfling.Geometry;

namespace Halfling.Graphics.Atlasing;

/// <summary>
/// Contains utility methods for atlas generation.
/// </summary>
public static class AtlasUtil
{
	/// <summary>
	/// Given the specified object sizes, computes a reasonably optimal arrangement in an atlas.
	/// </summary>
	/// <param name="sizes">The objects to insert into the atlas and their associated sizes.</param>
	/// <param name="maxSize">The maximum size of the atlas.</param>
	/// <param name="padding">The number of pixels between each image in the atlas.</param>
	/// <param name="resultRects">A collection that will be filled with the passed objects and their locations in the atlas.</param>
	/// <param name="resultSize">The size of the resulting atlas.</param>
	/// <returns>Whether an atlas no larger than the specified maxSize was able to be created.</returns>
	public static bool ComputeAtlasRects<TKey>(IEnumerable<KeyValuePair<TKey, IntVector2>> sizes, IntVector2 maxSize, int padding, ICollection<KeyValuePair<TKey, IntRect>> resultRects, out IntVector2 resultSize)
	{
		LinkedList<IntRect> rects = new LinkedList<IntRect>();
		rects.AddLast(new IntRect(new IntVector2(padding, padding), in maxSize));
		return AddAtlasRects(sizes, padding, rects, resultRects, out resultSize);
	}

	/// <summary>
	/// Given the specified object sizes and available atlas rects, adds rects of the specified sizes in an atlas in a reasonably optimal arrangement.
	/// </summary>
	/// <param name="sizes">The objects to insert into the atlas and their associated sizes.</param>
	/// <param name="padding">The number of pixels between each image in the atlas.</param>
	/// <param name="availableRects">The rectangles defining the areas of the atlas that are *not* already occupied.</param>
	/// <param name="resultRects">A collection that will be filled with the passed objects and their locations in the atlas.</param>
	/// <param name="resultSize">The size of the resulting atlas.</param>
	/// <returns>Whether an atlas no larger than the specified maxSize was able to be created.</returns>
	public static bool AddAtlasRects<TKey>(IEnumerable<KeyValuePair<TKey, IntVector2>> sizes, int padding, LinkedList<IntRect> availableRects, ICollection<KeyValuePair<TKey, IntRect>> resultRects, out IntVector2 resultSize)
	{
		if (sizes == null)
		{
			throw new ArgumentNullException("sizes");
		}
		if (availableRects == null)
		{
			throw new ArgumentNullException("availableRects");
		}
		if (resultRects == null)
		{
			throw new ArgumentNullException("resultRects");
		}
		List<KeyValuePair<TKey, IntVector2>> sorted = new List<KeyValuePair<TKey, IntVector2>>(sizes);
		sorted.Sort((KeyValuePair<TKey, IntVector2> a, KeyValuePair<TKey, IntVector2> b) =>
		{
			int num = a.Value.X + a.Value.Y;
			int value2 = b.Value.X + b.Value.Y;
			return num.CompareTo(value2);
		});
		resultSize = IntVector2.Zero;
		while (sorted.Count > 0)
		{
			sorted[sorted.Count - 1].Deconstruct(out var key, out var value);
			TKey key2 = key;
			IntVector2 size = value;
			sorted.RemoveAt(sorted.Count - 1);
			IntVector2 findSize = size;
			findSize.X += padding;
			findSize.Y += padding;
			LinkedListNode<IntRect> lln = FindBestRect(availableRects, findSize, resultSize);
			if (lln != null)
			{
				value = lln.Value.Location;
				IntRect r = new IntRect(in value, in size);
				resultRects.Add(new KeyValuePair<TKey, IntRect>(key2, r));
				r.Width += padding;
				r.Height += padding;
				SplitRect(lln, r.Size);
				resultSize.X = Mathx.Max(resultSize.X, r.Right);
				resultSize.Y = Mathx.Max(resultSize.Y, r.Bottom);
				continue;
			}
			return false;
		}
		return true;
	}

	/// <summary>
	/// Returns the best rect that can fit an object of the specified size, or null if there is no such rect.
	/// </summary>
	private static LinkedListNode<IntRect>? FindBestRect(LinkedList<IntRect> rects, IntVector2 size, IntVector2 curSize)
	{
		int curArea = curSize.X * curSize.Y;
		int curPerimeter = curSize.X + curSize.Y;
		LinkedListNode<IntRect> lln = rects.First;
		LinkedListNode<IntRect> best = null;
		int bestAreaEnlargement = int.MaxValue;
		int bestPerimeterEnlargement = int.MaxValue;
		while (lln != null)
		{
			IntRect r = lln.Value;
			if (r.Width >= size.X && r.Height >= size.Y)
			{
				IntVector2 newSize = new IntVector2(Mathx.Max(curSize.X, r.X + size.X), Mathx.Max(curSize.Y, r.Y + size.Y));
				int newArea = newSize.X * newSize.Y;
				int areaEnlargement = newArea - curArea;
				int newPerimeter = newSize.X + newSize.Y;
				int perimeterEnlargement = newPerimeter - curPerimeter;
				if (areaEnlargement < bestAreaEnlargement || (areaEnlargement == bestAreaEnlargement && perimeterEnlargement < bestPerimeterEnlargement))
				{
					best = lln;
					bestAreaEnlargement = areaEnlargement;
					bestPerimeterEnlargement = perimeterEnlargement;
				}
			}
			lln = lln.Next;
		}
		return best;
	}

	/// <summary>
	/// Splits the specified rect into two sub-rects based on adding an object of the specified size to the upper-left corner of the rect.
	/// </summary>
	private static void SplitRect(LinkedListNode<IntRect> lln, IntVector2 size)
	{
		IntRect r = lln.Value;
		IntRect newRect1;
		IntRect newRect2;
		if (r.Width - size.X >= r.Height - size.Y)
		{
			newRect1 = new IntRect(r.X, r.Y + size.Y, size.X, r.Height - size.Y);
			newRect2 = new IntRect(r.X + size.X, r.Y, r.Width - size.X, r.Height);
		}
		else
		{
			newRect1 = new IntRect(r.X + size.X, r.Y, r.Width - size.X, size.Y);
			newRect2 = new IntRect(r.X, r.Y + size.Y, r.Width, r.Height - size.Y);
		}
		LinkedList<IntRect> list = lln.List;
		list.Remove(lln);
		if (newRect1.Area > 0)
		{
			InsertRect(list, newRect1);
		}
		if (newRect2.Area > 0)
		{
			InsertRect(list, newRect2);
		}
	}

	/// <summary>
	/// Inserts the specified rect into the linked list in the proper location.
	/// </summary>
	private static void InsertRect(LinkedList<IntRect> rects, IntRect r)
	{
		for (LinkedListNode<IntRect> lln = rects.First; lln != null; lln = lln.Next)
		{
			IntRect r2 = lln.Value;
			if (r.Left == r2.Left && r.Right == r2.Right)
			{
				if (r.Top == r2.Bottom || r.Bottom == r2.Top)
				{
					rects.Remove(lln);
					InsertRect(rects, IntRect.BoundRects(in r, in r2));
					return;
				}
			}
			else if (r.Top == r2.Top && r.Bottom == r2.Bottom && (r.Left == r2.Right || r.Right == r2.Left))
			{
				rects.Remove(lln);
				InsertRect(rects, IntRect.BoundRects(in r, in r2));
				return;
			}
		}
		int rSize = r.Width + r.Height;
		for (LinkedListNode<IntRect> lln = rects.First; lln != null; lln = lln.Next)
		{
			int llnSize = lln.Value.Width + lln.Value.Height;
			if (rSize < llnSize)
			{
				rects.AddBefore(lln, r);
				return;
			}
		}
		rects.AddLast(r);
	}
}
