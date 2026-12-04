using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Halfling.Geometry;
using Halfling.Gui;
using Halfling.Gui.Quick;
using Halfling.Gui.Quick.Components;
using Halfling.Serialization;

namespace Halfling.Developer.Editing;

/// <summary>
/// Creates gui controls that allow objects to be edited.
/// </summary>
public class EditorFactory
{
	/// <summary>
	/// Stores data about how to edit a particular type, field, or property.
	/// </summary>
	private record EditingInfo(IEditor? CustomEditor, bool ImplementsIEditable, EditorFlags ReflectiveFlagsMask)
	{
		public List<MemberEditingInfo> ReflectiveEditableMembers { get; } = new List<MemberEditingInfo>();
	}

	/// <summary>
	/// Stores data about a field, property, or method being edited.
	/// </summary>
	private abstract record MemberEditingInfo(string Name, string? ToolTip);

	private record FieldEditingInfo(string Name, string? ToolTip, FieldInfo Field, EditorFlags Flags) : MemberEditingInfo(Name, ToolTip);

	private record PropertyEditingInfo(string Name, string? ToolTip, PropertyInfo Property, EditorFlags Flags) : MemberEditingInfo(Name, ToolTip);

	private record MethodEditingInfo(string Name, string? ToolTip, MethodInfo Method) : MemberEditingInfo(Name, ToolTip);

	private readonly EditorFactory? _baseFactory;

	private readonly List<IEditor> _editors = new List<IEditor>();

	private readonly Dictionary<(Type Type, MemberInfo? Member), EditingInfo> _editingInfos = new Dictionary<(Type, MemberInfo), EditingInfo>();

	/// <summary>
	/// Gets or sets whether sub-objects of created GUIs may be "popped out" into their own windows.
	/// The default is false.
	/// </summary>
	public bool AllowPopouts { get; set; }

	/// <summary>
	/// Creates a new EditorManager and automatically registers the default custom editors.
	/// </summary>
	public EditorFactory()
		: this(registerDefaults: true)
	{
	}

	/// <summary>
	/// Creates a new EditorManager that falls back to the specified base manager when the new manager cannot edit a type, field, or property.
	/// </summary>
	public EditorFactory(EditorFactory baseFactory)
		: this(registerDefaults: false)
	{
		if (baseFactory == null)
		{
			throw new ArgumentNullException("baseFactory");
		}
		_baseFactory = baseFactory;
	}

	/// <summary>
	/// Creates and returns a new EditorManager without the default custom editors.
	/// </summary>
	public static EditorFactory MakeWithoutDefaults()
	{
		return new EditorFactory(registerDefaults: false);
	}

	/// <summary>
	/// Creates a new EditorManager with no base manager.
	/// </summary>
	/// <param name="registerDefaults">Whether to register the default custom editors.</param>
	protected EditorFactory(bool registerDefaults)
	{
		if (!registerDefaults)
		{
			return;
		}
		foreach (IEditor customEditor in DefaultEditorAttribute.GetDefaultEditors())
		{
			RegisterCustomEditor(customEditor);
		}
	}

	/// <summary>
	/// Registers a custom IEditor that can create editor gui controls.
	/// </summary>
	public void RegisterCustomEditor(IEditor editor)
	{
		_editors.Add(editor);
		foreach (var (key, ei) in _editingInfos)
		{
			if (ei.CustomEditor == null && editor.CanEdit(this, key.Item1, key.Item2))
			{
				_editingInfos[key] = ei with
				{
					CustomEditor = editor
				};
			}
		}
	}

	/// <summary>
	/// Creates and returns a new QuickWindowBox containing a GUI that can be used to edit the specified object.
	/// </summary>
	/// <param name="copySettingsFrom">If not null, settings for the returned QuickWindowBox will be copied from here. If null, it will have the default settings.</param>
	public QuickWindowBox CreateEditorWindow(object? obj, QuickWindowBox? copySettingsFrom = null, QuickGuiCallback? preGuiCallback = null, QuickGuiCallback? postGuiCallback = null)
	{
		return CreateEditorWindow(obj?.GetType() ?? typeof(object), obj, copySettingsFrom, preGuiCallback, postGuiCallback);
	}

	/// <summary>
	/// Creates and returns a new QuickWindowBox containing a GUI that can be used to edit the specified object of the specified type.
	/// </summary>
	/// <param name="copySettingsFrom">If not null, settings for the returned QuickWindowBox will be copied from here. If null, it will have the default settings.</param>
	/// <param name="preGuiCallback">If not null, will be called *before* the editor GUI is generated to generate custom widgets.</param>
	/// <param name="postGuiCallback">If not null, will be called *after* the editor GUI is generated to generate custom widgets.</param>
	public QuickWindowBox CreateEditorWindow(Type type, object? obj, QuickWindowBox? copySettingsFrom = null, QuickGuiCallback? preGuiCallback = null, QuickGuiCallback? postGuiCallback = null)
	{
		if (type == null)
		{
			throw new ArgumentNullException("type");
		}
		QuickWindowBox ret = new QuickWindowBox(_Callback, copySettingsFrom ?? QuickWindowBox.Default)
		{
			TitleText = type.Name,
			Size = new Vector2(250f, 250f)
		};
		if (obj != null)
		{
			IObjectSaver saver = ObjectSaverAttribute.GetObjectSaver(obj, type);
			if (saver != null)
			{
				Button saveButton = new Button();
				saveButton.Text = "Save";
				saveButton.Size = new Vector2(50f, 0f);
				saveButton.DockMode = DockMode.Right;
				saveButton.StateNormalNineSlice.Flags = NineSliceFlags.Center;
				saveButton.StateHighlightedNineSlice.Flags = NineSliceFlags.Center;
				saveButton.StatePressedNineSlice.Flags = NineSliceFlags.Center;
				saveButton.StateDisabledNineSlice.Flags = NineSliceFlags.Center;
				saveButton.Clicked += delegate
				{
					saver.Write(obj, type);
					saver.SaveFiles();
				};
				ret.TitleBox.DockedChildren.Add(saveButton);
			}
		}
		return ret;
		void _Callback(QuickGui gui)
		{
			gui.LayoutAlgorithm = LayoutAlgorithms.StretchTopToBottom;
			preGuiCallback?.Invoke(gui);
			OnEditorGui(gui, type, null, obj, "ROOT", EditorFlags.ReadOnly);
			postGuiCallback?.Invoke(gui);
		}
	}

	/// <summary>
	/// Uses the passed QuickGui object to create an editor GUI for a value of the specified type.
	/// </summary>
	/// <param name="gui">The QuickGui object used to create the GUI.</param>
	/// <param name="type">The type of object being edited.</param>
	/// <param name="member">The MemberInfo for the field or property being edited. May be null if the object being edited isn't from a field or property.</param>
	/// <param name="curValue">The current value of the object being edited.</param>
	/// <param name="curPath">The current path of the value being edited. Useful for creating uniquely-named variables.</param>
	/// <param name="flags">Flags indicating what modifications should be allowed on the object.</param>
	/// <param name="skipCustomEditor">If true, custom editors will not be used to create the gui.</param>
	/// <param name="skipSelfEditor">If true, the object's self-editor will not be used to create the gui.</param>
	/// <returns>The new value as edited by the user.</returns>
	public object? OnEditorGui(QuickGui gui, Type type, MemberInfo? member, object? curValue, string curPath = "ROOT", EditorFlags flags = EditorFlags.None, bool skipCustomEditor = false, bool skipSelfEditor = false)
	{
		return OnEditorGui(gui, this, type, member, curValue, curPath, flags, skipCustomEditor, skipSelfEditor);
	}

	/// <summary>
	/// Uses the passed QuickGui object to create an editor GUI for the specified value.
	/// </summary>
	/// <param name="gui">The QuickGui object used to create the GUI.</param>
	/// <param name="member">The MemberInfo for the field or property being edited. May be null if the object being edited isn't from a field or property.</param>
	/// <param name="curValue">The current value of the object being edited.</param>
	/// <param name="curPath">The current path of the value being edited. Useful for creating uniquely-named variables.</param>
	/// <param name="flags">Flags indicating what modifications should be allowed on the object.</param>
	/// <param name="skipCustomEditor">If true, custom editors will not be used to create the gui.</param>
	/// <param name="skipSelfEditor">If true, the object's self-editor will not be used to create the gui.</param>
	/// <returns>The new value as edited by the user.</returns>
	public object? OnEditorGui(QuickGui gui, MemberInfo? member, object? curValue, string curPath = "ROOT", EditorFlags flags = EditorFlags.None, bool skipCustomEditor = false, bool skipSelfEditor = false)
	{
		if (curValue == null)
		{
			throw new ArgumentNullException("curValue");
		}
		return OnEditorGui(gui, this, curValue.GetType(), member, curValue, curPath, flags, skipCustomEditor, skipSelfEditor);
	}

	/// <summary>
	/// Returns the EditorFormFactor which indicates how the GUI created by OnEditorGui should be inserted into its parent GUI.
	/// </summary>
	/// <param name="type">The type of object being edited.</param>
	/// <param name="member">The MemberInfo for the field or property being edited. May be null if the object being edited isn't from a field or property.</param>
	/// <param name="curValue">The current value of the object being edited.</param>
	/// <param name="curPath">The current path of the value being edited. Useful for creating uniquely-named variables.</param>
	/// <param name="flags">Flags indicating what modifications should be allowed on the object.</param>
	/// <param name="skipCustomEditor">If true, custom editors will not be used to get the form factor.</param>
	/// <param name="skipSelfEditor">If true, the object's self-editor will not be used to get the form factor.</param>
	public EditorFormFactor GetEditorFormFactor(Type type, MemberInfo? member, object? curValue, string curPath, EditorFlags flags = EditorFlags.None, bool skipCustomEditor = false, bool skipSelfEditor = false)
	{
		return GetEditorFormFactor(this, type, member, curValue, curPath, flags, skipCustomEditor, skipSelfEditor);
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
	/// <param name="skipCustomEditor">If true, custom editors will not be used to create the gui.</param>
	/// <param name="skipSelfEditor">If true, the object's self-editor will not be used to create the gui.</param>
	/// <returns>The new value as edited by the user.</returns>
	private object? OnEditorGui(QuickGui gui, EditorFactory ef, Type type, MemberInfo? member, object? curValue, string curPath, EditorFlags flags, bool skipCustomEditor, bool skipSelfEditor)
	{
		if ((flags & EditorFlags.Polymorphic) != 0 && curValue != null)
		{
			type = curValue.GetType();
		}
		return EditorHelpers.WrapNullableGui(gui, type, curValue, curPath, flags, () =>
		{
			Type type2 = type;
			if (type2.IsGenericType && type2.GetGenericTypeDefinition() == typeof(Nullable<>))
			{
				type2 = type2.GetGenericArguments()[0];
			}
			EditingInfo editingInfo = GetEditingInfo(type2, member);
			if (editingInfo.CustomEditor != null && !skipCustomEditor)
			{
				return editingInfo.CustomEditor.OnEditorGui(gui, ef, type2, member, curValue, curPath, flags);
			}
			if (_baseFactory != null)
			{
				return _baseFactory.OnEditorGui(gui, ef, type2, member, curValue, curPath, flags, skipCustomEditor, skipSelfEditor);
			}
			return (editingInfo.ImplementsIEditable && !skipSelfEditor) ? ((IEditable)curValue).OnEditorGui(gui, ef, member, curPath, flags) : OnReflectiveGui(gui, ef, editingInfo, curValue, curPath, flags);
		});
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
	/// <param name="skipCustomEditor">If true, custom editors will not be used to get the form factor.</param>
	/// <param name="skipSelfEditor">If true, the object's self-editor will not be used to get the form factor.</param>
	private EditorFormFactor GetEditorFormFactor(EditorFactory ef, Type type, MemberInfo? member, object? curValue, string curPath, EditorFlags flags, bool skipCustomEditor, bool skipSelfEditor)
	{
		if (curValue != null)
		{
			EditingInfo ei = GetEditingInfo(type, member);
			if (ei.CustomEditor != null && !skipCustomEditor)
			{
				return ei.CustomEditor.GetEditorFormFactor(ef, type, member, curValue, curPath, flags);
			}
			if (_baseFactory != null)
			{
				return _baseFactory.GetEditorFormFactor(ef, type, member, curValue, curPath, flags, skipCustomEditor, skipSelfEditor);
			}
			if (ei.ImplementsIEditable && !skipSelfEditor)
			{
				return ((IEditable)curValue).GetEditorFormFactor(ef, member, curPath, flags);
			}
			if (type.IsValueType)
			{
				return EditorFormFactor.ExpandableBelow;
			}
			return EditorFormFactor.ExpandableBelowOrPopout;
		}
		return EditorFormFactor.Inline;
	}

	/// <summary>
	/// Automatically generates a GUI based on the fields and property of the specified object.
	/// </summary>
	private static object OnReflectiveGui(QuickGui gui, EditorFactory ef, EditingInfo ei, object curValue, string curPath, EditorFlags flags)
	{
		flags &= ei.ReflectiveFlagsMask;
		using (gui.LayoutRegion(LayoutAlgorithms.StretchTopToBottom))
		{
			foreach (MemberEditingInfo member in ei.ReflectiveEditableMembers)
			{
				FieldEditingInfo field = member as FieldEditingInfo;
				if ((object)field != null)
				{
					EditorFlags memberFlags = field.Flags;
					if ((flags & EditorFlags.ReadOnly) != 0)
					{
						memberFlags |= EditorFlags.ReadOnly;
					}
					object curFieldValue = field.Field.GetValue(curValue);
					string fieldPath = curPath + "/" + field.Name;
					EditorFormFactor formFactor = ef.GetEditorFormFactor(ef, field.Field.FieldType, field.Field, curFieldValue, fieldPath, flags, skipCustomEditor: false, skipSelfEditor: false);
					curFieldValue = EditorHelpers.WrapWithLabeledFormFactor(gui, ef, field.Name, curFieldValue, fieldPath, formFactor, () => ef.OnEditorGui(gui, ef, field.Field.FieldType, field.Field, curFieldValue, fieldPath, memberFlags, skipCustomEditor: false, skipSelfEditor: false), (field.ToolTip != null) ? QuickWidgetModifiers.ToolTip(field.ToolTip) : null);
					if ((memberFlags & EditorFlags.ReadOnly) == 0)
					{
						field.Field.SetValue(curValue, curFieldValue);
					}
					continue;
				}
				PropertyEditingInfo property = member as PropertyEditingInfo;
				if ((object)property != null)
				{
					EditorFlags memberFlags2 = property.Flags;
					if ((flags & EditorFlags.ReadOnly) != 0)
					{
						memberFlags2 |= EditorFlags.ReadOnly;
					}
					object curPropertyValue = property.Property.GetValue(curValue);
					string propertyPath = curPath + "/" + property.Name;
					EditorFormFactor formFactor2 = ef.GetEditorFormFactor(ef, property.Property.PropertyType, property.Property, curPropertyValue, propertyPath, flags, skipCustomEditor: false, skipSelfEditor: false);
					curPropertyValue = EditorHelpers.WrapWithLabeledFormFactor(gui, ef, property.Name, curPropertyValue, propertyPath, formFactor2, () => ef.OnEditorGui(gui, ef, property.Property.PropertyType, property.Property, curPropertyValue, propertyPath, memberFlags2, skipCustomEditor: false, skipSelfEditor: false), (property.ToolTip != null) ? QuickWidgetModifiers.ToolTip(property.ToolTip) : null);
					if ((memberFlags2 & EditorFlags.ReadOnly) == 0)
					{
						property.Property.SetValue(curValue, curPropertyValue);
					}
				}
				else if (member is MethodEditingInfo method && gui.Button(method.Name, (method.ToolTip != null) ? QuickWidgetModifiers.ToolTip(method.ToolTip) : null))
				{
					method.Method.Invoke(curValue, null);
				}
			}
			return curValue;
		}
	}

	/// <summary>
	/// Returns the EditingInfo for the specified type.
	/// </summary>
	private EditingInfo GetEditingInfo(Type type, MemberInfo? member)
	{
		(Type, MemberInfo) key = (type, member);
		if (_editingInfos.TryGetValue(key, out EditingInfo ret))
		{
			return ret;
		}
		ReflectiveEditingAttribute rea = (ReflectiveEditingAttribute)Attribute.GetCustomAttribute(type, typeof(ReflectiveEditingAttribute));
		ret = new EditingInfo(_editors.FirstOrDefault((IEditor e) => e.CanEdit(this, type, member)), typeof(IEditable).IsAssignableFrom(type), type.IsValueType ? ((EditorFlags)(-1)) : (~EditorFlags.ReadOnly));
		foreach (MethodInfo method in GetMethods(type))
		{
			InvokableAttribute ia = EditorHelpers.GetAttribute<InvokableAttribute>(method);
			if (ia != null)
			{
				if (method.GetParameters().Length != 0)
				{
					throw new InvalidOperationException($"An InvokableAttribute was applied to method '{method}' which has more than zero parameters.");
				}
				MethodEditingInfo mei = new MethodEditingInfo(ia.Name ?? ("<" + method.Name + ">"), ia.ToolTip, method);
				if (ret.ReflectiveEditableMembers.Any((MemberEditingInfo m) => m.Name == mei.Name))
				{
					throw new InvalidOperationException($"Type {type} contains multiple members with name '{mei.Name}'");
				}
				ret.ReflectiveEditableMembers.Add(mei);
			}
		}
		foreach (MemberInfo mi in GetMembers(type))
		{
			if (mi is FieldInfo field)
			{
				EditableAttribute ea = EditorHelpers.GetAttribute<EditableAttribute>(field);
				if (ea != null || ((rea == null || !rea.Explicit) && field.IsPublic && !Attribute.IsDefined(field, typeof(ObjectSaverAttribute))))
				{
					EditorFlags flags = EditorFlags.None;
					if (ea != null && ea.Nullable)
					{
						flags |= EditorFlags.Nullable;
					}
					if (ea != null && ea.ElementsNullable)
					{
						flags |= EditorFlags.ElementsNullable;
					}
					if (ea != null && ea.Polymorphic)
					{
						flags |= EditorFlags.Polymorphic;
					}
					if (ea != null && ea.ElementsPolymorphic)
					{
						flags |= EditorFlags.ElementsPolymorphic;
					}
					if ((ea != null && ea.ForceReadOnly) || (field.IsInitOnly && (ea == null || !ea.ForceWritable)))
					{
						flags |= EditorFlags.ReadOnly;
					}
					FieldEditingInfo fei = new FieldEditingInfo(ea?.Name ?? field.Name, ea?.ToolTip, field, flags);
					if (ret.ReflectiveEditableMembers.Any((MemberEditingInfo m) => m.Name == fei.Name))
					{
						throw new InvalidOperationException($"Type {type} contains multiple members with name '{fei.Name}'");
					}
					ret.ReflectiveEditableMembers.Add(fei);
				}
			}
			else
			{
				if (!(mi is PropertyInfo property))
				{
					continue;
				}
				EditableAttribute ea2 = EditorHelpers.GetAttribute<EditableAttribute>(property);
				if (property.CanRead && property.GetIndexParameters().Length == 0 && (ea2 != null || ((rea == null || !rea.Explicit) && property.GetMethod.IsPublic)))
				{
					EditorFlags flags2 = EditorFlags.None;
					if (ea2 != null && ea2.Nullable)
					{
						flags2 |= EditorFlags.Nullable;
					}
					if (ea2 != null && ea2.ElementsNullable)
					{
						flags2 |= EditorFlags.ElementsNullable;
					}
					if (ea2 != null && ea2.Polymorphic)
					{
						flags2 |= EditorFlags.Polymorphic;
					}
					if (ea2 != null && ea2.ElementsPolymorphic)
					{
						flags2 |= EditorFlags.ElementsPolymorphic;
					}
					if ((ea2 != null && ea2.ForceReadOnly) || property.GetSetMethod(ea2?.ForceWritable ?? false) == null)
					{
						flags2 |= EditorFlags.ReadOnly;
					}
					PropertyEditingInfo pei = new PropertyEditingInfo(ea2?.Name ?? property.Name, ea2?.ToolTip, property, flags2);
					if (ret.ReflectiveEditableMembers.Any((MemberEditingInfo m) => m.Name == pei.Name))
					{
						throw new InvalidOperationException($"Type {type} contains multiple members with name '{pei.Name}'");
					}
					ret.ReflectiveEditableMembers.Add(pei);
				}
			}
		}
		if (rea != null && rea.SortAlphabetically)
		{
			ret.ReflectiveEditableMembers.Sort((MemberEditingInfo m1, MemberEditingInfo m2) => string.Compare(m1.Name, m2.Name, StringComparison.Ordinal));
		}
		_editingInfos.Add(key, ret);
		return ret;
	}

	/// <summary>
	/// Returns the methods of the specified type.
	/// </summary>
	private static IEnumerable<MethodInfo> GetMethods(Type type)
	{
		Type baseType = type.BaseType;
		if (baseType != null)
		{
			foreach (MethodInfo method in GetMethods(baseType))
			{
				yield return method;
			}
		}
		MethodInfo[] methods = type.GetMethods(BindingFlags.DeclaredOnly | BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
		for (int i = 0; i < methods.Length; i++)
		{
			yield return methods[i];
		}
	}

	/// <summary>
	/// Returns the members of the specified type.
	/// </summary>
	private static IEnumerable<MemberInfo> GetMembers(Type type)
	{
		Type baseType = type.BaseType;
		if (baseType != null)
		{
			foreach (MemberInfo member in GetMembers(baseType))
			{
				yield return member;
			}
		}
		MemberInfo[] members = type.GetMembers(BindingFlags.DeclaredOnly | BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
		for (int i = 0; i < members.Length; i++)
		{
			yield return members[i];
		}
	}
}
