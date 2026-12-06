using System;
using Halfling.Gui.Components.AutoSizing;
using Halfling.Gui.Components.Children;
using Halfling.Gui.Components.Masking;
using Halfling.Serialization;

namespace Halfling.Gui;

/// <summary>
/// A widget that contains some number of child widgets and possesses the
/// capability of automatically arranging those widgets according to a desired mode.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
public class LayoutBox : LayoutBox<Widget, Widget>
{
	/// <summary>
	/// If creating a new LayoutBox via the default constructor, then its settings will be copied from here.
	/// </summary>
	public new static LayoutBox Default
	{
		get
		{
			if (field == null)
			{
				field = new LayoutBox(null);
				field.CopySettingsFrom(StaticWidget.Default);
				field.DockedChildren.CullChildren = true;
				field.DockedChildren.ClipChildren = true;
				field.Children.CullChildren = true;
				field.Children.ClipChildren = true;
			}
			return field;
		}
		set;
	}

	/// <summary>
	/// Creates a new LayoutBox.
	/// </summary>
	/// <param name="copySettingsFrom">If not null, copies settings from the specified LayoutBox.</param>
	public LayoutBox(LayoutBox? copySettingsFrom)
		: base(copySettingsFrom)
	{
	}

	/// <summary>
	/// Creates a new LayoutBox, copying settings from LayoutBox.Default.
	/// </summary>
	public LayoutBox()
		: base(Default)
	{
	}
}
/// <summary>
/// A widget that contains some number of child widgets and possesses the
/// capability of automatically arranging those widgets according to a desired mode.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
public class LayoutBox<TChild, TDockedChild> : StaticWidget where TChild : Widget where TDockedChild : Widget
{
	/// <summary>
	/// Gets the children docked to the edges of this widget.
	/// The remaining area will be used by the widgets in the Children collection.
	/// This property will be copied by the CopySettingsFrom() method by calling its own CopySettingsFrom() method.
	/// The children themselves will NOT be copied.
	/// </summary>
	[Serialize(Optional = true, ReadContentOnly = true)]
	public WidgetDockedChildren<TDockedChild> DockedChildren { get; }

	/// <summary>
	/// Gets the children of this widget and options for controlling their automatic layout.
	/// This property will be copied by the CopySettingsFrom() method by calling its own CopySettingsFrom() method.
	/// The children themselves will NOT be copied.
	/// </summary>
	[Serialize(Optional = true, ReadContentOnly = true)]
	public WidgetLayoutChildren<TChild> Children { get; }

	/// <summary>
	/// Gets the component that masks the rendering of child components.
	/// This property will be copied by the CopySettingsFrom() method by calling its own CopySettingsFrom() method.
	/// </summary>
	[Serialize(Optional = true, ReadContentOnly = true)]
	public NineSlicedMask ChildMask { get; }

	/// <summary>
	/// Creates a new LayoutBox.
	/// </summary>
	/// <param name="copySettingsFrom">If not null, copies settings from the specified LayoutBox.</param>
	public LayoutBox(LayoutBox<TChild, TDockedChild>? copySettingsFrom)
		: base(null)
	{
		DockedChildren = new WidgetDockedChildren<TDockedChild>(NineSlice);
		Components.Add(DockedChildren);
		Children = new WidgetLayoutChildren<TChild>(DockedChildren);
		Components.Add(Children);
		ChildMask = new NineSlicedMask(NineSlice);
		ChildMask.SelfActive = false;
		AddMask(ChildMask, DockedChildren, Children);
		AutoSize.DesiredSizeProvider = new DesiredSizeMultiProvider(DesiredSizeMultiOperation.Add, NineSlice, DockedChildren, Children);
		if (copySettingsFrom != null)
		{
			CopySettingsFrom(copySettingsFrom);
		}
	}

	/// <summary>
	/// Creates a new LayoutBox.
	/// </summary>
	/// <param name="copySettingsFrom">If not null, copies settings from the specified LayoutBox.</param>
	public LayoutBox(LayoutBox? copySettingsFrom)
		: this((LayoutBox<TChild, TDockedChild>?)null)
	{
		if (copySettingsFrom != null)
		{
			CopySettingsFrom(copySettingsFrom);
		}
	}

	/// <summary>
	/// Creates a new LayoutBox, copying settings from LayoutBox.Default.
	/// </summary>
	public LayoutBox()
		: this(LayoutBox.Default)
	{
	}

	/// <summary>
	/// Copies settings from the specified LayoutBox.
	/// All properties that will be copied are documented as such; any other properties will not be copied.
	/// </summary>
	public void CopySettingsFrom<T, S>(LayoutBox<T, S> other) where T : Widget where S : Widget
	{
		if (other == null)
		{
			throw new ArgumentNullException("other");
		}
		DoCopySettingsFrom(base.CopySettingsFrom, other, () =>
		{
			DockedChildren.CopySettingsFrom(other.DockedChildren);
			Children.CopySettingsFrom(other.Children);
			ChildMask.CopySettingsFrom(other.ChildMask);
		});
	}

	/// <summary>
	/// Adds the specified child to this LayoutBox.
	/// This is a simple shortcut method for Children.Add.
	/// For more advanced adding, removing, and ordering of children, using the Children collection.
	/// </summary>
	public void AddChild(TChild child)
	{
		Children.Add(child);
	}
}
