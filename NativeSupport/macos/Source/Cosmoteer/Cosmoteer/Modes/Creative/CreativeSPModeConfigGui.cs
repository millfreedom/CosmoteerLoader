using Cosmoteer.Game;
using Cosmoteer.Game.Multiplayer;
using Cosmoteer.Localization;
using Halfling;
using Halfling.Geometry;
using Halfling.Graphics;
using Halfling.Gui;

namespace Cosmoteer.Modes.Creative;

/// <summary>
/// Configures and creates a new Creative Mode game.
/// </summary>
[SPGameModeConfig("CreativeMode", "CreativeModeConfig/Name", "CreativeModeConfig/Description", "LargeIcon", SortOrder = -1)]
internal class CreativeSPModeConfigGui : SPModeConfigGui
{
	private readonly DropList _mapSize;

	private readonly ToggleButton _generatePlanets;

	private readonly ToggleButton _generateNebulas;

	private readonly ToggleButton _generateFtlGates;

	/// <summary>
	/// Gets the creative mode rules.
	/// </summary>
	public CreativeModeRules Rules => GameApp.Rules.CreativeMode;

	/// <summary>
	/// Gets the large icon variant for this game mode.
	/// </summary>
	public static ISprite LargeIcon => GameApp.Rules.CreativeMode.LargeIcon;

	/// <summary>
	/// Creates a new CreativeSPModeConfigGui.
	/// </summary>
	public CreativeSPModeConfigGui()
	{
		Children.LayoutAlgorithm = LayoutAlgorithms.StretchTopToBottom;
		Children.BorderPadding = new Borders(10f);
		Children.WidgetPadding = new Vector2(10f, 10f);
		_mapSize = new DropList();
		_mapSize.ToolTips.TextProvider = Strings.KeyString("CreativeModeConfig/MapSizeTip");
		_mapSize.ListBox.Children.BindToData(Rules.MapSizes, (MapSize mapSize) =>
		{
			ListItem listItem = new ListItem();
			listItem.TextProvider = mapSize.NameKey;
			listItem.ToolTips.TextProvider = mapSize.TipKey;
			return listItem;
		});
		_mapSize.ListBox.Children[Mathx.Clamp(Settings.DefaultCreativeModeMapSize, 0, _mapSize.ListBox.Children.Count - 1)].IsSelected = true;
		SPModeConfigGui.WrapInLabeledBox(_mapSize, this, Strings.KeyString("CreativeModeConfig/MapSize"), 45f);
		_generatePlanets = new ToggleButton(ToggleButton.Style.Check);
		_generatePlanets.TextProvider = Strings.KeyString("CreativeModeConfig/GeneratePlanets");
		_generatePlanets.ToolTips.TextProvider = Strings.KeyString("CreativeModeConfig/GeneratePlanetsTip");
		_generatePlanets.IsSelected = (Settings.DefaultCreativeModeSimGenFlags & SimGenerationFlags.Planets) != 0;
		AddChild(_generatePlanets);
		_generateNebulas = new ToggleButton(ToggleButton.Style.Check);
		_generateNebulas.TextProvider = Strings.KeyString("CreativeModeConfig/GenerateNebulas");
		_generateNebulas.ToolTips.TextProvider = Strings.KeyString("CreativeModeConfig/GenerateNebulasTip");
		_generateNebulas.IsSelected = (Settings.DefaultCreativeModeSimGenFlags & SimGenerationFlags.Nebulas) != 0;
		AddChild(_generateNebulas);
		_generateFtlGates = new ToggleButton(ToggleButton.Style.Check);
		_generateFtlGates.TextProvider = Strings.KeyString("CreativeModeConfig/GenerateFtlGates");
		_generateFtlGates.ToolTips.TextProvider = Strings.KeyString("CreativeModeConfig/GenerateFtlGatesTip");
		_generateFtlGates.IsSelected = (Settings.DefaultCreativeModeSimGenFlags & SimGenerationFlags.FtlGates) != 0;
		AddChild(_generateFtlGates);
	}

	/// <summary>
	/// Creates and returns a new GameRoot using this mode and its current settings.
	/// </summary>
	public override GameRoot CreateGame()
	{
		SimGenerationFlags genFlags = SimGenerationFlags.None;
		if (_generatePlanets.IsSelected)
		{
			genFlags |= SimGenerationFlags.Planets;
		}
		if (_generateNebulas.IsSelected)
		{
			genFlags |= SimGenerationFlags.Nebulas;
		}
		if (_generateFtlGates.IsSelected)
		{
			genFlags |= SimGenerationFlags.FtlGates;
		}
		Settings.DefaultCreativeModeSimGenFlags = genFlags;
		CreativeInit init = new CreativeInit(null, _mapSize.ListBox.Children.IndexOf(_mapSize.ListBox.SelectedWidget), genFlags, App.Rand.UInt64());
		Settings.DefaultCreativeModeMapSize = init.MapSizeIndex;
		return init.CreateGame(SPManager.Create);
	}
}
