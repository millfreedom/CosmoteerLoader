using System;

namespace Halfling.Gui.Quick.WidgetTypes;

/// <summary>
/// Contains inner classes for each of the possible ToggleButton styles.
/// </summary>
public static class ToggleButtonType
{
	/// <summary>
	/// Represents the type of a quick-mode "check"-style ToggleButton widget.
	/// </summary>
	public class Check : IQuickWidgetType<ToggleButton>
	{
		public static readonly Check Instance = new Check();

		/// <summary>
		/// Gets or sets the default settings for a quick-mode ToggleButton widget.
		/// </summary>
		public static ToggleButton DefaultCheck
		{
			get
			{
				if (field == null)
				{
					field = new ToggleButton(ToggleButton.DefaultCheck);
					field.Width = 100f;
					field.Height = 28f;
				}
				return field;
			}
			set;
		}

		private Check()
		{
		}

		/// <summary>
		/// Creates a new quick-mode "check"-style ToggleButton widget.
		/// </summary>
		public ToggleButton Create()
		{
			return new ToggleButton(DefaultCheck);
		}
	}

	/// <summary>
	/// Represents the type of a quick-mode "radio"-style ToggleButton widget.
	/// </summary>
	public class Radio : IQuickWidgetType<ToggleButton>
	{
		public static readonly Radio Instance = new Radio();

		/// <summary>
		/// Gets or sets the default settings for a quick-mode "radio"-style ToggleButton widget.
		/// </summary>
		public static ToggleButton DefaultRadio
		{
			get
			{
				if (field == null)
				{
					field = new ToggleButton(ToggleButton.DefaultRadio);
					field.Width = 100f;
					field.Height = 28f;
				}
				return field;
			}
			set;
		}

		private Radio()
		{
		}

		/// <summary>
		/// Creates a new quick-mode "radio"-style ToggleButton widget.
		/// </summary>
		public ToggleButton Create()
		{
			return new ToggleButton(DefaultRadio);
		}
	}

	/// <summary>
	/// Represents the type of a quick-mode "expander"-style ToggleButton widget.
	/// </summary>
	public class Expander : IQuickWidgetType<ToggleButton>
	{
		public static readonly Expander Instance = new Expander();

		/// <summary>
		/// Gets or sets the default settings for a quick-mode "expander"-style ToggleButton widget.
		/// </summary>
		public static ToggleButton DefaultExpander
		{
			get
			{
				if (field == null)
				{
					field = new ToggleButton(ToggleButton.DefaultExpander);
					field.Width = 100f;
					field.Height = 28f;
				}
				return field;
			}
			set;
		}

		private Expander()
		{
		}

		/// <summary>
		/// Creates a new quick-mode "expander"-style ToggleButton widget.
		/// </summary>
		public ToggleButton Create()
		{
			return new ToggleButton(DefaultExpander);
		}
	}

	/// <summary>
	/// Returns the IQuickWidgetType instance for the specified ToggleButton.Style.
	/// </summary>
	public static IQuickWidgetType<ToggleButton> GetTypeInstanceForStyle(ToggleButton.Style style)
	{
		return style switch
		{
			ToggleButton.Style.Check => (IQuickWidgetType<ToggleButton>)Check.Instance, 
			ToggleButton.Style.Radio => Radio.Instance, 
			ToggleButton.Style.Expander => Expander.Instance, 
			_ => throw new NotSupportedException($"Unknown style '{style}'."), 
		};
	}
}
