using System;

namespace Halfling.Gui.Quick.WidgetTypes;

/// <summary>
/// Contains inner classes for each of the possible MenuToggleItem styles.
/// </summary>
public static class MenuToggleItemType
{
	/// <summary>
	/// Represents the type of a quick-mode "check"-style MenuToggleItem widget.
	/// </summary>
	public class Check : IQuickWidgetType<MenuToggleItem>
	{
		public static readonly Check Instance = new Check();

		/// <summary>
		/// Gets or sets the default settings for a quick-mode "check"-style MenuToggleItem widget.
		/// </summary>
		public static MenuToggleItem DefaultCheck
		{
			get
			{
				if (field == null)
				{
					field = new MenuToggleItem(MenuToggleItem.DefaultCheck);
				}
				return field;
			}
			set;
		}

		private Check()
		{
		}

		/// <summary>
		/// Creates and returns a new quick-mode "check"-style MenuToggleItem widget.
		/// </summary>
		public MenuToggleItem Create()
		{
			return new MenuToggleItem(DefaultCheck);
		}
	}

	/// <summary>
	/// Represents the type of a quick-mode "radio"-style MenuToggleItem widget.
	/// </summary>
	public class Radio : IQuickWidgetType<MenuToggleItem>
	{
		public static readonly Radio Instance = new Radio();

		/// <summary>
		/// Gets or sets the default settings for a quick-mode "radio"-style MenuToggleItem widget.
		/// </summary>
		public static MenuToggleItem DefaultRadio
		{
			get
			{
				if (field == null)
				{
					field = new MenuToggleItem(MenuToggleItem.DefaultRadio);
				}
				return field;
			}
			set;
		}

		private Radio()
		{
		}

		/// <summary>
		/// Creates and returns a new quick-mode "radio"-style MenuToggleItem widget.
		/// </summary>
		public MenuToggleItem Create()
		{
			return new MenuToggleItem(DefaultRadio);
		}
	}

	/// <summary>
	/// Returns the IQuickWidgetType instance for the specified ToggleButton.Style.
	/// </summary>
	public static IQuickWidgetType<MenuToggleItem> GetTypeInstanceForStyle(ToggleButton.Style style)
	{
		return style switch
		{
			ToggleButton.Style.Check => (IQuickWidgetType<MenuToggleItem>)Check.Instance, 
			ToggleButton.Style.Radio => Radio.Instance, 
			_ => throw new NotSupportedException($"Unknown style '{style}'."), 
		};
	}
}
