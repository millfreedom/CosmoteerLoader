using System;

namespace Halfling.Gui.Quick.WidgetModifiers;

/// <summary>
/// Combines multiple IQuickWidgetModifier objects into a single modifier that can be passed to a widget.
/// </summary>
public class QuickWidgetModifierArray<TWidget> : IQuickWidgetModifier<TWidget>, IQuickWidgetModifier, IEquatable<QuickWidgetModifierArray<TWidget>> where TWidget : class
{
	private readonly IQuickWidgetModifier<TWidget>?[]? _modifiers;

	/// <summary>
	/// Creates a new QuickWidgetModifierArray that applies the specified modifiers. The specified modifiers array must *not* be changed afterwards.
	/// </summary>
	public QuickWidgetModifierArray(params IQuickWidgetModifier<TWidget>?[]? modifiers)
	{
		_modifiers = modifiers;
	}

	/// <summary>
	/// Modifies the specified widget according to this modifier.
	/// </summary>
	void IQuickWidgetModifier.Modify(object widget)
	{
		if (widget is TWidget typedWidget)
		{
			Modify(typedWidget);
		}
	}

	/// <summary>
	/// Modifies the specified widget according to this modifier.
	/// </summary>
	public void Modify(TWidget widget)
	{
		if (_modifiers != null)
		{
			for (int i = 0; i < _modifiers.Length; i++)
			{
				_modifiers[i]?.Modify(widget);
			}
		}
	}

	/// <summary>
	/// Returns whether this QuickWidgetModifierArray is equal to the specified object.
	/// </summary>
	public override bool Equals(object? obj)
	{
		if (obj is QuickWidgetModifierArray<TWidget> qwma)
		{
			return Equals(qwma);
		}
		return false;
	}

	/// <summary>
	/// Returns whether this QuickWidgetModifierArray is equal to the specified QuickWidgetModifierArray.
	/// </summary>
	public bool Equals(QuickWidgetModifierArray<TWidget>? other)
	{
		int ourLength = _modifiers?.Length ?? 0;
		int theirLength = (other?._modifiers?.Length).GetValueOrDefault();
		if (ourLength != theirLength)
		{
			return false;
		}
		for (int i = 0; i < ourLength; i++)
		{
			if (!object.Equals(_modifiers[i], other._modifiers[i]))
			{
				return false;
			}
		}
		return true;
	}

	/// <summary>
	/// Returns the hash code for this quick widget modifier.
	/// </summary>
	public override int GetHashCode()
	{
		int hash = 17;
		int length = _modifiers?.Length ?? 0;
		hash = hash * 23 + length.GetHashCode();
		for (int i = 0; i < length; i++)
		{
			int num = hash * 29;
			IQuickWidgetModifier<TWidget>?[]? modifiers = _modifiers;
			hash = num + ((modifiers != null) ? modifiers[i]?.GetHashCode() : ((int?)null)).GetValueOrDefault();
		}
		return hash;
	}
}
