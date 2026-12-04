using System;

namespace Halfling.Gui.Components.Status;

/// <summary>
/// Exposes events and properties that convey the "active" and "input enabled" status of a widget.
/// </summary>
public interface IWidgetStatus
{
	/// <summary>
	/// Gets whether this widget is currently active.
	/// </summary>
	bool IsActive { get; }

	/// <summary>
	/// Gets whether this widget itself is set to be active regardless of its parent's IsActive status.
	/// </summary>
	bool SelfActive { get; }

	/// <summary>
	/// Gets whether this widget will respond to user input when it is active.
	/// </summary>
	bool IsInputActive { get; }

	/// <summary>
	/// Gets whether this widget itself is set to respond to user input regardless of its parent's IsInputActive status.
	/// </summary>
	bool SelfInputActive { get; }

	/// <summary>
	/// Gets whether this widget's rendering is currently active.
	/// </summary>
	bool IsRenderingActive { get; }

	/// <summary>
	/// Gets whether this widget will render itself assuming its parent's rendering is active.
	/// </summary>
	bool IsSelfRenderingActive { get; }

	/// <summary>
	/// Invoked when this widget's IsActive property has switched from false to true.
	/// </summary>
	event EventHandler<EventArgs> Activated;

	/// <summary>
	/// Invoked when this widget's IsActive property has switched from true to false.
	/// </summary>
	event EventHandler<EventArgs> Deactivated;

	/// <summary>
	/// Invoked when this widget's SelfActive property has switched from false to true.
	/// </summary>
	event EventHandler<EventArgs> SelfActivated;

	/// <summary>
	/// Invoked when this widget's SelfActive property has switched from true to false.
	/// </summary>
	event EventHandler<EventArgs> SelfDeactivated;

	/// <summary>
	/// Invoked when this widget's IsInputActive property has switched from false to true.
	/// </summary>
	event EventHandler<EventArgs> InputActivated;

	/// <summary>
	/// Invoked when this widget's IsInputActive property has switched from true to false.
	/// </summary>
	event EventHandler<EventArgs> InputDeactivated;

	/// <summary>
	/// Invoked when this widget's SelfInputActive property has switched from false to true.
	/// </summary>
	event EventHandler<EventArgs> SelfInputActivated;

	/// <summary>
	/// Invoked when this widget's SelfInputActive property has switched from true to false.
	/// </summary>
	event EventHandler<EventArgs> SelfInputDeactivated;

	/// <summary>
	/// Invoked when this widget's IsRenderingActive property has switched from false to true.
	/// </summary>
	event EventHandler<EventArgs> RenderingActivated;

	/// <summary>
	/// Invoked when this widget's IsRenderingActive property has switched from true to false.
	/// </summary>
	event EventHandler<EventArgs> RenderingDeactivated;

	/// <summary>
	/// Invoked when this widget's IsSelfRenderingActive property has switched from false to true.
	/// </summary>
	event EventHandler<EventArgs> SelfRenderingActivated;

	/// <summary>
	/// Invoked when this widget's IsSelfRenderingActive property has switched from true to false.
	/// </summary>
	event EventHandler<EventArgs> SelfRenderingDeactivated;
}
