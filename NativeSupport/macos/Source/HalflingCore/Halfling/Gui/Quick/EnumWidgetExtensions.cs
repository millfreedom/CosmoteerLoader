using System;
using System.Collections.Generic;
using Halfling.Gui.Quick.WidgetModifiers;
using Halfling.Pooling;

namespace Halfling.Gui.Quick;

/// <summary>
/// Contains enum-type widget declaration extension methods for the IQuickGui interface.
/// </summary>
public static class EnumWidgetExtensions
{
	/// <summary>
	/// Stores cached info for a particular type of enum.
	/// </summary>
	private class EnumInfo
	{
		public readonly bool IsFlagsEnum;

		public readonly string[] Names;

		public readonly long[] Values;

		public EnumInfo(Type enumType)
		{
			IsFlagsEnum = Attribute.IsDefined(enumType, typeof(FlagsAttribute));
			Names = Enum.GetNames(enumType);
			Array valuesArr = Enum.GetValues(enumType);
			Values = new long[valuesArr.Length];
			for (int i = 0; i < Values.Length; i++)
			{
				Values[i] = Convert.ToInt64(valuesArr.GetValue(i));
			}
		}
	}

	private static readonly Dictionary<Type, EnumInfo> _enumInfos = new Dictionary<Type, EnumInfo>();

	/// <summary>
	/// Declares a DropList widget that that allows the value of an enumeration type to be selected.
	/// </summary>
	/// <typeparam name="TEnum">The particular type of enumeration whose possible values should be displayed.</typeparam>
	/// <param name="gui">The IQuickGui interface used to declare widgets.</param>
	/// <param name="selectedEnumValue">The currently-selected value of the enumeration.</param>
	/// <param name="nameLookupFunc">If not null, a function that will translate enum values to their human-readable names.</param>
	/// <param name="modifiers">An optional list of modifications to make to the widget. Use the QuickWidgetModifiers class to access a quick list of modifiers.</param>
	public static void EnumDropList<TEnum>(this IQuickGui gui, ref TEnum selectedEnumValue, Func<TEnum, string>? nameLookupFunc, params IQuickWidgetModifier<DropList>?[]? modifiers) where TEnum : struct, IConvertible
	{
		Func<object, string> lookup = ((nameLookupFunc == null) ? null : ((Func<object, string>)((object val) => nameLookupFunc((TEnum)val))));
		object obj = selectedEnumValue;
		gui.EnumDropList(typeof(TEnum), ref obj, lookup, modifiers);
		selectedEnumValue = (TEnum)obj;
	}

	/// <summary>
	/// Declares a DropList widget that that allows the value of an enumeration type to be selected.
	/// </summary>
	/// <typeparam name="TEnum">The particular type of enumeration whose possible values should be displayed.</typeparam>
	/// <param name="gui">The IQuickGui interface used to declare widgets.</param>
	/// <param name="selectedEnumValue">The currently-selected value of the enumeration.</param>
	/// <param name="modifiers">An optional list of modifications to make to the widget. Use the QuickWidgetModifiers class to access a quick list of modifiers.</param>
	public static void EnumDropList<TEnum>(this IQuickGui gui, ref TEnum selectedEnumValue, params IQuickWidgetModifier<DropList>?[]? modifiers) where TEnum : struct, IConvertible
	{
		object obj = selectedEnumValue;
		gui.EnumDropList(typeof(TEnum), ref obj, modifiers);
		selectedEnumValue = (TEnum)obj;
	}

	/// <summary>
	/// Declares a DropList widget that that allows the value of an enumeration type to be selected.
	/// </summary>
	/// <typeparam name="TEnum">The particular type of enumeration whose possible values should be displayed.</typeparam>
	/// <param name="gui">The IQuickGui interface used to declare widgets.</param>
	/// <param name="selectedEnumValue">The currently-selected value of the enumeration.</param>
	/// <param name="nameLookupFunc">If not null, a function that will translate enum values to their human-readable names.</param>
	/// <param name="modifiers">An optional list of modifications to make to the widget. Use the QuickWidgetModifiers class to access a quick list of modifiers.</param>
	/// <returns>The currently-selected value of the enumeration after being modified by the user.</returns>
	public static TEnum EnumDropList<TEnum>(this IQuickGui gui, TEnum selectedEnumValue, Func<TEnum, string> nameLookupFunc, params IQuickWidgetModifier<DropList>?[]? modifiers) where TEnum : struct, IConvertible
	{
		gui.EnumDropList(ref selectedEnumValue, nameLookupFunc, modifiers);
		return selectedEnumValue;
	}

	/// <summary>
	/// Declares a DropList widget that that allows the value of an enumeration type to be selected.
	/// </summary>
	/// <typeparam name="TEnum">The particular type of enumeration whose possible values should be displayed.</typeparam>
	/// <param name="gui">The IQuickGui interface used to declare widgets.</param>
	/// <param name="selectedEnumValue">The currently-selected value of the enumeration.</param>
	/// <param name="modifiers">An optional list of modifications to make to the widget. Use the QuickWidgetModifiers class to access a quick list of modifiers.</param>
	/// <returns>The currently-selected value of the enumeration after being modified by the user.</returns>
	public static TEnum EnumDropList<TEnum>(this IQuickGui gui, TEnum selectedEnumValue, params IQuickWidgetModifier<DropList>?[]? modifiers) where TEnum : struct, IConvertible
	{
		gui.EnumDropList(ref selectedEnumValue, modifiers);
		return selectedEnumValue;
	}

	/// <summary>
	/// Declares a DropList widget that that allows the value of an enumeration type to be selected.
	/// </summary>
	/// <param name="gui">The IQuickGui interface used to declare widgets.</param>
	/// <param name="enumType">The particular type of enumeration whose possible values should be displayed.</param>
	/// <param name="selectedEnumValue">The currently-selected value of the enumeration.</param>
	/// <param name="nameLookupFunc">If not null, a function that will translate enum values to their human-readable names.</param>
	/// <param name="modifiers">An optional list of modifications to make to the widget. Use the QuickWidgetModifiers class to access a quick list of modifiers.</param>
	public static void EnumDropList(this IQuickGui gui, Type enumType, ref object selectedEnumValue, Func<object, string>? nameLookupFunc, params IQuickWidgetModifier<DropList>?[]? modifiers)
	{
		if (enumType == null)
		{
			throw new ArgumentNullException("enumType");
		}
		if (selectedEnumValue == null)
		{
			throw new ArgumentNullException("selectedEnumValue");
		}
		if (!enumType.IsEnum)
		{
			throw new ArgumentException("The specified type is not an enum type.", "enumType");
		}
		EnumInfo ei = GetEnumInfo(enumType);
		using TempList<string> names = TempList<string>.Alloc();
		if (nameLookupFunc != null)
		{
			long[] values = ei.Values;
			foreach (long value in values)
			{
				names.Add(nameLookupFunc(Enum.ToObject(enumType, value)));
			}
		}
		else
		{
			names.AddRange(ei.Names);
		}
		long curValue = Convert.ToInt64(selectedEnumValue);
		long newValue = ((!ei.IsFlagsEnum) ? SingleEnumDropList(gui, ei, curValue, names, modifiers) : FlagsEnumDropList(gui, ei, curValue, names, (nameLookupFunc != null) ? nameLookupFunc(selectedEnumValue) : (selectedEnumValue.ToString() ?? ""), modifiers));
		selectedEnumValue = Enum.ToObject(enumType, newValue);
	}

	/// <summary>
	/// Declares a DropList widget that that allows the value of an enumeration type to be selected.
	/// </summary>
	/// <param name="gui">The IQuickGui interface used to declare widgets.</param>
	/// <param name="enumType">The particular type of enumeration whose possible values should be displayed.</param>
	/// <param name="selectedEnumValue">The currently-selected value of the enumeration.</param>
	/// <param name="modifiers">An optional list of modifications to make to the widget. Use the QuickWidgetModifiers class to access a quick list of modifiers.</param>
	public static void EnumDropList(this IQuickGui gui, Type enumType, ref object selectedEnumValue, params IQuickWidgetModifier<DropList>?[]? modifiers)
	{
		gui.EnumDropList(enumType, ref selectedEnumValue, null, modifiers);
	}

	/// <summary>
	/// Declares a DropList widget that that allows the value of an enumeration type to be selected.
	/// </summary>
	/// <param name="gui">The IQuickGui interface used to declare widgets.</param>
	/// <param name="enumType">The particular type of enumeration whose possible values should be displayed.</param>
	/// <param name="selectedEnumValue">The currently-selected value of the enumeration.</param>
	/// <param name="nameLookupFunc">If not null, a function that will translate enum values to their human-readable names.</param>
	/// <param name="modifiers">An optional list of modifications to make to the widget. Use the QuickWidgetModifiers class to access a quick list of modifiers.</param>
	/// <returns>The currently-selected value of the enumeration after being modified by the user.</returns>
	public static object EnumDropList(this IQuickGui gui, Type enumType, object selectedEnumValue, Func<object, string> nameLookupFunc, params IQuickWidgetModifier<DropList>?[]? modifiers)
	{
		gui.EnumDropList(enumType, ref selectedEnumValue, nameLookupFunc, modifiers);
		return selectedEnumValue;
	}

	/// <summary>
	/// Declares a DropList widget that that allows the value of an enumeration type to be selected.
	/// </summary>
	/// <param name="gui">The IQuickGui interface used to declare widgets.</param>
	/// <param name="enumType">The particular type of enumeration whose possible values should be displayed.</param>
	/// <param name="selectedEnumValue">The currently-selected value of the enumeration.</param>
	/// <param name="modifiers">An optional list of modifications to make to the widget. Use the QuickWidgetModifiers class to access a quick list of modifiers.</param>
	/// <returns>The currently-selected value of the enumeration after being modified by the user.</returns>
	public static object EnumDropList(this IQuickGui gui, Type enumType, object selectedEnumValue, params IQuickWidgetModifier<DropList>?[]? modifiers)
	{
		gui.EnumDropList(enumType, ref selectedEnumValue, null, modifiers);
		return selectedEnumValue;
	}

	/// <summary>
	/// Declares a DropList widget that that allows the value of a single-valued enumeration type to be selected.
	/// </summary>
	private static long SingleEnumDropList(IQuickGui gui, EnumInfo ei, long curValue, List<string> names, IQuickWidgetModifier<DropList>?[]? modifiers)
	{
		int selectedIndex = Array.IndexOf(ei.Values, curValue);
		gui.DropList(names, ref selectedIndex, modifiers);
		if (selectedIndex < 0)
		{
			return curValue;
		}
		return ei.Values[selectedIndex];
	}

	/// <summary>
	/// Declares a DropList widget that that allows the value of a multi-valued [Flags] enumeration type to be selected.
	/// </summary>
	private static long FlagsEnumDropList(IQuickGui gui, EnumInfo ei, long curValue, List<string> names, string curValueText, IQuickWidgetModifier<DropList>?[]? modifiers)
	{
		using TempHashSet<int> selectedIndices = TempHashSet<int>.Alloc();
		using TempHashSet<int> newSelectedIndices = TempHashSet<int>.Alloc();
		AddSelectionsToSet(ei, curValue, selectedIndices);
		foreach (int i in selectedIndices)
		{
			newSelectedIndices.Add(i);
		}
		gui.MultiDropList(curValueText, ToggleButton.Style.Check, names, newSelectedIndices, modifiers);
		long newValue = curValue;
		foreach (int addedIndex in GetAddedIndices(selectedIndices, newSelectedIndices))
		{
			long addedVal = ei.Values[addedIndex];
			newValue = ((addedVal != 0L) ? (newValue | addedVal) : 0);
		}
		foreach (int removedIndex in GetRemovedIndices(selectedIndices, newSelectedIndices))
		{
			long removedVal = ei.Values[removedIndex];
			newValue &= ~removedVal;
		}
		return newValue;
	}

	/// <summary>
	/// Adds the currently-selected values to the specified set.
	/// </summary>
	private static void AddSelectionsToSet(EnumInfo ei, long curValue, HashSet<int> selectedIndices)
	{
		for (int i = 0; i < ei.Values.Length; i++)
		{
			long val = ei.Values[i];
			if (val == 0L)
			{
				if (curValue == 0L)
				{
					selectedIndices.Add(i);
				}
			}
			else if ((curValue & val) == val)
			{
				selectedIndices.Add(i);
			}
		}
	}

	/// <summary>
	/// Returns the indices in newSelectedIndices that are not contained in oldSelectedIndices.
	/// </summary>
	private static IEnumerable<int> GetAddedIndices(HashSet<int> oldSelectedIndices, HashSet<int> newSelectedIndices)
	{
		foreach (int i in newSelectedIndices)
		{
			if (!oldSelectedIndices.Contains(i))
			{
				yield return i;
			}
		}
	}

	/// <summary>
	/// Returns the indices in oldSelectedIndices that are not contained in newSelectedIndices.
	/// </summary>
	private static IEnumerable<int> GetRemovedIndices(HashSet<int> oldSelectedIndices, HashSet<int> newSelectedIndices)
	{
		return GetAddedIndices(newSelectedIndices, oldSelectedIndices);
	}

	/// <summary>
	/// Returns the EnumInfo object for the specified enum type.
	/// </summary>
	private static EnumInfo GetEnumInfo(Type enumType)
	{
		lock (_enumInfos)
		{
			if (!_enumInfos.TryGetValue(enumType, out EnumInfo ei))
			{
				_enumInfos.Add(enumType, ei = new EnumInfo(enumType));
			}
			return ei;
		}
	}
}
