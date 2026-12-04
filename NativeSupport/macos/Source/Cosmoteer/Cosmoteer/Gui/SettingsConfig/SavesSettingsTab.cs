using Cosmoteer.Localization;
using Halfling;
using Halfling.Graphics.Text;
using Halfling.Gui;
using Halfling.Gui.Components.Toggles;
using Halfling.Input;
using Halfling.Timing;

namespace Cosmoteer.Gui.SettingsConfig;

/// <summary>
/// Contains saved game settings.
/// </summary>
internal class SavesSettingsTab : SettingsTab
{
	private bool _autoSave = Settings.AutoSave;

	private Time _autoSaveInterval = Settings.AutoSaveInterval;

	private bool _ftlAutoSave = Settings.FtlAutoSave;

	private int _autoSavesToKeep = Settings.AutoSavesToKeep;

	private int _quickSavesToKeep = Settings.QuickSavesToKeep;

	private bool _saveLostShips = Settings.SaveLostShips;

	private int _lostShipsToKeep = Settings.LostShipsToKeep;

	/// <summary>
	/// Returns whether there are any changes in this tab that need to be applied.
	/// </summary>
	public override bool HasChanges()
	{
		if (Settings.AutoSave == _autoSave && !(Settings.AutoSaveInterval != _autoSaveInterval) && Settings.FtlAutoSave == _ftlAutoSave && Settings.AutoSavesToKeep == _autoSavesToKeep && Settings.QuickSavesToKeep == _quickSavesToKeep && Settings.SaveLostShips == _saveLostShips)
		{
			return Settings.LostShipsToKeep != _lostShipsToKeep;
		}
		return true;
	}

	/// <summary>
	/// Applies these settings to the game.
	/// </summary>
	public override void ApplySettings()
	{
		Settings.AutoSave = _autoSave;
		Settings.AutoSaveInterval = _autoSaveInterval;
		Settings.FtlAutoSave = _ftlAutoSave;
		Settings.AutoSavesToKeep = _autoSavesToKeep;
		Settings.QuickSavesToKeep = _quickSavesToKeep;
		Settings.SaveLostShips = _saveLostShips;
		Settings.LostShipsToKeep = _lostShipsToKeep;
	}

	/// <summary>
	/// Creates the GUI for this settings tab.
	/// </summary>
	public override void CreateSettingsGui(ScrollBox page)
	{
		Label warningLbl = new Label();
		warningLbl.AutoSize.AutoHeightMode = AutoSizeMode.Enable;
		warningLbl.TextProvider = Strings.KeyString("Settings/Saves/Warning");
		warningLbl.TextRenderer.XmlFormatting = true;
		warningLbl.TextRenderer.FontSize = 14;
		warningLbl.TextRenderer.HAlignment = HAlignment.Left;
		page.AddChild(warningLbl);
		LayoutBox gamesBox = SettingsTab.CreateCategoryBox(page, Strings.KeyString("Settings/Saves/SavedGamesLbl"));
		ToggleButton autoSave = new ToggleButton(ToggleButton.Style.Check);
		autoSave.TextProvider = Strings.KeyString("Settings/Saves/AutoSave");
		autoSave.ToolTips.TextProvider = Strings.KeyString("Settings/Saves/AutoSaveTip");
		autoSave.Height = 32f;
		autoSave.IsSelected = _autoSave;
		gamesBox.AddChild(autoSave);
		autoSave.SelectionChanged += delegate
		{
			_autoSave = autoSave.IsSelected;
		};
		LayoutBox intervalBox = new LayoutBox();
		intervalBox.Height = 28f;
		intervalBox.NineSlice.Flags = NineSliceFlags.None;
		intervalBox.Children.LayoutAlgorithm = LayoutAlgorithms.StretchLeftToRight;
		intervalBox.Children.BorderPadding = new Borders(32f, 0f, 0f, 0f);
		gamesBox.AddChild(intervalBox);
		autoSave.ComponentToggles[intervalBox] = new SelectionStateToggle(autoSave.SelectionController, onWhenSelected: true);
		Label intervalLbl1 = new Label();
		intervalLbl1.TextProvider = Strings.KeyString("Settings/Saves/AutoSaveEvery");
		intervalLbl1.AutoSize.AutoWidthMode = AutoSizeMode.Enable;
		intervalBox.AddChild(intervalLbl1);
		TextEditField autoSaveInterval = new TextEditField(TextEditField.Style.SingleLine);
		autoSaveInterval.Width = 50f;
		autoSaveInterval.Text = _autoSaveInterval.Minutes.ToString();
		autoSaveInterval.ToolTips.TextProvider = Strings.KeyString("Settings/Saves/AutoSaveEveryMinutesTip");
		autoSaveInterval.TextEditController.CharFilter = CharFilters.UnsignedDecimal;
		intervalBox.AddChild(autoSaveInterval);
		autoSaveInterval.TextChanged += delegate
		{
			float.TryParse(autoSaveInterval.Text, out var result);
			Time time = Time.FromMinutes(result);
			_autoSaveInterval = Mathx.Max(time, Settings.MIN_AUTO_SAVE_INTERVAL);
		};
		autoSaveInterval.FocusController.Defocused += delegate
		{
			autoSaveInterval.Text = _autoSaveInterval.Minutes.ToString();
		};
		Label intervalLbl2 = new Label();
		intervalLbl2.TextProvider = Strings.KeyString("Settings/Saves/AutoSaveEveryMinutes");
		intervalLbl2.TextRenderer.HAlignment = HAlignment.Left;
		intervalLbl2.AutoSize.AutoWidthMode = AutoSizeMode.Enable;
		intervalLbl2.AutoSize.Bounds = intervalBox;
		intervalBox.AddChild(intervalLbl2);
		ToggleButton ftlAutoSave = new ToggleButton(ToggleButton.Style.Check);
		ftlAutoSave.TextProvider = Strings.KeyString("Settings/Saves/FtlAutoSave");
		ftlAutoSave.ToolTips.TextProvider = Strings.KeyString("Settings/Saves/FtlAutoSaveTip");
		ftlAutoSave.Height = 32f;
		ftlAutoSave.IsSelected = _ftlAutoSave;
		gamesBox.AddChild(ftlAutoSave);
		ftlAutoSave.SelectionChanged += delegate
		{
			_ftlAutoSave = ftlAutoSave.IsSelected;
		};
		LayoutBox autoKeepBox = new LayoutBox();
		autoKeepBox.Height = 28f;
		autoKeepBox.NineSlice.Flags = NineSliceFlags.None;
		autoKeepBox.Children.LayoutAlgorithm = LayoutAlgorithms.StretchLeftToRight;
		gamesBox.AddChild(autoKeepBox);
		Label autoKeepLbl1 = new Label();
		autoKeepLbl1.TextProvider = Strings.KeyString("Settings/Saves/AutoSavesToKeep1");
		autoKeepLbl1.AutoSize.AutoWidthMode = AutoSizeMode.Enable;
		autoKeepBox.AddChild(autoKeepLbl1);
		TextEditField autoSavesToKeep = new TextEditField(TextEditField.Style.SingleLine);
		autoSavesToKeep.Width = 50f;
		autoSavesToKeep.Text = _autoSavesToKeep.ToString();
		autoSavesToKeep.ToolTips.TextProvider = Strings.KeyString("Settings/Saves/AutoSavesToKeepTip");
		autoSavesToKeep.TextEditController.CharFilter = CharFilters.UnsignedInteger;
		autoKeepBox.AddChild(autoSavesToKeep);
		autoSavesToKeep.TextChanged += delegate
		{
			int.TryParse(autoSavesToKeep.Text, out var result);
			_autoSavesToKeep = Mathx.Max(result, 1);
		};
		autoSavesToKeep.FocusController.Defocused += delegate
		{
			autoSavesToKeep.Text = _autoSavesToKeep.ToString();
		};
		Label autoKeepLbl2 = new Label();
		autoKeepLbl2.TextProvider = Strings.KeyString("Settings/Saves/AutoSavesToKeep2");
		autoKeepLbl2.TextRenderer.HAlignment = HAlignment.Left;
		autoKeepLbl2.AutoSize.AutoWidthMode = AutoSizeMode.Enable;
		autoKeepLbl2.AutoSize.Bounds = autoKeepBox;
		autoKeepBox.AddChild(autoKeepLbl2);
		LayoutBox quickKeepBox = new LayoutBox();
		quickKeepBox.Height = 28f;
		quickKeepBox.NineSlice.Flags = NineSliceFlags.None;
		quickKeepBox.Children.LayoutAlgorithm = LayoutAlgorithms.StretchLeftToRight;
		gamesBox.AddChild(quickKeepBox);
		Label quickKeepLbl1 = new Label();
		quickKeepLbl1.TextProvider = Strings.KeyString("Settings/Saves/QuickSavesToKeep1");
		quickKeepLbl1.AutoSize.AutoWidthMode = AutoSizeMode.Enable;
		quickKeepBox.AddChild(quickKeepLbl1);
		TextEditField quickSavesToKeep = new TextEditField(TextEditField.Style.SingleLine);
		quickSavesToKeep.Width = 50f;
		quickSavesToKeep.Text = _quickSavesToKeep.ToString();
		quickSavesToKeep.ToolTips.TextProvider = Strings.KeyString("Settings/Saves/QuickSavesToKeepTip");
		quickSavesToKeep.TextEditController.CharFilter = CharFilters.UnsignedInteger;
		quickKeepBox.AddChild(quickSavesToKeep);
		quickSavesToKeep.TextChanged += delegate
		{
			int.TryParse(quickSavesToKeep.Text, out var result);
			_quickSavesToKeep = Mathx.Max(result, 1);
		};
		quickSavesToKeep.FocusController.Defocused += delegate
		{
			quickSavesToKeep.Text = _quickSavesToKeep.ToString();
		};
		Label quickKeepLbl2 = new Label();
		quickKeepLbl2.TextProvider = Strings.KeyString("Settings/Saves/QuickSavesToKeep2");
		quickKeepLbl2.TextRenderer.HAlignment = HAlignment.Left;
		quickKeepLbl2.AutoSize.AutoWidthMode = AutoSizeMode.Enable;
		quickKeepLbl2.AutoSize.Bounds = quickKeepBox;
		quickKeepBox.AddChild(quickKeepLbl2);
		LayoutBox shipsBox = SettingsTab.CreateCategoryBox(page, Strings.KeyString("Settings/Saves/SavedShipsLbl"));
		ToggleButton saveLostShips = new ToggleButton(ToggleButton.Style.Check);
		saveLostShips.TextProvider = Strings.KeyString("Settings/Saves/SaveLostShips");
		saveLostShips.ToolTips.TextProvider = Strings.KeyString("Settings/Saves/SaveLostShipsTip");
		saveLostShips.Height = 32f;
		saveLostShips.IsSelected = _saveLostShips;
		shipsBox.AddChild(saveLostShips);
		saveLostShips.SelectionChanged += delegate
		{
			_saveLostShips = saveLostShips.IsSelected;
		};
		LayoutBox lostKeepBox = new LayoutBox();
		lostKeepBox.Height = 28f;
		lostKeepBox.NineSlice.Flags = NineSliceFlags.None;
		lostKeepBox.Children.LayoutAlgorithm = LayoutAlgorithms.StretchLeftToRight;
		shipsBox.AddChild(lostKeepBox);
		Label lostKeepLbl1 = new Label();
		lostKeepLbl1.TextProvider = Strings.KeyString("Settings/Saves/LostShipsToKeep1");
		lostKeepLbl1.AutoSize.AutoWidthMode = AutoSizeMode.Enable;
		lostKeepBox.AddChild(lostKeepLbl1);
		TextEditField lostShipsToKeep = new TextEditField(TextEditField.Style.SingleLine);
		lostShipsToKeep.Width = 50f;
		lostShipsToKeep.Text = _lostShipsToKeep.ToString();
		lostShipsToKeep.ToolTips.TextProvider = Strings.KeyString("Settings/Saves/LostShipsToKeepTip");
		lostShipsToKeep.TextEditController.CharFilter = CharFilters.UnsignedInteger;
		lostKeepBox.AddChild(lostShipsToKeep);
		lostShipsToKeep.TextChanged += delegate
		{
			int.TryParse(lostShipsToKeep.Text, out var result);
			_lostShipsToKeep = Mathx.Max(result, 1);
		};
		lostShipsToKeep.FocusController.Defocused += delegate
		{
			lostShipsToKeep.Text = _lostShipsToKeep.ToString();
		};
		Label lostKeepLbl2 = new Label();
		lostKeepLbl2.TextProvider = Strings.KeyString("Settings/Saves/LostShipsToKeep2");
		lostKeepLbl2.TextRenderer.HAlignment = HAlignment.Left;
		lostKeepLbl2.AutoSize.AutoWidthMode = AutoSizeMode.Enable;
		lostKeepLbl2.AutoSize.Bounds = lostKeepBox;
		lostKeepBox.AddChild(lostKeepLbl2);
		WidgetRules.AddChildrenLocationTweens(page.Children);
		WidgetRules.AddChildrenLocationTweens(gamesBox.Children);
		WidgetRules.AddChildrenLocationTweens(shipsBox.Children);
	}
}
