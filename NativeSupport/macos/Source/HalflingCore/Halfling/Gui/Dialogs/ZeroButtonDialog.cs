using System;
using Halfling.Geometry;
using Halfling.Graphics.RenderTrees;
using Halfling.Serialization;

namespace Halfling.Gui.Dialogs;

/// <summary>
/// Shows a message to the user without having any way for the user to close the dialog.
/// The dialog should be automatically closed by the application.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
public class ZeroButtonDialog : DialogBase
{
	/// <summary>
	/// If creating a new ZeroButtonDialog without specifying the copySettingsFrom parameter, then its settings will be copied from here.
	/// </summary>
	public static ZeroButtonDialog Default
	{
		get
		{
			if (field == null)
			{
				field = new ZeroButtonDialog(null, "");
				field.OuterBox.CopySettingsFrom(LayoutBox.Default);
				field.OuterBox.AnchorRect = AnchorPresets.Center;
				field.OuterBox.X = -200f;
				field.OuterBox.Width = 400f;
				field.OuterBox.AutoSize.AutoHeightMode = AutoSizeMode.Enable;
				field.OuterBox.AutoSize.Anchor = new Vector2(0.5f, 0.5f);
				field.OuterBox.AutoSize.MinHeight = 100f;
				field.OuterBox.Children.LayoutAlgorithm = LayoutAlgorithms.StretchTopToBottom;
				field.OuterBox.Children.BorderPadding = new Borders(10f);
				field.OuterBox.DockedChildren.BorderPadding = new Borders(10f, 10f, 10f, 10f);
				field.OuterBox.RenderSettings.PerformanceMode = RenderPerformanceMode.Static;
				field.MessageLabel.CopySettingsFrom(Label.Default);
				field.MessageLabel.AnchorRect = AnchorPresets.Fill;
				field.MessageLabel.AutoSize.AutoHeightMode = AutoSizeMode.CalculateOnly;
			}
			return field;
		}
		set;
	}

	/// <summary>
	/// Gets the settings for the outer-most LayoutBox containing all of the dialog widgets.
	/// This property will be copied by the CopySettingsFrom() method by calling its own CopySettingsFrom() method.
	/// </summary>
	[Serialize(Optional = true, ReadContentOnly = true)]
	public LayoutBox OuterBox { get; }

	/// <summary>
	/// Gets the settings for the Label displaying the message to the user.
	/// This property will be copied by the CopySettingsFrom() method by calling its own CopySettingsFrom() method.
	/// </summary>
	[Serialize(Optional = true, ReadContentOnly = true)]
	public Label MessageLabel { get; }

	/// <summary>
	/// Creates a new ZeroButtonDialog that displays the specified message to the user.
	/// </summary>
	/// <param name="copySettingsFrom">If not null, copies settings from the specified ZeroButtonDialog.</param>
	/// <param name="message">The text to display on the message label.</param>
	public ZeroButtonDialog(ZeroButtonDialog? copySettingsFrom, string message)
	{
		if (message == null)
		{
			throw new ArgumentNullException("message");
		}
		OuterBox = new LayoutBox(null);
		AddChild(OuterBox);
		MessageLabel = new Label(null);
		OuterBox.AddChild(MessageLabel);
		if (copySettingsFrom != null)
		{
			CopySettingsFrom(copySettingsFrom);
		}
		MessageLabel.Text = message;
	}

	/// <summary>
	/// Creates a new ZeroButtonDialog that displays the specified message to the user, copying settings from ZeroButtonDialog.Default.
	/// </summary>
	/// <param name="message">The text to display on the message label.</param>
	public ZeroButtonDialog(string message)
		: this(Default, message)
	{
	}

	/// <summary>
	/// Copies settings from the specified ZeroButtonDialog.
	/// All properties that will be copied are documented as such; any other properties will not be copied.
	/// </summary>
	public void CopySettingsFrom(ZeroButtonDialog other)
	{
		if (other == null)
		{
			throw new ArgumentNullException("other");
		}
		CopySettingsFrom((DialogBase)other);
		OuterBox.CopySettingsFrom(other.OuterBox);
		MessageLabel.CopySettingsFrom(other.MessageLabel);
	}

	/// <summary>
	/// Returns the string representation of this dialog.
	/// </summary>
	public override string ToString()
	{
		return base.ToString() + " \"" + MessageLabel.Text + "\"";
	}
}
