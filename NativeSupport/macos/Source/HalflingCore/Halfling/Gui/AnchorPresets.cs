using System;
using System.Reflection;
using Halfling.Geometry;
using Halfling.ObjectText;
using Halfling.Serialization;
using Halfling.Serialization.Base;
using Halfling.Serialization.ObjectText;

namespace Halfling.Gui;

/// <summary>
/// Contains a handful of pre-defined values usable with the Widget.AnchorRect property.
/// </summary>
public static class AnchorPresets
{
	/// <summary>
	/// Serializes and deserializes a Rect by allowing an AnchorPreset to be specified.
	/// </summary>
	public class Serializer : IObjectTextSerializer, IBaseSerializer<ObjectTextSerializer, IOTNode>, IObjectTextDeserializer, IBaseDeserializer<ObjectTextSerializer, IOTNode>
	{
		public bool CanWrite(Type type)
		{
			return type == typeof(Rect);
		}

		public void Write(ObjectTextSerializer s, IOTNode dest, object? obj, Type type, ProgressTracker? progressTracker, MemberInfo? member)
		{
			Rect r = (Rect)obj;
			FieldInfo[] fields = typeof(AnchorPresets).GetFields(BindingFlags.Static | BindingFlags.Public);
			foreach (FieldInfo fi in fields)
			{
				if (r.Equals((Rect)fi.GetValue(null)))
				{
					s.Write(dest, fi.Name, WriteFlags.None, null, member);
					return;
				}
			}
			s.Write(dest, obj);
		}

		public bool CanRead(Type type)
		{
			return type == typeof(Rect);
		}

		public object? Read(ObjectTextSerializer s, IOTNode source, Type type, ProgressTracker? progressTracker, MemberInfo? member)
		{
			if (source is OTFieldNode f)
			{
				string name = s.Read<string>(f, ReadFlags.None, null, member);
				FieldInfo fi = typeof(AnchorPresets).GetField(name, BindingFlags.Static | BindingFlags.Public) ?? throw new DeserializeException("Cannot parse anchor preset named '" + name + "'.");
				return fi.GetValue(null);
			}
			return s.Read<Rect>(source);
		}
	}

	/// <summary>
	/// The widget is anchored to the top-left corner of its parent.
	/// </summary>
	public static readonly Rect TopLeft = new Rect(0f, 0f, 0f, 0f);

	/// <summary>
	/// The widget is anchored to the center of the top edge of its parent.
	/// </summary>
	public static readonly Rect TopCenter = new Rect(0.5f, 0f, 0f, 0f);

	/// <summary>
	/// The widget is anchored to the top-right corner of its parent.
	/// </summary>
	public static readonly Rect TopRight = new Rect(1f, 0f, 0f, 0f);

	/// <summary>
	/// The widget is anchored to the center of the left edge of its parent.
	/// </summary>
	public static readonly Rect LeftCenter = new Rect(0f, 0.5f, 0f, 0f);

	/// <summary>
	/// The widget is anchored to the center of its parent.
	/// </summary>
	public static readonly Rect Center = new Rect(0.5f, 0.5f, 0f, 0f);

	/// <summary>
	/// The widget is anchored to the center of the right edge of its parent.
	/// </summary>
	public static readonly Rect RightCenter = new Rect(1f, 0.5f, 0f, 0f);

	/// <summary>
	/// The widget is anchored to the bottom-left corner of its parent.
	/// </summary>
	public static readonly Rect BottomLeft = new Rect(0f, 1f, 0f, 0f);

	/// <summary>
	/// The widget is anchored to the center of the bottom edge of its parent.
	/// </summary>
	public static readonly Rect BottomCenter = new Rect(0.5f, 1f, 0f, 0f);

	/// <summary>
	/// The widget is anchored to the bottom-right corner of its parent.
	/// </summary>
	public static readonly Rect BottomRight = new Rect(1f, 1f, 0f, 0f);

	/// <summary>
	/// The widget is anchored to the left edge of its parent, and its height is stretched to be relative to the height of its OTParentNode.
	/// </summary>
	public static readonly Rect LeftStretch = new Rect(0f, 0f, 0f, 1f);

	/// <summary>
	/// The widget is anchored to the right edge of its parent, and its height is stretched to be relative to the height of its OTParentNode.
	/// </summary>
	public static readonly Rect RightStretch = new Rect(1f, 0f, 0f, 1f);

	/// <summary>
	/// The widget is anchored to the top edge of its parent, and its width is stretched to be relative to the width of its OTParentNode.
	/// </summary>
	public static readonly Rect TopStretch = new Rect(0f, 0f, 1f, 0f);

	/// <summary>
	/// The widget is anchored to the bottom edge of its parent, and its width is stretched to be relative to the width of its OTParentNode.
	/// </summary>
	public static readonly Rect BottomStretch = new Rect(0f, 1f, 1f, 0f);

	/// <summary>
	/// The widget's width and height are stretched to be relative to the width and height of its parent.
	/// </summary>
	public static readonly Rect Fill = new Rect(0f, 0f, 1f, 1f);
}
