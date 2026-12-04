using System;

namespace Halfling.Gui.Components.AutoSizing;

/// <summary>
/// Implements the IAutoSizeContents interface given a desired screen width and height.
/// </summary>
public class SimpleDesiredSizeProvider : IDesiredSizeProvider
{
	private readonly object _sender;

	private float _desiredScreenWidth;

	private float _desiredScreenHeight;

	/// <summary>
	/// Gets or sets the desired screen-relative width of the widget.
	/// </summary>
	public float DesiredScreenWidth
	{
		get
		{
			return _desiredScreenWidth;
		}
		set
		{
			if (!value.Equals(_desiredScreenWidth))
			{
				_desiredScreenWidth = value;
				DesiredScreenWidthPotentiallyChanged?.Invoke(_sender, EventArgs.Empty);
			}
		}
	}

	/// <summary>
	/// Gets or sets the desired screen-relative height of the widget.
	/// </summary>
	public float DesiredScreenHeight
	{
		get
		{
			return _desiredScreenHeight;
		}
		set
		{
			if (!value.Equals(_desiredScreenHeight))
			{
				_desiredScreenHeight = value;
				DesiredScreenHeightPotentiallyChanged?.Invoke(_sender, EventArgs.Empty);
			}
		}
	}

	/// <summary>
	/// Invoked when the DesiredScreenWidth property has *potentially* been changed.
	/// </summary>
	public event EventHandler<EventArgs>? DesiredScreenWidthPotentiallyChanged;

	/// <summary>
	/// Invoked when the DesiredScreenHeight property has *potentially* been changed.
	/// </summary>
	public event EventHandler<EventArgs>? DesiredScreenHeightPotentiallyChanged;

	/// <summary>
	/// Creates a new SimpleDesiredSizeProvider that provides the specified screen-relative width and height.
	/// </summary>
	/// <param name="sender">The object to pass as the 'sender' parameter to invoked events, or null to pass this SimpleDesiredSizeProvider.</param>
	public SimpleDesiredSizeProvider(float desiredScreenWidth, float desiredScreenHeight, object? sender)
	{
		_sender = sender ?? this;
		_desiredScreenWidth = desiredScreenWidth;
		_desiredScreenHeight = desiredScreenHeight;
	}
}
