using System;
using System.Threading.Tasks;
using Halfling.Geometry;
using Halfling.Graphics;
using Halfling.Graphics.Text;
using Halfling.Serialization;

namespace Halfling.Gui.Dialogs;

/// <summary>
/// Displays an exception to the user, prompting them to press a button.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
public class ExceptionDialog : DialogBase
{
	/// <summary>
	/// If creating a new ExceptionDialog without specifying the copySettingsFrom parameter, then its settings will be copied from here.
	/// </summary>
	public static ExceptionDialog Default
	{
		get
		{
			if (field == null)
			{
				field = new ExceptionDialog(null, new Exception("DEFAULT"));
				field.OuterBox.CopySettingsFrom(LayoutBox.Default);
				field.OuterBox.AnchorRect = AnchorPresets.Center;
				field.OuterBox.Rect = Rect.FromEdges(-400f, -250f, 400f, 250f);
				field.OuterBox.Children.LayoutAlgorithm = LayoutAlgorithms.StretchTopToBottom;
				field.OuterBox.Children.BorderPadding = new Borders(10f);
				field.OuterBox.DockedChildren.BorderPadding = new Borders(10f, 10f, 10f, 10f);
				field.ErrorLabel.CopySettingsFrom(Label.Default);
				field.ErrorLabel.Text = "An error has occurred.";
				field.ErrorLabel.TextRenderer.Color = Color.Red;
				field.ErrorLabel.DockMode = DockMode.Top;
				field.ErrorLabel.AutoSize.AutoHeightMode = AutoSizeMode.Enable;
				field.ExceptionField.CopySettingsFrom(TextEditField.DefaultMultiLine);
				field.ExceptionField.AnchorRect = AnchorPresets.Fill;
				field.ExceptionField.StateEnabledTextRenderer.OversizeMode = OversizeMode.Wrap;
				field.ExceptionField.StateDisabledTextRenderer.OversizeMode = OversizeMode.Wrap;
				field.ExceptionField.SettingsCopied += (object? sender, SettingsCopiedEventArgs args) =>
				{
					TextEditField textEditField = (TextEditField)args.DestWidget;
					textEditField.InternalTextField.ComponentToggles.Remove(textEditField.TextEditController);
					textEditField.TextEditController.SelfActive = false;
				};
				field.ButtonBox.CopySettingsFrom(LayoutBox.Default);
				field.ButtonBox.Height = 50f;
				field.ButtonBox.DockMode = DockMode.Bottom;
				field.ButtonBox.NineSlice.SelfActive = false;
				field.Button.CopySettingsFrom(Halfling.Gui.Button.Default);
				field.Button.PercentileRect = new Rect(25f, 0f, 50f, 100f);
				field.Button.Text = "Okay";
				field.Button.Hotkey = App.Keyboard.ViEnter;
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
	/// Gets the settings for the label that displays and error message.
	/// This property will be copied by the CopySettingsFrom() method by calling its own CopySettingsFrom() method.
	/// </summary>
	[Serialize(Optional = true, ReadContentOnly = true)]
	public Label ErrorLabel { get; }

	/// <summary>
	/// Gets the settings for the read-only TextEditField containing the exception text.
	/// This property will be copied by the CopySettingsFrom() method by calling its own CopySettingsFrom() method.
	/// </summary>
	[Serialize(Optional = true, ReadContentOnly = true)]
	public TextEditField ExceptionField { get; }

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
	/// Creates a new ExceptionDialog that displays the specified exception and button to the user.
	/// </summary>
	/// <param name="copySettingsFrom">If not null, copies settings from the specified ExceptionDialog.</param>
	/// <param name="exception">The exception whose message and stack trace should be displayed to the user.</param>
	/// <param name="errorLabelText">If not null, the text to display on the error label.</param>
	/// <param name="buttonText">If not null, the text to display on the button.</param>
	public ExceptionDialog(ExceptionDialog? copySettingsFrom, Exception exception, string? errorLabelText = null, string? buttonText = null)
		: this(copySettingsFrom, exception.ToString(), errorLabelText, buttonText)
	{
	}

	/// <summary>
	/// Creates a new ExceptionDialog that displays the specified exception and button to the user.
	/// </summary>
	/// <param name="copySettingsFrom">If not null, copies settings from the specified ExceptionDialog.</param>
	/// <param name="exception">The exception message to be displayed to the user.</param>
	/// <param name="errorLabelText">If not null, the text to display on the error label.</param>
	/// <param name="buttonText">If not null, the text to display on the button.</param>
	public ExceptionDialog(ExceptionDialog? copySettingsFrom, string exception, string? errorLabelText = null, string? buttonText = null)
	{
		if (exception == null)
		{
			throw new ArgumentNullException("exception");
		}
		OuterBox = new LayoutBox(null);
		AddChild(OuterBox);
		ErrorLabel = new Label(null);
		OuterBox.DockedChildren.Add(ErrorLabel);
		ButtonBox = new LayoutBox(null);
		OuterBox.DockedChildren.Add(ButtonBox);
		Button = new Button(null);
		ButtonBox.AddChild(Button);
		Button.Clicked += delegate
		{
			App.Director.PopState(this);
			ButtonClicked?.Invoke(this, EventArgs.Empty);
		};
		ExceptionField = new TextEditField(null);
		OuterBox.AddChild(ExceptionField);
		if (copySettingsFrom != null)
		{
			CopySettingsFrom(copySettingsFrom);
		}
		ExceptionField.Text = exception;
		if (errorLabelText != null)
		{
			ErrorLabel.Text = errorLabelText;
		}
		if (buttonText != null)
		{
			Button.Text = buttonText;
		}
	}

	/// <summary>
	/// Creates a new ExceptionDialog that displays the specified exception and button to the user, copying settings from ExceptionDialog.Default.
	/// </summary>
	/// <param name="exception">The exception whose message and stack trace should be displayed to the user.</param>
	/// <param name="errorLabelText">If not null, the text to display on the error label.</param>
	/// <param name="buttonText">If not null, the text to display on the button.</param>
	public ExceptionDialog(Exception exception, string? errorLabelText = null, string? buttonText = null)
		: this(exception.ToString(), errorLabelText, buttonText)
	{
	}

	/// <summary>
	/// Creates a new ExceptionDialog that displays the specified exception and button to the user, copying settings from ExceptionDialog.Default.
	/// </summary>
	/// <param name="exception">The exception message to be be displayed to the user.</param>
	/// <param name="errorLabelText">If not null, the text to display on the error label.</param>
	/// <param name="buttonText">If not null, the text to display on the button.</param>
	public ExceptionDialog(string exception, string? errorLabelText = null, string? buttonText = null)
		: this(Default, exception, errorLabelText, buttonText)
	{
	}

	/// <summary>
	/// Shows a ExceptionDialog that displays the specified exception and button to the user.
	/// </summary>
	/// <param name="copySettingsFrom">If not null, copies settings from the specified ExceptionDialog.</param>
	/// <param name="exception">The exception whose message and stack trace should be displayed to the user.</param>
	/// <param name="errorLabelText">If not null, the text to display on the error label.</param>
	/// <param name="buttonText">If not null, the text to display on the button.</param>
	public static Task Show(ExceptionDialog? copySettingsFrom, Exception exception, string? errorLabelText = null, string? buttonText = null)
	{
		ExceptionDialog dialog = new ExceptionDialog(copySettingsFrom, exception, errorLabelText, buttonText);
		return App.Director.PushState(dialog);
	}

	/// <summary>
	/// Shows a ExceptionDialog that displays the specified exception and button to the user.
	/// </summary>
	/// <param name="copySettingsFrom">If not null, copies settings from the specified ExceptionDialog.</param>
	/// <param name="exception">The exception message to be displayed to the user.</param>
	/// <param name="errorLabelText">If not null, the text to display on the error label.</param>
	/// <param name="buttonText">If not null, the text to display on the button.</param>
	public static Task Show(ExceptionDialog? copySettingsFrom, string exception, string? errorLabelText = null, string? buttonText = null)
	{
		ExceptionDialog dialog = new ExceptionDialog(copySettingsFrom, exception, errorLabelText, buttonText);
		return App.Director.PushState(dialog);
	}

	/// <summary>
	/// Shows a ExceptionDialog that displays the specified exception and button to the user, copying settings from ExceptionDialog.Default.
	/// </summary>
	/// <param name="exception">The exception whose message and stack trace should be displayed to the user.</param>
	/// <param name="errorLabelText">If not null, the text to display on the error label.</param>
	/// <param name="buttonText">If not null, the text to display on the button.</param>
	public static Task Show(Exception exception, string? errorLabelText = null, string? buttonText = null)
	{
		ExceptionDialog dialog = new ExceptionDialog(exception, errorLabelText, buttonText);
		return App.Director.PushState(dialog);
	}

	/// <summary>
	/// Shows a ExceptionDialog that displays the specified exception and button to the user, copying settings from ExceptionDialog.Default.
	/// </summary>
	/// <param name="exception">The exception message to be displayed to the user.</param>
	/// <param name="errorLabelText">If not null, the text to display on the error label.</param>
	/// <param name="buttonText">If not null, the text to display on the button.</param>
	public static Task Show(string exception, string? errorLabelText = null, string? buttonText = null)
	{
		ExceptionDialog dialog = new ExceptionDialog(exception, errorLabelText, buttonText);
		return App.Director.PushState(dialog);
	}

	/// <summary>
	/// Copies settings from the specified ExceptionDialog.
	/// All properties that will be copied are documented as such; any other properties will not be copied.
	/// </summary>
	public void CopySettingsFrom(ExceptionDialog other)
	{
		if (other == null)
		{
			throw new ArgumentNullException("other");
		}
		CopySettingsFrom((DialogBase)other);
		OuterBox.CopySettingsFrom(other.OuterBox);
		ErrorLabel.CopySettingsFrom(other.ErrorLabel);
		ExceptionField.CopySettingsFrom(other.ExceptionField);
		ButtonBox.CopySettingsFrom(other.ButtonBox);
		Button.CopySettingsFrom(other.Button);
	}
}
