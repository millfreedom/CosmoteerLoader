using System;
using Halfling.Events;
using Halfling.Graphics;
using Halfling.Graphics.Text;
using Halfling.Gui.Components.Graphics;
using Halfling.Gui.Components.Text;
using Halfling.Serialization;

namespace Halfling.Gui;

/// <summary>
/// A widget that displays a simple text label.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
public class Label : StaticWidget, IModifiableTextProvider, ITextProvider
{
	/// <summary>
	/// If creating a new Label via the default constructor, then its settings will be copied from here.
	/// </summary>
	public new static Label Default
	{
		get
		{
			if (field == null)
			{
				field = new Label(null);
				field.CopySettingsFrom(StaticWidget.Default);
				field.NineSlice.Flags = NineSliceFlags.None;
				field.InputBlockMode = InputBlockMode.Auto;
				field.TextRenderer.Font = Font.Default;
				field.TextRenderer.Color = Color.White;
				field.TextRenderer.BackgroundColor = Color.Zero;
				field.TextRenderer.FontSize = 16;
				field.TextRenderer.FontStyle = FontStyle.Regular;
				field.TextRenderer.HAlignment = HAlignment.Center;
				field.TextRenderer.VAlignment = VAlignment.Center;
				field.TextRenderer.OversizeMode = OversizeMode.Wrap;
				field.TextRenderer.XmlFormatting = false;
			}
			return field;
		}
		set;
	}

	/// <summary>
	/// Gets the settings for how this label's text is rendered.
	/// This property will be copied by the CopySettingsFrom() method by calling its own CopySettingsFrom() method.
	/// </summary>
	[Serialize(Optional = true, ReadContentOnly = true)]
	public WidgetTextRenderer TextRenderer { get; }

	/// <summary>
	/// Gets or sets this label's text.
	/// This is a simple shortcut property for TextRenderer.Text.
	/// This property will be copied by the CopySettingsFrom() method.
	/// </summary>
	[Serialize(Optional = true)]
	public string Text
	{
		get
		{
			return TextRenderer.Text;
		}
		set
		{
			TextRenderer.Text = value;
		}
	}

	/// <summary>
	/// Gets or sets an ITextProvider object that, if not null, will keep this Label's Text property updated to match the ITextProvider.
	/// This property will be copied by the CopySettingsFrom() method.
	/// </summary>
	[Serialize(Optional = true)]
	public ITextProvider? TextProvider
	{
		get
		{
			return TextRenderer.TextProvider;
		}
		set
		{
			TextRenderer.TextProvider = value;
		}
	}

	/// <summary>
	/// Invoked when the value of the Text property has changed.
	/// This is a simple shortcut event for TextRenderer.TextChanged.
	/// </summary>
	public event EventHandler<ValueChangedEventArgs<string>> TextChanged
	{
		add
		{
			TextRenderer.TextChanged += value;
		}
		remove
		{
			TextRenderer.TextChanged -= value;
		}
	}

	/// <summary>
	/// Creates a new Label.
	/// </summary>
	/// <param name="copySettingsFrom">If not null, copies settings from the specified Label.</param>
	public Label(Label? copySettingsFrom)
		: base(null)
	{
		TextRenderer = new WidgetTextRenderer(this);
		Components.Add(TextRenderer);
		AutoSize.DesiredSizeProvider = TextRenderer;
		if (copySettingsFrom != null)
		{
			CopySettingsFrom(copySettingsFrom);
		}
	}

	/// <summary>
	/// Creates a new Label, copying settings from Label.Default.
	/// </summary>
	public Label()
		: this(Default)
	{
	}

	/// <summary>
	/// Copies settings from the specified Label.
	/// All properties that will be copied are documented as such; any other properties will not be copied.
	/// </summary>
	public void CopySettingsFrom(Label other)
	{
		if (other == null)
		{
			throw new ArgumentNullException("other");
		}
		DoCopySettingsFrom(base.CopySettingsFrom, other, () =>
		{
			TextRenderer.CopySettingsFrom(other.TextRenderer);
		});
	}
}
