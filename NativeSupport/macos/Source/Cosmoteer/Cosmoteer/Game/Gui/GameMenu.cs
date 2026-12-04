using System;
using Cosmoteer.Codex;
using Cosmoteer.Gui;
using Cosmoteer.Gui.SettingsConfig;
using Cosmoteer.Input;
using Cosmoteer.Localization;
using Cosmoteer.Steamworks;
using Halfling;
using Halfling.Geometry;
using Halfling.Graphics;
using Halfling.Gui;
using Halfling.Gui.Dialogs;

namespace Cosmoteer.Game.Gui;

/// <summary>
/// The menu shown when the player presses ESC in-game.
/// </summary>
internal class GameMenu : DialogBase
{
	private readonly GameRoot _game;

	/// <summary>
	/// Creates the GameMenu.
	/// </summary>
	public GameMenu(GameRoot game)
	{
		if (game == null)
		{
			throw new ArgumentNullException("game");
		}
		_game = game;
		ToolTipBox toolTip = new ToolTipBox();
		AddDropTarget(toolTip);
		ToolTipDisplay = toolTip;
		LayoutBox layout = new LayoutBox();
		layout.AnchorRect = AnchorPresets.Fill;
		layout.NineSlice.Flags = NineSliceFlags.None;
		AddChild(layout);
		LayoutBox centerBox = new LayoutBox();
		centerBox.AnchorRect = AnchorPresets.Center;
		centerBox.AutoSize.AutoWidthMode = AutoSizeMode.Enable;
		centerBox.AutoSize.AutoHeightMode = AutoSizeMode.Enable;
		centerBox.AutoSize.Anchor = new Vector2(0.5f, 0.5f);
		centerBox.DockedChildren.BorderPadding = new Borders(10f);
		centerBox.Children.WidgetPadding = new Vector2(10f, 10f);
		centerBox.Children.LayoutAlgorithm = LayoutAlgorithms.StretchLeftToRight;
		layout.AddChild(centerBox);
		if (GameApp.IsDemo)
		{
			centerBox.DockedChildren.RemainderPadding = new Borders(0f, 35f, 0f, 0f);
			centerBox.DockedChildren.WidgetPadding = new Vector2(10f);
			Button wishlistBtn = new Button(WidgetRules.Instance.GoodButton);
			wishlistBtn.DockMode = DockMode.Top;
			wishlistBtn.Height = 60f;
			wishlistBtn.TextProvider = Strings.KeyString("TitleScreen/WishlistNow");
			wishlistBtn.StateNormalTextRenderer.XmlFormatting = true;
			wishlistBtn.StateHighlightedTextRenderer.XmlFormatting = true;
			wishlistBtn.StatePressedTextRenderer.XmlFormatting = true;
			wishlistBtn.StateDisabledTextRenderer.XmlFormatting = true;
			centerBox.DockedChildren.Add(wishlistBtn);
			wishlistBtn.Clicked += delegate
			{
				Steam.OpenStorePage(out var _);
				if (!App.Preferences.Get("PauseMenuWishlistClicked", defaultValue: false))
				{
					ABTester.Report("wishlistprompt_pausemenu_clicked");
					App.Preferences.Set("PauseMenuWishlistClicked", true);
				}
			};
		}
		LayoutBox leftColumn = new LayoutBox();
		leftColumn.NineSlice.Flags = NineSliceFlags.None;
		leftColumn.Width = 180f;
		leftColumn.AutoSize.AutoHeightMode = AutoSizeMode.Enable;
		leftColumn.Children.LayoutAlgorithm = LayoutAlgorithms.StretchTopToBottom;
		leftColumn.Children.WidgetPadding = new Vector2(10f, 10f);
		centerBox.AddChild(leftColumn);
		Button newGameBtn = new Button();
		newGameBtn.SelfInputActive = game.AllowNewGame;
		newGameBtn.Height = 50f;
		newGameBtn.TextProvider = Strings.KeyString("GameMenu/NewGame");
		newGameBtn.ToolTips.TextProvider = Strings.KeyString("GameMenu/NewGameTip");
		leftColumn.AddChild(newGameBtn);
		newGameBtn.Clicked += OnNewGameClicked;
		Button saveAsBtn = new Button();
		saveAsBtn.SelfInputActive = game.AllowSaveGame;
		saveAsBtn.Height = 50f;
		saveAsBtn.TextProvider = Strings.KeyString("GameMenu/SaveGame");
		saveAsBtn.ToolTips.TextProvider = Strings.KeyString("GameMenu/SaveGameTip");
		saveAsBtn.ToolTips.InputDisabledTextProvider = Strings.KeyString("GameMenu/CantSaveGameTip");
		leftColumn.AddChild(saveAsBtn);
		saveAsBtn.Clicked += OnSaveAsClicked;
		Button loadBtn = new Button();
		loadBtn.SelfInputActive = game.AllowLoadGame;
		loadBtn.Height = 50f;
		loadBtn.TextProvider = Strings.KeyString("GameMenu/LoadGame");
		loadBtn.ToolTips.TextProvider = Strings.KeyString("GameMenu/LoadGameTip");
		leftColumn.AddChild(loadBtn);
		loadBtn.Clicked += OnLoadClicked;
		centerBox.AddChild(new MenuSeparator
		{
			Width = 2f
		});
		LayoutBox rightColumn = new LayoutBox();
		rightColumn.NineSlice.Flags = NineSliceFlags.None;
		rightColumn.Width = 180f;
		rightColumn.AutoSize.AutoHeightMode = AutoSizeMode.Enable;
		rightColumn.Children.LayoutAlgorithm = LayoutAlgorithms.StretchTopToBottom;
		rightColumn.Children.WidgetPadding = new Vector2(10f, 10f);
		centerBox.AddChild(rightColumn);
		Button codexBtn = new Button();
		codexBtn.Height = 50f;
		codexBtn.TextProvider = Strings.KeyString("GameMenu/Codex");
		codexBtn.ToolTips.TextProvider = Strings.KeyString("GameMenu/CodexTip");
		rightColumn.AddChild(codexBtn);
		codexBtn.Clicked += OnCodexClicked;
		Button settingsBtn = new Button();
		settingsBtn.Height = 50f;
		settingsBtn.TextProvider = Strings.KeyString("GameMenu/Settings");
		settingsBtn.ToolTips.TextProvider = Strings.KeyString("GameMenu/SettingsTip");
		rightColumn.AddChild(settingsBtn);
		settingsBtn.Clicked += OnSettingsClicked;
		Button feedbackBtn = new Button();
		feedbackBtn.Height = 50f;
		feedbackBtn.TextProvider = Strings.KeyString("GameMenu/Feedback");
		feedbackBtn.ToolTips.TextProvider = Strings.KeyString("GameMenu/FeedbackTip");
		rightColumn.AddChild(feedbackBtn);
		feedbackBtn.Clicked += OnFeedbackClicked;
		LayoutBox bottomRow = new LayoutBox();
		bottomRow.NineSlice.Flags = NineSliceFlags.None;
		bottomRow.Height = 85f;
		bottomRow.DockMode = DockMode.Bottom;
		bottomRow.Children.BorderPadding = new Borders(0f, 35f, 0f, 0f);
		centerBox.DockedChildren.Add(bottomRow);
		Button resumeBtn = new Button(WidgetRules.Instance.OkayButton);
		resumeBtn.AnchorRect = new Rect(0.5f, 0f, 0f, 1f);
		resumeBtn.Rect = Rect.FromEdges(-155f, 0f, -5f, 0f);
		resumeBtn.TextProvider = Strings.KeyString("GameMenu/Resume");
		resumeBtn.Hotkey = Inputs.General.Cancel;
		resumeBtn.ToolTips.TextProvider = Strings.KeyString("GameMenu/ResumeTip");
		bottomRow.AddChild(resumeBtn);
		resumeBtn.Clicked += OnResumeClicked;
		Button quitBtn = new Button();
		quitBtn.SelfInputActive = game.AllowEndGame;
		quitBtn.AnchorRect = new Rect(0.5f, 0f, 0f, 1f);
		quitBtn.Rect = Rect.FromEdges(5f, 0f, 155f, 0f);
		quitBtn.TextProvider = Strings.KeyString("GameMenu/Quit");
		quitBtn.ToolTips.TextProvider = Strings.KeyString("GameMenu/QuitTip");
		bottomRow.AddChild(quitBtn);
		quitBtn.Clicked += OnQuitClicked;
		WidgetRules.AddDialogTweens(this);
		WidgetRules.AddBlur(centerBox);
	}

	/// <summary>
	/// Called soon after this state is pushed onto the stack, sometime before the next input, update, or draw operation.
	/// </summary>
	protected override void PushedDelayed()
	{
		base.PushedDelayed();
		FeedbackDialog.TakingScreenshot += OnTakingScreenshot;
		FeedbackDialog.TookScreenshot += OnTookScreenshot;
	}

	/// <summary>
	/// Called soon after this state is popped off of the stack, sometime before the next input, update, or draw operation.
	/// </summary>
	protected override void PoppedDelayed()
	{
		base.PoppedDelayed();
		FeedbackDialog.TakingScreenshot -= OnTakingScreenshot;
		FeedbackDialog.TookScreenshot -= OnTookScreenshot;
	}

	/// <summary>
	/// Called when a feedback report screenshot is about to be taken.
	/// </summary>
	private void OnTakingScreenshot(object? sender, EventArgs e)
	{
		RootWidget.RenderSettings.ColorScale = Color.TransparentWhite;
	}

	/// <summary>
	/// Called when a feedback report screenshot has been taken.
	/// </summary>
	private void OnTookScreenshot(object? sender, EventArgs e)
	{
		RootWidget.RenderSettings.ColorScale = Color.White;
	}

	/// <summary>
	/// Called when the player clicks to start a new game.
	/// </summary>
	private async void OnNewGameClicked(object? sender, EventArgs e)
	{
		if (!Inputs.General.SuppressConfirmation && (!_game.Mode.IsIronmanModeEnabled || _game.IsGameSavingBlocked))
		{
			string msg = Strings.GetText("GameMenu/ConfirmNewGame") + Strings.FormatText("GameMenu/ConfirmEndFmt", _game.GetLastSaveText());
			if (await TwoButtonDialog.Show(msg, Strings.GetText("GameMenu/NewGame")) != TwoButtonDialog.DialogResponse.Option1)
			{
				return;
			}
		}
		NewGameDialog ngd = new NewGameDialog(showFakeBackground: true);
		ngd.StartingNewGame += delegate
		{
			App.Director.PopState(this);
			App.Director.PopState(_game);
		};
		App.Director.PushState(ngd);
	}

	/// <summary>
	/// Called when the player clicks the save as button.
	/// </summary>
	private void OnSaveAsClicked(object? sender, EventArgs e)
	{
		_game.PromptToSave();
	}

	/// <summary>
	/// Called when the player clicks the load button.
	/// </summary>
	private async void OnLoadClicked(object? sender, EventArgs e)
	{
		if (!Inputs.General.SuppressConfirmation && (!_game.Mode.IsIronmanModeEnabled || _game.IsGameSavingBlocked))
		{
			string msg = Strings.GetText("GameMenu/ConfirmLoadGame") + Strings.FormatText("GameMenu/ConfirmEndFmt", _game.GetLastSaveText());
			if (await TwoButtonDialog.Show(msg, Strings.GetText("GameMenu/LoadGame")) != TwoButtonDialog.DialogResponse.Option1)
			{
				return;
			}
		}
		string filename = await LoadSaveGameDialog.Show(LoadSaveGameDialogMode.Load, !_game.NetManager.IsMultiplayer);
		if (filename != null && (!_game.Mode.IsIronmanModeEnabled || await _game.TrySaveIfIronmanAsync(exitingGame: true)))
		{
			App.Director.PopState(this);
			_game.NetManager.LoadGame(filename);
		}
	}

	/// <summary>
	/// Called when the codex button is clicked.
	/// </summary>
	private static void OnCodexClicked(object? sender, EventArgs e)
	{
		App.Director.PushState(new CodexDialog());
	}

	/// <summary>
	/// Called when the settings button is clicked.
	/// </summary>
	private void OnSettingsClicked(object? sender, EventArgs e)
	{
		App.Director.PushState(new SettingsDialog(_game));
	}

	/// <summary>
	/// Called when the bug report button is clicked.
	/// </summary>
	private static void OnFeedbackClicked(object? sender, EventArgs e)
	{
		App.Director.PushState(new FeedbackDialog());
	}

	/// <summary>
	/// Called when the quit button is clicked.
	/// </summary>
	private async void OnQuitClicked(object? sender, EventArgs e)
	{
		if (_game.NetManager.AllowAbortGame)
		{
			switch (await ThreeButtonDialog.Show(_game.NetManager.QuitGameText, Strings.GetText("GameMenu/QuitToMenu"), Strings.GetText("GameMenu/Abort")))
			{
			case ThreeButtonDialog.DialogResponse.Option1:
				_QuitToMenu();
				break;
			case ThreeButtonDialog.DialogResponse.Option2:
				if (!_game.Mode.IsIronmanModeEnabled || await _game.TrySaveIfIronmanAsync(exitingGame: true))
				{
					App.Director.PopState(this);
					_game.NetManager.Abort();
				}
				break;
			}
		}
		else if (_game.NetManager.AllowQuitToDesktop)
		{
			switch (await ThreeButtonDialog.Show(_game.NetManager.QuitGameText, Strings.GetText("GameMenu/QuitToMenu"), Strings.GetText("GameMenu/QuitToDesktop")))
			{
			case ThreeButtonDialog.DialogResponse.Option1:
				_QuitToMenu();
				break;
			case ThreeButtonDialog.DialogResponse.Option2:
				GameApp.UserExit();
				break;
			}
		}
		else if (await TwoButtonDialog.Show(_game.NetManager.QuitGameText, Strings.GetText("GameMenu/QuitToMenu")) == TwoButtonDialog.DialogResponse.Option1)
		{
			_QuitToMenu();
		}
		async void _QuitToMenu()
		{
			if (!_game.Mode.IsIronmanModeEnabled || await _game.TrySaveIfIronmanAsync(exitingGame: true))
			{
				App.Director.PopState(this);
				App.Director.PopState(_game);
			}
		}
	}

	/// <summary>
	/// Called when the resume button is clicked.
	/// </summary>
	private void OnResumeClicked(object? sender, EventArgs e)
	{
		App.Director.PopState(this);
	}
}
