using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Halfling.Gui;
using Halfling.Gui.Components.DataBinding;
using Halfling.Gui.Quick;

namespace Halfling.Developer.Editing.CustomEditors;

/// <summary>
/// Allows the contents of any System.Collections.Generic.List object to be edited.
/// </summary>
[DefaultEditor]
public class GenericListEditor : IEditor
{
	/// <summary>
	/// Returns whether this IEditor can edit the specified type of object.
	/// </summary>
	/// <param name="member">The MemberInfo for the field or property being edited. May be null if the object being edited isn't from a field or property.</param>
	public bool CanEdit(EditorFactory ef, Type type, MemberInfo? member)
	{
		if (type.IsGenericType && !type.ContainsGenericParameters && !type.IsGenericTypeDefinition)
		{
			if (!(type.GetGenericTypeDefinition() == typeof(List<>)) && !(type.GetGenericTypeDefinition() == typeof(ListDataSource<>)))
			{
				return type.GetGenericTypeDefinition() == typeof(IList<>);
			}
			return true;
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
		Type elementType = type.GetGenericArguments()[0];
		MethodInfo method = typeof(GenericListEditor).GetMethod("OnListEditorGui", BindingFlags.Static | BindingFlags.NonPublic).MakeGenericMethod(elementType);
		return method.Invoke(null, new object[6] { gui, ef, elementType, curValue, curPath, flags });
	}

	/// <summary>
	/// A generic version of OnEditorGui for a list of a specific element type.
	/// </summary>
	private static IList<TElement> OnListEditorGui<TElement>(QuickGui gui, EditorFactory ef, Type elementType, IList<TElement> list, string curPath, EditorFlags flags)
	{
		uint newListCount;
		using (gui.InlineLabelLayout("Count"))
		{
			newListCount = gui.UInt32EditField((uint)list.Count);
		}
		int? deleteIndex = null;
		int? insertIndex = null;
		(int, int)? swapIndices = null;
		for (int i = 0; i < list.Count; i++)
		{
			ContextMenuRef contextMenu;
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
					if (i < list.Count - 1 && gui.MenuItem("Move Down"))
					{
						swapIndices = (i, i + 1);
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
			TElement elementValue = list[i];
			EditorFormFactor formFactor = ef.GetEditorFormFactor(elementType, null, elementValue, elementPath, flags);
			if (formFactor == EditorFormFactor.Inline)
			{
				formFactor = EditorFormFactor.InlineSmallLabel;
			}
			string lbl = ((formFactor == EditorFormFactor.InlineSmallLabel) ? i.ToString() : $"{i} {elementValue}");
			elementValue = (TElement)EditorHelpers.WrapWithLabeledFormFactor(gui, ef, lbl, elementValue, elementPath, formFactor, () => ef.OnEditorGui(gui, elementType, null, elementValue, elementPath, elementFlags), contextMenu, EditorHelpers.ContextMenuTooltip);
			list[i] = elementValue;
		}
		Type newItemType = elementType;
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
						newListCount++;
						newItemType = subclasses[selectedIndex];
					}
					gui.DropList(subclassNames, ref selectedIndex, QuickWidgetModifiers.Width(300f));
					selectedNewInstanceType.Value = ((selectedIndex >= 0) ? subclassNames[selectedIndex] : "");
				}
			}
		}
		else if (gui.Button("Add One"))
		{
			newListCount++;
		}
		if (newListCount > list.Count)
		{
			do
			{
				if ((flags & EditorFlags.ElementsNullable) == 0)
				{
					list.Add((TElement)EditorHelpers.CreateNewInstanceOf(newItemType, returnNullOnFailure: true));
				}
				else
				{
					list.Add(default);
				}
			}
			while (newListCount > list.Count);
		}
		else if (newListCount < list.Count)
		{
			do
			{
				list.RemoveAt(list.Count - 1);
			}
			while (newListCount < list.Count);
		}
		else if (deleteIndex.HasValue)
		{
			list.RemoveAt(deleteIndex.Value);
		}
		else if (insertIndex.HasValue)
		{
			if ((flags & EditorFlags.ElementsNullable) == 0)
			{
				list.Insert(insertIndex.Value, (TElement)EditorHelpers.CreateNewInstanceOf(elementType, returnNullOnFailure: true));
			}
			else
			{
				list.Insert(insertIndex.Value, default);
			}
		}
		else if (swapIndices.HasValue)
		{
			int index1 = swapIndices.Value.Item1;
			int index2 = swapIndices.Value.Item2;
			TElement temp = list[index1];
			list[index1] = list[index2];
			list[index2] = temp;
		}
		return list;
	}
}
