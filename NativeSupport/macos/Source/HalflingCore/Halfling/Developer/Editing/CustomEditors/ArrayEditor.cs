using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Halfling.Gui;
using Halfling.Gui.Quick;

namespace Halfling.Developer.Editing.CustomEditors;

/// <summary>
/// Allows the contents of any 1-dimensional array to be edited.
/// </summary>
[DefaultEditor]
public class ArrayEditor : IEditor
{
	/// <summary>
	/// Returns whether this IEditor can edit the specified type of object.
	/// </summary>
	/// <param name="member">The MemberInfo for the field or property being edited. May be null if the object being edited isn't from a field or property.</param>
	public bool CanEdit(EditorFactory ef, Type type, MemberInfo? member)
	{
		if (type.IsArray)
		{
			return type.GetArrayRank() == 1;
		}
		return false;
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
	public EditorFormFactor GetEditorFormFactor(EditorFactory ef, Type type, MemberInfo? member, object? curValue, string curPath, EditorFlags flags)
	{
		return EditorFormFactor.ExpandableBelowOrPopout;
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
	public object OnEditorGui(QuickGui gui, EditorFactory ef, Type type, MemberInfo? member, object? curValue, string curPath, EditorFlags flags)
	{
		if (curValue == null)
		{
			throw new ArgumentNullException("curValue");
		}
		Array array = (Array)curValue;
		Type elementType = type.GetElementType();
		bool isReadOnly = (flags & EditorFlags.ReadOnly) != 0;
		uint newArrayLength;
		using (gui.InlineLabelLayout("Length"))
		{
			newArrayLength = gui.UInt32EditField((uint)array.Length, EditorHelpers.ReadOnly(flags), isReadOnly ? QuickWidgetModifiers.ToolTip("Cannot change length because the array reference is read-only.") : null);
		}
		int? deleteIndex = null;
		int? insertIndex = null;
		(int, int)? swapIndices = null;
		for (int i = 0; i < array.Length; i++)
		{
			ContextMenuRef contextMenu = null;
			if (!isReadOnly)
			{
				bool open;
				using (gui.ContextMenu(out contextMenu, out open))
				{
					if (open)
					{
						if (gui.MenuItem("Delete"))
						{
							deleteIndex = i;
						}
						if (gui.MenuItem("Insert Before"))
						{
							insertIndex = i;
						}
						if (i > 0 && gui.MenuItem("Move Up"))
						{
							swapIndices = (i, i - 1);
						}
						if (i < array.Length - 1 && gui.MenuItem("Move Down"))
						{
							swapIndices = (i, i + 1);
						}
					}
				}
			}
			EditorFlags elementFlags = EditorFlags.None;
			if ((flags & EditorFlags.ElementsNullable) != 0)
			{
				elementFlags |= EditorFlags.Nullable;
			}
			if ((flags & EditorFlags.ElementsPolymorphic) != 0)
			{
				elementFlags |= EditorFlags.Polymorphic;
			}
			string elementPath = curPath + "." + i;
			object elementValue = array.GetValue(i);
			EditorFormFactor formFactor = ef.GetEditorFormFactor(elementType, null, elementValue, elementPath, flags);
			if (formFactor == EditorFormFactor.Inline)
			{
				formFactor = EditorFormFactor.InlineSmallLabel;
			}
			string lbl = ((formFactor == EditorFormFactor.InlineSmallLabel) ? i.ToString() : $"{i} {elementValue}");
			elementValue = EditorHelpers.WrapWithLabeledFormFactor(gui, ef, lbl, elementValue, elementPath, formFactor, () => ef.OnEditorGui(gui, elementType, null, elementValue, elementPath, elementFlags), contextMenu, EditorHelpers.ContextMenuTooltip);
			array.SetValue(elementValue, i);
		}
		Type newItemType = elementType;
		if (!isReadOnly)
		{
			if ((flags & EditorFlags.ElementsNullable) == 0 && Attribute.IsDefined(elementType, typeof(EditorInstantiateSubclassesAttribute)))
			{
				using (gui.LayoutRegion(LayoutAlgorithms.StretchLeftToRight, QuickWidgetModifiers.DisableAutoHeight, QuickWidgetModifiers.Height(28f)))
				{
					List<Type> subclasses = new List<Type>(EditorHelpers.GetInstantiatableSubclassesOf(elementType));
					if (subclasses.Count > 0)
					{
						List<string> subclassNames = new List<string>(subclasses.Select((Type subclass) => subclass.Name));
						QuickVar<string> selectedNewInstanceType = gui.GetVariable(curPath + ".selectedNewInstanceType", subclassNames[0]);
						int selectedIndex = subclassNames.IndexOf(selectedNewInstanceType);
						if (gui.Button(" Add One ", QuickWidgetModifiers.AutoWidth))
						{
							newArrayLength++;
							newItemType = subclasses[selectedIndex];
						}
						gui.DropList(subclassNames, ref selectedIndex, QuickWidgetModifiers.Width(300f));
						selectedNewInstanceType.Value = ((selectedIndex >= 0) ? subclassNames[selectedIndex] : "");
					}
				}
			}
			else if (gui.Button("Add One"))
			{
				newArrayLength++;
			}
		}
		if (newArrayLength != array.Length)
		{
			Array newArray = Array.CreateInstance(elementType, newArrayLength);
			Array.Copy(array, newArray, Mathx.Min(newArrayLength, array.Length));
			if ((flags & EditorFlags.ElementsNullable) == 0)
			{
				for (int i2 = array.Length; i2 < newArray.Length; i2++)
				{
					newArray.SetValue(EditorHelpers.CreateNewInstanceOf(newItemType, returnNullOnFailure: true), i2);
				}
			}
			array = newArray;
		}
		else if (deleteIndex.HasValue)
		{
			Array newArray2 = Array.CreateInstance(elementType, array.Length - 1);
			Array.Copy(array, 0, newArray2, 0, deleteIndex.Value);
			Array.Copy(array, deleteIndex.Value + 1, newArray2, deleteIndex.Value, newArray2.Length - deleteIndex.Value);
			array = newArray2;
		}
		else if (insertIndex.HasValue)
		{
			Array newArray3 = Array.CreateInstance(elementType, array.Length + 1);
			Array.Copy(array, 0, newArray3, 0, insertIndex.Value);
			Array.Copy(array, insertIndex.Value, newArray3, insertIndex.Value + 1, array.Length - insertIndex.Value);
			if ((flags & EditorFlags.ElementsNullable) == 0)
			{
				newArray3.SetValue(EditorHelpers.CreateNewInstanceOf(elementType, returnNullOnFailure: true), insertIndex.Value);
			}
			array = newArray3;
		}
		else if (swapIndices.HasValue)
		{
			int index1 = swapIndices.Value.Item1;
			int index2 = swapIndices.Value.Item2;
			object temp = array.GetValue(index1);
			array.SetValue(array.GetValue(index2), index1);
			array.SetValue(temp, index2);
		}
		return array;
	}
}
