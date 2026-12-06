using System;
using System.Linq;
using System.Text;
using Halfling.Events;
using Halfling.Gui.Components.Hierarchy;
using Halfling.Gui.Components.Selection;
using Halfling.Gui.Components.Text;
using Halfling.Serialization;

namespace Halfling.Gui;

/// <summary>
/// A list box that is accessed by clicking on a button. The list box is displayed underneath the button as a "drop down".
/// </summary>
[ReflectiveSerialization(Explicit = true)]
public class DropList : DropList<SelectableButton>
{
	/// <summary>
	/// If creating a DropList via the default constructor, then its settings will be copied from here.
	/// </summary>
	public new static DropList Default
	{
		get
		{
			if (field == null)
			{
				field = new DropList(null);
				field.CopySettingsFrom(DropButton.Default);
				field.ListBox.CopySettingsFrom(Halfling.Gui.ListBox.Default);
				field.ListBox.AutoSize.AutoHeightMode = AutoSizeMode.Enable;
				field.ListBox.SelfActive = false;
				field.MatchTextToSelection = true;
				field.HideListWhenSelected = true;
				field.AutoCenterOnSelected = true;
			}
			return field;
		}
		set;
	}

	/// <summary>
	/// Creates a new DropList.
	/// </summary>
	/// <param name="copySettingsFrom">If not null, copies settings from the specified DropList.</param>
	public DropList(DropList? copySettingsFrom)
		: base(copySettingsFrom)
	{
	}

	/// <summary>
	/// Creates a new DropList, copying settings from DropList.Default.
	/// </summary>
	public DropList()
		: base(Default)
	{
	}
}
/// <summary>
/// A list box that is accessed by clicking on a button. The list box is displayed underneath the button as a "drop down".
/// </summary>
[ReflectiveSerialization(Explicit = true)]
public class DropList<TChild> : DropButton, ListBox<TChild>.IHasListBox where TChild : Widget, ISelectableWidget
{
	/// <summary>
	/// Gets the ListBox widget that is shown underneath the button when the button is clicked.
	/// This property will be copied by the CopySettingsFrom() method by calling its own CopySettingsFrom() method.
	/// </summary>
	[Serialize(Optional = true, ReadContentOnly = true)]
	public ListBox<TChild> ListBox { get; }

	/// <summary>
	/// Gets or sets whether the text of the Button will be automatically set to match the text of the selected item.
	/// This property will be copied by the CopySettingsFrom() method.
	/// </summary>
	[Serialize(Optional = true)]
	public bool MatchTextToSelection { get; set; }

	/// <summary>
	/// Gets or sets whether the ListBox will be hidden when one of its items is selected.
	/// This property will be copied by the CopySettingsFrom() method.
	/// </summary>
	[Serialize(Optional = true)]
	public bool HideListWhenSelected { get; set; }

	/// <summary>
	/// Gets or sets whether the ListBox will be automatically centered on the selected item when it is opened.
	/// This property will be copied by the CopySettingsFrom() method.
	/// </summary>
	[Serialize(Optional = true)]
	public bool AutoCenterOnSelected { get; set; }

	/// <summary>
	/// Gets or sets the single selected widget. If no widgets are selected, the getting this property
	/// will return null. If more than one widgets are selected, then an exception will be thrown.
	/// This is a simple shortcut property for ListBox.SelectedWidget.
	/// </summary>
	public TChild? SelectedWidget
	{
		get
		{
			return ListBox.SelectedWidget;
		}
		set
		{
			ListBox.SelectedWidget = value;
		}
	}

	/// <summary>
	/// Creates a new DropList.
	/// </summary>
	/// <param name="copySettingsFrom">If not null, copies settings from the specified DropList.</param>
	public DropList(DropList<TChild>? copySettingsFrom)
		: base(null)
	{
		ListBox = new ListBox<TChild>((ListBox<TChild>?)null);
		ListBox.SelectionManager.WidgetSelected += OnWidgetSelected;
		ListBox.SelectionManager.WidgetReSelected += OnWidgetReSelected;
		ListBox.SelectionManager.WidgetDeselected += OnWidgetDeselected;
		DropTargetController.DropTarget = ListBox;
		DropTargetController.TargetShown += OnTargetShown;
		if (copySettingsFrom != null)
		{
			CopySettingsFrom(copySettingsFrom);
		}
	}

	/// <summary>
	/// Creates a new DropList.
	/// </summary>
	/// <param name="copySettingsFrom">If not null, copies settings from the specified DropList.</param>
	public DropList(DropList? copySettingsFrom)
		: this((DropList<TChild>?)null)
	{
		if (copySettingsFrom != null)
		{
			CopySettingsFrom(copySettingsFrom);
		}
	}

	/// <summary>
	/// Creates a new DropList, copying settings from DropList.Default.
	/// </summary>
	public DropList()
		: this(DropList.Default)
	{
	}

	/// <summary>
	/// Copies settings from the specified DropList.
	/// All properties that will be copied are documented as such; any other properties will not be copied.
	/// </summary>
	public void CopySettingsFrom<T>(DropList<T> other) where T : Widget, ISelectableWidget
	{
		if (other == null)
		{
			throw new ArgumentNullException("other");
		}
		DoCopySettingsFrom(base.CopySettingsFrom, other, () =>
		{
			ListBox.CopySettingsFrom(other.ListBox);
			MatchTextToSelection = other.MatchTextToSelection;
			HideListWhenSelected = other.HideListWhenSelected;
			AutoCenterOnSelected = other.AutoCenterOnSelected;
		});
	}

	/// <summary>
	/// Adds the specified child to the ListBox.
	/// This is a simple shortcut method for ListBox.Children.Add.
	/// For more advanced adding, removing, and ordering of children, using the ListBox.Children collection.
	/// </summary>
	public void AddChild(TChild child)
	{
		ListBox.Children.Add(child);
	}

	/// <summary>
	/// Returns the ListBox contained by this widget.
	/// </summary>
	ListBox<TChild> ListBox<TChild>.IHasListBox.GetListBox()
	{
		return ListBox;
	}

	/// <summary>
	/// Called when the ListBox has been displayed.
	/// </summary>
	private void OnTargetShown(object? sender, EventArgs e)
	{
		if (AutoCenterOnSelected)
		{
			Root.AddOneTimePreInputOrDrawCallback(_Callback, int.MaxValue);
		}
		void _Callback(IGuiRoot root)
		{
			if (ListBox.SelectionManager.SelectedCount > 0)
			{
				ListBox.ScrollBarController.CenterOn(ListBox.SelectionManager.First().ScreenRect);
			}
		}
	}

	/// <summary>
	/// Called when a widget in the ListBox is selected.
	/// </summary>
	private void OnWidgetSelected(object? sender, WidgetEventArgs e)
	{
		if (e.Widget is ITextProvider tp)
		{
			tp.TextChanged += OnSelectedWidgetTextChanged;
			OnSelectedWidgetTextChanged(null, null);
		}
		if (HideListWhenSelected)
		{
			FocusController.RelinquishFocus();
		}
	}

	/// <summary>
	/// Called when an already-selected widget in the ListBox is re-selected.
	/// </summary>
	private void OnWidgetReSelected(object? sender, WidgetEventArgs e)
	{
		if (HideListWhenSelected)
		{
			FocusController.RelinquishFocus();
		}
	}

	/// <summary>
	/// Called when a widget in the ListBox is deselected.
	/// </summary>
	private void OnWidgetDeselected(object? sender, WidgetEventArgs e)
	{
		if (e.Widget is ITextProvider tp)
		{
			tp.TextChanged -= OnSelectedWidgetTextChanged;
			OnSelectedWidgetTextChanged(null, null);
		}
	}

	/// <summary>
	/// Called when the text on a selected widget has changed.
	/// </summary>
	private void OnSelectedWidgetTextChanged(object? sender, ValueChangedEventArgs<string>? e)
	{
		if (!MatchTextToSelection || ListBox.SelectionManager.SelectedCount <= 0)
		{
			return;
		}
		if (ListBox.SelectionManager.SelectedCount == 1)
		{
			if (ListBox.SelectedWidget is ITextProvider textProvider)
			{
				TextProvider = textProvider;
			}
			return;
		}
		StringBuilder sb = new StringBuilder();
		foreach (Widget w in ListBox.SelectionManager)
		{
			string str = (w as ITextProvider)?.Text;
			if (!string.IsNullOrEmpty(str))
			{
				if (sb.Length > 0)
				{
					sb.Append(", ");
				}
				sb.Append(str);
			}
		}
		Text = sb.ToString();
		TextProvider = null;
	}
}
