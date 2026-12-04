using System;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Text;
using Cosmoteer.Game;
using Cosmoteer.Input;
using Cosmoteer.Localization;
using Halfling;
using Halfling.Events;
using Halfling.Geometry;
using Halfling.Graphics;
using Halfling.Gui;
using Halfling.Gui.Dialogs;
using Halfling.Logging;
using Halfling.ObjectBits;

namespace Cosmoteer.Gui;

/// <summary>
/// Allows the player to enter some text and send it to the developer.
/// </summary>
internal class FeedbackDialog : DialogBase
{
	private const int DEFAULT_WIDTH = 600;

	private const int DEFAULT_HEIGHT = 600;

	private static string? s_rememberedText;

	private readonly WindowBox _window;

	private readonly TextEditField _textBox;

	private readonly TextEditField _emailBox;

	private readonly ToggleButton _screenshotToggle;

	private readonly ToggleButton? _savedGameToggle;

	private readonly ToggleButton _errorLogToggle;

	private readonly Button _submitBtn;

	private byte[]? _screenshotBytes;

	/// <summary>
	/// Invoked when a screenshot is about to be taken.
	/// </summary>
	public static event EventHandler<EventArgs>? TakingScreenshot;

	/// <summary>
	/// Invoked after a screenshot has been taken.
	/// </summary>
	public static event EventHandler<EventArgs>? TookScreenshot;

	/// <summary>
	/// Creates a new, blank FeedbackDialog.
	/// </summary>
	public FeedbackDialog()
	{
		ToolTipBox toolTip = new ToolTipBox();
		AddDropTarget(toolTip);
		ToolTipDisplay = toolTip;
		_window = new WindowBox();
		_window.Size = new IntVector2(600, 600);
		_window.ResizeController.MinSize = _window.Size;
		_window.BoundsProvider = RootWidget;
		_window.TitleTextProvider = Strings.KeyString("Feedback/Title");
		_window.CloseButton.Clicked += OnCanceled;
		_window.AutoClose = false;
		_window.Children.LayoutAlgorithm = LayoutAlgorithms.StretchTopToBottom;
		AddChild(_window);
		LayoutBox layoutBox = new LayoutBox();
		layoutBox.NineSlice.Flags = NineSliceFlags.None;
		layoutBox.AnchorRect = AnchorPresets.Fill;
		layoutBox.DockedChildren.BorderPadding = new Borders(10f);
		layoutBox.DockedChildren.RemainderPadding = new Borders(0f, 10f, 0f, 10f);
		layoutBox.DockedChildren.WidgetPadding = new Vector2(0f, 10f);
		_window.AddChild(layoutBox);
		Label lbl = new Label();
		lbl.TextProvider = Strings.KeyString("Feedback/Desc");
		lbl.AutoSize.AutoHeightMode = AutoSizeMode.Enable;
		lbl.DockMode = DockMode.Top;
		layoutBox.DockedChildren.Add(lbl);
		_textBox = new TextEditField(TextEditField.Style.MultiLineWrapped);
		_textBox.AnchorRect = AnchorPresets.Fill;
		_textBox.TextChanged += OnTextChanged;
		layoutBox.AddChild(_textBox);
		Label hintLbl = new Label();
		hintLbl.TextProvider = Strings.KeyString("Feedback/Hint");
		hintLbl.TextRenderer.XmlFormatting = true;
		hintLbl.AutoSize.AutoHeightMode = AutoSizeMode.Enable;
		hintLbl.DockMode = DockMode.Bottom;
		layoutBox.DockedChildren.Add(hintLbl);
		SimpleBox bottomBox = new SimpleBox();
		bottomBox.NineSlice.Flags = NineSliceFlags.None;
		bottomBox.DockMode = DockMode.Bottom;
		bottomBox.Height = 50f;
		layoutBox.DockedChildren.Add(bottomBox);
		_submitBtn = new Button(WidgetRules.Instance.OkayButton);
		_submitBtn.PercentileRect = new Rect(0f, 0f, 50f, 100f);
		_submitBtn.Right -= 5f;
		_submitBtn.TextProvider = Strings.KeyString("Feedback/Submit");
		_submitBtn.SelfInputActive = false;
		_submitBtn.Clicked += OnSubmitClicked;
		bottomBox.AddChild(_submitBtn);
		Button cancelBtn = new Button
		{
			PercentileRect = new Rect(50f, 0f, 50f, 100f)
		};
		cancelBtn.Left += 5f;
		cancelBtn.TextProvider = Strings.KeyString("Misc/Cancel");
		cancelBtn.Hotkey = Inputs.General.Cancel;
		cancelBtn.Clicked += OnCanceled;
		bottomBox.AddChild(cancelBtn);
		_errorLogToggle = new ToggleButton(ToggleButton.Style.Check);
		_errorLogToggle.DockMode = DockMode.Bottom;
		_errorLogToggle.Height = 28f;
		_errorLogToggle.TextProvider = Strings.KeyString("Feedback/AttachErrorLog");
		_errorLogToggle.ToolTips.TextProvider = Strings.KeyString("Feedback/AttachErrorLogTip");
		layoutBox.DockedChildren.Add(_errorLogToggle);
		GameRoot? gameRoot = GetGameRoot();
		if (gameRoot != null && !gameRoot.IsGameSavingBlocked)
		{
			_savedGameToggle = new ToggleButton(ToggleButton.Style.Check);
			_savedGameToggle.DockMode = DockMode.Bottom;
			_savedGameToggle.Height = 28f;
			_savedGameToggle.TextProvider = Strings.KeyString("Feedback/AttachSavedGame");
			_savedGameToggle.ToolTips.TextProvider = Strings.KeyString("Feedback/AttachSavedGameTip");
			layoutBox.DockedChildren.Add(_savedGameToggle);
		}
		_screenshotToggle = new ToggleButton(ToggleButton.Style.Check);
		_screenshotToggle.DockMode = DockMode.Bottom;
		_screenshotToggle.Height = 28f;
		_screenshotToggle.TextProvider = Strings.KeyString("Feedback/AttachScreenshot");
		_screenshotToggle.ToolTips.TextProvider = Strings.KeyString("Feedback/AttachScreenshotTip");
		layoutBox.DockedChildren.Add(_screenshotToggle);
		Label emailTip = new Label();
		emailTip.TextProvider = Strings.KeyString("Feedback/EmailTip");
		emailTip.DockMode = DockMode.Bottom;
		emailTip.AutoSize.AutoHeightMode = AutoSizeMode.Enable;
		emailTip.TextRenderer.FontSize = 14;
		layoutBox.DockedChildren.Add(emailTip);
		_emailBox = new TextEditField(TextEditField.Style.SingleLine);
		SimpleBox emailBox = UITools.WrapInLabeledBox(_emailBox, Strings.KeyString("Feedback/Email"), 50f, 28f);
		emailBox.DockMode = DockMode.Bottom;
		layoutBox.DockedChildren.Add(emailBox);
		_textBox.FocusController.RequestFocus();
		WidgetRules.AddDialogTweens(this, _window);
		WidgetRules.AddBlur(_window);
	}

	/// <summary>
	/// Called immediately when this state is pushed onto the stack.
	/// This will be called before the Director.PushState() method returns.
	/// </summary>
	protected override void Pushed()
	{
		base.Pushed();
		_window.Location = RootWidget.ScreenRect.Center - _window.Size / 2f;
		_textBox.Text = s_rememberedText ?? "";
		_emailBox.Text = Settings.FeedbackEmail ?? "";
		TakeScreenshot();
	}

	/// <summary>
	/// Called immediately when this state is popped off of the stack.
	/// This will be called before the Director.PopState() method returns.
	/// </summary>
	protected override void Popped()
	{
		base.Popped();
		Settings.FeedbackEmail = _emailBox.Text;
	}

	/// <summary>
	/// Takes a screenshot and stores the result in the _screenshotBytes field.
	/// </summary>
	private async void TakeScreenshot()
	{
		_ = 1;
		try
		{
			TakingScreenshot?.Invoke(this, EventArgs.Empty);
			using TextureData td = await App.Graphics.GetEndOfFrameScreenShot();
			await using MemoryStream stream = new MemoryStream();
			td.SaveTo(stream, ImageFileFormat.Jpeg);
			_screenshotBytes = stream.ToArray();
			TookScreenshot?.Invoke(this, EventArgs.Empty);
		}
		catch (Exception ex)
		{
			Logger.LogError("Error taking feedback screenshot: " + ex);
		}
	}

	/// <summary>
	/// Called when the text entered by the user has changed.
	/// </summary>
	private void OnTextChanged(object? sender, ValueChangedEventArgs<string> e)
	{
		_submitBtn.SelfInputActive = _textBox.Text.Length > 0;
		s_rememberedText = _textBox.Text;
	}

	/// <summary>
	/// Called when the user clicks the submit button.
	/// </summary>
	private async void OnSubmitClicked(object? sender, EventArgs e)
	{
		if (string.IsNullOrWhiteSpace(_emailBox.Text) && await TwoButtonDialog.Show(Strings.GetText("Feedback/ConfirmNoEmail"), Strings.GetText("Feedback/SendAnyway")) == TwoButtonDialog.DialogResponse.Option2)
		{
			return;
		}
		byte[] screenshotBytes = null;
		if (_screenshotToggle.IsSelected)
		{
			screenshotBytes = _screenshotBytes;
		}
		byte[] saveFileBytes = null;
		ToggleButton savedGameToggle = _savedGameToggle;
		if (savedGameToggle != null && savedGameToggle.IsSelected)
		{
			try
			{
				GameRoot game = GetGameRoot();
				await using MemoryStream stream = new MemoryStream();
				game.SaveTo(stream, out OBNode _);
				saveFileBytes = stream.ToArray();
			}
			catch (Exception ex)
			{
				OneButtonDialog.Show(ex.Message);
				return;
			}
		}
		StringBuilder sb = new StringBuilder("USER SUBMITTED FEEDBACK (0.30.5a)");
		sb.AppendLine();
		sb.AppendLine();
		sb.AppendLine(_textBox.Text);
		ZeroButtonDialog zbd = new ZeroButtonDialog(Strings.GetText("Feedback/Sending"));
		App.Director.PushState(zbd);
		string url = "https://cosmoteer.net/feedback_report.php";
		if (!string.IsNullOrWhiteSpace(_emailBox.Text))
		{
			sb.AppendLine();
			sb.AppendLine("REPLY TO: " + _emailBox.Text);
			url = url + "?replyto=" + WebUtility.UrlEncode(_emailBox.Text);
		}
		try
		{
			using HttpClient client = new HttpClient();
			using MultipartFormDataContent formData = new MultipartFormDataContent();
			formData.Add(new StringContent(sb.ToString()), "message");
			if (screenshotBytes != null)
			{
				formData.Add(new ByteArrayContent(screenshotBytes), "screenshot.jpg", "screenshot.jpg");
			}
			if (saveFileBytes != null)
			{
				formData.Add(new ByteArrayContent(saveFileBytes), "game.savedgame", "game.savedgame");
			}
			if (_errorLogToggle.IsSelected)
			{
				formData.Add(new StringContent(Logger.History.ToString()), "log.txt", "log.txt");
				string[] logFiles = Directory.GetFiles(Paths.LogsFolder, "*.txt");
				Array.Sort(logFiles, (string lf1, string lf2) => File.GetLastWriteTime(lf2).CompareTo(File.GetLastWriteTime(lf1)));
				for (int i = 1; i < logFiles.Length && i <= 2; i++)
				{
					try
					{
						string fileText = File.ReadAllText(logFiles[i]);
						string filename = Path.GetFileName(logFiles[i]);
						formData.Add(new StringContent(fileText), filename, filename);
					}
					catch
					{
					}
				}
			}
			HttpResponseMessage response = await client.PostAsync(url, formData);
			if (response.IsSuccessStatusCode)
			{
				string responseMsg = await response.Content.ReadAsStringAsync();
				if (responseMsg.Contains("success", StringComparison.InvariantCultureIgnoreCase))
				{
					_textBox.Text = "";
				}
				App.Director.PopState(zbd);
				App.Director.PopState(this);
				App.Director.PushState(new OneButtonDialog(responseMsg));
			}
			else
			{
				App.Director.PopState(zbd);
				App.Director.PushState(new OneButtonDialog(Strings.GetText("Feedback/Error")));
			}
		}
		catch
		{
			App.Director.PopState(zbd);
			App.Director.PushState(new OneButtonDialog(Strings.GetText("Feedback/Error")));
		}
	}

	/// <summary>
	/// Called when the user cancels reporting feedback.
	/// </summary>
	private void OnCanceled(object? sender, EventArgs e)
	{
		App.Director.PopState(this);
	}

	/// <summary>
	/// Returns the top-most GameRoot on the state stack.
	/// </summary>
	private static GameRoot? GetGameRoot()
	{
		return App.Director.States.OfType<GameRoot>().FirstOrDefault();
	}
}
