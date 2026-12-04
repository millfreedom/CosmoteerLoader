using System;
using System.Threading.Tasks;
using Halfling.Events;
using Halfling.Geometry;
using Halfling.Graphics.RenderTrees;
using Halfling.Input;
using Halfling.Serialization;

namespace Halfling.Gui.Dialogs;

/// <summary>
/// Shows a message to the user, prompting them to edit text and select one of two options.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
public class TwoButtonTextEntryDialog : DialogBase
{
	/// <summary>
	/// Specifies the user's response to the dialog.
	/// </summary>
	public enum DialogResponse
	{
		/// <summary>
		/// The user has not yet selected an option.
		/// </summary>
		None = 0,
		/// <summary>
		/// The user has selected the first option.
		/// </summary>
		Option1 = 1,
		/// <summary>
		/// The user has selected the second option.
		/// </summary>
		Option2 = 2,
		/// <summary>
		/// The user has selected the first option, which by default shows an "Okay" button.
		/// </summary>
		Okay = Option1,
		/// <summary>
		/// The user has selected the second option which by default shows a "Cancel" button.
		/// </summary>
		Cancel = Option2
	}

	/// <summary>
	/// If creating a new TwoButtonTextEntryDialog without specifying the copySettingsFrom parameter, then its settings will be copied from here.
	/// </summary>
	public static TwoButtonTextEntryDialog Default
	{
		get
		{
			if (field == null)
			{
				field = new TwoButtonTextEntryDialog(null, "", null, null, null, null);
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
				field.OptionButtonsBox.CopySettingsFrom(LayoutBox.Default);
				field.OptionButtonsBox.Height = 50f;
				field.OptionButtonsBox.DockMode = DockMode.Bottom;
				field.OptionButtonsBox.NineSlice.SelfActive = false;
				field.Option1Button.CopySettingsFrom(Button.Default);
				field.Option1Button.PercentileRect = new Rect(0f, 0f, 49f, 100f);
				field.Option1Button.Text = "Okay";
				field.Option1Button.Hotkey = App.Keyboard.CreateHotkey(Key.ViEnter);
				field.Option2Button.CopySettingsFrom(Button.Default);
				field.Option2Button.PercentileRect = new Rect(51f, 0f, 49f, 100f);
				field.Option2Button.Text = "Cancel";
				field.Option2Button.Hotkey = App.Keyboard.CreateHotkey(Key.ViEscape);
			}
			return field;
		}
		set;
	}

	/// <summary>
	/// The default TwoButtonTextEntryDialog to use when the user needs to enter a password.
	/// </summary>
	public static TwoButtonTextEntryDialog DefaultPassword
	{
		get
		{
			if (field == null)
			{
				field = new TwoButtonTextEntryDialog(Default, "");
				field.TextEditField.CharacterMask = (char c) => '●';
				field.TextEditField.ClipboardController.AllowCopy = false;
			}
			return field;
		}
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
	/// Gets the settings for the LayoutBox that contains the option buttons.
	/// This property will be copied by the CopySettingsFrom() method by calling its own CopySettingsFrom() method.
	/// </summary>
	[Serialize(Optional = true, ReadContentOnly = true)]
	public LayoutBox OptionButtonsBox { get; }

	/// <summary>
	/// Gets the settings for the button that the player can press to select the first option.
	/// This property will be copied by the CopySettingsFrom() method by calling its own CopySettingsFrom() method.
	/// </summary>
	[Serialize(Optional = true, ReadContentOnly = true)]
	public Button Option1Button { get; }

	/// <summary>
	/// Gets the settings for the button that the player can press to select the second option.
	/// This property will be copied by the CopySettingsFrom() method by calling its own CopySettingsFrom() method.
	/// </summary>
	[Serialize(Optional = true, ReadContentOnly = true)]
	public Button Option2Button { get; }

	/// <summary>
	/// Gets the callback used to validate the entered text.
	/// The player will not be able to press Option1Button until the text is valid.
	/// </summary>
	public Predicate<string>? Validator { get; set; }

	/// <summary>
	/// Gets the user's response to this dialog.
	/// </summary>
	public DialogResponse Response { get; private set; }

	/// <summary>
	/// Gets the text that was entered by the user.
	/// </summary>
	public string? Text
	{
		get
		{
			if (Response != DialogResponse.Option1)
			{
				return null;
			}
			return TextEditField.Text;
		}
	}

	/// <summary>
	/// Invoked after the first option has been clicked and the dialog has been popped off the state stack.
	/// </summary>
	public event EventHandler<EventArgs>? Option1Clicked;

	/// <summary>
	/// Invoked after the second option has been clicked and the dialog has been popped off the state stack.
	/// </summary>
	public event EventHandler<EventArgs>? Option2Clicked;

	/// <summary>
	/// Creates a new TwoButtonTextEntryDialog that allows the user to edit the specified text and displays the specified message and button.
	/// </summary>
	/// <param name="copySettingsFrom">If not null, copies settings from the specified OneButtonDialog.</param>
	/// <param name="message">The text to display on the message label.</param>
	/// <param name="initText">The initial text to display in the text edit field before the user has an opportunity to change it.</param>
	/// <param name="option1Text">If not null, the text to display on the first option button.</param>
	/// <param name="option2Text">If not null, the text to display on the second option button.</param>
	/// <param name="validator">The callback used to validate the entered text. The player will not be able to press Option1Button until the text is valid.</param>
	public TwoButtonTextEntryDialog(TwoButtonTextEntryDialog? copySettingsFrom, string message, string? initText = null, string? option1Text = null, string? option2Text = null, Predicate<string>? validator = null)
	{
		if (message == null)
		{
			throw new ArgumentNullException("message");
		}
		Validator = validator;
		OuterBox = new LayoutBox(null);
		AddChild(OuterBox);
		OptionButtonsBox = new LayoutBox(null);
		OuterBox.DockedChildren.Add(OptionButtonsBox);
		Option1Button = new Button(null);
		OptionButtonsBox.AddChild(Option1Button);
		Option1Button.Clicked += delegate
		{
			Response = DialogResponse.Option1;
			App.Director.PopState(this);
			Option1Clicked?.Invoke(this, EventArgs.Empty);
		};
		Option2Button = new Button(null);
		OptionButtonsBox.AddChild(Option2Button);
		Option2Button.Clicked += delegate
		{
			Response = DialogResponse.Option2;
			App.Director.PopState(this);
			Option2Clicked?.Invoke(this, EventArgs.Empty);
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
		if (option1Text != null)
		{
			Option1Button.Text = option1Text;
		}
		if (option2Text != null)
		{
			Option2Button.Text = option2Text;
		}
		OnTextChanged(null, null);
	}

	/// <summary>
	/// Creates a new TwoButtonTextEntryDialog that allows the user to edit the specified text and displays the specified message and button, copying settings from TwoButtonTextEntryDialog.Default.
	/// </summary>
	/// <param name="message">The text to display on the message label.</param>
	/// <param name="initText">The initial text to display in the text edit field before the user has an opportunity to change it.</param>
	/// <param name="option1Text">If not null, the text to display on the first option button.</param>
	/// <param name="option2Text">If not null, the text to display on the second option button.</param>
	/// <param name="validator">The callback used to validate the entered text. The player will not be able to press Option1Button until the text is valid.</param>
	public TwoButtonTextEntryDialog(string message, string? initText = null, string? option1Text = null, string? option2Text = null, Predicate<string>? validator = null)
		: this(Default, message, initText, option1Text, option2Text, validator)
	{
	}

	/// <summary>
	/// Shows a TwoButtonTextEntryDialog that allows the user to edit the specified text and displays the specified message and button.
	/// </summary>
	/// <param name="copySettingsFrom">If not null, copies settings from the specified OneButtonDialog.</param>
	/// <param name="message">The text to display on the message label.</param>
	/// <param name="initText">The initial text to display in the text edit field before the user has an opportunity to change it.</param>
	/// <param name="option1Text">If not null, the text to display on the first option button.</param>
	/// <param name="option2Text">If not null, the text to display on the second option button.</param>
	/// <param name="validator">The callback used to validate the entered text. The player will not be able to press Option1Button until the text is valid.</param>
	/// <returns>Returns the entered text if the first option is selected, or null if the second option is selected.</returns>
	public static async Task<string?> Show(TwoButtonTextEntryDialog copySettingsFrom, string message, string? initText = null, string? option1Text = null, string? option2Text = null, Predicate<string>? validator = null)
	{
		TwoButtonTextEntryDialog dialog = new TwoButtonTextEntryDialog(copySettingsFrom, message, initText, option1Text, option2Text, validator);
		await App.Director.PushState(dialog);
		return dialog.Text;
	}

	/// <summary>
	/// Shows a OneButtonTextEntryDialog that allows the user to edit the specified text and displays the specified message and button, copying settings from OneButtonTextEntryDialog.Default.
	/// </summary>
	/// <param name="message">The text to display on the message label.</param>
	/// <param name="initText">The initial text to display in the text edit field before the user has an opportunity to change it.</param>
	/// <param name="option1Text">If not null, the text to display on the first option button.</param>
	/// <param name="option2Text">If not null, the text to display on the second option button.</param>
	/// <param name="validator">The callback used to validate the entered text. The player will not be able to press Option1Button until the text is valid.</param>
	/// <returns>Returns the entered text if the first option is selected, or null if the second option is selected.</returns>
	public static async Task<string?> Show(string message, string? initText = null, string? option1Text = null, string? option2Text = null, Predicate<string>? validator = null)
	{
		TwoButtonTextEntryDialog dialog = new TwoButtonTextEntryDialog(message, initText, option1Text, option2Text, validator);
		await App.Director.PushState(dialog);
		return dialog.Text;
	}

	/// <summary>
	/// Copies settings from the specified TwoButtonTextEntryDialog.
	/// All properties that will be copied are documented as such; any other properties will not be copied.
	/// </summary>
	public void CopySettingsFrom(TwoButtonTextEntryDialog other)
	{
		if (other == null)
		{
			throw new ArgumentNullException("other");
		}
		CopySettingsFrom((DialogBase)other);
		OuterBox.CopySettingsFrom(other.OuterBox);
		MessageLabel.CopySettingsFrom(other.MessageLabel);
		TextEditField.CopySettingsFrom(other.TextEditField);
		OptionButtonsBox.CopySettingsFrom(other.OptionButtonsBox);
		Option1Button.CopySettingsFrom(other.Option1Button);
		Option2Button.CopySettingsFrom(other.Option2Button);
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
		Option1Button.SelfInputActive = Validator == null || Validator(TextEditField.Text);
	}
}
