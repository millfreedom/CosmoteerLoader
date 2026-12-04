using System;
using System.Diagnostics.CodeAnalysis;
using Halfling.Events;
using Halfling.Serialization;

namespace Halfling.Gui.Components.Selection;

/// <summary>
/// Extends the WidgetSelectionController class such that clicking on the attached Widget will attempt to select it.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
public class WidgetTriggeredSelectionController : WidgetSelectionController
{
	private ITrigger p_trigger;

	/// <summary>
	/// Gets or sets whether triggering when the Widget is deselected will cause it to be selected.
	/// This property will be copied by the CopySettingsFrom() method.
	/// </summary>
	[Serialize(Optional = true)]
	public bool EnableSelect { get; set; } = true;

	/// <summary>
	/// Gets or sets whether triggering when the Widget is already selected will cause it to be deselected.
	/// This property will be copied by the CopySettingsFrom() method.
	/// </summary>
	[Serialize(Optional = true)]
	public bool EnableDeselect { get; set; }

	/// <summary>
	/// Gets or sets the ITrigger object that, when triggered, will attempt to toggle the selection status of the Widget.
	/// </summary>
	public ITrigger Trigger
	{
		get
		{
			return p_trigger;
		}
		[MemberNotNull("p_trigger")]
		set
		{
			if (value == null)
			{
				throw new ArgumentNullException("value");
			}
			if (value != p_trigger)
			{
				if (IsActive && p_trigger != null)
				{
					WeakEventHandler.Unsubscribe<ITrigger, EventArgs>(Trigger, "Triggered", OnTriggered);
				}
				p_trigger = value;
				if (IsActive)
				{
					WeakEventHandler.Subscribe<ITrigger, EventArgs>(Trigger, "Triggered", OnTriggered);
				}
			}
		}
	}

	/// <summary>
	/// Creates a new WidgetTriggeredSelectionController
	/// </summary>
	/// <param name="trigger">The ITrigger object that, when triggered, will attempt to toggle the selection status of the Widget.</param>
	public WidgetTriggeredSelectionController(ITrigger trigger)
	{
		if (trigger == null)
		{
			throw new ArgumentNullException("trigger");
		}
		Trigger = trigger;
	}

	/// <summary>
	/// Copies settings from the specified WidgetTriggeredSelectionController.
	/// All properties that will be copied are documented as such; any other properties will not be copied.
	/// </summary>
	public void CopySettingsFrom(WidgetTriggeredSelectionController other)
	{
		if (other == null)
		{
			throw new ArgumentNullException("other");
		}
		CopySettingsFrom((WidgetSelectionController)other);
		EnableSelect = other.EnableSelect;
		EnableDeselect = other.EnableDeselect;
	}

	/// <summary>
	/// Called when this WidgetComponent has been activated.
	/// This method will be called before events are fired.
	/// </summary>
	protected override void OnComponentActivated()
	{
		WeakEventHandler.Subscribe<ITrigger, EventArgs>(Trigger, "Triggered", OnTriggered);
	}

	/// <summary>
	/// Called when this WidgetComponent has been deactivated.
	/// This method will be called before events are fired.
	/// </summary>
	protected override void OnComponentDeactivated()
	{
		WeakEventHandler.Unsubscribe<ITrigger, EventArgs>(Trigger, "Triggered", OnTriggered);
	}

	/// <summary>
	/// Called when the ITrigger object has been triggered.
	/// </summary>
	private void OnTriggered(object? sender, EventArgs e)
	{
		if (IsSelected && EnableDeselect)
		{
			AttemptToDeselect();
		}
		else if (EnableSelect)
		{
			AttemptToSelect();
		}
	}
}
