using System;
using Halfling.Events;
using Halfling.Geometry;
using Halfling.Gui.Components.Children;
using Halfling.Gui.Components.Selection;
using Halfling.Gui.Components.Text;
using Halfling.Gui.Components.Toggles;
using Halfling.Serialization;

namespace Halfling.Gui;

/// <summary>
/// A single selectable item in a tree view that can contain multiple collapsable sub-items.
/// </summary>
public class TreeItem : TreeItem<TreeItem>
{
	/// <summary>
	/// If creating a new TreeItem via the default constructor, then its settings will be copied from here.
	/// </summary>
	public new static TreeItem Default
	{
		get
		{
			if (field == null)
			{
				field = new TreeItem(null);
				field.CopySettingsFrom(LayoutBox.Default);
				field.NineSlice.Flags = NineSliceFlags.None;
				field.AutoSize.AutoHeightMode = AutoSizeMode.Enable;
				field.Children.LayoutAlgorithm = LayoutAlgorithms.StretchTopToBottom;
				field.Children.BorderPadding = new Borders(14f, 0f, 0f, 0f);
				field.ItemBox.CopySettingsFrom(LayoutBox.Default);
				field.ItemBox.Height = 28f;
				field.ItemBox.DockMode = DockMode.Top;
				field.ItemBox.NineSlice.Flags = NineSliceFlags.None;
				field.ShowToggle.CopySettingsFrom(ToggleButton.DefaultCheck);
				field.ShowToggle.DockMode = DockMode.Left;
				field.ShowToggle.Width = 28f;
				field.ShowToggle.SelfInputActive = false;
				field.ShowToggle.SelectedNineSlice.CenterSprite.CopyFrom(DefaultResources.ArrowDown);
				field.ShowToggle.SelectedDisabledNineSlice.CenterSprite.CopyFrom(null);
				field.ShowToggle.DeselectedNineSlice.CenterSprite.CopyFrom(DefaultResources.ArrowRight);
				field.ShowToggle.DeselectedDisabledNineSlice.CenterSprite.CopyFrom(null);
				field.Item.CopySettingsFrom(ListItem.Default);
				field.Item.PercentileRect = new Rect(0f, 0f, 100f, 100f);
			}
			return field;
		}
		set;
	}

	/// <summary>
	/// Creates a new TreeItem.
	/// </summary>
	/// <param name="copySettingsFrom">If not null, copies settings from the specified TreeItem.</param>
	public TreeItem(TreeItem? copySettingsFrom)
		: base(copySettingsFrom)
	{
	}

	/// <summary>
	/// Creates a new TreeItem, copying settings from TreeItem.Default.
	/// </summary>
	public TreeItem()
		: base(Default)
	{
	}
}
/// <summary>
/// A single selectable item in a tree view that can contain multiple collapsable sub-items.
/// </summary>
public class TreeItem<TChild> : LayoutBox<TChild, Widget>, ISelectableWidget, IModifiableTextProvider, ITextProvider where TChild : Widget
{
	/// <summary>
	/// Gets the LayoutBox that contains the Item and ShowToggle.
	/// This property will be copied by the CopySettingsFrom() method by calling its own CopySettingsFrom() method.
	/// </summary>
	[Serialize(Optional = true, ReadContentOnly = true)]
	public LayoutBox ItemBox { get; }

	/// <summary>
	/// Gets the ToggleButton that is pressed to show and hide the sub-items.
	/// This property will be copied by the CopySettingsFrom() method by calling its own CopySettingsFrom() method.
	/// </summary>
	[Serialize(Optional = true, ReadContentOnly = true)]
	public ToggleButton ShowToggle { get; }

	/// <summary>
	/// Gets the ListItem showing the text of this TreeItem and that can be clicked to select it.
	/// This property will be copied by the CopySettingsFrom() method by calling its own CopySettingsFrom() method.
	/// </summary>
	[Serialize(Optional = true, ReadContentOnly = true)]
	public ListItem Item { get; }

	/// <summary>
	/// Gets or sets whether this Widget is currently selected.
	/// This property is a simple shortcut for Item.IsSelected.
	/// </summary>
	[Serialize(Optional = true)]
	public bool IsSelected
	{
		get
		{
			return Item.IsSelected;
		}
		set
		{
			Item.IsSelected = value;
		}
	}

	/// <summary>
	/// Gets or sets the text displayed on this TreeItem.
	/// This property is a simple shortcut for Item.Text.
	/// This property will be copied by the CopySettingsFrom() method.
	/// </summary>
	[Serialize(Optional = true)]
	public string Text
	{
		get
		{
			return Item.Text;
		}
		set
		{
			Item.Text = value;
		}
	}

	/// <summary>
	/// Gets or sets an ITextProvider object that, if not null, will keep this Button's Text property updated to match the ITextProvider.
	/// This property will be copied by the CopySettingsFrom() method.
	/// </summary>
	[Serialize(Optional = true)]
	public ITextProvider? TextProvider
	{
		get
		{
			return Item.TextProvider;
		}
		set
		{
			Item.TextProvider = value;
		}
	}

	/// <summary>
	/// Gets or sets whether the ShowToggle's SelfInputActive status will be handled manually instead of being dependent on the presence of child items.
	/// This property will be copied by the CopySettingsFrom() method.
	/// </summary>
	[Serialize(Optional = true)]
	public bool ManualShowToggle { get; set; }

	/// <summary>
	/// Sets the ISelectionManager object that is used to manage the selection state of the attached Widget.
	/// If null, then the selection state of the Widget will be managed by itself.
	/// </summary>
	ISelectionManager? ISelectableWidget.SelectionManager
	{
		set
		{
			Item.SelectionController.SelectionManager = value;
			foreach (TChild child in Children)
			{
				if (child is ISelectableWidget sw)
				{
					sw.SelectionManager = value;
				}
			}
		}
	}

	/// <summary>
	/// Invoked when this Widget has been selected.
	/// This is a simple shortcut event for Item.SelectionController.Selected.
	/// </summary>
	public event EventHandler<EventArgs> Selected
	{
		add
		{
			Item.SelectionController.Selected += value;
		}
		remove
		{
			Item.SelectionController.Selected -= value;
		}
	}

	/// <summary>
	/// Invoked when this Widget has been deselected.
	/// This is a simple shortcut event for Item.SelectionController.Deselected.
	/// </summary>
	public event EventHandler<EventArgs> Deselected
	{
		add
		{
			Item.SelectionController.Deselected += value;
		}
		remove
		{
			Item.SelectionController.Deselected -= value;
		}
	}

	/// <summary>
	/// Invoked when the value of the Text property has changed.
	/// </summary>
	event EventHandler<ValueChangedEventArgs<string>> ITextProvider.TextChanged
	{
		add
		{
			Item.TextChanged += value;
		}
		remove
		{
			Item.TextChanged -= value;
		}
	}

	/// <summary>
	/// Creates a new TreeItem.
	/// </summary>
	/// <param name="copySettingsFrom">If not null, copies settings from the specified TreeItem.</param>
	public TreeItem(TreeItem? copySettingsFrom)
		: base((LayoutBox<TChild, Widget>?)null)
	{
		ItemBox = new LayoutBox(null);
		DockedChildren.Add(ItemBox);
		ShowToggle = new ToggleButton(null);
		ItemBox.DockedChildren.Add(ShowToggle);
		Item = new ListItem(null);
		ItemBox.AddChild(Item);
		Item.Components.Remove(Item.SelectionController);
		Components.Add(Item.SelectionController);
		Children.ChildAdded += OnChildAdded;
		Children.ChildRemoved += OnChildRemoved;
		ComponentToggles[Children] = new SelectionStateToggle(ShowToggle.SelectionController, onWhenSelected: true);
		if (copySettingsFrom != null)
		{
			CopySettingsFrom(copySettingsFrom);
		}
	}

	/// <summary>
	/// Creates a new TreeItem, copying settings from TreeItem.Default.
	/// </summary>
	public TreeItem()
		: this(TreeItem.Default)
	{
	}

	/// <summary>
	/// Copies settings from the specified TreeItem.
	/// All properties that will be copied are documented as such; any other properties will not be copied.
	/// </summary>
	public void CopySettingsFrom<T>(TreeItem<T> other) where T : Widget, ISelectableWidget
	{
		if (other == null)
		{
			throw new ArgumentNullException("other");
		}
		DoCopySettingsFrom(base.CopySettingsFrom, other, () =>
		{
			ItemBox.CopySettingsFrom(other.ItemBox);
			ShowToggle.CopySettingsFrom(other.ShowToggle);
			Item.CopySettingsFrom(other.Item);
			ManualShowToggle = other.ManualShowToggle;
		});
	}

	/// <summary>
	/// Called when a child has been added to this ListBox.
	/// </summary>
	private void OnChildAdded(object? sender, ChildEventArgs<TChild> e)
	{
		if (e.Child is ISelectableWidget sw)
		{
			sw.SelectionManager = Item.SelectionController.SelectionManager;
		}
		if (!ManualShowToggle)
		{
			ShowToggle.SelfInputActive = Children.Count > 0;
		}
	}

	/// <summary>
	/// Called when a child has been removed from this ListBox.
	/// </summary>
	private void OnChildRemoved(object? sender, ChildEventArgs<TChild> e)
	{
		if (e.Child is ISelectableWidget sw)
		{
			Item.SelectionController.SelectionManager?.DeselectWidget(e.Child);
			sw.SelectionManager = null;
		}
		if (!ManualShowToggle)
		{
			ShowToggle.SelfInputActive = Children.Count > 0;
		}
	}
}
