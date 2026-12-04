using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Halfling.Geometry;
using Halfling.Gui;
using Halfling.Gui.Components.Hierarchy;
using Halfling.Gui.Quick;
using Halfling.Gui.Quick.WidgetModifiers;

namespace Halfling.Developer.Editing;

/// <summary>
/// Contains static helper methods for creating editor GUIs.
/// </summary>
public static class EditorHelpers
{
	/// <summary>
	/// Pass as a widget modifier to display a tool tip informing the user that they can right-click to access more options.
	/// </summary>
	public static readonly IQuickWidgetModifier<Widget> ContextMenuTooltip = QuickWidgetModifiers.ToolTip("right-click for more options");

	private static readonly Dictionary<(MemberInfo?, Type), Attribute?> s_memberAttributes = new Dictionary<(MemberInfo, Type), Attribute>();

	private static readonly Dictionary<Type, List<Type>> s_instantiableSubclasses = new Dictionary<Type, List<Type>>();

	/// <summary>
	/// Returns whether the specified member has defined the specified attribute. Returns false if the specified member is null.
	/// </summary>
	public static bool HasAttribute(MemberInfo? member, Type attributeType)
	{
		(MemberInfo, Type) key = (member, attributeType);
		if (s_memberAttributes.TryGetValue(key, out Attribute attr))
		{
			return attr != null;
		}
		attr = ((member != null) ? Attribute.GetCustomAttribute(member, attributeType) : null);
		s_memberAttributes.Add(key, attr);
		return attr != null;
	}

	/// <summary>
	/// Returns the attribute of the specified type on the specified member, or null if there is no such attribute defined or if the specified member is null.
	/// </summary>
	public static TAttribute? GetAttribute<TAttribute>(MemberInfo? member) where TAttribute : Attribute
	{
		(MemberInfo, Type) key = (member, typeof(TAttribute));
		if (s_memberAttributes.TryGetValue(key, out Attribute attr))
		{
			return (TAttribute)attr;
		}
		attr = ((member != null) ? Attribute.GetCustomAttribute(member, typeof(TAttribute)) : null);
		s_memberAttributes.Add(key, attr);
		return (TAttribute)attr;
	}

	/// <summary>
	/// Returns the attribute of the specified type on the specified member, or null if there is no such attribute defined or if the specified member is null.
	/// </summary>
	public static Attribute? GetAttribute(MemberInfo? member, Type attributeType)
	{
		(MemberInfo, Type) key = (member, attributeType);
		if (s_memberAttributes.TryGetValue(key, out Attribute attr))
		{
			return attr;
		}
		attr = ((member != null) ? Attribute.GetCustomAttribute(member, attributeType) : null);
		s_memberAttributes.Add(key, attr);
		return attr;
	}

	/// <summary>
	/// Pass to a Widget's modifiers to prevent it from being edited if the specified flags contains the ReadOnly flag.
	/// </summary>
	public static IQuickWidgetModifier<Widget>? ReadOnly(EditorFlags flags)
	{
		if ((flags & EditorFlags.ReadOnly) == 0)
		{
			return null;
		}
		return QuickWidgetModifiers.InputDisabled;
	}

	/// <summary>
	/// Wraps a GUI created by 'onEditorGui', adding the ability to set it to null, or if already null, instantiate a new value of the specified type.
	/// </summary>
	/// <param name="gui">The QuickGui object used to create the GUI.</param>
	/// <param name="type">The type of object being edited.</param>
	/// <param name="curValue">The current value of the object being edited.</param>
	/// <param name="curPath">The current path of the value being edited. Useful for creating uniquely-named variables.</param>
	/// <param name="flags">Flags indicating what modifications should be allowed on the object.</param>
	/// <param name="onEditorGui">The function that will be called to create the GUI for a non-null object.</param>
	/// <returns>The new value as edited by the user.</returns>
	public static object? WrapNullableGui(QuickGui gui, Type type, object? curValue, string curPath, EditorFlags flags, Func<object?> onEditorGui)
	{
		bool allowSetToNull = (flags & EditorFlags.ReadOnly) == 0 && (flags & EditorFlags.Nullable) != 0;
		if (curValue != null)
		{
			curValue = ((!allowSetToNull || !gui.Button("Make Null")) ? onEditorGui() : null);
		}
		else
		{
			using (gui.LayoutRegion(LayoutAlgorithms.StretchLeftToRight, QuickWidgetModifiers.DisableAutoHeight, QuickWidgetModifiers.Height(28f)))
			{
				gui.Label("NULL", QuickWidgetModifiers.AutoWidth);
				if ((flags & EditorFlags.ReadOnly) == 0)
				{
					if (Attribute.IsDefined(type, typeof(EditorInstantiateSubclassesAttribute)))
					{
						List<Type> subclasses = new List<Type>(GetInstantiatableSubclassesOf(type));
						if (subclasses.Count > 0)
						{
							List<string> subclassNames = new List<string>(subclasses.Select((Type subclass) => subclass.Name));
							QuickVar<string> selectedNewInstanceType = gui.GetVariable(curPath + ".selectedNewInstanceType", subclassNames[0]);
							int selectedIndex = subclassNames.IndexOf(selectedNewInstanceType);
							if (gui.Button(" New ", QuickWidgetModifiers.AutoWidth))
							{
								curValue = CreateNewInstanceOf(subclasses[selectedIndex], returnNullOnFailure: false);
							}
							gui.DropList(subclassNames, ref selectedIndex, QuickWidgetModifiers.Width(300f));
							selectedNewInstanceType.Value = ((selectedIndex >= 0) ? subclassNames[selectedIndex] : "");
						}
					}
					else if (CanCreateNewInstanceOf(type) && gui.Button("New " + type.Name, QuickWidgetModifiers.AutoWidth))
					{
						curValue = CreateNewInstanceOf(type, returnNullOnFailure: false);
					}
				}
			}
		}
		return curValue;
	}

	/// <summary>
	/// Wraps a GUI created by 'onEditorGui', adding a label and other folding/format features depending on the form factor.
	/// </summary>
	/// <param name="gui">The QuickGui object used to create the GUI.</param>
	/// <param name="ef">The EditorFactory making the call.</param>
	/// <param name="labelName">The text to put on the label displayed to the left or above of the GUI.</param>
	/// <param name="curValue">The current value of the field or property.</param>
	/// <param name="curPath">The current path of the value being edited. Useful for creating uniquely-named variables.</param>
	/// <param name="formFactor">How the GUI should be positioned and folded relative to the label.</param>
	/// <param name="onEditorGui">The function that will be called to create the GUI for the object.</param>
	/// <param name="labelModifiers">An optional list of modifiers to apply to the label widget.</param>
	/// <returns>The new value as edited by the user.</returns>
	public static object? WrapWithLabeledFormFactor(QuickGui gui, EditorFactory ef, string labelName, object? curValue, string curPath, EditorFormFactor formFactor, Func<object?> onEditorGui, params IQuickWidgetModifier<Label>?[]? labelModifiers)
	{
		switch (formFactor)
		{
		case EditorFormFactor.Inline:
			using (gui.InlineLabelLayout(labelName, labelModifiers))
			{
				return onEditorGui();
			}
		case EditorFormFactor.InlineSmallLabel:
			using (gui.InlineSmallLabelLayout(labelName, labelModifiers))
			{
				return onEditorGui();
			}
		case EditorFormFactor.Below:
			using (gui.BelowLabelLayout(labelName, labelModifiers))
			{
				return onEditorGui();
			}
		case EditorFormFactor.ExpandableBelow:
		case EditorFormFactor.ExpandableBelowOrPopout:
		{
			QuickVar<bool> expanded = gui.GetVariable<bool>(curPath + ".expanded");
			using (gui.LayoutRegion(LayoutAlgorithms.StretchTopToBottom))
			{
				if (ef.AllowPopouts)
				{
					IGuiRoot root = gui.Root;
					GuiRoot guiRoot = root as GuiRoot;
					if (guiRoot != null && formFactor == EditorFormFactor.ExpandableBelowOrPopout && gui.Button(">>", QuickWidgetModifiers.Width(36f), QuickWidgetModifiers.Dock(DockMode.Right)))
					{
						QuickWindowBox popout = ef.CreateEditorWindow(curValue);
						guiRoot.AddChild(popout);
						popout.ScreenRect = new Rect(guiRoot.UIMouseLocation, popout.ScreenRect.Size);
						popout.CloseButton.Clicked += (object? sender, EventArgs e) =>
						{
							guiRoot.RootWidget.Children.Remove(popout);
						};
					}
				}
				if (gui.Button(expanded ? "-" : "+", QuickWidgetModifiers.Width(28f), QuickWidgetModifiers.Dock(DockMode.Right)))
				{
					expanded.Value = !expanded;
				}
				gui.Label(labelName, QuickWidgetModifiers.TextAlignLeft, QuickWidgetModifiers.ClipText, new QuickWidgetModifierArray<Label>(labelModifiers));
			}
			if ((bool)expanded)
			{
				using (gui.LayoutRegion(LayoutAlgorithms.StretchTopToBottom, QuickWidgetModifiers.BorderPadding(24f, 0f, 0f, 0f)))
				{
					return onEditorGui();
				}
			}
			return curValue;
		}
		default:
			throw new NotSupportedException($"GuiFormFactor '{formFactor}' is not supported.");
		}
	}

	/// <summary>
	/// Returns whether the CreateNewInstanceOf method will not fail for the specified type.
	/// </summary>
	public static bool CanCreateNewInstanceOf(Type type)
	{
		if (!type.IsValueType && !type.IsArray)
		{
			if (!type.IsAbstract)
			{
				return type.GetConstructor(Type.EmptyTypes) != null;
			}
			return false;
		}
		return true;
	}

	/// <summary>
	/// Returns a new non-null instance of the specified type.
	/// Use CanCreateNewInstanceOf() to determine whether this method will not fail.
	/// </summary>
	public static object? CreateNewInstanceOf(Type type, bool returnNullOnFailure)
	{
		if (type.IsGenericType && type.GetGenericTypeDefinition() == typeof(Nullable<>))
		{
			type = type.GetGenericArguments()[0];
		}
		if (type.IsValueType)
		{
			return Activator.CreateInstance(type);
		}
		if (type.IsArray)
		{
			int[] ranks = new int[type.GetArrayRank()];
			return Array.CreateInstance(type.GetElementType(), ranks);
		}
		ConstructorInfo constructor = type.GetConstructor(Type.EmptyTypes);
		if (constructor != null)
		{
			return constructor.Invoke(Array.Empty<object>());
		}
		if (returnNullOnFailure)
		{
			return null;
		}
		throw new InvalidOperationException("Cannot create a new instance of type '" + type.Name + "'.");
	}

	/// <summary>
	/// Returns all subclasses of the specified class that can be instantiated using CreateNewInstanceOf.
	/// </summary>
	public static IReadOnlyList<Type> GetInstantiatableSubclassesOf(Type baseType)
	{
		if (s_instantiableSubclasses.TryGetValue(baseType, out List<Type> list))
		{
			return list;
		}
		list = new List<Type>();
		if (baseType.IsValueType)
		{
			list.Add(baseType);
		}
		Assembly[] assemblies = AppDomain.CurrentDomain.GetAssemblies();
		foreach (Assembly a in assemblies)
		{
			foreach (Type t in a.GetLoadableTypes())
			{
				if (baseType.IsAssignableFrom(t) && CanCreateNewInstanceOf(t))
				{
					list.Add(t);
				}
			}
		}
		s_instantiableSubclasses.Add(baseType, list);
		return list;
	}
}
