using System;
using System.Threading.Tasks;
using Halfling.Geometry;
using Halfling.Graphics.RenderTrees;
using Halfling.Input;
using Halfling.Serialization;

namespace Halfling.Gui.Dialogs;

/// <summary>
/// Shows a message to the user, prompting them to select one of three options.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
public class ThreeButtonDialog : DialogBase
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
		/// The user has selected the third option.
		/// </summary>
		Option3 = 3,
		/// <summary>
		/// The user has selected the first option, which by default shows a "Yes" button.
		/// </summary>
		Yes = Option1,
		/// <summary>
		/// The user has selected the second option, which by default shows a "No" button.
		/// </summary>
		No = Option2,
		/// <summary>
		/// The user has selected the third option, which by default shows a "Cancel" button.
		/// </summary>
		Cancel = Option3
	}

	/// <summary>
	/// If creating a new ThreeButtonDialog without specifying the copySettingsFrom parameter, then its settings will be copied from here.
	/// </summary>
	public static ThreeButtonDialog Default
	{
		get
		{
			if (field == null)
			{
				field = new ThreeButtonDialog(null, "", null, null, null);
				field.OuterBox.CopySettingsFrom(LayoutBox.Default);
				field.OuterBox.AnchorRect = AnchorPresets.Center;
				field.OuterBox.X = -300f;
				field.OuterBox.Width = 600f;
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
				field.OptionButtonsBox.CopySettingsFrom(LayoutBox.Default);
				field.OptionButtonsBox.Height = 50f;
				field.OptionButtonsBox.DockMode = DockMode.Bottom;
				field.OptionButtonsBox.NineSlice.SelfActive = false;
				field.Option1Button.CopySettingsFrom(Button.Default);
				field.Option1Button.PercentileRect = new Rect(0f, 0f, 32f, 100f);
				field.Option1Button.Text = "Yes";
				field.Option1Button.Hotkey = App.Keyboard.CreateHotkey(Key.ViY);
				field.Option2Button.CopySettingsFrom(Button.Default);
				field.Option2Button.PercentileRect = new Rect(34f, 0f, 32f, 100f);
				field.Option2Button.Text = "No";
				field.Option2Button.Hotkey = App.Keyboard.CreateHotkey(Key.ViN);
				field.Option3Button.CopySettingsFrom(Button.Default);
				field.Option3Button.PercentileRect = new Rect(68f, 0f, 32f, 100f);
				field.Option3Button.Text = "Cancel";
				field.Option3Button.Hotkey = App.Keyboard.CreateHotkey(Key.ViEscape);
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
	/// Gets the settings for the button that the player can press to select the third option.
	/// This property will be copied by the CopySettingsFrom() method by calling its own CopySettingsFrom() method.
	/// </summary>
	[Serialize(Optional = true, ReadContentOnly = true)]
	public Button Option3Button { get; }

	/// <summary>
	/// Gets the user's response to this dialog.
	/// </summary>
	public DialogResponse Response { get; private set; }

	/// <summary>
	/// Invoked after the first option has been clicked and the dialog has been popped off the state stack.
	/// </summary>
	public event EventHandler<EventArgs>? Option1Clicked;

	/// <summary>
	/// Invoked after the second option has been clicked and the dialog has been popped off the state stack.
	/// </summary>
	public event EventHandler<EventArgs>? Option2Clicked;

	/// <summary>
	/// Invoked after the third option has been clicked and the dialog has been popped off the state stack.
	/// </summary>
	public event EventHandler<EventArgs>? Option3Clicked;

	/// <summary>
	/// Creates a new ThreeButtonDialog that displays the specified message and options to the user.
	/// </summary>
	/// <param name="copySettingsFrom">If not null, copies settings from the specified ThreeButtonDialog.</param>
	/// <param name="message">The text to display on the message label.</param>
	/// <param name="option1Text">If not null, the text to display on the first option button.</param>
	/// <param name="option2Text">If not null, the text to display on the second option button.</param>
	/// <param name="option3Text">If not null, the text to display on the third option button.</param>
	public ThreeButtonDialog(ThreeButtonDialog? copySettingsFrom, string message, string? option1Text = null, string? option2Text = null, string? option3Text = null)
	{
		if (message == null)
		{
			throw new ArgumentNullException("message");
		}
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
		Option3Button = new Button(null);
		OptionButtonsBox.AddChild(Option3Button);
		Option3Button.Clicked += delegate
		{
			Response = DialogResponse.Option3;
			App.Director.PopState(this);
			Option3Clicked?.Invoke(this, EventArgs.Empty);
		};
		MessageLabel = new Label(null);
		OuterBox.AddChild(MessageLabel);
		if (copySettingsFrom != null)
		{
			CopySettingsFrom(copySettingsFrom);
		}
		MessageLabel.Text = message;
		if (option1Text != null)
		{
			Option1Button.Text = option1Text;
		}
		if (option2Text != null)
		{
			Option2Button.Text = option2Text;
		}
		if (option3Text != null)
		{
			Option3Button.Text = option3Text;
		}
	}

	/// <summary>
	/// Creates a new ThreeButtonDialog that displays the specified message and options to the user, copying settings from ThreeButtonDialog.Default.
	/// </summary>
	/// <param name="message">The text to display on the message label.</param>
	/// <param name="option1Text">If not null, the text to display on the first option button.</param>
	/// <param name="option2Text">If not null, the text to display on the second option button.</param>
	/// <param name="option3Text">If not null, the text to display on the third option button.</param>
	public ThreeButtonDialog(string message, string? option1Text = null, string? option2Text = null, string? option3Text = null)
		: this(Default, message, option1Text, option2Text, option3Text)
	{
	}

	/// <summary>
	/// Shows a ThreeButtonDialog that displays the specified message and options to the user.
	/// </summary>
	/// <param name="copySettingsFrom">If not null, copies settings from the specified ThreeButtonDialog.</param>
	/// <param name="message">The text to display on the message label.</param>
	/// <param name="option1Text">If not null, the text to display on the first option button.</param>
	/// <param name="option2Text">If not null, the text to display on the second option button.</param>
	/// <param name="option3Text">If not null, the text to display on the third option button.</param>
	public static async Task<DialogResponse> Show(ThreeButtonDialog copySettingsFrom, string message, string? option1Text = null, string? option2Text = null, string? option3Text = null)
	{
		ThreeButtonDialog dialog = new ThreeButtonDialog(copySettingsFrom, message, option1Text, option2Text, option3Text);
		await App.Director.PushState(dialog);
		return dialog.Response;
	}

	/// <summary>
	/// Shows a ThreeButtonDialog that displays the specified message and options to the user, copying settings from ThreeButtonDialog.Default.
	/// </summary>
	/// <param name="message">The text to display on the message label.</param>
	/// <param name="option1Text">If not null, the text to display on the first option button.</param>
	/// <param name="option2Text">If not null, the text to display on the second option button.</param>
	/// <param name="option3Text">If not null, the text to display on the third option button.</param>
	public static async Task<DialogResponse> Show(string message, string? option1Text = null, string? option2Text = null, string? option3Text = null)
	{
		ThreeButtonDialog dialog = new ThreeButtonDialog(message, option1Text, option2Text, option3Text);
		await App.Director.PushState(dialog);
		return dialog.Response;
	}

	/// <summary>
	/// Copies settings from the specified ThreeButtonDialog.
	/// All properties that will be copied are documented as such; any other properties will not be copied.
	/// </summary>
	public void CopySettingsFrom(ThreeButtonDialog other)
	{
		if (other == null)
		{
			throw new ArgumentNullException("other");
		}
		CopySettingsFrom((DialogBase)other);
		OuterBox.CopySettingsFrom(other.OuterBox);
		MessageLabel.CopySettingsFrom(other.MessageLabel);
		OptionButtonsBox.CopySettingsFrom(other.OptionButtonsBox);
		Option1Button.CopySettingsFrom(other.Option1Button);
		Option2Button.CopySettingsFrom(other.Option2Button);
		Option3Button.CopySettingsFrom(other.Option3Button);
	}

	/// <summary>
	/// Returns the string representation of this dialog.
	/// </summary>
	public override string ToString()
	{
		return base.ToString() + " \"" + MessageLabel.Text + "\"";
	}
}
