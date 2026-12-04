using System;
using System.Diagnostics.CodeAnalysis;
using Halfling.Gui.Components.Children;
using Halfling.Gui.Components.Hierarchy;
using Halfling.Gui.Quick.WidgetModifiers;
using Halfling.Gui.Quick.WidgetTypes;

namespace Halfling.Gui.Quick;

/// <summary>
/// Exposes methods for procedurally creating widgets inside of a per-frame callback method.
/// </summary>
public interface IQuickGui
{
	/// <summary>
	/// Gets the root of the GUI.
	/// </summary>
	IGuiRoot? Root { get; }

	/// <summary>
	/// Gets which phase of operation is currently happening.
	/// </summary>
	QuickGuiPhase Phase { get; }

	/// <summary>
	/// Gets or sets the layout algorithm used to automatically arrange top-level declared widgets, or null to not arrange top-level widgets.
	/// </summary>
	ILayoutAlgorithm? LayoutAlgorithm { get; set; }

	/// <summary>
	/// Declares a new widget of the specified type and with the specified modifiers.
	/// </summary>
	/// <returns>
	/// A reference to the declared widget, which may or may not have been newly-created and initialized with the specified modifiers.
	/// In general, this returned widget should *not* be modified, unless you are very careful to modify the same properties every frame.
	/// </returns>
	TWidget DeclareWidget<TWidget>(IQuickWidgetType<TWidget> widgetType, params IQuickWidgetModifier<TWidget>?[]? modifiers) where TWidget : Widget;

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
	bool TryRetrieveWidget<TWidget>(IQuickWidgetType<TWidget> widgetType, [MaybeNullWhen(false)] out TWidget widget, params IQuickWidgetModifier<TWidget>?[]? modifiers) where TWidget : Widget;

	/// <summary>
	/// Should be called after a significant input event to cause all future calls this frame to TryRetrieveWidget() to fail.
	/// </summary>
	void InvalidateFutureRetrievals();

	/// <summary>
	/// Begins a new layout section. Any calls to DeclareWidget will cause the new widgets to be parented to one of the specified collections.
	/// </summary>
	/// <returns>A LayoutPopper object that can be used in a using(){...} statement to automatically pop the layout section.</returns>
	LayoutPopper PushLayout(WidgetLayoutChildren<Widget> children, WidgetDockedChildren<Widget>? dockedChildren);

	/// <summary>
	/// Ends a previously-declared layout section. Every call to PushLayout() must be balanced with a call to PopLayout().
	/// </summary>
	void PopLayout();

	/// <summary>
	/// Pushes the specified list of widget modifiers onto the modifier stack. Any modifiers on the stack will
	/// modify any widgets declared until they are popped off of the stack.
	/// </summary>
	/// <returns>A ModifiersPopper object that can be used in a using(){...} statement to automatically pop the pushed modifiers.</returns>
	ModifiersPopper PushModifiers(params IQuickWidgetModifier[] modifiers);

	/// <summary>
	/// Pops the specified number of widget modifiers off of the modifier stack.
	/// </summary>
	void PopModifiers(int count);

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
	QuickVar<T> GetVariable<T>(string variableName, T defaultValue);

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
	QuickVar<T> GetVariable<T>(string variableName, Func<T> initializer);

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
	QuickVar<T?> GetVariable<T>(string variableName);

	/// <summary>
	/// Sets the value of a variable that is persisted between QuickGuiCallback calls.
	/// </summary>
	/// <typeparam name="T">The type of variable to be persisted.</typeparam>
	/// <param name="variableName">A string used to uniquely-identify the variable in question. Any given string/type pair will always set the same variable.</param>
	/// <param name="value">The value to which the variable should be set.</param>
	void SetVariable<T>(string variableName, T value);
}
