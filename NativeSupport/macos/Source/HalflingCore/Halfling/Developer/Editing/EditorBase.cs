using System;
using System.Reflection;
using Halfling.Gui.Quick;

namespace Halfling.Developer.Editing;

/// <summary>
/// Partially implements the IEditor interface to use default implementations for some methods.
/// </summary>
public abstract class EditorBase<TValue> : IEditor
{
	/// <summary>
	/// Returns whether this IEditor can edit the specified type of object.
	/// </summary>
	/// <param name="member">The MemberInfo for the field or property being edited. May be null if the object being edited isn't from a field or property.</param>
	bool IEditor.CanEdit(EditorFactory ef, Type type, MemberInfo? member)
	{
		return type == typeof(TValue);
	}

	/// <summary>
	/// Returns the EditorFormFactor which indicates how the GUI created by OnEditorGui should be inserted into its parent GUI.
	/// </summary>
	/// <param name="ef">The EditorFactory making the call.</param>
	/// <param name="type">The type of object being edited.</param>
	/// <param name="member">The MemberInfo for the field or property being edited. May be null if the object being edited isn't from a field or property.</param>
	/// <param name="curValue">The current value of the object being edited.</param>
	/// <param name="curPath">The current path of the value being edited. Useful for creating uniquely-named variables.</param>
	/// <param name="flags">Flags indicating what modifications should be allowed on the object.</param>
	EditorFormFactor IEditor.GetEditorFormFactor(EditorFactory ef, Type type, MemberInfo? member, object? curValue, string curPath, EditorFlags flags)
	{
		return GetEditorFormFactor(ef, member, (TValue)curValue, curPath, flags);
	}

	/// <summary>
	/// Uses the passed QuickGui object to create an editor GUI for a value of the specified type.
	/// </summary>
	/// <param name="gui">The QuickGui object used to create the GUI.</param>
	/// <param name="ef">The EditorFactory making the call.</param>
	/// <param name="type">The type of object being edited.</param>
	/// <param name="member">The MemberInfo for the field or property being edited. May be null if the object being edited isn't from a field or property.</param>
	/// <param name="curValue">The current value of the object being edited.</param>
	/// <param name="curPath">The current path of the value being edited. Useful for creating uniquely-named variables.</param>
	/// <param name="flags">Flags indicating what modifications should be allowed on the object.</param>
	/// <returns>The new value as edited by the user.</returns>
	object? IEditor.OnEditorGui(QuickGui gui, EditorFactory ef, Type type, MemberInfo? member, object? curValue, string curPath, EditorFlags flags)
	{
		return OnEditorGui(gui, ef, member, (TValue)curValue, curPath, flags);
	}

	/// <summary>
	/// Returns the EditorFormFactor which indicates how the GUI created by OnEditorGui should be inserted into its parent GUI.
	/// </summary>
	/// <param name="ef">The EditorFactory making the call.</param>
	/// <param name="member">The MemberInfo for the field or property being edited. May be null if the object being edited isn't from a field or property.</param>
	/// <param name="curValue">The current value of the object being edited.</param>
	/// <param name="curPath">The current path of the value being edited. Useful for creating uniquely-named variables.</param>
	/// <param name="flags">Flags indicating what modifications should be allowed on the object.</param>
	protected virtual EditorFormFactor GetEditorFormFactor(EditorFactory ef, MemberInfo? member, TValue curValue, string curPath, EditorFlags flags)
	{
		return EditorFormFactor.Inline;
	}

	/// <summary>
	/// Uses the passed QuickGui object to create an editor GUI for a value of the specified type.
	/// </summary>
	/// <param name="gui">The QuickGui object used to create the GUI.</param>
	/// <param name="ef">The EditorFactory making the call.</param>
	/// <param name="member">The MemberInfo for the field or property being edited. May be null if the object being edited isn't from a field or property.</param>
	/// <param name="curValue">The current value of the object being edited.</param>
	/// <param name="curPath">The current path of the value being edited. Useful for creating uniquely-named variables.</param>
	/// <param name="flags">Flags indicating what modifications should be allowed on the object.</param>
	/// <returns>The new value as edited by the user.</returns>
	protected abstract TValue? OnEditorGui(QuickGui gui, EditorFactory ef, MemberInfo? member, TValue curValue, string curPath, EditorFlags flags);
}
