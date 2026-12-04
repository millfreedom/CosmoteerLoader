using System;
using Cosmoteer.Game;
using Cosmoteer.Game.Gui;
using Cosmoteer.Gui;
using Cosmoteer.Localization;
using Halfling;
using Halfling.Geometry;
using Halfling.Graphics;
using Halfling.Graphics.Text;
using Halfling.Gui;

namespace Cosmoteer.Modes.Career;

/// <summary>
/// The GUI displayed when all of the player's ships have been destroyed.
/// </summary>
internal class GameOverGui : SimpleBox
{
	private readonly GameRoot _game;

	/// <summary>
	/// Creates the GameOverGui.
	/// </summary>
	public GameOverGui(GameRoot game)
	{
		if (game == null)
		{
			throw new ArgumentNullException("game");
		}
		_game = game;
		NineSlice.Flags = NineSliceFlags.None;
		AnchorRect = AnchorPresets.Fill;
		InputBlockMode = InputBlockMode.Auto;
		LayoutBox layout = new LayoutBox();
		layout.NineSlice.Flags = NineSliceFlags.None;
		layout.AnchorRect = AnchorPresets.Center;
		layout.AutoSize.AutoWidthMode = AutoSizeMode.Enable;
		layout.AutoSize.AutoHeightMode = AutoSizeMode.Enable;
		layout.AutoSize.Anchor = new Vector2(0.5f, 0.5f);
		layout.Children.LayoutAlgorithm = LayoutAlgorithms.StretchTopToBottom;
		layout.Children.WidgetPadding = new Vector2(20f);
		layout.InputBlockMode = InputBlockMode.Auto;
		AddChild(layout);
		Label gameOverLbl = new Label();
		gameOverLbl.TextProvider = Strings.KeyString("CareerMode/GameOver");
		gameOverLbl.TextRenderer.Font = WidgetRules.Instance.ShadowGlowFont;
		gameOverLbl.TextRenderer.FontSize = 48;
		gameOverLbl.TextRenderer.Color = WidgetRules.Instance.BadTextColor;
		gameOverLbl.TextRenderer.HAlignment = HAlignment.Center;
		gameOverLbl.TextRenderer.VAlignment = VAlignment.Center;
		gameOverLbl.AutoSize.AutoWidthMode = AutoSizeMode.Enable;
		gameOverLbl.AutoSize.AutoHeightMode = AutoSizeMode.Enable;
		layout.AddChild(gameOverLbl);
		Label fameTitleLbl = new Label();
		string title = ((CareerGameModeManager)game.Mode).GetCurrentFameTitle().NameKey.Text;
		fameTitleLbl.TextProvider = Strings.KeyStringFmt("CareerMode/RememberedAsFmt", title);
		fameTitleLbl.TextRenderer.Font = WidgetRules.Instance.ShadowGlowFont;
		fameTitleLbl.TextRenderer.HAlignment = HAlignment.Center;
		fameTitleLbl.TextRenderer.VAlignment = VAlignment.Center;
		fameTitleLbl.TextRenderer.XmlFormatting = true;
		fameTitleLbl.AutoSize.AutoWidthMode = AutoSizeMode.Enable;
		fameTitleLbl.AutoSize.AutoHeightMode = AutoSizeMode.Enable;
		layout.AddChild(fameTitleLbl);
		LayoutBox bottomBox = new LayoutBox();
		bottomBox.NineSlice.Flags = NineSliceFlags.None;
		bottomBox.Children.LayoutAlgorithm = LayoutAlgorithms.CenterTop;
		bottomBox.Children.WidgetPadding = new Vector2(20f);
		bottomBox.Children.BorderPadding = new Borders(10f);
		bottomBox.AutoSize.AutoWidthMode = AutoSizeMode.Enable;
		bottomBox.AutoSize.AutoHeightMode = AutoSizeMode.Enable;
		bottomBox.InputBlockMode = InputBlockMode.Auto;
		layout.AddChild(bottomBox);
		if (game.NetManager.IsHost)
		{
			if (game.AllowLoadGame)
			{
				Button loadGameBtn = new Button(WidgetRules.Instance.FlatButton);
				loadGameBtn.Size = new Vector2(200f, 50f);
				loadGameBtn.TextProvider = Strings.KeyString("GameMenu/LoadGame");
				loadGameBtn.Clicked += OnLoadClicked;
				bottomBox.AddChild(loadGameBtn);
			}
			if (game.AllowQuickLoad)
			{
				Button quickLoadBtn = new Button(WidgetRules.Instance.FlatButton);
				quickLoadBtn.SelfInputActive = game.LastSaveFile != null;
				quickLoadBtn.Size = new Vector2(200f, 50f);
				quickLoadBtn.TextProvider = Strings.KeyString("CareerMode/LoadLastSave");
				quickLoadBtn.Clicked += OnQuickLoadClicked;
				bottomBox.AddChild(quickLoadBtn);
			}
			if (game.AllowNewGame)
			{
				Button newGameBtn = new Button(WidgetRules.Instance.FlatButton);
				newGameBtn.Size = new Vector2(200f, 50f);
				newGameBtn.TextProvider = Strings.KeyString("GameMenu/NewGame");
				newGameBtn.Clicked += OnNewGameClicked;
				bottomBox.AddChild(newGameBtn);
			}
			if (game.NetManager.AllowAbortGame)
			{
				Button abortBtn = new Button(WidgetRules.Instance.FlatButton);
				abortBtn.Size = new Vector2(200f, 50f);
				abortBtn.TextProvider = Strings.KeyString("GameMenu/Abort");
				abortBtn.Clicked += OnAbortClicked;
				bottomBox.AddChild(abortBtn);
			}
			Button quitBtn = new Button(WidgetRules.Instance.FlatButton);
			quitBtn.Size = new Vector2(200f, 50f);
			quitBtn.TextProvider = Strings.KeyString("GameMenu/QuitToMenu");
			quitBtn.Clicked += OnQuitClicked;
			bottomBox.AddChild(quitBtn);
		}
		Components.Add(WidgetFader.ShowWhenMapHidden(game));
		Animator.TweenColorFrom(Color.TransparentWhite, 2f, Mathx.EaseOut);
	}

	/// <summary>
	/// Called when the player clicks to load a saved game.
	/// </summary>
	private void OnLoadClicked(object? sender, EventArgs e)
	{
		_game.PromptToLoad();
	}

	/// <summary>
	/// Called when the player clicks to load the last save.
	/// </summary>
	private void OnQuickLoadClicked(object? sender, EventArgs e)
	{
		_game.QuickLoad();
	}

	/// <summary>
	/// Called when the player clicks to start a new game.
	/// </summary>
	private void OnNewGameClicked(object? sender, EventArgs e)
	{
		_game.PromptNewGame();
	}

	/// <summary>
	/// Called when the player clicks to quit the game.
	/// </summary>
	private void OnQuitClicked(object? sender, EventArgs e)
	{
		App.Director.PopState(_game);
	}

	/// <summary>
	/// Called when the player clicks to abort the game and return to the setup screen.
	/// </summary>
	private void OnAbortClicked(object? sender, EventArgs e)
	{
		_game.NetManager.Abort();
	}
}
