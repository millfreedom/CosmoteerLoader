using System;
using System.Collections.Generic;
using System.Reflection;
using Halfling.Developer.Editing;
using Halfling.Gui;
using Halfling.Gui.Quick;
using Halfling.ObjectText;
using Halfling.PortableHashing;
using Halfling.Serialization;
using Halfling.Serialization.Base;
using Halfling.Serialization.ObjectText;

namespace Halfling;

/// <summary>
/// Stores two values of the same type indicating a range of possible values.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[ReflectivePortableHashing(Explicit = true)]
[ReflectiveEditing(Explicit = true)]
public struct Range<T> : IEquatable<Range<T>>, IComparable, IComparable<Range<T>>, IObjectTextSerializable, IBaseSerializable<ObjectTextSerializer, IOTNode>, IObjectTextContentDeserializable, IBaseContentDeserializable<ObjectTextSerializer, IOTNode>, IEditable
{
	/// <summary>
	/// Gets the lower bound of the range.
	/// </summary>
	[Serialize(InheritMember = true)]
	[PortableHash]
	[Editable]
	public T Min;

	/// <summary>
	/// Gets the upper bound of the range.
	/// </summary>
	[Serialize(InheritMember = true)]
	[PortableHash]
	[Editable]
	public T Max;

	/// <summary>
	/// Gets whether this Range actually has differing Min and Max values.
	/// </summary>
	public readonly bool IsRanged => !object.Equals(Min, Max);

	/// <summary>
	/// Initializes a new Range with the specified lower and upper bounds.
	/// </summary>
	public Range(T min, T max)
	{
		Min = min;
		Max = max;
	}

	/// <summary>
	/// Initializes a new Range with both the lower and upper bounds equal to the specified value.
	/// </summary>
	public Range(T value)
	{
		Min = value;
		Max = value;
	}

	/// <summary>
	/// Deconstructs this Range into its constituent min and max values.
	/// </summary>
	public readonly void Deconstruct(out T min, out T max)
	{
		min = Min;
		max = Max;
	}

	/// <summary>
	/// Returns whether this Range is equal to the specified Range.
	/// </summary>
	public readonly bool Equals(Range<T> other)
	{
		EqualityComparer<T> comparer = EqualityComparer<T>.Default;
		if (comparer.Equals(Min, other.Min))
		{
			return comparer.Equals(Max, other.Max);
		}
		return false;
	}

	/// <summary>
	/// Returns whether this Range is equal to the specified object.
	/// </summary>
	public override readonly bool Equals(object? obj)
	{
		if (obj is Range<T> r)
		{
			return Equals(r);
		}
		return false;
	}

	/// <summary>
	/// Returns the hash code for this Range.
	/// </summary>
	public override readonly int GetHashCode()
	{
		return HashCode.Combine(Min, Max);
	}

	/// <summary>
	/// Compares this Range to the specified object.
	/// </summary>
	readonly int IComparable.CompareTo(object? obj)
	{
		return CompareTo((Range<T>)obj);
	}

	/// <summary>
	/// Compares this Range to the specified other Range.
	/// </summary>
	public readonly int CompareTo(Range<T> other)
	{
		int ret = Comparer<T>.Default.Compare(Min, other.Min);
		if (ret != 0)
		{
			return ret;
		}
		return Comparer<T>.Default.Compare(Max, other.Max);
	}

	/// <summary>
	/// Returns the string representation of this Range.
	/// </summary>
	public override readonly string ToString()
	{
		return $"{{Min: {Min}, Max: {Max}}}";
	}

	/// <summary>
	/// Writes this object to the specified ObjectText node.
	/// </summary>
	readonly void IBaseSerializable<ObjectTextSerializer, IOTNode>.WriteTo(ObjectTextSerializer s, IOTNode node, ProgressTracker? progressTracker, MemberInfo? member)
	{
		if (IsRanged && node is OTFieldNode)
		{
			node = OTGroupNode.Replace(node, (string[]?)null, (string[]?)null);
		}
		if (node is OTFieldNode)
		{
			s.Write(node, Min, WriteFlags.None, null, member);
			return;
		}
		if (node is OTListNode l)
		{
			s.WriteToPath(l, "0", Min, WriteFlags.None, null, member);
			s.WriteToPath(l, "1", Max, WriteFlags.None, null, member);
			return;
		}
		if (!(node is OTGroupNode))
		{
			node = OTGroupNode.Replace(node, (string[]?)null, (string[]?)null);
		}
		s.WriteToPath(node, "Min", Min, WriteFlags.None, null, member);
		s.WriteToPath(node, "Max", Max, WriteFlags.None, null, member);
	}

	/// <summary>
	/// Reads this object's content from the specified source object.
	/// </summary>
	void IBaseContentDeserializable<ObjectTextSerializer, IOTNode>.ReadContentFrom(ObjectTextSerializer s, IOTNode source, ProgressTracker? progressTracker, MemberInfo? member)
	{
		if (source is OTFieldNode)
		{
			Min = s.Read<T>(source, ReadFlags.None, null, member);
			Max = Min;
			return;
		}
		if (source is OTListNode l)
		{
			if (l.Count == 2)
			{
				Min = s.ReadFromPath<T>(l, "0", ReadFlags.None, null, member);
				Max = s.ReadFromPath<T>(l, "1", ReadFlags.None, null, member);
				return;
			}
			if (l.Count == 1)
			{
				Min = s.ReadFromPath<T>(l, "0", ReadFlags.None, null, member);
				Max = Min;
				return;
			}
			throw new DeserializeException("List at path " + l.PathAndPosWithFile + " must have either 1 or 2 elements to deserialize a range.");
		}
		if (source is OTGroupNode g)
		{
			T min;
			T max;
			if (s.TryReadFromPath<T>(g, "Value", out var value, ReadFlags.None, null, member))
			{
				Min = value;
				Max = value;
			}
			else if (s.TryReadFromPath<T>(g, "Min", out min, ReadFlags.None, null, member) && s.TryReadFromPath<T>(g, "Max", out max, ReadFlags.None, null, member))
			{
				Min = min;
				Max = max;
			}
			else
			{
				Min = s.Read<T>(source, ReadFlags.None, null, member);
				Max = Min;
			}
			return;
		}
		throw new DeserializeException("Unable to deserialize a Range from ObjectText node at path " + source.PathAndPosWithFile + ".");
	}

	/// <summary>
	/// Implicitly converts a value to a Range object with identical Min and Max bounds.
	/// </summary>
	public static implicit operator Range<T>(T value)
	{
		return new Range<T>(value);
	}

	/// <summary>
	/// Implicitly converts a Range object to a tuple.
	/// </summary>
	public static implicit operator (T Min, T Max)(Range<T> range)
	{
		return (Min: range.Min, Max: range.Max);
	}

	/// <summary>
	/// Implicitly converts a tuple to a Range object.
	/// </summary>
	public static implicit operator Range<T>((T Min, T Max) tuple)
	{
		return new Range<T>(tuple.Min, tuple.Max);
	}

	/// <summary>
	/// Returns the EditorFormFactor which indicates how the GUI created by OnEditorGui should be inserted into its parent GUI.
	/// </summary>
	/// <param name="ef">The EditorFactory making the call.</param>
	/// <param name="member">The MemberInfo for the field or property being edited. May be null if the object being edited isn't from a field or property.</param>
	/// <param name="curPath">The current path of the value being edited. Useful for creating uniquely-named variables.</param>
	/// <param name="flags">Flags indicating what modifications should be allowed on the object.</param>
	readonly EditorFormFactor IEditable.GetEditorFormFactor(EditorFactory ef, MemberInfo? member, string curPath, EditorFlags flags)
	{
		return EditorFormFactor.Inline;
	}

	/// <summary>
	/// Uses the passed QuickGui object to create an editor GUI for this object.
	/// </summary>
	/// <param name="gui">The QuickGui object used to create the GUI.</param>
	/// <param name="ef">The EditorFactory making the call.</param>
	/// <param name="member">The MemberInfo for the field or property being edited. May be null if the object being edited isn't from a field or property.</param>
	/// <param name="curPath">The current path of the value being edited. Useful for creating uniquely-named variables.</param>
	/// <param name="flags">Flags indicating what modifications should be allowed on the object.</param>
	/// <returns>The new object value as edited by the user.</returns>
	object? IEditable.OnEditorGui(QuickGui gui, EditorFactory ef, MemberInfo? member, string curPath, EditorFlags flags)
	{
		using (gui.LayoutRegion(LayoutAlgorithms.StretchLeftToRight, QuickWidgetModifiers.WidgetPadding(0f, 0f), EditorHelpers.ReadOnly(flags)))
		{
			using (gui.LayoutRegion(LayoutAlgorithms.StretchTopToBottom, QuickWidgetModifiers.DisableAutoWidth, QuickWidgetModifiers.PercentileWidth(50f), QuickWidgetModifiers.WidgetPadding(0f, 0f)))
			{
				gui.Label("Min:", QuickWidgetModifiers.Dock(DockMode.Left), QuickWidgetModifiers.Width(36f));
				Min = (T)ef.OnEditorGui(gui, null, Min, curPath);
			}
			using (gui.LayoutRegion(LayoutAlgorithms.StretchTopToBottom, QuickWidgetModifiers.DisableAutoWidth, QuickWidgetModifiers.PercentileWidth(50f), QuickWidgetModifiers.WidgetPadding(0f, 0f)))
			{
				gui.Label("Max:", QuickWidgetModifiers.Dock(DockMode.Left), QuickWidgetModifiers.Width(36f));
				Max = (T)ef.OnEditorGui(gui, null, Max, curPath);
			}
		}
		return this;
	}
}
