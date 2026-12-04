using System;
using System.Threading;
using System.Threading.Tasks;
using Cosmoteer.Game;
using Cosmoteer.Input;
using Cosmoteer.Localization;
using Cosmoteer.Modes;
using Cosmoteer.Modes.Career;
using Halfling;
using Halfling.Geometry;
using Halfling.Graphics.Text;
using Halfling.Gui;
using Halfling.Gui.Dialogs;
using Halfling.IO;
using Halfling.Logging;

namespace Cosmoteer.Gui;

/// <summary>
/// Allows the player to configure options for a new single-player game.
/// </summary>
internal class NewGameConfigDialog : DialogBase
{
	private readonly NewGameDialog _newGameDialog;

	private readonly SPModeConfigGui _configGui;

	private readonly bool _showFakeBackground;

	/// <summary>
	/// Invoked when the player has chosen to start a new game.
	/// Will be call after this dialog is popped and before the new game is pushed.
	/// </summary>
	public event EventHandler<EventArgs>? StartingNewGame;

	/// <summary>
	/// Creates a new NewGameConfigDialog for the specified game mode.
	/// </summary>
	public NewGameConfigDialog(NewGameDialog newGameDialog, SPModes.ModeInfo modeInfo, bool showFakeBackground)
	{
		NewGameConfigDialog newGameConfigDialog = this;
		if (newGameDialog == null)
		{
			throw new ArgumentNullException("newGameDialog");
		}
		_newGameDialog = newGameDialog;
		_showFakeBackground = showFakeBackground;
		ToolTipBox toolTip = new ToolTipBox();
		AddDropTarget(toolTip);
		ToolTipDisplay = toolTip;
		LayoutBox box = new LayoutBox(WidgetRules.Instance.MaskedLayoutBox);
		box.AnchorRect = AnchorPresets.Center;
		box.Left = -275f;
		box.Right = 275f;
		box.AutoSize.AutoHeightMode = AutoSizeMode.Enable;
		box.AutoSize.Anchor = new Vector2(0.5f);
		box.Children.LayoutAlgorithm = LayoutAlgorithms.StretchTopToBottom;
		AddChild(box);
		SimpleBox topBox = new SimpleBox();
		topBox.DockMode = DockMode.Top;
		topBox.AutoSize.AutoHeightMode = AutoSizeMode.Enable;
		topBox.AutoSize.MinHeight = 99f;
		topBox.NineSlice.Flags = NineSliceFlags.Bottom | NineSliceFlags.Center;
		box.DockedChildren.Add(topBox);
		topBox.AddChild(new Image(modeInfo.Metadata.GetLargeIcon(modeInfo.ConfigGuiType))
		{
			Rect = new Rect(0f, 0f, 98f, 98f)
		});
		Label name = new Label();
		name.AnchorRect = AnchorPresets.TopStretch;
		name.Left = 98f;
		name.TextProvider = modeInfo.Metadata.NameKey;
		name.TextRenderer.Color = WidgetRules.Instance.GoodTextColor;
		name.TextRenderer.FontSize = 32;
		name.TextRenderer.HAlignment = HAlignment.Left;
		name.TextRenderer.VAlignment = VAlignment.Top;
		name.TextRenderer.Padding = new Borders(0f, 5f, 10f, 10f);
		topBox.AddChild(name);
		Label description = new Label();
		description.AnchorRect = AnchorPresets.TopStretch;
		description.Left = 98f;
		description.Top = 45f;
		description.TextProvider = modeInfo.Metadata.DescriptionKey;
		description.TextRenderer.Padding = new Borders(2f, 0f, 10f, 10f);
		description.TextRenderer.HAlignment = HAlignment.Left;
		description.TextRenderer.VAlignment = VAlignment.Top;
		description.AutoSize.AutoHeightMode = AutoSizeMode.Enable;
		topBox.AddChild(description);
		SimpleBox bottomBox = new SimpleBox();
		bottomBox.DockMode = DockMode.Bottom;
		bottomBox.Height = 70f;
		bottomBox.NineSlice.Flags = NineSliceFlags.Top | NineSliceFlags.Center;
		bottomBox.Children.BorderPadding = new Borders(10f);
		box.DockedChildren.Insert(0, bottomBox);
		Button startBtn = new Button(WidgetRules.Instance.OkayButton);
		startBtn.PercentileRect = new Rect(0f, 0f, 50f, 100f);
		startBtn.Right = -5f;
		startBtn.TextProvider = Strings.KeyString("NewGame/StartNewGame");
		startBtn.Hotkey = Inputs.General.Confirm;
		startBtn.Clicked += OnStartClicked;
		bottomBox.AddChild(startBtn);
		Button cancelBtn = new Button();
		cancelBtn.PercentileRect = new Rect(50f, 0f, 50f, 100f);
		cancelBtn.Left = 5f;
		cancelBtn.TextProvider = Strings.KeyString("Misc/Cancel");
		cancelBtn.Hotkey = Inputs.General.Cancel;
		cancelBtn.Clicked += OnCancelClicked;
		bottomBox.AddChild(cancelBtn);
		_configGui = (SPModeConfigGui)Activator.CreateInstance(modeInfo.ConfigGuiType);
		box.AddChild(_configGui);
		startBtn.SelfInputActive = _configGui.CanStartNewGame;
		_configGui.CanStartNewGameRefreshed += delegate
		{
			startBtn.SelfInputActive = newGameConfigDialog._configGui.CanStartNewGame;
		};
		WidgetRules.AddDialogTweens(this);
		WidgetRules.AddBlur(box);
	}

	/// <summary>
	/// Called when the player clicks to start a new game.
	/// </summary>
	private async void OnStartClicked(object? sender, EventArgs e)
	{
		SPModeConfigGui configGui = _configGui;
		if (configGui is CareerSPModeConfigGui { IsIronmanModeEnabled: not false } careerSPModeConfigGui)
		{
			string filename = await LoadSaveGameDialog.Show(LoadSaveGameDialogMode.IronmanInit);
			if (filename == null)
			{
				return;
			}
			careerSPModeConfigGui.IronmanSavePath = new AbsolutePath(filename);
		}
		GameRoot currentGame = GameRoot.Current;
		if (currentGame != null && currentGame.Mode.IsIronmanModeEnabled && !(await currentGame.TrySaveIfIronmanAsync(exitingGame: true)))
		{
			return;
		}
		App.Director.PopState(this);
		StartingNewGame?.Invoke(this, EventArgs.Empty);
		FakeLoadingBackground bg = null;
		if (_showFakeBackground)
		{
			bg = new FakeLoadingBackground();
			App.Director.PushState(bg);
			await bg.UntilDraw(2);
		}
		ZeroButtonDialog zbd = new ZeroButtonDialog(Strings.GetText("NewGame/Starting"));
		App.Director.PushState(zbd);
		GameRoot game = null;
		try
		{
			game = await Task.Run(() => _configGui.CreateGame());
		}
		catch (Exception ex)
		{
			Logger.Log(ex.ToString());
			await OneButtonDialog.Show(Strings.FormatText("Misc/LoadGameError", StringTools.EscapeForXml(ex.GetBaseException().Message)));
		}
		game?.SetMainThread(Thread.CurrentThread);
		App.Director.PopState(zbd);
		if (bg != null)
		{
			App.Director.PopState(bg);
		}
		if (game != null)
		{
			App.Director.PushState(game);
			App.Clock.ResetThisFrameElapsedTime();
		}
	}

	/// <summary>
	/// Called when the player clicks to cancel starting a new game.
	/// </summary>
	private void OnCancelClicked(object? sender, EventArgs e)
	{
		App.Director.PopState(this);
		App.Director.PushState(_newGameDialog);
	}
}
