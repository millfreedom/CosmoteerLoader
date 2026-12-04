using System;
using System.Threading.Tasks;
using Halfling.Events;
using Halfling.Geometry;
using Halfling.Graphics.RenderTrees;
using Halfling.Input;
using Halfling.Serialization;

namespace Halfling.Gui.Dialogs;

/// <summary>
/// Shows a message to the user, prompting them to edit text and press a button.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
public class OneButtonTextEntryDialog : DialogBase
{
	/// <summary>
	/// If creating a new OneButtonTextEntryDialog without specifying the copySettingsFrom parameter, then its settings will be copied from here.
	/// </summary>
	public static OneButtonTextEntryDialog Default
	{
		get
		{
			if (field == null)
			{
				field = new OneButtonTextEntryDialog(null, "", null, null, null);
				field.OuterBox.CopySettingsFrom(LayoutBox.Default);
				field.OuterBox.AnchorRect = AnchorPresets.Center;
				field.OuterBox.X = -200f;
				field.OuterBox.Width = 400f;
				field.OuterBox.AutoSize.AutoHeightMode = AutoSizeMode.Enable;
				field.OuterBox.AutoSize.Anchor = new Vector2(0.5f, 0.5f);
				field.OuterBox.AutoSize.MinHeight = 150f;
				field.OuterBox.DockedChildren.BorderPadding = new Borders(10f);
				field.OuterBox.DockedChildren.WidgetPadding = new Vector2(10f, 10f);
				field.OuterBox.DockedChildren.RemainderPadding = new Borders(0f, 10f, 0f, 0f);
				field.OuterBox.RenderSettings.PerformanceMode = RenderPerformanceMode.Static;
				field.MessageLabel.CopySettingsFrom(Label.Default);
				field.MessageLabel.DockMode = DockMode.Top;
				field.MessageLabel.AutoSize.AutoHeightMode = AutoSizeMode.Enable;
				field.TextEditField.CopySettingsFrom(Halfling.Gui.TextEditField.DefaultSingleLine);
				field.TextEditField.DockMode = DockMode.Top;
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
	/// Gets the settings for the TextEditBox in which the user can enter text.
	/// This property will be copied by the CopySettingsFrom() method by calling its own CopySettingsFrom() method.
	/// </summary>
	[Serialize(Optional = true, ReadContentOnly = true)]
	public TextEditField TextEditField { get; }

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
	/// Gets the callback used to validate the entered text.
	/// The player will not be able to press the button until the text is valid.
	/// </summary>
	public Predicate<string>? Validator { get; set; }

	/// <summary>
	/// Gets the text that was entered by the user.
	/// </summary>
	public string Text => TextEditField.Text;

	/// <summary>
	/// Invoked after the button has been clicked and the dialog has been popped off the state stack.
	/// </summary>
	public event EventHandler<EventArgs>? ButtonClicked;

	/// <summary>
	/// Creates a new OneButtonTextEntryDialog that allows the user to edit the specified text and displays the specified message and button.
	/// </summary>
	/// <param name="copySettingsFrom">If not null, copies settings from the specified OneButtonDialog.</param>
	/// <param name="message">The text to display on the message label.</param>
	/// <param name="initText">The initial text to display in the text edit field before the user has an opportunity to change it.</param>
	/// <param name="buttonText">If not null, the text to display on the button.</param>
	/// <param name="validator">The callback used to validate the entered text. The player will not be able to press the button until the text is valid.</param>
	public OneButtonTextEntryDialog(OneButtonTextEntryDialog? copySettingsFrom, string message, string? initText = null, string? buttonText = null, Predicate<string>? validator = null)
	{
		if (message == null)
		{
			throw new ArgumentNullException("message");
		}
		Validator = validator;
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
		OuterBox.DockedChildren.Add(MessageLabel);
		TextEditField = new TextEditField(null);
		TextEditField.TextChanged += OnTextChanged;
		OuterBox.DockedChildren.Add(TextEditField);
		if (copySettingsFrom != null)
		{
			CopySettingsFrom(copySettingsFrom);
		}
		MessageLabel.Text = message;
		if (initText != null)
		{
			TextEditField.Text = initText;
		}
		if (buttonText != null)
		{
			Button.Text = buttonText;
		}
		OnTextChanged(null, null);
	}

	/// <summary>
	/// Creates a new OneButtonTextEntryDialog that allows the user to edit the specified text and displays the specified message and button, copying settings from OneButtonTextEntryDialog.Default.
	/// </summary>
	/// <param name="message">The text to display on the message label.</param>
	/// <param name="initText">The initial text to display in the text edit field before the user has an opportunity to change it.</param>
	/// <param name="buttonText">If not null, the text to display on the button.</param>
	/// <param name="validator">The callback used to validate the entered text. The player will not be able to press the button until the text is valid.</param>
	public OneButtonTextEntryDialog(string message, string? initText = null, string? buttonText = null, Predicate<string>? validator = null)
		: this(Default, message, initText, buttonText, validator)
	{
	}

	/// <summary>
	/// Shows a OneButtonTextEntryDialog that allows the user to edit the specified text and displays the specified message and button.
	/// </summary>
	/// <param name="copySettingsFrom">If not null, copies settings from the specified OneButtonDialog.</param>
	/// <param name="message">The text to display on the message label.</param>
	/// <param name="initText">The initial text to display in the text edit field before the user has an opportunity to change it.</param>
	/// <param name="buttonText">If not null, the text to display on the button.</param>
	/// <param name="validator">The callback used to validate the entered text. The player will not be able to press the button until the text is valid.</param>
	/// <returns>Returns the text that was entered by the user.</returns>
	public static async Task<string> Show(OneButtonTextEntryDialog copySettingsFrom, string message, string? initText = null, string? buttonText = null, Predicate<string>? validator = null)
	{
		OneButtonTextEntryDialog dialog = new OneButtonTextEntryDialog(copySettingsFrom, message, initText, buttonText, validator);
		await App.Director.PushState(dialog);
		return dialog.Text;
	}

	/// <summary>
	/// Shows a OneButtonTextEntryDialog that allows the user to edit the specified text and displays the specified message and button, copying settings from OneButtonTextEntryDialog.Default.
	/// </summary>
	/// <param name="message">The text to display on the message label.</param>
	/// <param name="initText">The initial text to display in the text edit field before the user has an opportunity to change it.</param>
	/// <param name="buttonText">If not null, the text to display on the button.</param>
	/// <param name="validator">The callback used to validate the entered text. The player will not be able to press the button until the text is valid.</param>
	/// <returns>Returns the text that was entered by the user.</returns>
	public static async Task<string> Show(string message, string? initText = null, string? buttonText = null, Predicate<string>? validator = null)
	{
		OneButtonTextEntryDialog dialog = new OneButtonTextEntryDialog(message, initText, buttonText, validator);
		await App.Director.PushState(dialog);
		return dialog.Text;
	}

	/// <summary>
	/// Copies settings from the specified OneButtonTextEntryDialog.
	/// All properties that will be copied are documented as such; any other properties will not be copied.
	/// </summary>
	public void CopySettingsFrom(OneButtonTextEntryDialog other)
	{
		if (other == null)
		{
			throw new ArgumentNullException("other");
		}
		CopySettingsFrom((DialogBase)other);
		OuterBox.CopySettingsFrom(other.OuterBox);
		MessageLabel.CopySettingsFrom(other.MessageLabel);
		TextEditField.CopySettingsFrom(other.TextEditField);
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

	/// <summary>
	/// Called soon after this state becomes the top state in the stack, sometime before the next input, update, or draw operation.
	/// </summary>
	protected override void ActivatedDelayed()
	{
		base.ActivatedDelayed();
		TextEditField.FocusController.RequestFocus();
		TextEditField.TextSelection.SelectAll();
	}

	/// <summary>
	/// Called when the text entered by the player has changed.
	/// </summary>
	private void OnTextChanged(object? sender, ValueChangedEventArgs<string>? e)
	{
		Button.SelfInputActive = Validator == null || Validator(Text);
	}
}
