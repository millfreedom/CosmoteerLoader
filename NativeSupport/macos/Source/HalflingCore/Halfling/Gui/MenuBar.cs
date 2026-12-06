using System;
using Halfling.Gui.Components.AutoSizing;
using Halfling.Gui.Components.Children;
using Halfling.Gui.Components.Text;
using Halfling.Gui.Quick.Components;
using Halfling.Serialization;

namespace Halfling.Gui;

/// <summary>
/// A bar intended to be docked to the top of the window that contains a number of menu categories.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
public class MenuBar : StaticWidget
{
	/// <summary>
	/// If creating a new Menubar via the default constructor, then its settings will be copied from here.
	/// </summary>
	public new static MenuBar Default
	{
		get
		{
			if (field == null)
			{
				field = new MenuBar(null);
				field.CopySettingsFrom(StaticWidget.Default);
				field.DockMode = DockMode.Top;
				field.Height = 24f;
				field.NineSlice.Flags = NineSliceFlags.Center;
				field.Children.LayoutAlgorithm = LayoutAlgorithms.StretchLeftToRight;
				field.Children.CullChildren = true;
				field.Children.ClipChildren = true;
			}
			return field;
		}
		set;
	}

	/// <summary>
	/// Gets the children of this widget and options for controlling their automatic layout.
	/// This property will be copied by the CopySettingsFrom() method by calling its own CopySettingsFrom() method.
	/// The children themselves will NOT be copied.
	/// </summary>
	[Serialize(Optional = true, ReadContentOnly = true)]
	public WidgetLayoutChildren<Widget> Children { get; }

	/// <summary>
	/// Creates a new MenuBar.
	/// </summary>
	/// <param name="copySettingsFrom">If not null, copies settings from the specified MenuBar.</param>
	public MenuBar(MenuBar? copySettingsFrom)
		: base(null)
	{
		Children = new WidgetLayoutChildren<Widget>(NineSlice);
		Components.Add(Children);
		AutoSize.DesiredSizeProvider = new DesiredSizeMultiProvider(DesiredSizeMultiOperation.Add, NineSlice, Children);
		if (copySettingsFrom != null)
		{
			CopySettingsFrom(copySettingsFrom);
		}
	}

	/// <summary>
	/// Creates a new MenuBar, copying settings from MenuBar&lt;TChild&gt;.Default.
	/// </summary>
	public MenuBar()
		: this(Default)
	{
	}

	/// <summary>
	/// Copies settings from the specified MenuBar.
	/// All properties that will be copied are documented as such; any other properties will not be copied.
	/// </summary>
	public void CopySettingsFrom(MenuBar other)
	{
		if (other == null)
		{
			throw new ArgumentNullException("other");
		}
		DoCopySettingsFrom(base.CopySettingsFrom, other, () =>
		{
			Children.CopySettingsFrom(other.Children);
		});
	}

	/// <summary>
	/// Adds a new MenuCategory to this MenuBar with the specified name text.
	/// </summary>
	public MenuCategory AddCategory(string name)
	{
		MenuCategory category = new MenuCategory();
		category.Text = name;
		Children.Add(category);
		return category;
	}

	/// <summary>
	/// Adds a new MenuCategory to this MenuBar with the specified name text.
	/// </summary>
	public MenuCategory AddCategory(ITextProvider name)
	{
		MenuCategory category = new MenuCategory();
		category.TextProvider = name;
		Children.Add(category);
		return category;
	}

	/// <summary>
	/// Adds a new MenuCategory to this MenuBar that uses the specified callback to declare a quick-mode user interface.
	/// </summary>
	public void AddQuickCategory(string name, QuickGuiCallback onQuickGui)
	{
		MenuCategory category = AddCategory(name);
		QuickWidgetManager qwm = new QuickWidgetManager(onQuickGui, category.MenuBox);
		category.MenuBox.Components.Add(qwm);
	}

	/// <summary>
	/// Adds a new MenuCategory to this MenuBar that uses the specified callback to declare a quick-mode user interface.
	/// </summary>
	public void AddQuickCategory(ITextProvider name, QuickGuiCallback onQuickGui)
	{
		MenuCategory category = AddCategory(name);
		QuickWidgetManager qwm = new QuickWidgetManager(onQuickGui, category.MenuBox);
		category.MenuBox.Components.Add(qwm);
	}
}
