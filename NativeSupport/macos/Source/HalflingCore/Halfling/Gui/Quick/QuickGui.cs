using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using Halfling.Gui.Components.Children;
using Halfling.Gui.Components.Hierarchy;
using Halfling.Gui.Quick.WidgetModifiers;
using Halfling.Gui.Quick.WidgetTypes;

namespace Halfling.Gui.Quick;

/// <summary>
/// Contains methods for procedurally creating widgets inside of a per-frame callback method.
/// </summary>
public abstract class QuickGui : IQuickGui
{
	private readonly LayoutPopper _layoutPopper;

	private readonly List<IQuickWidgetModifier?> _modifierStack = new List<IQuickWidgetModifier>();

	/// <summary>
	/// Gets the root of the GUI.
	/// </summary>
	public abstract IGuiRoot? Root { get; }

	/// <summary>
	/// Gets which phase of operation is currently happening.
	/// </summary>
	QuickGuiPhase IQuickGui.Phase => GetPhase();

	/// <summary>
	/// Gets or sets the layout algorithm used to automatically arrange top-level declared widgets, or null to not arrange top-level widgets.
	/// </summary>
	public abstract ILayoutAlgorithm? LayoutAlgorithm { get; set; }

	/// <summary>
	/// Initializes a new QuickGui.
	/// </summary>
	protected QuickGui()
	{
		_layoutPopper = new LayoutPopper(this);
	}

	/// <summary>
	/// Declares a new widget of the specified type and with the specified modifiers.
	/// </summary>
	/// <returns>
	/// A reference to the declared widget, which may or may not have been newly-created and initialized with the specified modifiers.
	/// In general, this returned widget should *not* be modified, unless you are very careful to modify the same properties every frame.
	/// </returns>
	TWidget IQuickGui.DeclareWidget<TWidget>(IQuickWidgetType<TWidget> widgetType, params IQuickWidgetModifier<TWidget>?[]? modifiers)
	{
		return DeclareWidget(widgetType, modifiers);
	}

	/// <summary>
	/// Attempts to retrieve a previously-declared widget of the specified type and with the specified modifiers.
	/// </summary>
	/// <param name="widget">
	/// A reference to the previously-declared widget, from which player input may be extracted.
	/// May be null if widgets are being retrieved out-of-sync with how they were declared.
	/// </param>
	/// <returns>
	/// True if a widget of the specified type and modifiers was previously declared.
	/// Otherwise, false, including if widgets are being retrieved out-of-sync with how they were declared.
	/// </returns>
	bool IQuickGui.TryRetrieveWidget<TWidget>(IQuickWidgetType<TWidget> widgetType, [MaybeNullWhen(false)] out TWidget widget, params IQuickWidgetModifier<TWidget>?[]? modifiers)
	{
		return TryRetrieveWidget(widgetType, out widget, modifiers);
	}

	/// <summary>
	/// Should be called after a significant input event to cause all future calls this frame to TryRetrieveWidget() to fail.
	/// </summary>
	void IQuickGui.InvalidateFutureRetrievals()
	{
		InvalidateFutureRetrievals();
	}

	/// <summary>
	/// Begins a new layout section. Any calls to DeclareWidget will cause the new widgets to be parented to one of the specified collections.
	/// </summary>
	LayoutPopper IQuickGui.PushLayout(WidgetLayoutChildren<Widget> children, WidgetDockedChildren<Widget>? dockedChildren)
	{
		PushLayout(children, dockedChildren);
		return _layoutPopper;
	}

	/// <summary>
	/// Ends a previously-declared layout section. Every call to PushLayout() must be balanced with a call to PopLayout().
	/// </summary>
	void IQuickGui.PopLayout()
	{
		PopLayout();
	}

	/// <summary>
	/// Pushes the specified list of widget modifiers onto the modifier stack. Any modifiers on the stack will
	/// modify any widgets declared until they are popped off of the stack.
	/// </summary>
	/// <returns>A ModifiersPopper object that can be used in a using(){...} statement to automatically pop the pushed modifiers.</returns>
	public ModifiersPopper PushModifiers(params IQuickWidgetModifier?[]? modifiers)
	{
		if (modifiers != null)
		{
			for (int i = 0; i < modifiers.Length; i++)
			{
				_modifierStack.Add(modifiers[i]);
			}
			return new ModifiersPopper(this, modifiers.Length);
		}
		return new ModifiersPopper(null, 0);
	}

	/// <summary>
	/// Pops the specified number of widget modifiers off of the modifier stack.
	/// </summary>
	void IQuickGui.PopModifiers(int count)
	{
		if (count > 0)
		{
			_modifierStack.RemoveRange(_modifierStack.Count - count, count);
		}
	}

	/// <summary>
	/// Gets a variable that is persisted between QuickGuiCallback calls.
	/// </summary>
	/// <typeparam name="T">The type of variable to be persisted.</typeparam>
	/// <param name="variableName">A string used to uniquely-identify the variable in question. Any given string/type pair will always return the same variable.</param>
	/// <param name="initializer">If the variable doesn't already exist, its initial value will be set to the return value of this delegate.</param>
	/// <returns>
	/// A QuickVar object containing the variable to be persisted, which can be implicitly casted to the contained value.
	/// Modifying the Value field of the QuickVar object will affect all variables with the same name, type, and QuickGui object.
	/// </returns>
	public QuickVar<T> GetVariable<T>(string variableName, Func<T> initializer)
	{
		return GetVariable(variableName, initializer, default);
	}

	/// <summary>
	/// Gets a variable that is persisted between QuickGuiCallback calls.
	/// </summary>
	/// <typeparam name="T">The type of variable to be persisted.</typeparam>
	/// <param name="variableName">A string used to uniquely-identify the variable in question. Any given string/type pair will always return the same variable.</param>
	/// <param name="defaultValue">If the variable doesn't already exist, its initial value will be set to this.</param>
	/// <returns>
	/// A QuickVar object containing the variable to be persisted, which can be implicitly casted to the contained value.
	/// Modifying the Value field of the QuickVar object will affect all variables with the same name, type, and QuickGui object.
	/// </returns>
	public QuickVar<T> GetVariable<T>(string variableName, T defaultValue)
	{
		return GetVariable(variableName, null, defaultValue);
	}

	/// <summary>
	/// Gets a variable that is persisted between QuickGuiCallback calls.
	/// Its default value will be the default for the given type.
	/// </summary>
	/// <typeparam name="T">The type of variable to be persisted.</typeparam>
	/// <param name="variableName">A string used to uniquely-identify the variable in question. Any given string/type pair will always return the same variable.</param>
	/// <returns>
	/// A QuickVar object containing the variable to be persisted, which can be implicitly casted to the contained value.
	/// Modifying the Value field of the QuickVar object will affect all variables with the same name, type, and QuickGui object.
	/// </returns>
	public QuickVar<T?> GetVariable<T>(string variableName)
	{
		return GetVariable<T>(variableName, null, default);
	}

	/// <summary>
	/// Sets the value of a variable that is persisted between QuickGuiCallback calls.
	/// </summary>
	/// <typeparam name="T">The type of variable to be persisted.</typeparam>
	/// <param name="variableName">A string used to uniquely-identify the variable in question. Any given string/type pair will always set the same variable.</param>
	/// <param name="value">The value to which the variable should be set.</param>
	public abstract void SetVariable<T>(string variableName, T value);

	/// <summary>
	/// Adds all of the modifiers in the current modifier stack to the specified list.
	/// </summary>
	protected void AddModifierStackToList(List<IQuickWidgetModifier?> modifiers)
	{
		modifiers.AddRange(_modifierStack);
	}

	/// <summary>
	/// Returns the number of modifiers in the modifier stack.
	/// </summary>
	protected int GetModifierStackCount()
	{
		return _modifierStack.Count;
	}

	/// <summary>
	/// Returns which phase of operation is currently happening.
	/// </summary>
	protected abstract QuickGuiPhase GetPhase();

	/// <summary>
	/// Declares a new widget of the specified type and with the specified modifiers.
	/// </summary>
	/// <returns>
	/// A reference to the declared widget, which may or may not have been newly-created and initialized with the specified modifiers.
	/// In general, this returned widget should *not* be modified, unless you are very careful to modify the same properties every frame.
	/// </returns>
	protected abstract TWidget DeclareWidget<TWidget>(IQuickWidgetType<TWidget> widgetType, params IQuickWidgetModifier<TWidget>?[]? modifiers) where TWidget : Widget;

	/// <summary>
	/// Attempts to retrieve a previously-declared widget of the specified type and with the specified modifiers.
	/// </summary>
	/// <param name="widget">
	/// A reference to the previously-declared widget, from which player input may be extracted.
	/// May be null if widgets are being retrieved out-of-sync with how they were declared.
	/// </param>
	/// <returns>
	/// True if a widget of the specified type and modifiers was previously declared.
	/// Otherwise, false, including if widgets are being retrieved out-of-sync with how they were declared.
	/// </returns>
	protected abstract bool TryRetrieveWidget<TWidget>(IQuickWidgetType<TWidget> widgetType, [MaybeNullWhen(false)] out TWidget widget, params IQuickWidgetModifier<TWidget>?[]? modifiers) where TWidget : Widget;

	/// <summary>
	/// Should be called after a significant input event to cause all future calls this frame to TryRetrieveWidget() to fail.
	/// </summary>
	protected abstract void InvalidateFutureRetrievals();

	/// <summary>
	/// Begins a new layout section. Any calls to DeclareWidget will cause the new widgets to be parented to one of the specified collections.
	/// </summary>
	protected abstract void PushLayout(WidgetLayoutChildren<Widget> children, WidgetDockedChildren<Widget>? dockedChildren);

	/// <summary>
	/// Ends a previously-declared layout section. Every call to PushLayout() must be balanced with a call to PopLayout().
	/// </summary>
	protected abstract void PopLayout();

	/// <summary>
	/// Gets variable that is persisted between QuickGuiCallback calls.
	/// </summary>
	/// <typeparam name="T">The type of variable to be persisted.</typeparam>
	/// <param name="variableName">A string used to uniquely-identify the variable in question. Any given string/type pair will always return the same variable.</param>
	/// <param name="initializer">If the variable doesn't already exist, its initial value will be set to the return value of this delegate.</param>
	/// <param name="defaultValue">If the variable doesn't already exist, its initial value will be set to this.</param>
	/// <returns>A QuickVar object containing the variable to be persisted. Modifying the Value field of the QuickVar object will affect all variables with the same name, type, and QuickGui object.</returns>
	protected abstract QuickVar<T> GetVariable<T>(string variableName, Func<T>? initializer, T defaultValue);
}
