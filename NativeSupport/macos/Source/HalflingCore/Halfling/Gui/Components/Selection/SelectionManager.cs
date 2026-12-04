using System;
using System.Collections;
using System.Collections.Generic;
using Halfling.Serialization;

namespace Halfling.Gui.Components.Selection;

/// <summary>
/// Tracks and manages a collection of selected Widgets.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
public class SelectionManager : ISelectionManager, ICollection<Widget>, IEnumerable<Widget>, IEnumerable
{
	private readonly HashSet<Widget> _set = new HashSet<Widget>();

	private readonly List<Widget> _queue = new List<Widget>();

	/// <summary>
	/// Gets or sets the minimum number of Widgets that may be selected at a time.
	/// Calling AttemptToDeselect() will have no effect if the number of selected Widgets
	/// is not greater than this value. Modifying this property will have no immediate
	/// effect on the currently-selected Widgets.
	/// This property will be copied by the CopySettingsFrom() method.
	/// </summary>
	[Serialize(Optional = true)]
	public int MinSelected { get; set; } = 1;

	/// <summary>
	/// Gets or sets the maximum number of Widgets that may be selected at a time.
	/// Calling AttemptToSelect() may fail or cause another Widget to become deselected
	/// depending on the value of the MaxSelectedMode property. Modifying this property will have no immediate
	/// effect on the currently-selected Widgets.
	/// This property will be copied by the CopySettingsFrom() method.
	/// </summary>
	[Serialize(Optional = true)]
	public int MaxSelected { get; set; } = 1;

	/// <summary>
	/// Gets or sets the action to take when AttemptToSelect() is called but the maximum
	/// number of Widgets are already selected. Modifying this property will have no immediate
	/// effect on the currently-selected Widgets.
	/// This property will be copied by the CopySettingsFrom() method.
	/// </summary>
	[Serialize(Optional = true)]
	public MaxSelectedMode MaxSelectedMode { get; set; } = MaxSelectedMode.DeselectPrevious;

	/// <summary>
	/// Gets or sets the order in which widgets will be selected and deselected when calling AttemptToSelect().
	/// This property will be copied by the CopySettingsFrom() method.
	/// </summary>
	[Serialize(Optional = true)]
	public SelectionChangeOrder SelectionChangeOrder { get; set; }

	/// <summary>
	/// Gets the number of currently-selected Widgets.
	/// </summary>
	public int SelectedCount => _queue.Count;

	/// <summary>
	/// Gets the selected widget at the specified list index.
	/// </summary>
	public Widget this[int index] => _queue[index];

	/// <summary>
	/// Gets the number of currently-selected Widgets.
	/// </summary>
	int ICollection<Widget>.Count => SelectedCount;

	/// <summary>
	/// Gets whether this collection is read-only.
	/// </summary>
	bool ICollection<Widget>.IsReadOnly => false;

	/// <summary>
	/// Fired when a Widget has been selected.
	/// </summary>
	public event EventHandler<WidgetEventArgs>? WidgetSelected;

	/// <summary>
	/// Fired when a Widget has been deselected.
	/// </summary>
	public event EventHandler<WidgetEventArgs>? WidgetDeselected;

	/// <summary>
	/// Fired when an already-selected Widget has attempted to select itself again.
	/// </summary>
	public event EventHandler<WidgetEventArgs>? WidgetReSelected;

	/// <summary>
	/// Copies settings from the specified SelectionManager.
	/// All properties that will be copied are documented as such; any other properties will not be copied.
	/// Does not copy the actual selection status of any selected Widgets.
	/// </summary>
	public void CopySettingsFrom(SelectionManager other)
	{
		if (other == null)
		{
			throw new ArgumentNullException("other");
		}
		MinSelected = other.MinSelected;
		MaxSelected = other.MaxSelected;
		MaxSelectedMode = other.MaxSelectedMode;
		SelectionChangeOrder = other.SelectionChangeOrder;
	}

	/// <summary>
	/// Selects the specified Widget, regardless of whether the maximum number of selectable Widgets has been reached.
	/// </summary>
	/// <returns>Whether the specified Widget was not already selected.</returns>
	public bool SelectWidget(Widget widget)
	{
		if (widget == null)
		{
			throw new ArgumentNullException("widget");
		}
		if (_set.Add(widget))
		{
			_queue.Add(widget);
			WidgetSelected?.Invoke(this, new WidgetEventArgs(widget));
			return true;
		}
		return false;
	}

	/// <summary>
	/// Selects the specified Widget, regardless of whether the maximum number of selectable Widgets has been reached.
	/// </summary>
	void ICollection<Widget>.Add(Widget widget)
	{
		SelectWidget(widget);
	}

	/// <summary>
	/// Deselects the specified Widget, regardless of whether the minimum number of selectable Widgets has been reached.
	/// </summary>
	/// <returns>Whether the specified Widget was not already deselected.</returns>
	public bool DeselectWidget(Widget widget)
	{
		if (widget == null)
		{
			throw new ArgumentNullException("widget");
		}
		if (_set.Remove(widget))
		{
			_queue.Remove(widget);
			WidgetDeselected?.Invoke(this, new WidgetEventArgs(widget));
			return true;
		}
		return false;
	}

	/// <summary>
	/// Deselects the specified Widget, regardless of whether the minimum number of selectable Widgets has been reached.
	/// </summary>
	bool ICollection<Widget>.Remove(Widget widget)
	{
		return DeselectWidget(widget);
	}

	/// <summary>
	/// Deselects all currently-selected Widgets, even if the MinSelected property is greater than zero.
	/// </summary>
	public void ClearSelected()
	{
		while (SelectedCount > 0)
		{
			List<Widget> queue = _queue;
			DeselectWidget(queue[queue.Count - 1]);
		}
	}

	/// <summary>
	/// Deselects all currently-selected Widgets, even if the MinSelected property is greater than zero.
	/// </summary>
	void ICollection<Widget>.Clear()
	{
		ClearSelected();
	}

	/// <summary>
	/// Selects only the specified widget and deselects all other widgets.
	/// If null is specified, then all widgets will be deselected.
	/// </summary>
	public void SetSelectedWidget(Widget? widget)
	{
		for (int i = 0; i < _queue.Count; i++)
		{
			Widget w = _queue[i];
			if (w != widget)
			{
				DeselectWidget(w);
				i--;
			}
		}
		if (widget != null)
		{
			SelectWidget(widget);
		}
	}

	/// <summary>
	/// Selects all of the specified Widgets, and deselects all non-specified Widgets.
	/// </summary>
	public void SetSelectedWidgets(IEnumerable<Widget> widgets)
	{
		HashSet<Widget> toSelect = new HashSet<Widget>(widgets);
		for (int i = 0; i < _queue.Count; i++)
		{
			Widget w = _queue[i];
			if (!toSelect.Contains(w))
			{
				DeselectWidget(w);
				i--;
			}
		}
		foreach (Widget w2 in toSelect)
		{
			SelectWidget(w2);
		}
	}

	/// <summary>
	/// Selects all of the specified Widgets, and deselects all non-specified Widgets.
	/// </summary>
	public void SetSelectedWidgets(params Widget[] widgets)
	{
		SetSelectedWidgets((IEnumerable<Widget>)widgets);
	}

	/// <summary>
	/// Attempts to select the specified Widget. If the maximum number of Widgets are already
	/// selected, then this call will either fail (returning false) or a previously-selected
	/// Widget will be deselected, depending on the MaxSelectedMode property.
	/// </summary>
	/// <returns>Whether the selected Widget is now selected.</returns>
	public bool AttemptToSelect(Widget widget)
	{
		if (widget == null)
		{
			throw new ArgumentNullException("widget");
		}
		if (!IsWidgetSelected(widget))
		{
			if (SelectedCount < MaxSelected)
			{
				SelectWidget(widget);
				return true;
			}
			if (MaxSelected > 0)
			{
				switch (MaxSelectedMode)
				{
				case MaxSelectedMode.DontSelect:
					return false;
				case MaxSelectedMode.DeselectPrevious:
					switch (SelectionChangeOrder)
					{
					case SelectionChangeOrder.DeselectThenSelect:
						DeselectWidget(_queue[0]);
						SelectWidget(widget);
						break;
					case SelectionChangeOrder.SelectThenDeselect:
						SelectWidget(widget);
						DeselectWidget(_queue[0]);
						break;
					default:
						throw new ArgumentOutOfRangeException();
					}
					return true;
				default:
					throw new NotSupportedException($"Unknown MaxSelectedMode '{MaxSelectedMode}'.");
				}
			}
			return false;
		}
		WidgetReSelected?.Invoke(this, new WidgetEventArgs(widget));
		return true;
	}

	/// <summary>
	/// Attempts to deselect the specified Widget. If the minimum number of Widgets are
	/// currently selected, then this call will fail.
	/// </summary>
	/// <returns>Whether the selected Widget is now deselected.</returns>
	public bool AttemptToDeselect(Widget widget)
	{
		if (widget == null)
		{
			throw new ArgumentNullException("widget");
		}
		if (IsWidgetSelected(widget))
		{
			if (SelectedCount > MinSelected)
			{
				DeselectWidget(widget);
				return true;
			}
			return false;
		}
		return true;
	}

	/// <summary>
	/// Returns whether the specified Widget is currently selected.
	/// </summary>
	public bool IsWidgetSelected(Widget widget)
	{
		return _set.Contains(widget);
	}

	/// <summary>
	/// Returns whether the specified Widget is currently selected.
	/// </summary>
	bool ICollection<Widget>.Contains(Widget widget)
	{
		return IsWidgetSelected(widget);
	}

	/// <summary>
	/// Returns an enumerator that iterates through the selected Widgets.
	/// </summary>
	public List<Widget>.Enumerator GetEnumerator()
	{
		return _queue.GetEnumerator();
	}

	/// <summary>
	/// Returns an enumerator that iterates through the selected Widgets.
	/// </summary>
	IEnumerator<Widget> IEnumerable<Widget>.GetEnumerator()
	{
		return GetEnumerator();
	}

	/// <summary>
	/// Returns an enumerator that iterates through the selected Widgets.
	/// </summary>
	IEnumerator IEnumerable.GetEnumerator()
	{
		return GetEnumerator();
	}

	/// <summary>
	/// Copies the currently-selected Widgets to the specified array.
	/// </summary>
	public void CopyTo(Widget[] array, int arrayIndex)
	{
		_queue.CopyTo(array, arrayIndex);
	}
}
