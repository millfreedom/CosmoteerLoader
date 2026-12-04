namespace Halfling.Gui.Components.Values;

/// <summary>
/// Extends the IValueProvider interface to also allow the value to be set.
/// </summary>
public interface IModifiableValueProvider<TValue> : IValueProvider<TValue>
{
	/// <summary>
	/// Gets or sets the current value.
	/// </summary>
	new TValue Value { get; set; }
}
