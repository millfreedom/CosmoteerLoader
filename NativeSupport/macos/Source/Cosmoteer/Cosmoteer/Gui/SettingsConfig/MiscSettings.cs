using System.Collections.Generic;
using Cosmoteer.Codex;
using Cosmoteer.Game;
using Cosmoteer.Game.Gui;
using Cosmoteer.Input;
using Cosmoteer.Localization;
using Cosmoteer.Steamworks;
using Halfling;
using Halfling.Application;
using Halfling.Graphics;
using Halfling.Gui;
using Halfling.Gui.Components.DataBinding;
using Halfling.Gui.Dialogs;
using Halfling.Input;
using Steamworks;

namespace Cosmoteer.Gui.SettingsConfig;

/// <summary>
/// Contains miscellaneous settings.
/// </summary>
internal class MiscSettings : SettingsTab
{
	private static readonly List<ImageFileFormat> SELECTABLE_SCREENSHOT_FORMATS = new List<ImageFileFormat>
	{
		ImageFileFormat.Jpeg,
		ImageFileFormat.Png,
		ImageFileFormat.Bmp
	};

	private static readonly List<DebugMode> SELECTABLE_DEBUG_MODES = new List<DebugMode>
	{
		DebugMode.None,
		DebugMode.FpsInCorner,
		DebugMode.FpsFollowsCursor
	};

	private bool _showNewsOnStartup = Settings.ShowNewsOnStartup;

	private bool _showTipsOnStartup = Settings.ShowTipsOnStartup;

	private bool _showNewsAlerts = Settings.ShowNewsAlerts;

	private bool _autoDisableMods = Settings.AutoDisableMods;

	private bool _pauseOnLostFocus = Settings.AutoPauseOnLostFocus;

	private bool _cycleMenuBackground = Settings.CycleMainMenuBackground;

	private DebugMode _debugMode = App.Director.DebugMode;

	private bool _desyncDebugging = Settings.EnableDesyncDebugging;

	private long _maxSendRate = Settings.MaxSendRate;

	private ImageFileFormat _screenshotFormat = Settings.DefaultScreenshotFormat;

	private bool _showTutorials = Settings.ShowTutorials;

	private string? _playerNameOverride = Settings.PlayerNameOverride;

	/// <summary>
	/// Returns whether there are any changes in this tab that need to be applied.
	/// </summary>
	public override bool HasChanges()
	{
		if (Settings.ShowNewsOnStartup == _showNewsOnStartup && Settings.ShowTipsOnStartup == _showTipsOnStartup && Settings.ShowNewsAlerts == _showNewsAlerts && Settings.AutoDisableMods == _autoDisableMods && Settings.AutoPauseOnLostFocus == _pauseOnLostFocus && Settings.CycleMainMenuBackground == _cycleMenuBackground && App.Director.DebugMode == _debugMode && Settings.EnableDesyncDebugging == _desyncDebugging && Settings.MaxSendRate == _maxSendRate && Settings.DefaultScreenshotFormat == _screenshotFormat && !(Settings.PlayerNameOverride != _playerNameOverride))
		{
			return Settings.ShowTutorials != _showTutorials;
		}
		return true;
	}

	/// <summary>
	/// Applies these settings to the game.
	/// </summary>
	public override void ApplySettings()
	{
		Settings.ShowNewsOnStartup = _showNewsOnStartup;
		Settings.ShowTipsOnStartup = _showTipsOnStartup;
		Settings.ShowNewsAlerts = _showNewsAlerts;
		Settings.AutoDisableMods = _autoDisableMods;
		Settings.AutoPauseOnLostFocus = _pauseOnLostFocus;
		Settings.CycleMainMenuBackground = _cycleMenuBackground;
		App.Director.DebugMode = _debugMode;
		Settings.EnableDesyncDebugging = _desyncDebugging;
		Settings.MaxSendRate = _maxSendRate;
		Settings.DefaultScreenshotFormat = _screenshotFormat;
		if (Settings.ShowTutorials != _showTutorials)
		{
			if (!_showTutorials)
			{
				CodexPageRules[] codexPages = GameApp.Assets.Rules.Codex.CodexPages;
				foreach (CodexPageRules page in codexPages)
				{
					page.TryCallOnSeenScript();
				}
			}
			Settings.ShowTutorials = _showTutorials;
		}
		if (Settings.PlayerNameOverride != _playerNameOverride)
		{
			if (Steam.IsInitialized && SteamFriends.GetPersonaName() == _playerNameOverride)
			{
				Settings.PlayerNameOverride = null;
			}
			else
			{
				Settings.PlayerNameOverride = _playerNameOverride;
			}
		}
	}

	/// <summary>
	/// Creates the GUI for this settings tab.
	/// </summary>
	public override void CreateSettingsGui(ScrollBox page)
	{
		LayoutBox updatesBox = SettingsTab.CreateCategoryBox(page, Strings.KeyString("Settings/Misc/UpdatesLbl"));
		ToggleButton autoDisableMods = new ToggleButton(ToggleButton.Style.Check);
		autoDisableMods.TextProvider = Strings.KeyString("Settings/Misc/AutoDisableMods");
		autoDisableMods.ToolTips.TextProvider = Strings.KeyString("Settings/Misc/AutoDisableModsTip");
		autoDisableMods.Height = 32f;
		autoDisableMods.IsSelected = _autoDisableMods;
		updatesBox.AddChild(autoDisableMods);
		autoDisableMods.SelectionChanged += delegate
		{
			_autoDisableMods = autoDisableMods.IsSelected;
		};
		ToggleButton showNews = new ToggleButton(ToggleButton.Style.Check);
		showNews.TextProvider = Strings.KeyString("Settings/Misc/ShowNews");
		showNews.ToolTips.TextProvider = Strings.KeyString("Settings/Misc/ShowNewsTip");
		showNews.Height = 32f;
		showNews.IsSelected = _showNewsOnStartup;
		updatesBox.AddChild(showNews);
		showNews.SelectionChanged += delegate
		{
			_showNewsOnStartup = showNews.IsSelected;
		};
		ToggleButton showAlerts = new ToggleButton(ToggleButton.Style.Check);
		showAlerts.TextProvider = Strings.KeyString("Settings/Misc/ShowAlerts");
		showAlerts.ToolTips.TextProvider = Strings.KeyString("Settings/Misc/ShowAlertsTip");
		showAlerts.Height = 32f;
		showAlerts.IsSelected = _showNewsAlerts;
		updatesBox.AddChild(showAlerts);
		showAlerts.SelectionChanged += delegate
		{
			_showNewsAlerts = showAlerts.IsSelected;
		};
		LayoutBox tutorialsBox = SettingsTab.CreateCategoryBox(page, Strings.KeyString("Settings/Misc/TutorialsLbl"));
		ToggleButton showTutorials = new ToggleButton(ToggleButton.Style.Check);
		showTutorials.TextProvider = Strings.KeyString("Settings/Misc/ShowTutorials");
		showTutorials.ToolTips.TextProvider = Strings.KeyString("Settings/Misc/ShowTutorialsTip");
		showTutorials.Height = 32f;
		showTutorials.IsSelected = _showTutorials;
		tutorialsBox.AddChild(showTutorials);
		showTutorials.SelectionChanged += delegate
		{
			_showTutorials = showTutorials.IsSelected;
		};
		ToggleButton showTips = new ToggleButton(ToggleButton.Style.Check);
		showTips.TextProvider = Strings.KeyString("Settings/Misc/ShowTips");
		showTips.ToolTips.TextProvider = Strings.KeyString("Settings/Misc/ShowTipsTip");
		showTips.Height = 32f;
		showTips.IsSelected = _showTipsOnStartup;
		tutorialsBox.AddChild(showTips);
		showTips.SelectionChanged += delegate
		{
			_showTipsOnStartup = showTips.IsSelected;
		};
		Button resetTutorialsBtn = new Button();
		resetTutorialsBtn.TextProvider = Strings.KeyString("Settings/Misc/ResetTutorials");
		resetTutorialsBtn.Height = 32f;
		resetTutorialsBtn.Clicked += async delegate
		{
			if (await TwoButtonDialog.Show(Strings.GetText("Settings/Misc/ConfirmResetTutorials")) == TwoButtonDialog.DialogResponse.Option1)
			{
				Settings.CodexPageStates.Clear();
			}
		};
		tutorialsBox.AddChild(resetTutorialsBtn);
		if (!GameApp.IsDemo)
		{
			LayoutBox networkBox = SettingsTab.CreateCategoryBox(page, Strings.KeyString("Settings/Misc/NetworkLbl"));
			ToggleButton desyncDebugging = new ToggleButton(ToggleButton.Style.Check);
			desyncDebugging.TextProvider = Strings.KeyString("Settings/Misc/DesyncDebugging");
			desyncDebugging.ToolTips.TextProvider = Strings.KeyString("Settings/Misc/DesyncDebuggingTip");
			desyncDebugging.Height = 32f;
			desyncDebugging.IsSelected = _desyncDebugging;
			networkBox.AddChild(desyncDebugging);
			desyncDebugging.SelectionChanged += delegate
			{
				_desyncDebugging = desyncDebugging.IsSelected;
			};
			TextEditField maxSendRate = new TextEditField(TextEditField.Style.SingleLine);
			maxSendRate.ToolTips.TextProvider = Strings.KeyString("Settings/Misc/MaxSendRateTip");
			maxSendRate.Height = 32f;
			maxSendRate.TextEditController.CharFilter = CharFilters.UnsignedInteger;
			maxSendRate.Text = _maxSendRate.ToString();
			maxSendRate.TextChanged += delegate
			{
				long.TryParse(maxSendRate.Text, out var result);
				_maxSendRate = Mathx.Max(result, 100L);
			};
			maxSendRate.FocusController.Defocused += delegate
			{
				maxSendRate.Text = _maxSendRate.ToString();
			};
			networkBox.AddChild(UITools.WrapInLabeledBox(maxSendRate, Strings.KeyString("Settings/Misc/MaxSendRate"), 60f));
			TextEditField playerName = new TextEditField(TextEditField.Style.SingleLine);
			playerName.MaxTextLength = 20;
			playerName.Text = GameApp.Instance.GetLocalPlayerName();
			playerName.StateEnabledTextRenderer.FontSize = 24;
			playerName.StateDisabledTextRenderer.FontSize = 24;
			playerName.ToolTips.TextProvider = Strings.KeyString("Settings/Gameplay/PlayerNameTip");
			playerName.ToolTips.InputDisabledTextProvider = Strings.KeyString("Settings/Gameplay/PlayerNameDisabledTip");
			playerName.SelfInputActive = !GameRoot.IsInGame;
			playerName.TextChanged += delegate
			{
				_playerNameOverride = TextUtils.SanitizePlayerName(playerName.Text);
			};
			playerName.FocusController.Defocused += delegate
			{
				if (!string.IsNullOrEmpty(playerName.Text))
				{
					playerName.Text = TextUtils.SanitizePlayerName(playerName.Text);
				}
				_playerNameOverride = playerName.Text;
			};
			networkBox.AddChild(UITools.WrapInLabeledBox(playerName, Strings.KeyString("Settings/Gameplay/PlayerName"), 40f));
			playerName.BeforeInputWhileFocused(delegate
			{
				IInputFilter inputFilter = App.Input.InputFilter;
				App.Input.InputFilter = null;
				bool wasPressed = Inputs.General.Confirm.WasPressed;
				App.Input.InputFilter = inputFilter;
				if (wasPressed)
				{
					playerName.FocusController.RelinquishFocus();
				}
			});
		}
		LayoutBox otherBox = SettingsTab.CreateCategoryBox(page, Strings.KeyString("Settings/Misc/OtherLbl"));
		DropList showFps = new DropList();
		showFps.ToolTips.TextProvider = Strings.KeyString("Settings/Misc/ShowFpsTip");
		DataBinder<SelectableButton, DebugMode> showFpsBinding = showFps.ListBox.Children.BindToData(SELECTABLE_DEBUG_MODES, (DebugMode mode) =>
		{
			ListItem listItem = new ListItem();
			switch (mode)
			{
			case DebugMode.None:
				listItem.TextProvider = Strings.KeyString("Settings/Misc/FpsNone");
				listItem.ToolTips.TextProvider = Strings.KeyString("Settings/Misc/FpsNoneTip");
				break;
			case DebugMode.FpsInCorner:
				listItem.TextProvider = Strings.KeyString("Settings/Misc/FpsInCorner");
				listItem.ToolTips.TextProvider = Strings.KeyString("Settings/Misc/FpsInCornerTip");
				break;
			case DebugMode.FpsFollowsCursor:
				listItem.TextProvider = Strings.KeyString("Settings/Misc/FpsFollowsCursor");
				listItem.ToolTips.TextProvider = Strings.KeyString("Settings/Misc/FpsFollowsCursorTip");
				break;
			}
			return listItem;
		});
		showFps.SelectedWidget = (showFpsBinding.HasWidgetForData(_debugMode) ? showFpsBinding.GetWidgetForData(_debugMode) : null);
		otherBox.AddChild(UITools.WrapInLabeledBox(showFps, Strings.KeyString("Settings/Misc/ShowFps"), 40f));
		showFps.ListBox.SelectionManager.WidgetSelected += delegate
		{
			if (showFps.SelectedWidget != null)
			{
				_debugMode = showFpsBinding.GetDataForWidget(showFps.SelectedWidget);
			}
		};
		DropList screenshotFormat = new DropList();
		screenshotFormat.ToolTips.TextProvider = Strings.KeyString("Settings/Misc/ScreenshotFormatTip");
		DataBinder<SelectableButton, ImageFileFormat> screenshotFormatBinding = screenshotFormat.ListBox.Children.BindToData(SELECTABLE_SCREENSHOT_FORMATS, (ImageFileFormat format) =>
		{
			ListItem listItem = new ListItem();
			switch (format)
			{
			case ImageFileFormat.Jpeg:
				listItem.TextProvider = Strings.KeyString("Settings/Misc/Jpeg");
				listItem.ToolTips.TextProvider = Strings.KeyString("Settings/Misc/JpegTip");
				break;
			case ImageFileFormat.Png:
				listItem.TextProvider = Strings.KeyString("Settings/Misc/Png");
				listItem.ToolTips.TextProvider = Strings.KeyString("Settings/Misc/PngTip");
				break;
			case ImageFileFormat.Bmp:
				listItem.TextProvider = Strings.KeyString("Settings/Misc/Bmp");
				listItem.ToolTips.TextProvider = Strings.KeyString("Settings/Misc/BmpTip");
				break;
			}
			return listItem;
		});
		screenshotFormat.SelectedWidget = (screenshotFormatBinding.HasWidgetForData(_screenshotFormat) ? screenshotFormatBinding.GetWidgetForData(_screenshotFormat) : null);
		otherBox.AddChild(UITools.WrapInLabeledBox(screenshotFormat, Strings.KeyString("Settings/Misc/ScreenshotFormat"), 60f));
		screenshotFormat.ListBox.SelectionManager.WidgetSelected += delegate
		{
			if (screenshotFormat.SelectedWidget != null)
			{
				_screenshotFormat = screenshotFormatBinding.GetDataForWidget(screenshotFormat.SelectedWidget);
			}
		};
		ToggleButton pauseOnLostFocus = new ToggleButton(ToggleButton.Style.Check);
		pauseOnLostFocus.TextProvider = Strings.KeyString("Settings/Misc/LostFocusPause");
		pauseOnLostFocus.ToolTips.TextProvider = Strings.KeyString("Settings/Misc/LostFocusPauseTip");
		pauseOnLostFocus.Height = 32f;
		pauseOnLostFocus.IsSelected = _pauseOnLostFocus;
		otherBox.AddChild(pauseOnLostFocus);
		pauseOnLostFocus.SelectionChanged += delegate
		{
			_pauseOnLostFocus = pauseOnLostFocus.IsSelected;
		};
		ToggleButton cycleMenuBackground = new ToggleButton(ToggleButton.Style.Check);
		cycleMenuBackground.TextProvider = Strings.KeyString("Settings/Misc/CycleMenuBackground");
		cycleMenuBackground.ToolTips.TextProvider = Strings.KeyString("Settings/Misc/CycleMenuBackgroundTip");
		cycleMenuBackground.Height = 32f;
		cycleMenuBackground.IsSelected = _cycleMenuBackground;
		otherBox.AddChild(cycleMenuBackground);
		cycleMenuBackground.SelectionChanged += delegate
		{
			_cycleMenuBackground = cycleMenuBackground.IsSelected;
		};
		WidgetRules.AddChildrenLocationTweens(page.Children);
		WidgetRules.AddChildrenLocationTweens(updatesBox.Children);
		WidgetRules.AddChildrenLocationTweens(tutorialsBox.Children);
		WidgetRules.AddChildrenLocationTweens(otherBox.Children);
	}
}
