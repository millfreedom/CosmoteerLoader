using System;
using Halfling.Gui.Components.Audio;
using Halfling.Gui.Components.Selection;
using Halfling.Serialization;

namespace Halfling.Gui;

/// <summary>
/// The base class for Button subclasses that can be selected by the user.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
public class SelectableButton : Button, ISelectableWidget
{
	/// <summary>
	/// If creating a new SelectableButton via the default constructor, then its settings will be copied from here.
	/// </summary>
	public new static SelectableButton Default
	{
		get
		{
			if (field == null)
			{
				field = new SelectableButton(null);
				field.CopySettingsFrom(Button.Default);
			}
			return field;
		}
		set;
	}

	/// <summary>
	/// Gets the settings for how and when the user can click to select this widget.
	/// This property will be copied by the CopySettingsFrom() method by calling its own CopySettingsFrom() method.
	/// </summary>
	[Serialize(Optional = true, ReadContentOnly = true)]
	public WidgetTriggeredSelectionController SelectionController { get; }

	/// <summary>
	/// Gets the audio sound effects to play when the selection state of this widget changes.
	/// This property will be copied by the CopySettingsFrom() method by calling its own CopySettingsFrom() method.
	/// </summary>
	[Serialize(Optional = true, ReadContentOnly = true)]
	public WidgetSelectionStateAudio SelectionStateAudio { get; }

	/// <summary>
	/// Gets or sets whether this Widget is currently selected.
	/// Getting this property is a simple shortcut for SelectionController.IsSelected.
	/// Setting this property will call SelectionController.AttemptToSelect or AttemptToDeselect and throw
	/// an InvalidOperationException if the attempt fails.
	/// </summary>
	[Serialize(Optional = true)]
	public bool IsSelected
	{
		get
		{
			return SelectionController.IsSelected;
		}
		set
		{
			if (value)
			{
				if (!SelectionController.AttemptToSelect())
				{
					throw new InvalidOperationException("Failed to select the Widget.");
				}
			}
			else if (!SelectionController.AttemptToDeselect())
			{
				throw new InvalidOperationException("Failed to deselect the Widget.");
			}
		}
	}

	/// <summary>
	/// Sets the ISelectionManager object that is used to manage the selection state of the attached Widget.
	/// If null, then the selection state of the Widget will be managed by itself.
	/// </summary>
	ISelectionManager? ISelectableWidget.SelectionManager
	{
		set
		{
			SelectionController.SelectionManager = value;
		}
	}

	/// <summary>
	/// Invoked when this Widget has been selected.
	/// This is a simple shortcut event for SelectionController.Selected.
	/// </summary>
	public event EventHandler<EventArgs> Selected
	{
		add
		{
			SelectionController.Selected += value;
		}
		remove
		{
			SelectionController.Selected -= value;
		}
	}

	/// <summary>
	/// Invoked when this Widget has been deselected.
	/// This is a simple shortcut event for SelectionController.Deselected.
	/// </summary>
	public event EventHandler<EventArgs> Deselected
	{
		add
		{
			SelectionController.Deselected += value;
		}
		remove
		{
			SelectionController.Deselected -= value;
		}
	}

	/// <summary>
	/// Invoked when this Widget is either selected or deselected.
	/// This is a simple shortcut event for SelectionController.SelectionChanged.
	/// </summary>
	public event EventHandler<EventArgs> SelectionChanged
	{
		add
		{
			SelectionController.SelectionChanged += value;
		}
		remove
		{
			SelectionController.SelectionChanged -= value;
		}
	}

	/// <summary>
	/// Creates a new SelectableButton.
	/// </summary>
	/// <param name="copySettingsFrom">If not null, copies settings from the specified SelectableButton.</param>
	public SelectableButton(SelectableButton? copySettingsFrom)
		: base(null)
	{
		SelectionController = new WidgetTriggeredSelectionController(ClickController);
		Components.Add(SelectionController);
		SelectionStateAudio = new WidgetSelectionStateAudio(SelectionController);
		Components.Add(SelectionStateAudio);
		if (copySettingsFrom != null)
		{
			CopySettingsFrom(copySettingsFrom);
		}
	}

	/// <summary>
	/// Creates a new SelectableButton, copying settings from SelectableButton.Default.
	/// </summary>
	public SelectableButton()
		: this(Default)
	{
	}

	/// <summary>
	/// Copies settings from the specified SelectableButton.
	/// All properties that will be copied are documented as such; any other properties will not be copied.
	/// </summary>
	public void CopySettingsFrom(SelectableButton other)
	{
		if (other == null)
		{
			throw new ArgumentNullException("other");
		}
		DoCopySettingsFrom(base.CopySettingsFrom, other, () =>
		{
			SelectionController.CopySettingsFrom(other.SelectionController);
			SelectionStateAudio.CopySettingsFrom(other.SelectionStateAudio);
		});
	}
}
