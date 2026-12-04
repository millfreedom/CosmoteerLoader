using System;
using System.Collections.Generic;
using Cosmoteer.Game;
using Cosmoteer.Localization;
using Cosmoteer.Simulation;
using Halfling.Gui;
using Halfling.Gui.Components.DataBinding;
using Halfling.Gui.Components.Text;
using Halfling.Gui.Components.Toggles;

namespace Cosmoteer.Gui.SettingsConfig;

/// <summary>
/// Contains gameplay settings.
/// </summary>
internal class GameplaySettingsTab : SettingsTab
{
	private static readonly List<ResourceDisplayMode> SELECTABLE_RESOURCE_DISPLAY_MODES = new List<ResourceDisplayMode>
	{
		ResourceDisplayMode.Context,
		ResourceDisplayMode.Owned,
		ResourceDisplayMode.Construction,
		ResourceDisplayMode.All
	};

	private static readonly List<MPBlipColorMode> SELECTABLE_BLIP_COLOR_MODES = new List<MPBlipColorMode>
	{
		MPBlipColorMode.RandomPerPlayer,
		MPBlipColorMode.RandomPerTeam,
		MPBlipColorMode.FriendAndFoe
	};

	private bool _allowShipDeselection = Settings.AllowShipDeselection;

	private bool _showAdvancedCommands = Settings.ShowAdvancedCommands;

	private bool _ctrlSelectsParts = Settings.CtrlSelectsParts;

	private bool _showNearbyMissions = Settings.ShowNearbyMissions;

	private bool _enableCollisionAvoidance = Settings.EnableCollisionAvoidance;

	private bool _enableHazardAvoidance = Settings.EnableHazardAvoidance;

	private bool _enableArrivalMatching = Settings.EnableArrivalMatching;

	private bool _breakFormationToAttack = Settings.BreakFormationToAttack;

	private bool _autoRecallCrew = Settings.AutoRecallCrew;

	private bool _showFavoriteCrewNamesOnHover = Settings.ShowFavoriteCrewNamesOnHover;

	private bool _logFavoriteCrewDeaths = Settings.LogFavoriteCrewDeaths;

	private bool _autoCollectNuggets = Settings.AutoCollectNuggets;

	private bool _showAllCommands = Settings.ShowAllCommands;

	private bool _alwaysShowCommandWidgets = Settings.AlwaysShowCommandWidgets;

	private bool _preferWorldRelativeAttackAngle = Settings.PreferWorldRelativeAttackAngle;

	private bool _preferWorldRelativeFollowAngle = Settings.PreferWorldRelativeFollowAngle;

	private bool _adjustWeaponCoverageEditAll = Settings.AdjustWeaponCoverageEditAll;

	private bool _adjustWeaponCoverageIntegerSnapping = Settings.AdjustWeaponCoverageIntegerSnapping;

	private bool _directControlEnableWeapons = Settings.DirectControlEnableWeapons;

	private bool _directControlAimAssist = Settings.DirectControlAimAssist;

	private bool _directControlAutoBrake = Settings.DirectControlAutoBrake;

	private bool _directControlAutoFaceCursor = Settings.DirectControlAutoFaceCursor;

	private bool _directControlShowWeaponCoverage = Settings.DirectControlShowWeaponCoverage;

	private ResourceDisplayMode _resourceDisplayMode = Settings.ResourceDisplayMode;

	private bool _showOnShipIndicators = Settings.ShowOnShipIndicators;

	private bool _showSelectedPartStatusBars = Settings.ShowSelectedPartStatusBars;

	private VelocityIndicatorDisplayMode _velocityIndicatorPlayerDisplayMode = Settings.VelocityIndicatorDisplayMode;

	private bool _showSpaceCrewLines = Settings.ShowSpaceCrewLines;

	private bool _showResourcePickupLines = Settings.ShowResourcePickupLines;

	private bool _nuggetsDots = Settings.NuggetsDots;

	private bool _pauseOnOpenDialogueWithEnemy = Settings.PauseOnOpenDialogueWithEnemy;

	private bool _pauseWhenHailedByEnemy = Settings.PauseWhenHailedByEnemy;

	private bool _showZoomedOutBlips = Settings.ShowZoomedOutBlips;

	private bool _showOffScreenBlips = Settings.ShowOffScreenBlips;

	private bool _showBreadcrumbTrails = Settings.ShowBreadcrumbTrails;

	private float _autoSlowWhenEnemySpotted = Settings.AutoSlowWhenEnemySpotted;

	private bool _partToolTips = Settings.PartToolTips;

	private MPBlipColorMode _blipColorMode = Settings.MPBlipColorMode;

	private bool _showDamagePoints = Settings.MPShowDamagePoints;

	/// <summary>
	/// Returns whether there are any changes in this tab that need to be applied.
	/// </summary>
	public override bool HasChanges()
	{
		if (Settings.AllowShipDeselection == _allowShipDeselection && Settings.ShowAdvancedCommands == _showAdvancedCommands && Settings.CtrlSelectsParts == _ctrlSelectsParts && Settings.ShowNearbyMissions == _showNearbyMissions && Settings.EnableCollisionAvoidance == _enableCollisionAvoidance && Settings.EnableHazardAvoidance == _enableHazardAvoidance && Settings.EnableArrivalMatching == _enableArrivalMatching && Settings.AutoRecallCrew == _autoRecallCrew && Settings.ShowFavoriteCrewNamesOnHover == _showFavoriteCrewNamesOnHover && Settings.LogFavoriteCrewDeaths == _logFavoriteCrewDeaths && Settings.BreakFormationToAttack == _breakFormationToAttack && Settings.AutoCollectNuggets == _autoCollectNuggets && Settings.ShowAllCommands == _showAllCommands && Settings.AlwaysShowCommandWidgets == _alwaysShowCommandWidgets && Settings.PreferWorldRelativeAttackAngle == _preferWorldRelativeAttackAngle && Settings.PreferWorldRelativeFollowAngle == _preferWorldRelativeFollowAngle && Settings.AdjustWeaponCoverageEditAll == _adjustWeaponCoverageEditAll && Settings.AdjustWeaponCoverageIntegerSnapping == _adjustWeaponCoverageIntegerSnapping && Settings.DirectControlEnableWeapons == _directControlEnableWeapons && Settings.DirectControlAimAssist == _directControlAimAssist && Settings.DirectControlAutoBrake == _directControlAutoBrake && Settings.DirectControlAutoFaceCursor == _directControlAutoFaceCursor && Settings.DirectControlShowWeaponCoverage == _directControlShowWeaponCoverage && Settings.ResourceDisplayMode == _resourceDisplayMode && Settings.ShowOnShipIndicators == _showOnShipIndicators && Settings.ShowSelectedPartStatusBars == _showSelectedPartStatusBars && Settings.VelocityIndicatorDisplayMode == _velocityIndicatorPlayerDisplayMode && Settings.ShowSpaceCrewLines == _showSpaceCrewLines && Settings.ShowResourcePickupLines == _showResourcePickupLines && Settings.NuggetsDots == _nuggetsDots && Settings.PauseOnOpenDialogueWithEnemy == _pauseOnOpenDialogueWithEnemy && Settings.PauseWhenHailedByEnemy == _pauseWhenHailedByEnemy && Settings.ShowZoomedOutBlips == _showZoomedOutBlips && Settings.ShowOffScreenBlips == _showOffScreenBlips && Settings.ShowBreadcrumbTrails == _showBreadcrumbTrails && Settings.AutoSlowWhenEnemySpotted.Equals(_autoSlowWhenEnemySpotted) && Settings.PartToolTips == _partToolTips && Settings.MPBlipColorMode == _blipColorMode)
		{
			return Settings.MPShowDamagePoints != _showDamagePoints;
		}
		return true;
	}

	/// <summary>
	/// Applies these settings to the game.
	/// </summary>
	public override void ApplySettings()
	{
		Settings.AllowShipDeselection = _allowShipDeselection;
		Settings.ShowAdvancedCommands = _showAdvancedCommands;
		Settings.CtrlSelectsParts = _ctrlSelectsParts;
		Settings.ShowNearbyMissions = _showNearbyMissions;
		Settings.EnableCollisionAvoidance = _enableCollisionAvoidance;
		Settings.EnableHazardAvoidance = _enableHazardAvoidance;
		Settings.EnableArrivalMatching = _enableArrivalMatching;
		Settings.AutoRecallCrew = _autoRecallCrew;
		Settings.ShowFavoriteCrewNamesOnHover = _showFavoriteCrewNamesOnHover;
		Settings.LogFavoriteCrewDeaths = _logFavoriteCrewDeaths;
		Settings.BreakFormationToAttack = _breakFormationToAttack;
		Settings.AutoCollectNuggets = _autoCollectNuggets;
		Settings.ShowAllCommands = _showAllCommands;
		Settings.AlwaysShowCommandWidgets = _alwaysShowCommandWidgets;
		Settings.PreferWorldRelativeAttackAngle = _preferWorldRelativeAttackAngle;
		Settings.PreferWorldRelativeFollowAngle = _preferWorldRelativeFollowAngle;
		Settings.AdjustWeaponCoverageEditAll = _adjustWeaponCoverageEditAll;
		Settings.AdjustWeaponCoverageIntegerSnapping = _adjustWeaponCoverageIntegerSnapping;
		Settings.DirectControlEnableWeapons = _directControlEnableWeapons;
		Settings.DirectControlAimAssist = _directControlAimAssist;
		Settings.DirectControlAutoBrake = _directControlAutoBrake;
		Settings.DirectControlAutoFaceCursor = _directControlAutoFaceCursor;
		Settings.DirectControlShowWeaponCoverage = _directControlShowWeaponCoverage;
		Settings.ResourceDisplayMode = _resourceDisplayMode;
		Settings.ShowOnShipIndicators = _showOnShipIndicators;
		Settings.ShowSelectedPartStatusBars = _showSelectedPartStatusBars;
		Settings.VelocityIndicatorDisplayMode = _velocityIndicatorPlayerDisplayMode;
		Settings.ShowSpaceCrewLines = _showSpaceCrewLines;
		Settings.ShowResourcePickupLines = _showResourcePickupLines;
		Settings.NuggetsDots = _nuggetsDots;
		Settings.PauseOnOpenDialogueWithEnemy = _pauseOnOpenDialogueWithEnemy;
		Settings.PauseWhenHailedByEnemy = _pauseWhenHailedByEnemy;
		Settings.ShowZoomedOutBlips = _showZoomedOutBlips;
		Settings.ShowOffScreenBlips = _showOffScreenBlips;
		Settings.ShowBreadcrumbTrails = _showBreadcrumbTrails;
		Settings.AutoSlowWhenEnemySpotted = _autoSlowWhenEnemySpotted;
		Settings.PartToolTips = _partToolTips;
		Settings.MPBlipColorMode = _blipColorMode;
		Settings.MPShowDamagePoints = _showDamagePoints;
	}

	/// <summary>
	/// Creates the GUI for this settings tab.
	/// </summary>
	public override void CreateSettingsGui(ScrollBox page)
	{
		LayoutBox interfaceBox = SettingsTab.CreateCategoryBox(page, Strings.KeyString("Settings/Gameplay/InterfaceLbl"));
		ToggleButton allowShipDeselection = new ToggleButton(ToggleButton.Style.Check);
		allowShipDeselection.TextProvider = Strings.KeyString("Settings/Gameplay/AllowShipDeselection");
		allowShipDeselection.ToolTips.TextProvider = Strings.KeyString("Settings/Gameplay/AllowShipDeselectionTip");
		allowShipDeselection.Height = 32f;
		allowShipDeselection.IsSelected = _allowShipDeselection;
		interfaceBox.AddChild(allowShipDeselection);
		allowShipDeselection.SelectionChanged += delegate
		{
			_allowShipDeselection = allowShipDeselection.IsSelected;
		};
		ToggleButton showAdvancedCommands = new ToggleButton(ToggleButton.Style.Check);
		showAdvancedCommands.TextProvider = Strings.KeyString("Settings/Gameplay/ShowAdvancedCommands");
		showAdvancedCommands.ToolTips.TextProvider = Strings.KeyString("Settings/Gameplay/ShowAdvancedCommandsTip");
		showAdvancedCommands.Height = 32f;
		showAdvancedCommands.IsSelected = _showAdvancedCommands;
		interfaceBox.AddChild(showAdvancedCommands);
		showAdvancedCommands.SelectionChanged += delegate
		{
			_showAdvancedCommands = showAdvancedCommands.IsSelected;
		};
		ToggleButton ctrlSelectsParts = new ToggleButton(ToggleButton.Style.Check);
		ctrlSelectsParts.TextProvider = Strings.KeyString("Settings/Gameplay/CtrlSelectsParts");
		ctrlSelectsParts.ToolTips.TextProvider = Strings.KeyString("Settings/Gameplay/CtrlSelectsPartsTip");
		ctrlSelectsParts.StateNormalTextRenderer.XmlFormatting = true;
		ctrlSelectsParts.StateHighlightedTextRenderer.XmlFormatting = true;
		ctrlSelectsParts.StatePressedTextRenderer.XmlFormatting = true;
		ctrlSelectsParts.StateDisabledTextRenderer.XmlFormatting = true;
		ctrlSelectsParts.Height = 32f;
		ctrlSelectsParts.IsSelected = _ctrlSelectsParts;
		interfaceBox.AddChild(ctrlSelectsParts);
		ctrlSelectsParts.SelectionChanged += delegate
		{
			_ctrlSelectsParts = ctrlSelectsParts.IsSelected;
		};
		LayoutBox commandsBox = SettingsTab.CreateCategoryBox(page, Strings.KeyString("Settings/Gameplay/CommandsLbl"));
		ToggleButton collisionAvoidance = new ToggleButton(ToggleButton.Style.Check);
		collisionAvoidance.TextProvider = Strings.KeyString("Settings/Gameplay/EnableCollisionAvoidance");
		collisionAvoidance.ToolTips.TextProvider = Strings.KeyString("Settings/Gameplay/EnableCollisionAvoidanceTip");
		collisionAvoidance.Height = 32f;
		collisionAvoidance.IsSelected = _enableCollisionAvoidance;
		commandsBox.AddChild(collisionAvoidance);
		collisionAvoidance.SelectionChanged += delegate
		{
			_enableCollisionAvoidance = collisionAvoidance.IsSelected;
		};
		ToggleButton nebulaAvoidance = new ToggleButton(ToggleButton.Style.Check);
		nebulaAvoidance.TextProvider = Strings.KeyString("Settings/Gameplay/EnableHazardAvoidance");
		nebulaAvoidance.ToolTips.TextProvider = Strings.KeyString("Settings/Gameplay/EnableHazardAvoidanceTip");
		nebulaAvoidance.Height = 32f;
		nebulaAvoidance.IsSelected = _enableHazardAvoidance;
		commandsBox.AddChild(nebulaAvoidance);
		nebulaAvoidance.SelectionChanged += delegate
		{
			_enableHazardAvoidance = nebulaAvoidance.IsSelected;
		};
		ToggleButton arrivalMatching = new ToggleButton(ToggleButton.Style.Check);
		arrivalMatching.TextProvider = Strings.KeyString("Settings/Gameplay/EnableArrivalMatching");
		arrivalMatching.ToolTips.TextProvider = Strings.KeyString("Settings/Gameplay/EnableArrivalMatchingTip");
		arrivalMatching.Height = 32f;
		arrivalMatching.IsSelected = _enableArrivalMatching;
		commandsBox.AddChild(arrivalMatching);
		arrivalMatching.SelectionChanged += delegate
		{
			_enableArrivalMatching = arrivalMatching.IsSelected;
		};
		ToggleButton autoRecallCrew = new ToggleButton(ToggleButton.Style.Check);
		autoRecallCrew.TextProvider = Strings.KeyString("Settings/Gameplay/AutoRecallCrew");
		autoRecallCrew.ToolTips.TextProvider = Strings.KeyString("Settings/Gameplay/AutoRecallCrewTip");
		autoRecallCrew.Height = 32f;
		autoRecallCrew.IsSelected = _autoRecallCrew;
		commandsBox.AddChild(autoRecallCrew);
		autoRecallCrew.SelectionChanged += delegate
		{
			_autoRecallCrew = autoRecallCrew.IsSelected;
		};
		ToggleButton breakToAttack = new ToggleButton(ToggleButton.Style.Check);
		breakToAttack.TextProvider = Strings.KeyString("Settings/Gameplay/BreakFormationToAttack");
		breakToAttack.ToolTips.TextProvider = Strings.KeyString("Settings/Gameplay/BreakFormationToAttackTip");
		breakToAttack.Height = 32f;
		breakToAttack.IsSelected = _breakFormationToAttack;
		commandsBox.AddChild(breakToAttack);
		breakToAttack.SelectionChanged += delegate
		{
			_breakFormationToAttack = breakToAttack.IsSelected;
		};
		ToggleButton showAllCommands = new ToggleButton(ToggleButton.Style.Check);
		showAllCommands.TextProvider = Strings.KeyString("Settings/Gameplay/ShowAllCommands");
		showAllCommands.ToolTips.TextProvider = Strings.KeyString("Settings/Gameplay/ShowAllCommandsTip");
		showAllCommands.Height = 32f;
		showAllCommands.IsSelected = _showAllCommands;
		commandsBox.AddChild(showAllCommands);
		showAllCommands.SelectionChanged += delegate
		{
			_showAllCommands = showAllCommands.IsSelected;
		};
		ToggleButton alwaysShowCommandWidgets = new ToggleButton(ToggleButton.Style.Check);
		alwaysShowCommandWidgets.TextProvider = Strings.KeyString("Settings/Gameplay/AlwaysShowCommandWidgets");
		alwaysShowCommandWidgets.ToolTips.TextProvider = Strings.KeyString("Settings/Gameplay/AlwaysShowCommandWidgetsTip");
		alwaysShowCommandWidgets.Height = 32f;
		alwaysShowCommandWidgets.IsSelected = _alwaysShowCommandWidgets;
		commandsBox.AddChild(alwaysShowCommandWidgets);
		alwaysShowCommandWidgets.SelectionChanged += delegate
		{
			_alwaysShowCommandWidgets = alwaysShowCommandWidgets.IsSelected;
		};
		ToggleButton preferWorldRelativeAttackAngle = new ToggleButton(ToggleButton.Style.Check);
		preferWorldRelativeAttackAngle.TextProvider = Strings.KeyString("Settings/Gameplay/PreferWorldRelativeAttackAngle");
		preferWorldRelativeAttackAngle.ToolTips.TextProvider = Strings.KeyString("Settings/Gameplay/PreferWorldRelativeAttackAngleTip");
		preferWorldRelativeAttackAngle.Height = 32f;
		preferWorldRelativeAttackAngle.IsSelected = _preferWorldRelativeAttackAngle;
		commandsBox.AddChild(preferWorldRelativeAttackAngle);
		preferWorldRelativeAttackAngle.SelectionChanged += delegate
		{
			_preferWorldRelativeAttackAngle = preferWorldRelativeAttackAngle.IsSelected;
		};
		ToggleButton preferWorldRelativeFollowAngle = new ToggleButton(ToggleButton.Style.Check);
		preferWorldRelativeFollowAngle.TextProvider = Strings.KeyString("Settings/Gameplay/PreferWorldRelativeFollowAngle");
		preferWorldRelativeFollowAngle.ToolTips.TextProvider = Strings.KeyString("Settings/Gameplay/PreferWorldRelativeFollowAngleTip");
		preferWorldRelativeFollowAngle.Height = 32f;
		preferWorldRelativeFollowAngle.IsSelected = _preferWorldRelativeFollowAngle;
		commandsBox.AddChild(preferWorldRelativeFollowAngle);
		preferWorldRelativeFollowAngle.SelectionChanged += delegate
		{
			_preferWorldRelativeFollowAngle = preferWorldRelativeFollowAngle.IsSelected;
		};
		ToggleButton autoCollectNuggets = new ToggleButton(ToggleButton.Style.Check);
		autoCollectNuggets.TextProvider = Strings.KeyString("Settings/Gameplay/AutoCollectNuggets");
		autoCollectNuggets.ToolTips.TextProvider = Strings.KeyString("Settings/Gameplay/AutoCollectNuggetsTip");
		autoCollectNuggets.Height = 32f;
		autoCollectNuggets.IsSelected = _autoCollectNuggets;
		commandsBox.AddChild(autoCollectNuggets);
		autoCollectNuggets.SelectionChanged += delegate
		{
			_autoCollectNuggets = autoCollectNuggets.IsSelected;
		};
		LayoutBox dcmBox = SettingsTab.CreateCategoryBox(page, Strings.KeyString("Settings/Gameplay/DirectControlLbl"));
		ToggleButton enableWeapons = new ToggleButton(ToggleButton.Style.Check);
		enableWeapons.TextProvider = Strings.KeyString("Settings/Gameplay/DirectControlEnableWeapons");
		enableWeapons.ToolTips.TextProvider = Strings.KeyString("Settings/Gameplay/DirectControlEnableWeaponsTip");
		enableWeapons.Height = 32f;
		enableWeapons.IsSelected = _directControlEnableWeapons;
		dcmBox.AddChild(enableWeapons);
		enableWeapons.SelectionChanged += delegate
		{
			_directControlEnableWeapons = enableWeapons.IsSelected;
		};
		ToggleButton aimAssist = new ToggleButton(ToggleButton.Style.Check);
		aimAssist.TextProvider = Strings.KeyString("Settings/Gameplay/DirectControlAimAssist");
		aimAssist.ToolTips.TextProvider = Strings.KeyString("Settings/Gameplay/DirectControlAimAssistTip");
		aimAssist.Height = 32f;
		aimAssist.IsSelected = _directControlAimAssist;
		dcmBox.AddChild(aimAssist);
		enableWeapons.ComponentToggles[aimAssist] = new SelectionStateToggle(enableWeapons.SelectionController, onWhenSelected: true);
		aimAssist.SelectionChanged += delegate
		{
			_directControlAimAssist = aimAssist.IsSelected;
		};
		ToggleButton autoBrake = new ToggleButton(ToggleButton.Style.Check);
		autoBrake.TextProvider = Strings.KeyString("Settings/Gameplay/DirectControlAutoBrake");
		autoBrake.ToolTips.TextProvider = Strings.KeyString("Settings/Gameplay/DirectControlAutoBrakeTip");
		autoBrake.Height = 32f;
		autoBrake.IsSelected = _directControlAutoBrake;
		dcmBox.AddChild(autoBrake);
		autoBrake.SelectionChanged += delegate
		{
			_directControlAutoBrake = autoBrake.IsSelected;
		};
		ToggleButton autoFaceCursor = new ToggleButton(ToggleButton.Style.Check);
		autoFaceCursor.TextProvider = Strings.KeyString("Settings/Gameplay/DirectControlAutoFaceCursor");
		autoFaceCursor.ToolTips.TextProvider = Strings.KeyString("Settings/Gameplay/DirectControlAutoFaceCursorTip");
		autoFaceCursor.Height = 32f;
		autoFaceCursor.IsSelected = _directControlAutoFaceCursor;
		dcmBox.AddChild(autoFaceCursor);
		autoFaceCursor.SelectionChanged += delegate
		{
			_directControlAutoFaceCursor = autoFaceCursor.IsSelected;
		};
		ToggleButton showWeaponCoverage = new ToggleButton(ToggleButton.Style.Check);
		showWeaponCoverage.TextProvider = Strings.KeyString("Settings/Gameplay/DirectControlShowWeaponCoverage");
		showWeaponCoverage.ToolTips.TextProvider = Strings.KeyString("Settings/Gameplay/DirectControlShowWeaponCoverageTip");
		showWeaponCoverage.Height = 32f;
		showWeaponCoverage.IsSelected = _directControlShowWeaponCoverage;
		dcmBox.AddChild(showWeaponCoverage);
		showWeaponCoverage.SelectionChanged += delegate
		{
			_directControlShowWeaponCoverage = showWeaponCoverage.IsSelected;
		};
		LayoutBox overlaysBox = SettingsTab.CreateCategoryBox(page, Strings.KeyString("Settings/Gameplay/OverlaysLbl"));
		DropList resourceMode = new DropList();
		resourceMode.ToolTips.TextProvider = Strings.KeyString("Settings/Gameplay/ResourceDisplayModeTip");
		DataBinder<SelectableButton, ResourceDisplayMode> resourceModeBinding = resourceMode.ListBox.Children.BindToData(SELECTABLE_RESOURCE_DISPLAY_MODES, (ResourceDisplayMode mode) =>
		{
			ListItem listItem = new ListItem();
			switch (mode)
			{
			case ResourceDisplayMode.Context:
				listItem.TextProvider = Strings.KeyString("Settings/Gameplay/ResourceDisplayModeContext");
				listItem.ToolTips.TextProvider = Strings.KeyString("Settings/Gameplay/ResourceDisplayModeContextTip");
				break;
			case ResourceDisplayMode.All:
				listItem.TextProvider = Strings.KeyString("Settings/Gameplay/ResourceDisplayModeAll");
				listItem.ToolTips.TextProvider = Strings.KeyString("Settings/Gameplay/ResourceDisplayModeAllTip");
				break;
			case ResourceDisplayMode.Owned:
				listItem.TextProvider = Strings.KeyString("Settings/Gameplay/ResourceDisplayModeOwned");
				listItem.ToolTips.TextProvider = Strings.KeyString("Settings/Gameplay/ResourceDisplayModeOwnedTip");
				break;
			case ResourceDisplayMode.Construction:
				listItem.TextProvider = Strings.KeyString("Settings/Gameplay/ResourceDisplayModeConstruction");
				listItem.ToolTips.TextProvider = Strings.KeyString("Settings/Gameplay/ResourceDisplayModeConstructionTip");
				break;
			default:
				throw new ArgumentOutOfRangeException("mode", mode, null);
			}
			return listItem;
		});
		resourceMode.SelectedWidget = (resourceModeBinding.HasWidgetForData(_resourceDisplayMode) ? resourceModeBinding.GetWidgetForData(Settings.ResourceDisplayMode) : resourceModeBinding.GetWidgetForData(ResourceDisplayMode.Context));
		overlaysBox.AddChild(UITools.WrapInLabeledBox(resourceMode, Strings.KeyString("Settings/Gameplay/ResourceDisplayMode")));
		resourceMode.ListBox.SelectionManager.WidgetSelected += delegate
		{
			_resourceDisplayMode = resourceModeBinding.GetDataForWidget(resourceMode.SelectedWidget);
		};
		CreateVelocityIndicatorSettings(overlaysBox);
		ToggleButton showNearbyMissions = new ToggleButton(ToggleButton.DefaultCheck);
		showNearbyMissions.TextProvider = Strings.KeyString("Settings/Gameplay/ShowNearbyMissions");
		showNearbyMissions.ToolTips.TextProvider = Strings.KeyString("Settings/Gameplay/ShowNearbyMissionsTip");
		showNearbyMissions.Height = 32f;
		showNearbyMissions.IsSelected = _showNearbyMissions;
		overlaysBox.AddChild(showNearbyMissions);
		showNearbyMissions.SelectionChanged += delegate
		{
			_showNearbyMissions = showNearbyMissions.IsSelected;
		};
		ToggleButton zoomedOutBlips = new ToggleButton(ToggleButton.Style.Check);
		zoomedOutBlips.TextProvider = Strings.KeyString("Settings/Gameplay/ZoomedOutBlips");
		zoomedOutBlips.ToolTips.TextProvider = Strings.KeyString("Settings/Gameplay/ZoomedOutBlipsTip");
		zoomedOutBlips.Height = 32f;
		zoomedOutBlips.IsSelected = _showZoomedOutBlips;
		overlaysBox.AddChild(zoomedOutBlips);
		zoomedOutBlips.SelectionChanged += delegate
		{
			_showZoomedOutBlips = zoomedOutBlips.IsSelected;
		};
		ToggleButton offScreenBlips = new ToggleButton(ToggleButton.Style.Check);
		offScreenBlips.TextProvider = Strings.KeyString("Settings/Gameplay/OffScreenBlips");
		offScreenBlips.ToolTips.TextProvider = Strings.KeyString("Settings/Gameplay/OffScreenBlipsTip");
		offScreenBlips.Height = 32f;
		offScreenBlips.IsSelected = _showOffScreenBlips;
		overlaysBox.AddChild(offScreenBlips);
		offScreenBlips.SelectionChanged += delegate
		{
			_showOffScreenBlips = offScreenBlips.IsSelected;
		};
		DropList autoSlow = new DropList();
		autoSlow.ToolTips.TextProvider = Strings.KeyString("Settings/Gameplay/AutoSlowWhenEnemySpottedTip");
		_AddAutoSlowOption(Strings.KeyString("Settings/Gameplay/AutoSlowWhenEnemySpottedPause"), 0f);
		for (int i = 0; i < GameApp.Rules.Simulation.GameSpeeds.Length - 1; i++)
		{
			GameSpeed gs = GameApp.Rules.Simulation.GameSpeeds[i];
			_AddAutoSlowOption(Strings.KeyStringFmt("Settings/Gameplay/AutoSlowWhenEnemySpottedSpeedFmt", gs.NameKey), gs.Speed);
		}
		_AddAutoSlowOption(Strings.KeyString("Settings/Gameplay/AutoSlowWhenEnemySpottedDisabled"), float.PositiveInfinity);
		SimpleBox autoSlowBox = UITools.WrapInLabeledBox(autoSlow, Strings.KeyString("Settings/Gameplay/AutoSlowWhenEnemySpotted"));
		overlaysBox.AddChild(autoSlowBox);
		autoSlowBox.SelfActive = offScreenBlips.IsSelected;
		offScreenBlips.Selected += delegate
		{
			autoSlowBox.SelfActive = true;
		};
		offScreenBlips.Deselected += delegate
		{
			autoSlowBox.SelfActive = false;
		};
		ToggleButton onShipIndicators = new ToggleButton(ToggleButton.Style.Check);
		onShipIndicators.TextProvider = Strings.KeyString("Settings/Gameplay/OnShipIndicators");
		onShipIndicators.ToolTips.TextProvider = Strings.KeyString("Settings/Gameplay/OnShipIndicatorsTip");
		onShipIndicators.Height = 32f;
		onShipIndicators.IsSelected = _showOnShipIndicators;
		overlaysBox.AddChild(onShipIndicators);
		onShipIndicators.SelectionChanged += delegate
		{
			_showOnShipIndicators = onShipIndicators.IsSelected;
		};
		ToggleButton selectedPartStatusBars = new ToggleButton(ToggleButton.Style.Check);
		selectedPartStatusBars.TextProvider = Strings.KeyString("Settings/Gameplay/SelectedPartStatusBars");
		selectedPartStatusBars.ToolTips.TextProvider = Strings.KeyString("Settings/Gameplay/SelectedPartStatusBarsTip");
		selectedPartStatusBars.Height = 32f;
		selectedPartStatusBars.IsSelected = _showSelectedPartStatusBars;
		overlaysBox.AddChild(selectedPartStatusBars);
		selectedPartStatusBars.SelectionChanged += delegate
		{
			_showSelectedPartStatusBars = selectedPartStatusBars.IsSelected;
		};
		ToggleButton partToolTips = new ToggleButton(ToggleButton.Style.Check);
		partToolTips.TextProvider = Strings.KeyString("Settings/Gameplay/PartToolTips");
		partToolTips.ToolTips.TextProvider = Strings.KeyString("Settings/Gameplay/PartToolTipsTip");
		partToolTips.Height = 32f;
		partToolTips.IsSelected = _partToolTips;
		overlaysBox.AddChild(partToolTips);
		partToolTips.SelectionChanged += delegate
		{
			_partToolTips = partToolTips.IsSelected;
		};
		ToggleButton breadcrumbTrails = new ToggleButton(ToggleButton.Style.Check);
		breadcrumbTrails.TextProvider = Strings.KeyString("Settings/Gameplay/BreadcrumbTrails");
		breadcrumbTrails.ToolTips.TextProvider = Strings.KeyString("Settings/Gameplay/BreadcrumbTrailsTip");
		breadcrumbTrails.Height = 32f;
		breadcrumbTrails.IsSelected = _showBreadcrumbTrails;
		overlaysBox.AddChild(breadcrumbTrails);
		breadcrumbTrails.SelectionChanged += delegate
		{
			_showBreadcrumbTrails = breadcrumbTrails.IsSelected;
		};
		ToggleButton showSpaceCrewLines = new ToggleButton(ToggleButton.Style.Check);
		showSpaceCrewLines.TextProvider = Strings.KeyString("Settings/Gameplay/ShowSpaceCrewLines");
		showSpaceCrewLines.ToolTips.TextProvider = Strings.KeyString("Settings/Gameplay/ShowSpaceCrewLinesTip");
		showSpaceCrewLines.Height = 32f;
		showSpaceCrewLines.IsSelected = _showSpaceCrewLines;
		overlaysBox.AddChild(showSpaceCrewLines);
		showSpaceCrewLines.SelectionChanged += delegate
		{
			_showSpaceCrewLines = showSpaceCrewLines.IsSelected;
		};
		ToggleButton showResourcePickupLines = new ToggleButton(ToggleButton.Style.Check);
		showResourcePickupLines.TextProvider = Strings.KeyString("Settings/Gameplay/ShowResourcePickupLines");
		showResourcePickupLines.ToolTips.TextProvider = Strings.KeyString("Settings/Gameplay/ShowResourcePickupLinesTip");
		showResourcePickupLines.Height = 32f;
		showResourcePickupLines.IsSelected = _showResourcePickupLines;
		overlaysBox.AddChild(showResourcePickupLines);
		showResourcePickupLines.SelectionChanged += delegate
		{
			_showResourcePickupLines = showResourcePickupLines.IsSelected;
		};
		ToggleButton nuggetsDots = new ToggleButton(ToggleButton.Style.Check);
		nuggetsDots.TextProvider = Strings.KeyString("Settings/Gameplay/NuggetsDots");
		nuggetsDots.ToolTips.TextProvider = Strings.KeyString("Settings/Gameplay/NuggetsDotsTip");
		nuggetsDots.Height = 32f;
		nuggetsDots.IsSelected = _nuggetsDots;
		overlaysBox.AddChild(nuggetsDots);
		nuggetsDots.SelectionChanged += delegate
		{
			_nuggetsDots = nuggetsDots.IsSelected;
		};
		ToggleButton pauseOnOpenDialogueWithEnemy = new ToggleButton(ToggleButton.Style.Check);
		pauseOnOpenDialogueWithEnemy.TextProvider = Strings.KeyString("Settings/Gameplay/PauseOnOpenDialogueWithEnemy");
		pauseOnOpenDialogueWithEnemy.ToolTips.TextProvider = Strings.KeyString("Settings/Gameplay/PauseOnOpenDialogueWithEnemyTip");
		pauseOnOpenDialogueWithEnemy.Height = 32f;
		pauseOnOpenDialogueWithEnemy.IsSelected = _pauseOnOpenDialogueWithEnemy;
		overlaysBox.AddChild(pauseOnOpenDialogueWithEnemy);
		pauseOnOpenDialogueWithEnemy.SelectionChanged += delegate
		{
			_pauseOnOpenDialogueWithEnemy = pauseOnOpenDialogueWithEnemy.IsSelected;
		};
		ToggleButton pauseWhenHailedByEnemy = new ToggleButton(ToggleButton.Style.Check);
		pauseWhenHailedByEnemy.TextProvider = Strings.KeyString("Settings/Gameplay/PauseWhenHailedByEnemy");
		pauseWhenHailedByEnemy.ToolTips.TextProvider = Strings.KeyString("Settings/Gameplay/PauseWhenHailedByEnemyTip");
		pauseWhenHailedByEnemy.Height = 32f;
		pauseWhenHailedByEnemy.IsSelected = _pauseWhenHailedByEnemy;
		overlaysBox.AddChild(pauseWhenHailedByEnemy);
		pauseWhenHailedByEnemy.SelectionChanged += delegate
		{
			_pauseWhenHailedByEnemy = pauseWhenHailedByEnemy.IsSelected;
		};
		LayoutBox multiplayerBox = SettingsTab.CreateCategoryBox(page, Strings.KeyString("Settings/Gameplay/MultiplayerLbl"));
		DropList blipColorMode = new DropList();
		blipColorMode.ToolTips.TextProvider = Strings.KeyString("Settings/Gameplay/BlipColorModeTip");
		DataBinder<SelectableButton, MPBlipColorMode> blipColorModeBinding = blipColorMode.ListBox.Children.BindToData(SELECTABLE_BLIP_COLOR_MODES, (MPBlipColorMode mode) =>
		{
			ListItem listItem = new ListItem();
			switch (mode)
			{
			case MPBlipColorMode.RandomPerPlayer:
				listItem.TextProvider = Strings.KeyString("Settings/Gameplay/RandomPerPlayer");
				listItem.ToolTips.TextProvider = Strings.KeyString("Settings/Gameplay/RandomPerPlayerTip");
				break;
			case MPBlipColorMode.RandomPerTeam:
				listItem.TextProvider = Strings.KeyString("Settings/Gameplay/RandomPerTeam");
				listItem.ToolTips.TextProvider = Strings.KeyString("Settings/Gameplay/RandomPerTeamTip");
				break;
			case MPBlipColorMode.FriendAndFoe:
				listItem.TextProvider = Strings.KeyString("Settings/Gameplay/FriendAndFoe");
				listItem.ToolTips.TextProvider = Strings.KeyString("Settings/Gameplay/FriendAndFoeTip");
				break;
			}
			return listItem;
		});
		blipColorMode.SelectedWidget = (blipColorModeBinding.HasWidgetForData(_blipColorMode) ? blipColorModeBinding.GetWidgetForData(_blipColorMode) : blipColorModeBinding.GetWidgetForData(MPBlipColorMode.RandomPerPlayer));
		multiplayerBox.AddChild(UITools.WrapInLabeledBox(blipColorMode, Strings.KeyString("Settings/Gameplay/BlipColorMode"), 40f));
		blipColorMode.ListBox.SelectionManager.WidgetSelected += delegate
		{
			_blipColorMode = blipColorModeBinding.GetDataForWidget(blipColorMode.SelectedWidget);
		};
		ToggleButton showDamagePoints = new ToggleButton(ToggleButton.Style.Check);
		showDamagePoints.TextProvider = Strings.KeyString("Settings/Gameplay/ShowDamagePoints");
		showDamagePoints.ToolTips.TextProvider = Strings.KeyString("Settings/Gameplay/ShowDamagePointsTip");
		showDamagePoints.Height = 32f;
		showDamagePoints.IsSelected = _showDamagePoints;
		multiplayerBox.AddChild(showDamagePoints);
		showDamagePoints.SelectionChanged += delegate
		{
			_showDamagePoints = showDamagePoints.IsSelected;
		};
		LayoutBox crewBox = SettingsTab.CreateCategoryBox(page, Strings.KeyString("Settings/Gameplay/CrewLbl"));
		ToggleButton showFavoriteCrewNamesOnHover = new ToggleButton(ToggleButton.Style.Check);
		showFavoriteCrewNamesOnHover.TextProvider = Strings.KeyString("Settings/Gameplay/ShowFavoriteCrewNamesOnHover");
		showFavoriteCrewNamesOnHover.ToolTips.TextProvider = Strings.KeyString("Settings/Gameplay/ShowFavoriteCrewNamesOnHoverTip");
		showFavoriteCrewNamesOnHover.Height = 32f;
		showFavoriteCrewNamesOnHover.IsSelected = _showFavoriteCrewNamesOnHover;
		crewBox.AddChild(showFavoriteCrewNamesOnHover);
		showFavoriteCrewNamesOnHover.SelectionChanged += delegate
		{
			_showFavoriteCrewNamesOnHover = showFavoriteCrewNamesOnHover.IsSelected;
		};
		ToggleButton logFavoriteCrewDeaths = new ToggleButton(ToggleButton.Style.Check);
		logFavoriteCrewDeaths.TextProvider = Strings.KeyString("Settings/Gameplay/LogFavoriteCrewDeaths");
		logFavoriteCrewDeaths.ToolTips.TextProvider = Strings.KeyString("Settings/Gameplay/LogFavoriteCrewDeathsTip");
		logFavoriteCrewDeaths.Height = 32f;
		logFavoriteCrewDeaths.IsSelected = _logFavoriteCrewDeaths;
		crewBox.AddChild(logFavoriteCrewDeaths);
		logFavoriteCrewDeaths.SelectionChanged += delegate
		{
			_logFavoriteCrewDeaths = logFavoriteCrewDeaths.IsSelected;
		};
		LayoutBox coverageBox = SettingsTab.CreateCategoryBox(page, Strings.KeyString("Settings/Gameplay/AdjustWeaponCoverageLbl"));
		ToggleButton adjustWeaponCoverageEditAll = new ToggleButton(ToggleButton.Style.Check);
		adjustWeaponCoverageEditAll.TextProvider = Strings.KeyString("Settings/Gameplay/AdjustWeaponCoverageEditAll");
		adjustWeaponCoverageEditAll.ToolTips.TextProvider = Strings.KeyString("Settings/Gameplay/AdjustWeaponCoverageEditAllTip");
		adjustWeaponCoverageEditAll.Height = 32f;
		adjustWeaponCoverageEditAll.IsSelected = _adjustWeaponCoverageEditAll;
		coverageBox.AddChild(adjustWeaponCoverageEditAll);
		adjustWeaponCoverageEditAll.SelectionChanged += delegate
		{
			_adjustWeaponCoverageEditAll = adjustWeaponCoverageEditAll.IsSelected;
		};
		AdjustWeaponCoverageGuiRules coverageRules = GameApp.Rules.Game.GameGui.AdjustWeaponCoverage;
		ToggleButton adjustWeaponCoverageIntegerSnapping = new ToggleButton(ToggleButton.Style.Check);
		adjustWeaponCoverageIntegerSnapping.TextProvider = Strings.KeyString("Settings/Gameplay/AdjustWeaponCoverageIntegerSnapping");
		adjustWeaponCoverageIntegerSnapping.ToolTips.TextProvider = Strings.KeyStringFmt("Settings/Gameplay/AdjustWeaponCoverageIntegerSnappingTip", coverageRules.CoverageRangeSnapIncrement, coverageRules.CoverageAngleSnapIncrement, coverageRules.CoverageFineRangeSnapIncrement, coverageRules.CoverageFineAngleSnapIncrement);
		adjustWeaponCoverageIntegerSnapping.Height = 32f;
		adjustWeaponCoverageIntegerSnapping.IsSelected = _adjustWeaponCoverageIntegerSnapping;
		coverageBox.AddChild(adjustWeaponCoverageIntegerSnapping);
		adjustWeaponCoverageIntegerSnapping.SelectionChanged += delegate
		{
			_adjustWeaponCoverageIntegerSnapping = adjustWeaponCoverageIntegerSnapping.IsSelected;
		};
		WidgetRules.AddChildrenLocationTweens(page.Children);
		WidgetRules.AddChildrenLocationTweens(interfaceBox.Children);
		WidgetRules.AddChildrenLocationTweens(commandsBox.Children);
		WidgetRules.AddChildrenLocationTweens(dcmBox.Children);
		WidgetRules.AddChildrenLocationTweens(overlaysBox.Children);
		WidgetRules.AddChildrenLocationTweens(multiplayerBox.Children);
		WidgetRules.AddChildrenLocationTweens(crewBox.Children);
		WidgetRules.AddChildrenLocationTweens(coverageBox.Children);
		void _AddAutoSlowOption(ITextProvider name, float speed)
		{
			ListItem li = new ListItem
			{
				TextProvider = name
			};
			autoSlow.AddChild(li);
			if (speed.Equals(Settings.AutoSlowWhenEnemySpotted))
			{
				li.IsSelected = true;
			}
			li.Selected += delegate
			{
				_autoSlowWhenEnemySpotted = speed;
			};
		}
	}

	private void CreateVelocityIndicatorSettings(LayoutBox container)
	{
		_CreateDropList(_velocityIndicatorPlayerDisplayMode, Settings.VelocityIndicatorDisplayMode, "Settings/Gameplay/VelocityArrowsMode", "Settings/Gameplay/VelocityArrowsModeTip", (VelocityIndicatorDisplayMode v) =>
		{
			_velocityIndicatorPlayerDisplayMode = v;
		});
		static SelectableButton _CreateBoundWidget(VelocityIndicatorDisplayMode mode)
		{
			ListItem li = new ListItem();
			switch (mode)
			{
			case VelocityIndicatorDisplayMode.All:
				li.TextProvider = Strings.KeyString("Settings/Gameplay/VelocityArrowsModeAll");
				li.ToolTips.TextProvider = Strings.KeyString("Settings/Gameplay/VelocityArrowsModeAllTip");
				break;
			case VelocityIndicatorDisplayMode.Selected:
				li.TextProvider = Strings.KeyString("Settings/Gameplay/VelocityArrowsModeSelected");
				li.ToolTips.TextProvider = Strings.KeyString("Settings/Gameplay/VelocityArrowsModeSelectedTip");
				break;
			case VelocityIndicatorDisplayMode.DirectControl:
				li.TextProvider = Strings.KeyString("Settings/Gameplay/VelocityArrowsModeDirectControl");
				li.ToolTips.TextProvider = Strings.KeyString("Settings/Gameplay/VelocityArrowsModeDirectControlTip");
				break;
			case VelocityIndicatorDisplayMode.None:
				li.TextProvider = Strings.KeyString("Settings/Gameplay/VelocityArrowsModeNone");
				li.ToolTips.TextProvider = Strings.KeyString("Settings/Gameplay/VelocityArrowsModeNoneTip");
				break;
			default:
				throw new ArgumentOutOfRangeException("mode", mode, null);
			}
			return li;
		}
		void _CreateDropList(VelocityIndicatorDisplayMode valueRef, VelocityIndicatorDisplayMode settingsValue, string labelKey, string tooltipKey, Action<VelocityIndicatorDisplayMode> setter)
		{
			DropList display = new DropList();
			display.ToolTips.TextProvider = Strings.KeyString(tooltipKey);
			DataBinder<SelectableButton, VelocityIndicatorDisplayMode> binding = display.ListBox.Children.BindToData(Enum.GetValues<VelocityIndicatorDisplayMode>(), _CreateBoundWidget);
			display.SelectedWidget = (binding.HasWidgetForData(valueRef) ? binding.GetWidgetForData(settingsValue) : binding.GetWidgetForData(VelocityIndicatorDisplayMode.DirectControl));
			container.AddChild(UITools.WrapInLabeledBox(display, Strings.KeyString(labelKey)));
			display.ListBox.SelectionManager.WidgetSelected += delegate
			{
				setter(binding.GetDataForWidget(display.SelectedWidget));
			};
		}
	}
}
