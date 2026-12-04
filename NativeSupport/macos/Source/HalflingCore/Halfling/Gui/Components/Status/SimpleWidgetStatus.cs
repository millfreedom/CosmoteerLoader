using System;

namespace Halfling.Gui.Components.Status;

/// <summary>
/// Implements the IWidgetStatus interface given SelfActive and SelfInputActive properties.
/// The IsActive and IsInputActive properties of IWidgetStatus will always match SelfActive and SelfInputActive.
/// The IsRenderingActive and IsSelfRenderingActive properties of IWidgetStatus will always match SelfActive.
/// </summary>
public class SimpleWidgetStatus : IWidgetStatus
{
	private readonly object? _sender;

	/// <summary>
	/// Gets whether this widget is currently active.
	/// </summary>
	bool IWidgetStatus.IsActive => SelfActive;

	/// <summary>
	/// Gets or sets whether this widget itself is set to be active regardless of it's parent's IsActive status.
	/// </summary>
	public bool SelfActive
	{
		get;
		set
		{
			if (value != field)
			{
				field = value;
				if (field)
				{
					SelfActivated?.Invoke(_sender, EventArgs.Empty);
				}
				else
				{
					SelfDeactivated?.Invoke(_sender, EventArgs.Empty);
				}
			}
		}
	}

	/// <summary>
	/// Gets whether this widget will respond to user input when it is active.
	/// </summary>
	bool IWidgetStatus.IsInputActive => SelfInputActive;

	/// <summary>
	/// Gets or sets whehter this widget itself is set to respond to user input regardless of its parent's IsInputActive status.
	/// </summary>
	public bool SelfInputActive
	{
		get;
		set
		{
			if (value != field)
			{
				field = value;
				if (field)
				{
					SelfInputActivated?.Invoke(_sender, EventArgs.Empty);
				}
				else
				{
					SelfInputDeactivated?.Invoke(_sender, EventArgs.Empty);
				}
			}
		}
	}

	/// <summary>
	/// Gets whether this widget's rendering is currently active.
	/// </summary>
	bool IWidgetStatus.IsRenderingActive => SelfActive;

	/// <summary>
	/// Gets whether this widget will render itself assuming its parent's rendering is active.
	/// </summary>
	bool IWidgetStatus.IsSelfRenderingActive => SelfActive;

	/// <summary>
	/// Invoked when this widget's IsActive property has switched from false to true.
	/// </summary>
	event EventHandler<EventArgs>? IWidgetStatus.Activated
	{
		add
		{
			SelfActivated += value;
		}
		remove
		{
			SelfActivated -= value;
		}
	}

	/// <summary>
	/// Invoked when this widget's IsActive property has switched from true to false.
	/// </summary>
	event EventHandler<EventArgs>? IWidgetStatus.Deactivated
	{
		add
		{
			SelfDeactivated += value;
		}
		remove
		{
			SelfDeactivated -= value;
		}
	}

	/// <summary>
	/// Invoked when this widget's SelfActive property has switched from false to true.
	/// </summary>
	public event EventHandler<EventArgs>? SelfActivated;

	/// <summary>
	/// Invoked when this widget's SelfActive property has switched from true to false.
	/// </summary>
	public event EventHandler<EventArgs>? SelfDeactivated;

	/// <summary>
	/// Invoked when this widget's InputActivated property has switched from false to true.
	/// </summary>
	event EventHandler<EventArgs>? IWidgetStatus.InputActivated
	{
		add
		{
			SelfInputActivated += value;
		}
		remove
		{
			SelfInputActivated -= value;
		}
	}

	/// <summary>
	/// Invoked when this widget's InputDeactivated property has switched from true to false.
	/// </summary>
	event EventHandler<EventArgs>? IWidgetStatus.InputDeactivated
	{
		add
		{
			SelfInputDeactivated += value;
		}
		remove
		{
			SelfInputDeactivated -= value;
		}
	}

	/// <summary>
	/// Invoked when this widget's SelfInputActive property has switched from false to true.
	/// </summary>
	public event EventHandler<EventArgs>? SelfInputActivated;

	/// <summary>
	/// Invoked when this widget's SelfInputActive property has switched from true to false.
	/// </summary>
	public event EventHandler<EventArgs>? SelfInputDeactivated;

	/// <summary>
	/// Invoked when this widget's IsRenderingActive property has switched from false to true.
	/// </summary>
	event EventHandler<EventArgs>? IWidgetStatus.RenderingActivated
	{
		add
		{
			SelfActivated += value;
		}
		remove
		{
			SelfActivated -= value;
		}
	}

	/// <summary>
	/// Invoked when this widget's IsRenderingActive property has switched from true to false.
	/// </summary>
	event EventHandler<EventArgs>? IWidgetStatus.RenderingDeactivated
	{
		add
		{
			SelfDeactivated += value;
		}
		remove
		{
			SelfDeactivated -= value;
		}
	}

	/// <summary>
	/// Invoked when this widget's IsSelfRenderingActive property has switched from false to true.
	/// </summary>
	event EventHandler<EventArgs>? IWidgetStatus.SelfRenderingActivated
	{
		add
		{
			SelfActivated += value;
		}
		remove
		{
			SelfActivated -= value;
		}
	}

	/// <summary>
	/// Invoked when this widget's IsSelfRenderingActive property has switched from true to false.
	/// </summary>
	event EventHandler<EventArgs>? IWidgetStatus.SelfRenderingDeactivated
	{
		add
		{
			SelfDeactivated += value;
		}
		remove
		{
			SelfDeactivated -= value;
		}
	}

	/// <summary>
	/// Creates a new SimpleWidgetStatus given the specified IsActive and IsInputActive properties.
	/// </summary>
	/// <param name="sender">The object to pass as the 'sender' parameter to invoked events, or null to pass this SimpleWidgetStatus.</param>
	public SimpleWidgetStatus(bool selfActive, bool selfInputActive, object? sender)
	{
		_sender = sender ?? this;
		SelfActive = selfActive;
		SelfInputActive = selfInputActive;
	}
}
