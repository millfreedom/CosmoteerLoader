using System;
using Halfling.Events;

namespace Halfling.Gui.Components.Values;

/// <summary>
/// Given an IValueProvider&lt;float&gt;, provides its negative value.
/// </summary>
public class NegativeFloatProvider : IValueProvider<float>
{
	private readonly IValueProvider<float> _valProvider;

	/// <summary>
	/// Gets the current value.
	/// </summary>
	public float Value => 0f - _valProvider.Value;

	/// <summary>
	/// Invoked when the Value property has changed.
	/// </summary>
	public event EventHandler<ValueChangedEventArgs<float>>? ValueChanged;

	/// <summary>
	/// Creates a new NegativeFloatProvider that provides the negative of the specified IValueProvider&lt;float&gt;.
	/// </summary>
	public NegativeFloatProvider(IValueProvider<float> valProvider)
	{
		if (valProvider == null)
		{
			throw new ArgumentNullException("valProvider");
		}
		_valProvider = valProvider;
		WeakEventHandler.Subscribe<IValueProvider<float>, ValueChangedEventArgs<float>>(_valProvider, "ValueChanged", OnValueChanged);
	}

	/// <summary>
	/// Called when the underlying value has changed.
	/// </summary>
	private void OnValueChanged(object? sender, ValueChangedEventArgs<float> e)
	{
		ValueChanged?.Invoke(this, new ValueChangedEventArgs<float>(0f - e.OldValue, 0f - e.NewValue));
	}
}
