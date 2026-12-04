using System;
using Halfling.Events;
using Halfling.Geometry;

namespace Halfling.Gui.Components.Values;

/// <summary>
/// Implements the IValueProvider&lt;Vector2&gt; interface via two separate IValueProvider&lt;float&gt; interfaces.
/// </summary>
public class TwoFloatProvider : IValueProvider<Vector2>
{
	private readonly IValueProvider<float> _x;

	private readonly IValueProvider<float> _y;

	/// <summary>
	/// Gets the current value.
	/// </summary>
	public Vector2 Value => new Vector2(_x.Value, _y.Value);

	/// <summary>
	/// Invoked when the Value property has changed.
	/// </summary>
	public event EventHandler<ValueChangedEventArgs<Vector2>>? ValueChanged;

	/// <summary>
	/// Creates a new TwoFloatProvider that provides a Vector2 based on the specified X and Y value providers.
	/// </summary>
	public TwoFloatProvider(IValueProvider<float> x, IValueProvider<float> y)
	{
		if (x == null)
		{
			throw new ArgumentNullException("x");
		}
		if (y == null)
		{
			throw new ArgumentNullException("y");
		}
		_x = x;
		_y = y;
		WeakEventHandler.Subscribe<IValueProvider<float>, ValueChangedEventArgs<float>>(x, "ValueChanged", OnXValueChanged);
		WeakEventHandler.Subscribe<IValueProvider<float>, ValueChangedEventArgs<float>>(y, "ValueChanged", OnYValueChanged);
	}

	/// <summary>
	/// Called when the X value has changed.
	/// </summary>
	private void OnXValueChanged(object? sender, ValueChangedEventArgs<float> e)
	{
		ValueChanged?.Invoke(this, new ValueChangedEventArgs<Vector2>(new Vector2(e.OldValue, _y.Value), new Vector2(e.NewValue, _y.Value)));
	}

	/// <summary>
	/// Called when the Y value has changed.
	/// </summary>
	private void OnYValueChanged(object? sender, ValueChangedEventArgs<float> e)
	{
		ValueChanged?.Invoke(this, new ValueChangedEventArgs<Vector2>(new Vector2(_x.Value, e.OldValue), new Vector2(_y.Value, e.NewValue)));
	}
}
