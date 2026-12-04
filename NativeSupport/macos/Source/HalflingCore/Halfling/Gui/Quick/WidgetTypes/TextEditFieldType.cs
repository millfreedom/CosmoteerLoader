using System;

namespace Halfling.Gui.Quick.WidgetTypes;

/// <summary>
/// Contains inner classes for each of the possible TextEditField styles.
/// </summary>
public static class TextEditFieldType
{
	/// <summary>
	/// Represents the type of a quick-mode single-line TextEditField widget.
	/// </summary>
	public class SingleLine : IQuickWidgetType<TextEditField>
	{
		public static readonly SingleLine Instance = new SingleLine();

		/// <summary>
		/// Gets or sets the default settings for a quick-mode single-line TextEditField widget.
		/// </summary>
		public static TextEditField DefaultSingleLine
		{
			get
			{
				if (field == null)
				{
					field = new TextEditField(TextEditField.DefaultSingleLine);
					field.Width = 100f;
					field.Height = 28f;
				}
				return field;
			}
			set;
		}

		private SingleLine()
		{
		}

		/// <summary>
		/// Creates a new quick-mode single-line TextEditField widget.
		/// </summary>
		public TextEditField Create()
		{
			return new TextEditField(DefaultSingleLine);
		}
	}

	/// <summary>
	/// Represents the type of a quick-mode single-line password TextEditField widget.
	/// </summary>
	public class SingleLinePassword : IQuickWidgetType<TextEditField>
	{
		public static readonly SingleLinePassword Instance = new SingleLinePassword();

		/// <summary>
		/// Gets or sets the default settings for a quick-mode single-line password TextEditField widget.
		/// </summary>
		public static TextEditField DefaultSingleLinePassword
		{
			get
			{
				if (field == null)
				{
					field = new TextEditField(TextEditField.DefaultSingleLinePassword);
					field.Width = 100f;
					field.Height = 28f;
				}
				return field;
			}
			set;
		}

		private SingleLinePassword()
		{
		}

		/// <summary>
		/// Creates a new quick-mode single-line password TextEditField widget.
		/// </summary>
		public TextEditField Create()
		{
			return new TextEditField(DefaultSingleLinePassword);
		}
	}

	/// <summary>
	/// Represents the type of a quick-mode multi-line TextEditField widget.
	/// </summary>
	public class MultiLine : IQuickWidgetType<TextEditField>
	{
		public static readonly MultiLine Instance = new MultiLine();

		/// <summary>
		/// Gets or sets the default settings for a quick-mode multi-line TextEditField widget.
		/// </summary>
		public static TextEditField DefaultMultiLine
		{
			get
			{
				if (field == null)
				{
					field = new TextEditField(TextEditField.DefaultMultiLine);
					field.Width = 100f;
					field.Height = 88f;
				}
				return field;
			}
			set;
		}

		private MultiLine()
		{
		}

		/// <summary>
		/// Creates a new quick-mode single-line multi-line TextEditField widget.
		/// </summary>
		public TextEditField Create()
		{
			return new TextEditField(DefaultMultiLine);
		}
	}

	/// <summary>
	/// Represents the type of a quick-mode multi-line wrapped TextEditField widget.
	/// </summary>
	public class MultiLineWrapped : IQuickWidgetType<TextEditField>
	{
		public static readonly MultiLineWrapped Instance = new MultiLineWrapped();

		/// <summary>
		/// Gets or sets the default settings for a quick-mode multi-line wrapped TextEditField widget.
		/// </summary>
		public static TextEditField DefaultMultiLineWrapped
		{
			get
			{
				if (field == null)
				{
					field = new TextEditField(TextEditField.DefaultMultiLineWrapped);
					field.Width = 100f;
					field.Height = 88f;
				}
				return field;
			}
			set;
		}

		private MultiLineWrapped()
		{
		}

		/// <summary>
		/// Creates a new quick-mode single-line multi-line wrapped TextEditField widget.
		/// </summary>
		public TextEditField Create()
		{
			return new TextEditField(DefaultMultiLineWrapped);
		}
	}

	/// <summary>
	/// Returns the IQuickWidgetType instance for the specified TextEditField.Style.
	/// </summary>
	public static IQuickWidgetType<TextEditField> GetTypeInstanceForStyle(TextEditField.Style style)
	{
		return style switch
		{
			TextEditField.Style.SingleLine => (IQuickWidgetType<TextEditField>)SingleLine.Instance, 
			TextEditField.Style.SingleLinePassword => SingleLinePassword.Instance, 
			TextEditField.Style.MultiLine => MultiLine.Instance, 
			TextEditField.Style.MultiLineWrapped => MultiLineWrapped.Instance, 
			_ => throw new NotSupportedException($"Unknown style '{style}'."), 
		};
	}
}
