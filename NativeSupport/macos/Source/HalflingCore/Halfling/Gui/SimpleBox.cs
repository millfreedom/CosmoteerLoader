using System;
using Halfling.Gui.Components.AutoSizing;
using Halfling.Gui.Components.Children;
using Halfling.Gui.Components.Masking;
using Halfling.Serialization;

namespace Halfling.Gui;

/// <summary>
/// A widget that contains some number of child widgets.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
public class SimpleBox : SimpleBox<Widget>
{
	/// <summary>
	/// If creating a new SimpleBox via the default constructor, then its settings will be copied from here.
	/// </summary>
	public new static SimpleBox Default
	{
		get
		{
			if (field == null)
			{
				field = new SimpleBox(null);
				field.CopySettingsFrom(StaticWidget.Default);
			}
			return field;
		}
		set;
	}

	/// <summary>
	/// Creates a new SimpleBox.
	/// </summary>
	/// <param name="copySettingsFrom">If not null, copies settings from the specified SimpleBox</param>
	public SimpleBox(SimpleBox? copySettingsFrom)
		: base(copySettingsFrom)
	{
	}

	/// <summary>
	/// Creates a new SimpleBox, copying settings from SimpleBox.Default.
	/// </summary>
	public SimpleBox()
		: base(Default)
	{
	}
}
/// <summary>
/// A widget that contains some number of child widgets.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
public class SimpleBox<TChild> : StaticWidget where TChild : class, IChildWidget
{
	/// <summary>
	/// Gets the children of this widget.
	/// This property will be copied by the CopySettingsFrom() method by calling its own CopySettingsFrom() method.
	/// The children themselves will NOT be copied.
	/// </summary>
	[Serialize(Optional = true, ReadContentOnly = true)]
	public WidgetChildren<TChild> Children { get; }

	/// <summary>
	/// Gets the component that masks the rendering of child components.
	/// This property will be copied by the CopySettingsFrom() method by calling its own CopySettingsFrom() method.
	/// </summary>
	[Serialize(Optional = true, ReadContentOnly = true)]
	public NineSlicedMask ChildMask { get; }

	/// <summary>
	/// Creates a new SimpleBox.
	/// </summary>
	/// <param name="copySettingsFrom">If not null, copies settings from the specified SimpleBox</param>
	public SimpleBox(SimpleBox<TChild>? copySettingsFrom)
		: base(null)
	{
		Children = new WidgetChildren<TChild>(NineSlice);
		Components.Add(Children);
		ChildMask = new NineSlicedMask(NineSlice);
		ChildMask.SelfActive = false;
		AddMask(ChildMask, Children);
		AutoSize.DesiredSizeProvider = new DesiredSizeMultiProvider(DesiredSizeMultiOperation.Add, NineSlice, Children);
		if (copySettingsFrom != null)
		{
			CopySettingsFrom(copySettingsFrom);
		}
	}

	/// <summary>
	/// Creates a new SimpleBox.
	/// </summary>
	/// <param name="copySettingsFrom">If not null, copies settings from the specified SimpleBox</param>
	public SimpleBox(SimpleBox? copySettingsFrom)
		: this((SimpleBox<TChild>?)null)
	{
		if (copySettingsFrom != null)
		{
			CopySettingsFrom(copySettingsFrom);
		}
	}

	/// <summary>
	/// Creates a new SimpleBox, copying settings from SimpleBox.Default.
	/// </summary>
	public SimpleBox()
		: this(SimpleBox.Default)
	{
	}

	/// <summary>
	/// Copies settings from the specified SimpleBox.
	/// All properties that will be copied are documented as such; any other properties will not be copied.
	/// </summary>
	public void CopySettingsFrom<T>(SimpleBox<T> other) where T : class, IChildWidget
	{
		if (other == null)
		{
			throw new ArgumentNullException("other");
		}
		DoCopySettingsFrom(base.CopySettingsFrom, other, () =>
		{
			Children.CopySettingsFrom(other.Children);
			ChildMask.CopySettingsFrom(other.ChildMask);
		});
	}

	/// <summary>
	/// Adds the specified child to this SimpleBox.
	/// This is a simple shortcut method for Children.Add.
	/// For more advanced adding, removing, and ordering of children, using the Children collection.
	/// </summary>
	public void AddChild(TChild child)
	{
		Children.Add(child);
	}
}
