using System;
using System.Linq;
using Halfling.Gui.Components.Children;
using Halfling.Gui.Components.Selection;
using Halfling.Serialization;

namespace Halfling.Gui;

/// <summary>
/// A variant of ScrollBox that manages the selection states of its children.
/// By default, the children in a ListBox are stretched horizontally and arranged from top to bottom.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
public class ListBox : ListBox<SelectableButton>
{
	/// <summary>
	/// If creating a new ListBox via the default constructor, then its settings will be copied from here.
	/// </summary>
	public new static ListBox Default
	{
		get
		{
			if (field == null)
			{
				field = new ListBox(null);
				field.CopySettingsFrom(ScrollBox.Default);
				field.Children.LayoutAlgorithm = LayoutAlgorithms.StretchTopToBottom;
				field.ScrollBarController.ShowHorizontal = ScrollBarShowMode.WhenNeeded;
				field.ScrollBarController.ShowVertical = ScrollBarShowMode.WhenNeeded;
				field.HorizontalScrollBar.SelfActive = false;
				field.VerticalScrollBar.SelfActive = false;
				field.SelectionManager.MaxSelectedMode = MaxSelectedMode.DeselectPrevious;
			}
			return field;
		}
		set;
	}

	/// <summary>
	/// Creates a new ListBox.
	/// </summary>
	/// <param name="copySettingsFrom">If not null, copies settings from the specified ListBox.</param>
	public ListBox(ListBox? copySettingsFrom)
		: base(copySettingsFrom)
	{
	}

	/// <summary>
	/// Creates a new ListBox, copying settings from ListBox.Default.
	/// </summary>
	public ListBox()
		: base(Default)
	{
	}
}
/// <summary>
/// A variant of ScrollBox that manages the selection states of its children.
/// By default, the children in a ListBox are stretched horizontally and arranged from top to bottom.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
public class ListBox<TChild> : ScrollBox<TChild>, ListBox<TChild>.IHasListBox where TChild : Widget, ISelectableWidget
{
	/// <summary>
	/// Exposes a method that returns the ListBox contained by this widget.
	/// </summary>
	public interface IHasListBox
	{
		/// <summary>
		/// Returns the ListBox contained by this widget.
		/// </summary>
		ListBox<TChild> GetListBox();
	}

	/// <summary>
	/// Gets the SelectionManager that manages the selection states of the children in this ListBox.
	/// This property will be copied by the CopySettingsFrom() method by calling its own CopySettingsFrom() method.
	/// </summary>
	[Serialize(Optional = true, ReadContentOnly = true)]
	public SelectionManager SelectionManager { get; }

	/// <summary>
	/// Gets or sets the single selected widget. If no widgets are selected, the getting this property
	/// will return null. If more than one widgets are selected, then an exception will be thrown.
	/// </summary>
	public TChild? SelectedWidget
	{
		get
		{
			if (SelectionManager.SelectedCount == 0)
			{
				return null;
			}
			if (SelectionManager.SelectedCount == 1)
			{
				return (TChild)SelectionManager.First();
			}
			throw new InvalidOperationException("Multiple widgets are selected.");
		}
		set
		{
			if (value != null)
			{
				SelectionManager.SetSelectedWidget(value);
			}
			else
			{
				SelectionManager.ClearSelected();
			}
		}
	}

	/// <summary>
	/// Creates a new ListBox.
	/// </summary>
	/// <param name="copySettingsFrom">If not null, copies settings from the specified ListBox.</param>
	public ListBox(ListBox<TChild>? copySettingsFrom)
		: base((ScrollBox<TChild>?)null)
	{
		SelectionManager = new SelectionManager();
		Children.ChildAdded += OnChildAdded;
		Children.ChildRemoved += OnChildRemoved;
		if (copySettingsFrom != null)
		{
			CopySettingsFrom(copySettingsFrom);
		}
	}

	/// <summary>
	/// Creates a new ListBox.
	/// </summary>
	/// <param name="copySettingsFrom">If not null, copies settings from the specified ListBox.</param>
	public ListBox(ListBox? copySettingsFrom)
		: this((ListBox<TChild>?)null)
	{
		if (copySettingsFrom != null)
		{
			CopySettingsFrom(copySettingsFrom);
		}
	}

	/// <summary>
	/// Creates a new ListBox, copying settings from ListBox.Default.
	/// </summary>
	public ListBox()
		: this(ListBox.Default)
	{
	}

	/// <summary>
	/// Copies settings from the specified ListBox.
	/// All properties that will be copied are documented as such; any other properties will not be copied.
	/// </summary>
	public void CopySettingsFrom<T>(ListBox<T> other) where T : Widget, ISelectableWidget
	{
		if (other == null)
		{
			throw new ArgumentNullException("other");
		}
		DoCopySettingsFrom(base.CopySettingsFrom, other, () =>
		{
			SelectionManager.CopySettingsFrom(other.SelectionManager);
		});
	}

	/// <summary>
	/// Returns the ListBox contained by this widget.
	/// </summary>
	ListBox<TChild> ListBox<TChild>.IHasListBox.GetListBox()
	{
		return this;
	}

	/// <summary>
	/// Called when a child has been added to this ListBox.
	/// </summary>
	private void OnChildAdded(object? sender, ChildEventArgs<TChild> e)
	{
		e.Child.SelectionManager = SelectionManager;
	}

	/// <summary>
	/// Called when a child has been removed from this ListBox.
	/// </summary>
	private void OnChildRemoved(object? sender, ChildEventArgs<TChild> e)
	{
		SelectionManager.DeselectWidget(e.Child);
		e.Child.SelectionManager = null;
	}
}
