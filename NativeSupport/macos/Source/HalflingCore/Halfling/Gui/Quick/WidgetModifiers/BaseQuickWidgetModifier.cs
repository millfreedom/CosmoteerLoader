using System.Collections.Generic;

namespace Halfling.Gui.Quick.WidgetModifiers;

/// <summary>
/// A base implementation of IQuickWidgetModifier that modifies a single value.
/// </summary>
/// <typeparam name="TWidget">The type of the Widget to be modified.</typeparam>
/// <typeparam name="TValue">The type of value that will be modified.</typeparam>
/// <typeparam name="TConcreteClass">The type of the concrete child class that extends this class.</typeparam>
public abstract class BaseQuickWidgetModifier<TWidget, TValue, TConcreteClass> : IQuickWidgetModifier<TWidget>, IQuickWidgetModifier where TWidget : class where TConcreteClass : BaseQuickWidgetModifier<TWidget, TValue, TConcreteClass>
{
	private readonly TValue _value;

	/// <summary>
	/// Initializes a new BaseQuickWidgetModifier.
	/// </summary>
	protected BaseQuickWidgetModifier(TValue value)
	{
		_value = value;
	}

	/// <summary>
	/// Modifies the specified widget according to this modifier.
	/// </summary>
	void IQuickWidgetModifier.Modify(object widget)
	{
		if (widget is TWidget typedWidget)
		{
			Modify(typedWidget, _value);
		}
	}

	/// <summary>
	/// Modifies the specified widget according to this modifier.
	/// </summary>
	void IQuickWidgetModifier<TWidget>.Modify(TWidget widget)
	{
		Modify(widget, _value);
	}

	/// <summary>
	/// Returns whether this quick widget modifier is equal to the specified object.
	/// </summary>
	public override bool Equals(object? obj)
	{
		if (obj is TConcreteClass concrete)
		{
			return ValuesEqual(_value, concrete._value);
		}
		return false;
	}

	/// <summary>
	/// Returns the hash code for this quick widget modifier.
	/// </summary>
	public override int GetHashCode()
	{
		int hash = 17;
		hash = hash * 23 + typeof(TConcreteClass).GetHashCode();
		return hash * 23 + ((_value != null) ? _value.GetHashCode() : 0);
	}

	/// <summary>
	/// Modifies the specified widget with the specified value.
	/// </summary>
	protected abstract void Modify(TWidget widget, TValue value);

	/// <summary>
	/// Returns whether the specified values are equal.
	/// </summary>
	protected virtual bool ValuesEqual(TValue val1, TValue val2)
	{
		return EqualityComparer<TValue>.Default.Equals(val1, val2);
	}
}
