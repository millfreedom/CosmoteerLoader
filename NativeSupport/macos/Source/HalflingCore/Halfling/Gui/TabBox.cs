using System;
using Halfling.Geometry;
using Halfling.Graphics.Text;
using Halfling.Gui.Components.Text;
using Halfling.Gui.Components.Toggles;
using Halfling.Serialization;

namespace Halfling.Gui;

/// <summary>
/// A widget that contains, as children, multiple tab boxes that can be toggled between using tab buttons.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
public class TabBox : TabBox<ScrollBox>
{
	/// <summary>
	/// If creating a new TabBox via the default constructor, then its settings will be copied from here.
	/// </summary>
	public new static TabBox Default
	{
		get
		{
			if (field == null)
			{
				field = new TabBox(null);
				field.CopySettingsFrom(LayoutBox.Default);
				field.Children.BorderPadding = new Borders(2f);
				field.TabsListBox.DockMode = DockMode.Top;
				field.TabsListBox.AutoSize.AutoHeightMode = AutoSizeMode.Enable;
				field.TabsListBox.NineSlice.Flags = NineSliceFlags.None;
				field.TabsListBox.Children.LayoutAlgorithm = LayoutAlgorithms.TileTopLeftHorizontalWrap;
				field.TabsListBox.Children.WidgetPadding = new Vector2(2f, 2f);
				field.TabsListBox.Children.BorderPadding = new Borders(2f);
				field.TabsListBox.ScrollBarController.ShowHorizontal = ScrollBarShowMode.Never;
				field.TabsListBox.ScrollBarController.ShowVertical = ScrollBarShowMode.Never;
				field.TabsListBox.HorizontalScrollBar.SelfActive = false;
				field.TabsListBox.VerticalScrollBar.SelfActive = false;
			}
			return field;
		}
		set;
	}

	/// <summary>
	/// By default, the settings for new tab buttons will be copied from here.
	/// </summary>
	public static ListItem DefaultTabButton
	{
		get
		{
			if (field == null)
			{
				field = new ListItem();
				field.AutoSize.AutoWidthMode = AutoSizeMode.Enable;
				field.AutoSize.WidthPadding = 10f;
				field.StateNormalNineSlice.Flags = ~NineSliceFlags.Center;
				field.StateHighlightedNineSlice.Flags = NineSliceFlags.All;
				field.StatePressedNineSlice.Flags = NineSliceFlags.All;
				field.StateDisabledNineSlice.Flags = NineSliceFlags.All;
				field.SelectedNineSlice.CopySettingsFrom(field.StatePressedNineSlice);
				field.SelectedNineSlice.Flags = NineSliceFlags.Left | NineSliceFlags.Top | NineSliceFlags.Right;
				field.StateNormalTextRenderer.HAlignment = HAlignment.Center;
				field.StateHighlightedTextRenderer.HAlignment = HAlignment.Center;
				field.StatePressedTextRenderer.HAlignment = HAlignment.Center;
				field.StateDisabledTextRenderer.HAlignment = HAlignment.Center;
			}
			return field;
		}
		set;
	}

	/// <summary>
	/// By default, the settings for new page scroll boxes will be copied from here.
	/// </summary>
	public static ScrollBox DefaultPageBox
	{
		get
		{
			if (field == null)
			{
				field = new ScrollBox();
				field.PercentileRect = new Rect(0f, 0f, 100f, 100f);
				field.NineSlice.Flags = NineSliceFlags.None;
				field.ScrollBarController.ShowHorizontal = ScrollBarShowMode.Never;
				field.ScrollBarController.ShowVertical = ScrollBarShowMode.Never;
				field.HorizontalScrollBar.SelfActive = false;
				field.VerticalScrollBar.SelfActive = false;
			}
			return field;
		}
		set;
	}

	/// <summary>
	/// Creates a new TabBox.
	/// </summary>
	/// <param name="copySettingsFrom">If not null, copies settings from the specified TabBox.</param>
	public TabBox(TabBox? copySettingsFrom)
		: base(copySettingsFrom)
	{
	}

	/// <summary>
	/// Creates a new TabBox, copying settings from TabBox.Default.
	/// </summary>
	public TabBox()
		: base(Default)
	{
	}

	/// <summary>
	/// Creates a new tab scroll box and corresponding button in this TabBox.
	/// </summary>
	/// <param name="tabText">The text to display on the tab button.</param>
	/// <param name="tabButtonSettings">If not null, the settings for the new tab button will be copied from here. If null, TabBox.DefaultTabButton will be used.</param>
	/// <param name="pageBoxSettings">If not null, the settings for the new tab scroll box will be copied from here. If null, TabBox.DefaultPageBox will be used.</param>
	/// <returns>The new scroll box that is shown when the new tab button is selected.</returns>
	public ScrollBox AddTab(string tabText, ListItem? tabButtonSettings = null, ScrollBox? pageBoxSettings = null)
	{
		ListItem tabButton;
		return AddTab(tabText, out tabButton, tabButtonSettings, pageBoxSettings);
	}

	/// <summary>
	/// Creates a new tab scroll box and corresponding button in this TabBox.
	/// </summary>
	/// <param name="tabText">The text to display on the tab button.</param>
	/// <param name="tabButtonSettings">If not null, the settings for the new tab button will be copied from here. If null, TabBox.DefaultTabButton will be used.</param>
	/// <param name="pageBoxSettings">If not null, the settings for the new tab scroll box will be copied from here. If null, TabBox.DefaultPageBox will be used.</param>
	/// <returns>The new scroll box that is shown when the new tab button is selected.</returns>
	public ScrollBox AddTab(ITextProvider tabText, ListItem? tabButtonSettings = null, ScrollBox? pageBoxSettings = null)
	{
		ListItem tabButton;
		return AddTab(tabText, out tabButton, tabButtonSettings, pageBoxSettings);
	}

	/// <summary>
	/// Creates a new tab scroll box and corresponding button in this TabBox.
	/// </summary>
	/// <param name="tabText">The text to display on the tab button.</param>
	/// <param name="tabButton">The new tab button.</param>
	/// <param name="tabButtonSettings">If not null, the settings for the new tab button will be copied from here. If null, TabBox.DefaultTabButton will be used.</param>
	/// <param name="pageBoxSettings">If not null, the settings for the new tab scroll box will be copied from here. If null, TabBox.DefaultPageBox will be used.</param>
	/// <returns>The new scroll box that is shown when the new tab button is selected.</returns>
	public ScrollBox AddTab(string tabText, out ListItem tabButton, ListItem? tabButtonSettings = null, ScrollBox? pageBoxSettings = null)
	{
		ScrollBox tabBox = new ScrollBox(pageBoxSettings ?? DefaultPageBox);
		AddTab(tabText, tabBox, out tabButton, tabButtonSettings);
		return tabBox;
	}

	/// <summary>
	/// Creates a new tab scroll box and corresponding button in this TabBox.
	/// </summary>
	/// <param name="tabText">The text to display on the tab button.</param>
	/// <param name="tabButton">The new tab button.</param>
	/// <param name="tabButtonSettings">If not null, the settings for the new tab button will be copied from here. If null, TabBox.DefaultTabButton will be used.</param>
	/// <param name="pageBoxSettings">If not null, the settings for the new tab scroll box will be copied from here. If null, TabBox.DefaultPageBox will be used.</param>
	/// <returns>The new scroll box that is shown when the new tab button is selected.</returns>
	public ScrollBox AddTab(ITextProvider tabText, out ListItem tabButton, ListItem? tabButtonSettings = null, ScrollBox? pageBoxSettings = null)
	{
		ScrollBox tabBox = new ScrollBox(pageBoxSettings ?? DefaultPageBox);
		AddTab(tabText, tabBox, out tabButton, tabButtonSettings);
		return tabBox;
	}
}
/// <summary>
/// A widget that contains, as children, multiple tab boxes that can be toggled between using tab buttons.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
public class TabBox<TPage> : LayoutBox<TPage, Widget> where TPage : Widget
{
	/// <summary>
	/// Gets the ListBox that contains the tab buttons.
	/// This property will be copied by the CopySettingsFrom() method by calling its own CopySettingsFrom() method.
	/// </summary>
	[Serialize(Optional = true, ReadContentOnly = true)]
	public ListBox TabsListBox { get; }

	/// <summary>
	/// Creates a new TabBox.
	/// </summary>
	/// <param name="copySettingsFrom">If not null, copies settings from the specified TabBox.</param>
	public TabBox(TabBox<TPage>? copySettingsFrom)
	{
		TabsListBox = new ListBox(null);
		DockedChildren.Add(TabsListBox);
		if (copySettingsFrom != null)
		{
			CopySettingsFrom(copySettingsFrom);
		}
	}

	/// <summary>
	/// Creates a new TabBox.
	/// </summary>
	/// <param name="copySettingsFrom">If not null, copies settings from the specified TabBox.</param>
	public TabBox(TabBox? copySettingsFrom)
		: this((TabBox<TPage>?)null)
	{
		if (copySettingsFrom != null)
		{
			CopySettingsFrom(copySettingsFrom);
		}
	}

	/// <summary>
	/// Creates a new TabBox, copying settings from TabBox.Default.
	/// </summary>
	public TabBox()
		: this(TabBox.Default)
	{
	}

	/// <summary>
	/// Copies settings from the specified TabBox.
	/// All properties that will be copied are documented as such; any other properties will not be copied.
	/// </summary>
	public void CopySettingsFrom(TabBox other)
	{
		if (other == null)
		{
			throw new ArgumentNullException("other");
		}
		DoCopySettingsFrom(base.CopySettingsFrom, other, () =>
		{
			TabsListBox.CopySettingsFrom(other.TabsListBox);
		});
	}

	/// <summary>
	/// Creates a new tab that shows the specified page box.
	/// </summary>
	/// <param name="tabText">The text to display on the tab button.</param>
	/// <param name="pageBox">The ScrollBox that will be displayed when the tab is selected.</param>
	/// <param name="tabButtonSettings">If not null, the settings for the new tab button will be copied from here. If null, TabBox.DefaultTabButton will be used.</param>
	/// <returns>The new scroll box that is shown when the new tab button is selected.</returns>
	public void AddTab(string tabText, TPage pageBox, ListItem? tabButtonSettings = null)
	{
		AddTab(tabText, pageBox, out ListItem _, tabButtonSettings);
	}

	/// <summary>
	/// Creates a new tab that shows the specified page box.
	/// </summary>
	/// <param name="tabText">The text to display on the tab button.</param>
	/// <param name="pageBox">The ScrollBox that will be displayed when the tab is selected.</param>
	/// <param name="tabButtonSettings">If not null, the settings for the new tab button will be copied from here. If null, TabBox.DefaultTabButton will be used.</param>
	/// <returns>The new scroll box that is shown when the new tab button is selected.</returns>
	public void AddTab(ITextProvider tabText, TPage pageBox, ListItem? tabButtonSettings = null)
	{
		AddTab(tabText, pageBox, out ListItem _, tabButtonSettings);
	}

	/// <summary>
	/// Creates a new tab that shows the specified page box.
	/// </summary>
	/// <param name="tabText">The text to display on the tab button.</param>
	/// <param name="pageBox">The ScrollBox that will be displayed when the tab is selected.</param>
	/// <param name="tabButton">The new tab button.</param>
	/// <param name="tabButtonSettings">If not null, the settings for the new tab button will be copied from here. If null, TabBox.DefaultTabButton will be used.</param>
	public void AddTab(string tabText, TPage pageBox, out ListItem tabButton, ListItem? tabButtonSettings = null)
	{
		tabButton = new ListItem(tabButtonSettings ?? TabBox.DefaultTabButton);
		tabButton.Text = tabText;
		TabsListBox.AddChild(tabButton);
		ListBox tabsListBox = TabsListBox;
		if (tabsListBox.SelectedWidget == null)
		{
			SelectableButton selectableButton = (tabsListBox.SelectedWidget = tabButton);
		}
		AddChild(pageBox);
		tabButton.ComponentToggles[pageBox] = new SelectionStateToggle(tabButton.SelectionController, onWhenSelected: true);
	}

	/// <summary>
	/// Creates a new tab that shows the specified page box.
	/// </summary>
	/// <param name="tabText">The text to display on the tab button.</param>
	/// <param name="pageBox">The ScrollBox that will be displayed when the tab is selected.</param>
	/// <param name="tabButton">The new tab button.</param>
	/// <param name="tabButtonSettings">If not null, the settings for the new tab button will be copied from here. If null, TabBox.DefaultTabButton will be used.</param>
	public void AddTab(ITextProvider tabText, TPage pageBox, out ListItem tabButton, ListItem? tabButtonSettings = null)
	{
		tabButton = new ListItem(tabButtonSettings ?? TabBox.DefaultTabButton);
		tabButton.TextProvider = tabText;
		TabsListBox.AddChild(tabButton);
		ListBox tabsListBox = TabsListBox;
		if (tabsListBox.SelectedWidget == null)
		{
			SelectableButton selectableButton = (tabsListBox.SelectedWidget = tabButton);
		}
		AddChild(pageBox);
		tabButton.ComponentToggles[pageBox] = new SelectionStateToggle(tabButton.SelectionController, onWhenSelected: true);
	}

	/// <summary>
	/// Adds a tab that shows the specified page box.
	/// </summary>
	/// <param name="tabButton">The new tab button.</param>
	/// <param name="pageBox">The ScrollBox that will be displayed when the tab is selected.</param>
	public void AddTab(ListItem tabButton, TPage pageBox)
	{
		TabsListBox.AddChild(tabButton);
		ListBox tabsListBox = TabsListBox;
		if (tabsListBox.SelectedWidget == null)
		{
			SelectableButton selectableButton = (tabsListBox.SelectedWidget = tabButton);
		}
		AddChild(pageBox);
		tabButton.ComponentToggles[pageBox] = new SelectionStateToggle(tabButton.SelectionController, onWhenSelected: true);
	}
}
