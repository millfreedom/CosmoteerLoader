using System;
using System.Collections.Generic;
using System.Reflection;
using Halfling;
using Halfling.Developer.Editing;
using Halfling.Graphics;
using Halfling.Gui.Quick;
using Halfling.Logging;
using Halfling.Serialization;

namespace Cosmoteer.Generators.Planets;

/// <summary>
/// Stores a sequence of colors at specific intervals and interpolates between them.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[ReflectiveEditing(Explicit = true)]
internal class ColorRamp : IEditable
{
	/// <summary>
	/// A single color and associated information within a ColorRamp.
	/// </summary>
	[ReflectiveSerialization(Explicit = true)]
	[ReflectiveEditing(Explicit = true)]
	public class ColorRampEntries : IEquatable<ColorRampEntries>, IComparable<ColorRampEntries>, IEditable
	{
		[Serialize]
		[Editable]
		public float Pos = 1f;

		[Serialize]
		[Editable]
		public IntColor Color = IntColor.White;

		[Serialize(Optional = true)]
		[Editable]
		public int Segments;

		public ColorRampEntries()
		{
		}

		public ColorRampEntries(IntColor color, float pos, int segments)
		{
			Color = color;
			Pos = pos;
			Segments = segments;
		}

		public bool Equals(ColorRampEntries? other)
		{
			if ((object)other == null)
			{
				return false;
			}
			if ((object)this == other)
			{
				return true;
			}
			if (Pos.Equals(other.Pos) && Color.Equals(other.Color))
			{
				return Segments == other.Segments;
			}
			return false;
		}

		public override bool Equals(object? obj)
		{
			if (obj is ColorRampEntries other)
			{
				return Equals(other);
			}
			return false;
		}

		public override int GetHashCode()
		{
			int hashCode = Pos.GetHashCode();
			hashCode = (hashCode * 397) ^ Color.GetHashCode();
			return (hashCode * 397) ^ Segments;
		}

		public static bool operator ==(ColorRampEntries left, ColorRampEntries right)
		{
			return object.Equals(left, right);
		}

		public static bool operator !=(ColorRampEntries left, ColorRampEntries right)
		{
			return !object.Equals(left, right);
		}

		public int CompareTo(ColorRampEntries? other)
		{
			if ((object)other == null)
			{
				return 1;
			}
			return Pos.CompareTo(other.Pos);
		}

		EditorFormFactor IEditable.GetEditorFormFactor(EditorFactory ef, MemberInfo? member, string curPath, EditorFlags flags)
		{
			return EditorFormFactor.Inline;
		}

		object? IEditable.OnEditorGui(QuickGui gui, EditorFactory ef, MemberInfo? member, string curPath, EditorFlags flags)
		{
			return ef.OnEditorGui(gui, member, this, curPath, flags, skipCustomEditor: false, skipSelfEditor: true);
		}
	}

	[Serialize]
	[Editable]
	public List<ColorRampEntries> Colors = new List<ColorRampEntries>
	{
		new ColorRampEntries(IntColor.Blue, -1f, 0),
		new ColorRampEntries(IntColor.Green, 1f, 0)
	};

	/// <summary>
	/// Returns the color that corresponds with the specified value according to this ramp.
	/// </summary>
	public IntColor GetColor(float value)
	{
		if (Colors.Count == 0)
		{
			return IntColor.Zero;
		}
		ColorRampEntries first = Colors[0];
		if (value <= first.Pos)
		{
			return first.Color;
		}
		List<ColorRampEntries> colors = Colors;
		ColorRampEntries last = colors[colors.Count - 1];
		if (value >= last.Pos)
		{
			return last.Color;
		}
		for (int i = 0; i < Colors.Count - 1; i++)
		{
			first = Colors[i];
			last = Colors[i + 1];
			if (value <= last.Pos)
			{
				float t = Mathx.InverseLerp(first.Pos, last.Pos, value);
				if (first.Segments != 0)
				{
					t = (float)(int)(t * (float)first.Segments) / (float)first.Segments;
				}
				return IntColor.Lerp(first.Color, last.Color, t);
			}
		}
		Logger.Log("Value: " + value);
		Logger.Log("Color Positions:");
		foreach (ColorRampEntries cre in Colors)
		{
			Logger.Log("\t" + cre.Pos);
		}
		throw new Exception("Internal error.");
	}

	EditorFormFactor IEditable.GetEditorFormFactor(EditorFactory ef, MemberInfo? member, string curPath, EditorFlags flags)
	{
		return EditorFormFactor.ExpandableBelowOrPopout;
	}

	object? IEditable.OnEditorGui(QuickGui gui, EditorFactory ef, MemberInfo? member, string curPath, EditorFlags flags)
	{
		Colors = (List<ColorRampEntries>)ef.OnEditorGui(gui, member, Colors, curPath, flags);
		if (!App.Mouse.LeftButton && ((IQuickGui)gui).Phase == QuickGuiPhase.Output)
		{
			Colors.Sort();
		}
		return this;
	}
}
