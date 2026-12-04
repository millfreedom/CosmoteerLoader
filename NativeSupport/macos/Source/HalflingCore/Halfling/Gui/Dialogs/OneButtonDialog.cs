using System;
using System.Threading.Tasks;
using Halfling.Geometry;
using Halfling.Graphics.RenderTrees;
using Halfling.Input;
using Halfling.Serialization;

namespace Halfling.Gui.Dialogs;

/// <summary>
/// Shows a message to the user, prompting them to press a button.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
public class OneButtonDialog : DialogBase
{
	/// <summary>
	/// If creating a new OneButtonDialog without specifying the copySettingsFrom parameter, then its settings will be copied from here.
	/// </summary>
	public static OneButtonDialog Default
	{
		get
		{
			if (field == null)
			{
				field = new OneButtonDialog(null, "", null);
				field.OuterBox.CopySettingsFrom(LayoutBox.Default);
				field.OuterBox.AnchorRect = AnchorPresets.Center;
				field.OuterBox.X = -200f;
				field.OuterBox.Width = 400f;
				field.OuterBox.AutoSize.AutoHeightMode = AutoSizeMode.Enable;
				field.OuterBox.AutoSize.Anchor = new Vector2(0.5f, 0.5f);
				field.OuterBox.AutoSize.MinHeight = 150f;
				field.OuterBox.Children.LayoutAlgorithm = LayoutAlgorithms.StretchTopToBottom;
				field.OuterBox.Children.BorderPadding = new Borders(10f);
				field.OuterBox.DockedChildren.BorderPadding = new Borders(10f, 0f, 10f, 10f);
				field.OuterBox.RenderSettings.PerformanceMode = RenderPerformanceMode.Static;
				field.MessageLabel.CopySettingsFrom(Label.Default);
				field.MessageLabel.AnchorRect = AnchorPresets.Fill;
				field.MessageLabel.AutoSize.AutoHeightMode = AutoSizeMode.CalculateOnly;
				field.ButtonBox.CopySettingsFrom(LayoutBox.Default);
				field.ButtonBox.Height = 50f;
				field.ButtonBox.DockMode = DockMode.Bottom;
				field.ButtonBox.NineSlice.SelfActive = false;
				field.Button.CopySettingsFrom(Halfling.Gui.Button.Default);
				field.Button.PercentileRect = new Rect(25f, 0f, 50f, 100f);
				field.Button.Text = "Okay";
				field.Button.Hotkey = App.Keyboard.CreateHotkey(Key.ViEnter);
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
	/// Gets the settings for the LayoutBox that contains the button.
	/// This property will be copied by the CopySettingsFrom() method by calling its own CopySettingsFrom() method.
	/// </summary>
	[Serialize(Optional = true, ReadContentOnly = true)]
	public LayoutBox ButtonBox { get; }

	/// <summary>
	/// Gets the settings for the button that the player can press to close the dialog.
	/// This property will be copied by the CopySettingsFrom() method by calling its own CopySettingsFrom() method.
	/// </summary>
	[Serialize(Optional = true, ReadContentOnly = true)]
	public Button Button { get; }

	/// <summary>
	/// Invoked after the button has been clicked and the dialog has been popped off the state stack.
	/// </summary>
	public event EventHandler<EventArgs>? ButtonClicked;

	/// <summary>
	/// Creates a new OneButtonDialog that displays the specified message and button to the user.
	/// </summary>
	/// <param name="copySettingsFrom">If not null, copies settings from the specified OneButtonDialog.</param>
	/// <param name="message">The text to display on the message label.</param>
	/// <param name="buttonText">If not null, the text to display on the button.</param>
	public OneButtonDialog(OneButtonDialog? copySettingsFrom, string message, string? buttonText = null)
	{
		if (message == null)
		{
			throw new ArgumentNullException("message");
		}
		OuterBox = new LayoutBox(null);
		AddChild(OuterBox);
		ButtonBox = new LayoutBox(null);
		OuterBox.DockedChildren.Add(ButtonBox);
		Button = new Button(null);
		ButtonBox.AddChild(Button);
		Button.Clicked += delegate
		{
			App.Director.PopState(this);
			ButtonClicked?.Invoke(this, EventArgs.Empty);
		};
		MessageLabel = new Label(null);
		OuterBox.AddChild(MessageLabel);
		if (copySettingsFrom != null)
		{
			CopySettingsFrom(copySettingsFrom);
		}
		MessageLabel.Text = message;
		if (buttonText != null)
		{
			Button.Text = buttonText;
		}
	}

	/// <summary>
	/// Creates a new OneButtonDialog that displays the specified message and button to the user, copying settings from OneButtonDialog.Default.
	/// </summary>
	/// <param name="message">The text to display on the message label.</param>
	/// <param name="buttonText">If not null, the text to display on the button.</param>
	public OneButtonDialog(string message, string? buttonText = null)
		: this(Default, message, buttonText)
	{
	}

	/// <summary>
	/// Shows a OneButtonDialog that displays the specified message and button to the user.
	/// </summary>
	/// <param name="copySettingsFrom">If not null, copies settings from the specified OneButtonDialog.</param>
	/// <param name="message">The text to display on the message label.</param>
	/// <param name="buttonText">If not null, the text to display on the button.</param>
	public static Task Show(OneButtonDialog copySettingsFrom, string message, string? buttonText = null)
	{
		OneButtonDialog dialog = new OneButtonDialog(copySettingsFrom, message, buttonText);
		return App.Director.PushState(dialog);
	}

	/// <summary>
	/// Shows a OneButtonDialog that displays the specified message and button to the user, copying settings from OneButtonDialog.Default.
	/// </summary>
	/// <param name="message">The text to display on the message label.</param>
	/// <param name="buttonText">If not null, the text to display on the button.</param>
	public static Task Show(string message, string? buttonText = null)
	{
		OneButtonDialog dialog = new OneButtonDialog(message, buttonText);
		return App.Director.PushState(dialog);
	}

	/// <summary>
	/// Copies settings from the specified OneButtonDialog.
	/// All properties that will be copied are documented as such; any other properties will not be copied.
	/// </summary>
	public void CopySettingsFrom(OneButtonDialog other)
	{
		if (other == null)
		{
			throw new ArgumentNullException("other");
		}
		CopySettingsFrom((DialogBase)other);
		OuterBox.CopySettingsFrom(other.OuterBox);
		MessageLabel.CopySettingsFrom(other.MessageLabel);
		ButtonBox.CopySettingsFrom(other.ButtonBox);
		Button.CopySettingsFrom(other.Button);
	}

	/// <summary>
	/// Returns the string representation of this dialog.
	/// </summary>
	public override string ToString()
	{
		return base.ToString() + " \"" + MessageLabel.Text + "\"";
	}
}
