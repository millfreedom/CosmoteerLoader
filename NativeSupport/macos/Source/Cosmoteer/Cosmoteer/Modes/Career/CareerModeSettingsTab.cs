using System;
using Cosmoteer.Data;
using Cosmoteer.Game;
using Cosmoteer.Game.Multiplayer;
using Cosmoteer.Gui;
using Cosmoteer.Gui.SettingsConfig;
using Cosmoteer.Input;
using Cosmoteer.Localization;
using Cosmoteer.Ships;
using Halfling;
using Halfling.Gui;
using Halfling.Gui.Components.DataBinding;
using Halfling.Network;
using Halfling.Serialization;

namespace Cosmoteer.Modes.Career;

/// <summary>
/// Contains Career mode settings.
/// </summary>
internal class CareerModeSettingsTab : SettingsTab
{
	/// <summary>
	/// Sets the combat difficulty level of the current game instance.
	/// </summary>
	[ReflectiveSerialization(Explicit = true)]
	[SerialDerivedType(TypeName = "SetCombatDifficulty")]
	public class MPSetCombatDifficultyInput : MPInput
	{
		/// <summary>
		/// Gets the ID of the new combat difficulty level.
		/// </summary>
		[Serialize]
		public ID<CombatDifficultyRules> DifficultyID { get; private set; }

		/// <summary>
		/// Creates a new MPSetCombatDifficultyInput.
		/// </summary>
		public MPSetCombatDifficultyInput(ID<CombatDifficultyRules> difficultyID)
		{
			DifficultyID = difficultyID;
		}

		/// <summary>
		/// Called immediately upon enqueuing an input to execute any local-side player feedback.
		/// </summary>
		public override void ExecuteLocalImmediate(GameRoot game)
		{
			((CareerGameModeManager)game.Mode).SetCombatDifficulty(DifficultyID, confirmed: false);
		}

		/// <summary>
		/// Executes this input on the specified game.
		/// </summary>
		/// <param name="playerIndex">The index of the player that made this input.</param>
		/// <param name="playerID">The ID of the player that made this input.</param>
		/// <param name="force">If true, the command will not check to see whether the source player is authorized to execute it.</param>
		public override void Execute(GameRoot game, int playerIndex, MessengerID playerID, bool force = false)
		{
			if (game.NetManager.IsPlayerHost(playerID))
			{
				((CareerGameModeManager)game.Mode).SetCombatDifficulty(DifficultyID, confirmed: true);
			}
		}
	}

	/// <summary>
	/// Sets the economic difficulty level of the current game instance.
	/// </summary>
	[ReflectiveSerialization(Explicit = true)]
	[SerialDerivedType(TypeName = "SetEconDifficulty")]
	public class MPSetEconDifficultyInput : MPInput
	{
		/// <summary>
		/// Gets the ID of the new economic difficulty level.
		/// </summary>
		[Serialize]
		public ID<EconDifficultyRules> DifficultyID { get; private set; }

		/// <summary>
		/// Creates a new MPSetEconDifficultyInput.
		/// </summary>
		public MPSetEconDifficultyInput(ID<EconDifficultyRules> difficultyID)
		{
			DifficultyID = difficultyID;
		}

		/// <summary>
		/// Called immediately upon enqueuing an input to execute any local-side player feedback.
		/// </summary>
		public override void ExecuteLocalImmediate(GameRoot game)
		{
			((CareerGameModeManager)game.Mode).SetEconDifficulty(DifficultyID, confirmed: false);
		}

		/// <summary>
		/// Executes this input on the specified game.
		/// </summary>
		/// <param name="playerIndex">The index of the player that made this input.</param>
		/// <param name="playerID">The ID of the player that made this input.</param>
		/// <param name="force">If true, the command will not check to see whether the source player is authorized to execute it.</param>
		public override void Execute(GameRoot game, int playerIndex, MessengerID playerID, bool force = false)
		{
			if (!game.NetManager.IsPlayerHost(playerID))
			{
				return;
			}
			CareerGameModeManager mode = (CareerGameModeManager)game.Mode;
			ConstructionMode oldConMode = mode.EconDifficulty.ConstructionMode;
			mode.SetEconDifficulty(DifficultyID, confirmed: true);
			ConstructionMode newConMode = mode.EconDifficulty.ConstructionMode;
			if (oldConMode != ConstructionMode.CrewResources || newConMode == ConstructionMode.CrewResources)
			{
				return;
			}
			foreach (Ship ship in game.Sim.Ships.HumanPlayerShips)
			{
				ship.OptionalConstructionManager?.CancelAll();
			}
		}
	}

	/// <summary>
	/// Sets the crew scarcity level of the current game instance.
	/// </summary>
	[ReflectiveSerialization(Explicit = true)]
	[SerialDerivedType(TypeName = "SetCrewScarcity")]
	public class MPSetCrewScarcityInput : MPInput
	{
		/// <summary>
		/// Gets the ID of the new crew scarcity level.
		/// </summary>
		[Serialize]
		public ID<CrewScarcityRules> CrewScarcityID { get; private set; }

		/// <summary>
		/// Creates a new MPSetCrewScarcityInput.
		/// </summary>
		public MPSetCrewScarcityInput(ID<CrewScarcityRules> crewScarcityID)
		{
			CrewScarcityID = crewScarcityID;
		}

		/// <summary>
		/// Called immediately upon enqueuing an input to execute any local-side player feedback.
		/// </summary>
		public override void ExecuteLocalImmediate(GameRoot game)
		{
			((CareerGameModeManager)game.Mode).SetCrewScarcity(CrewScarcityID, confirmed: false);
		}

		/// <summary>
		/// Executes this input on the specified game.
		/// </summary>
		/// <param name="playerIndex">The index of the player that made this input.</param>
		/// <param name="playerID">The ID of the player that made this input.</param>
		/// <param name="force">If true, the command will not check to see whether the source player is authorized to execute it.</param>
		public override void Execute(GameRoot game, int playerIndex, MessengerID playerID, bool force = false)
		{
			if (game.NetManager.IsPlayerHost(playerID))
			{
				((CareerGameModeManager)game.Mode).SetCrewScarcity(CrewScarcityID, confirmed: true);
				Strings.Reload();
			}
		}
	}

	/// <summary>
	/// Sets the whether the exploration mechanics are disabled.
	/// </summary>
	[ReflectiveSerialization(Explicit = true)]
	[SerialDerivedType(TypeName = "SetExplorationDisabled")]
	public class MPSetExplorationDisabledInput : MPInput
	{
		/// <summary>
		/// Gets the whether exploration should be disabled.
		/// </summary>
		[Serialize]
		public bool DisableExploration { get; private set; }

		/// <summary>
		/// Creates a new MPSetExplorationDisabledInput.
		/// </summary>
		public MPSetExplorationDisabledInput(bool disableExploration)
		{
			DisableExploration = disableExploration;
		}

		/// <summary>
		/// Called immediately upon enqueuing an input to execute any local-side player feedback.
		/// </summary>
		public override void ExecuteLocalImmediate(GameRoot game)
		{
			CareerGameModeManager mode = (CareerGameModeManager)game.Mode;
			mode.DisableExploration = new MPValue<bool>(DisableExploration, mode.DisableExploration.Confirmed);
		}

		/// <summary>
		/// Executes this input on the specified game.
		/// </summary>
		/// <param name="playerIndex">The index of the player that made this input.</param>
		/// <param name="playerID">The ID of the player that made this input.</param>
		/// <param name="force">If true, the command will not check to see whether the source player is authorized to execute it.</param>
		public override void Execute(GameRoot game, int playerIndex, MessengerID playerID, bool force = false)
		{
			if (game.NetManager.IsPlayerHost(playerID))
			{
				((CareerGameModeManager)game.Mode).DisableExploration = new MPValue<bool>(DisableExploration);
			}
		}
	}

	/// <summary>
	/// Sets the whether the salvaging mechanics are disabled.
	/// </summary>
	[ReflectiveSerialization(Explicit = true)]
	[SerialDerivedType(TypeName = "SetSalvagingDisabled")]
	public class MPSetSalvagingDisabledInput : MPInput
	{
		/// <summary>
		/// Gets the whether salvaging should be disabled.
		/// </summary>
		[Serialize]
		public bool DisableSalvaging { get; private set; }

		/// <summary>
		/// Creates a new MPSetExplorationDisabledInput.
		/// </summary>
		public MPSetSalvagingDisabledInput(bool disableSalvaging)
		{
			DisableSalvaging = disableSalvaging;
		}

		/// <summary>
		/// Called immediately upon enqueuing an input to execute any local-side player feedback.
		/// </summary>
		public override void ExecuteLocalImmediate(GameRoot game)
		{
			CareerGameModeManager mode = (CareerGameModeManager)game.Mode;
			mode.DisableSalvaging = new MPValue<bool>(DisableSalvaging, mode.DisableSalvaging.Confirmed);
		}

		/// <summary>
		/// Executes this input on the specified game.
		/// </summary>
		/// <param name="playerIndex">The index of the player that made this input.</param>
		/// <param name="playerID">The ID of the player that made this input.</param>
		/// <param name="force">If true, the command will not check to see whether the source player is authorized to execute it.</param>
		public override void Execute(GameRoot game, int playerIndex, MessengerID playerID, bool force = false)
		{
			if (game.NetManager.IsPlayerHost(playerID))
			{
				((CareerGameModeManager)game.Mode).DisableSalvaging = new MPValue<bool>(DisableSalvaging);
			}
		}
	}

	/// <summary>
	/// Sets the whether the crew construction mechanics are disabled.
	/// </summary>
	[ReflectiveSerialization(Explicit = true)]
	[SerialDerivedType(TypeName = "SetCrewConstructionDisabled")]
	public class MPSetCrewConstructionDisabledInput : MPInput
	{
		/// <summary>
		/// Gets the whether crew construction should be disabled.
		/// </summary>
		[Serialize]
		public bool DisableCrewConstruction { get; private set; }

		/// <summary>
		/// Creates a new MPSetCrewConstructionDisabledInput.
		/// </summary>
		public MPSetCrewConstructionDisabledInput(bool disableCrewConstruction)
		{
			DisableCrewConstruction = disableCrewConstruction;
		}

		/// <summary>
		/// Called immediately upon enqueuing an input to execute any local-side player feedback.
		/// </summary>
		public override void ExecuteLocalImmediate(GameRoot game)
		{
			CareerGameModeManager mode = (CareerGameModeManager)game.Mode;
			mode.DisableCrewConstruction = new MPValue<bool>(DisableCrewConstruction, mode.DisableCrewConstruction.Confirmed);
		}

		/// <summary>
		/// Executes this input on the specified game.
		/// </summary>
		/// <param name="playerIndex">The index of the player that made this input.</param>
		/// <param name="playerID">The ID of the player that made this input.</param>
		/// <param name="force">If true, the command will not check to see whether the source player is authorized to execute it.</param>
		public override void Execute(GameRoot game, int playerIndex, MessengerID playerID, bool force = false)
		{
			if (!game.NetManager.IsPlayerHost(playerID))
			{
				return;
			}
			((CareerGameModeManager)game.Mode).DisableCrewConstruction = new MPValue<bool>(DisableCrewConstruction);
			if (!DisableCrewConstruction)
			{
				return;
			}
			foreach (Ship ship in game.Sim.Ships.HumanPlayerShips)
			{
				ship.OptionalConstructionManager?.CancelAll();
			}
		}
	}

	/// <summary>
	/// Sets the whether nebula generation is disabled.
	/// </summary>
	[ReflectiveSerialization(Explicit = true)]
	[SerialDerivedType(TypeName = "SetNebulasDisabled")]
	public class MPSetNebulasDisabledInput : MPInput
	{
		/// <summary>
		/// Gets the whether nebula generation should be disabled.
		/// </summary>
		[Serialize]
		public bool DisableNebulas { get; private set; }

		/// <summary>
		/// Creates a new MPSetNebulasDisabledInput.
		/// </summary>
		public MPSetNebulasDisabledInput(bool disableNebulas)
		{
			DisableNebulas = disableNebulas;
		}

		/// <summary>
		/// Called immediately upon enqueuing an input to execute any local-side player feedback.
		/// </summary>
		public override void ExecuteLocalImmediate(GameRoot game)
		{
			CareerGameModeManager mode = (CareerGameModeManager)game.Mode;
			mode.DisableNebulas = new MPValue<bool>(DisableNebulas, mode.DisableCrewConstruction.Confirmed);
		}

		/// <summary>
		/// Executes this input on the specified game.
		/// </summary>
		/// <param name="playerIndex">The index of the player that made this input.</param>
		/// <param name="playerID">The ID of the player that made this input.</param>
		/// <param name="force">If true, the command will not check to see whether the source player is authorized to execute it.</param>
		public override void Execute(GameRoot game, int playerIndex, MessengerID playerID, bool force = false)
		{
			if (game.NetManager.IsPlayerHost(playerID))
			{
				((CareerGameModeManager)game.Mode).DisableNebulas = new MPValue<bool>(DisableNebulas);
			}
		}
	}

	private readonly CareerGameModeManager _mode;

	private ID<CombatDifficultyRules> _combatDifficulty;

	private ID<EconDifficultyRules> _econDifficulty;

	private ID<CrewScarcityRules> _crewScarcity;

	private bool _disableCrewConstruction;

	private bool _disableSalvaging;

	private bool _disableExploration;

	private bool _disableNebulas;

	/// <summary>
	/// Gets the CareerModeRules.
	/// </summary>
	public CareerModeRules Rules => _mode.Rules;

	/// <summary>
	/// Creates a CareerModeSettingsTab for the specified CareerGameModeManager.
	/// </summary>
	public CareerModeSettingsTab(CareerGameModeManager mode)
	{
		if (mode == null)
		{
			throw new ArgumentNullException("mode");
		}
		_mode = mode;
		_combatDifficulty = mode.CombatDifficultyID.Displayed;
		_econDifficulty = mode.EconDifficultyID.Displayed;
		_crewScarcity = mode.CrewScarcityID.Displayed;
		_disableCrewConstruction = _mode.DisableCrewConstruction.Displayed;
		_disableSalvaging = _mode.DisableSalvaging.Displayed;
		_disableExploration = mode.DisableExploration.Displayed;
		_disableNebulas = mode.DisableNebulas.Displayed;
	}

	/// <summary>
	/// Returns whether there are any changes in this tab that need to be applied.
	/// </summary>
	public override bool HasChanges()
	{
		if (_mode.Game.NetManager.IsHost)
		{
			if (!(_mode.CombatDifficultyID.Displayed != _combatDifficulty) && !(_mode.EconDifficultyID.Displayed != _econDifficulty) && !(_mode.CrewScarcityID.Displayed != _crewScarcity) && _mode.DisableCrewConstruction.Displayed == _disableCrewConstruction && _mode.DisableExploration.Displayed == _disableExploration && _mode.DisableSalvaging.Displayed == _disableSalvaging)
			{
				return _mode.DisableNebulas.Displayed != _disableNebulas;
			}
			return true;
		}
		return false;
	}

	/// <summary>
	/// Applies these settings to the game.
	/// </summary>
	public override void ApplySettings()
	{
		if (_mode.Game.NetManager.IsHost)
		{
			if (_mode.CombatDifficultyID.Displayed != _combatDifficulty)
			{
				_mode.Game.NetManager.EnqueueInput(new MPSetCombatDifficultyInput(_combatDifficulty));
			}
			if (_mode.EconDifficultyID.Displayed != _econDifficulty)
			{
				_mode.Game.NetManager.EnqueueInput(new MPSetEconDifficultyInput(_econDifficulty));
			}
			if (_mode.CrewScarcityID.Displayed != _crewScarcity)
			{
				_mode.Game.NetManager.EnqueueInput(new MPSetCrewScarcityInput(_crewScarcity));
			}
			if (_mode.DisableCrewConstruction.Displayed != _disableCrewConstruction)
			{
				_mode.Game.NetManager.EnqueueInput(new MPSetCrewConstructionDisabledInput(_disableCrewConstruction));
			}
			if (_mode.DisableSalvaging.Displayed != _disableSalvaging)
			{
				_mode.Game.NetManager.EnqueueInput(new MPSetSalvagingDisabledInput(_disableSalvaging));
			}
			if (_mode.DisableExploration.Displayed != _disableExploration)
			{
				_mode.Game.NetManager.EnqueueInput(new MPSetExplorationDisabledInput(_disableExploration));
			}
			if (_mode.DisableNebulas.Displayed != _disableNebulas)
			{
				_mode.Game.NetManager.EnqueueInput(new MPSetNebulasDisabledInput(_disableNebulas));
			}
		}
	}

	/// <summary>
	/// Creates the GUI for this settings group.
	/// </summary>
	public override void CreateSettingsGui(ScrollBox page)
	{
		LayoutBox difficultyBox = SettingsTab.CreateCategoryBox(page, Strings.KeyString("Settings/CurrentGame/DifficultyLbl"));
		DropList combatDiff = new DropList();
		combatDiff.SelfInputActive = _mode.Game.NetManager.IsHost && !_mode.IsIronmanModeEnabled;
		combatDiff.ToolTips.TextProvider = Strings.KeyString("CareerModeConfig/CombatDifficultyTip");
		combatDiff.ToolTips.InputDisabledTextProvider = (_mode.IsIronmanModeEnabled ? Strings.KeyString("Settings/CurrentGame/IronmanMode") : Strings.KeyString("Settings/CurrentGame/OnlyHostChangeable"));
		DataBinder<SelectableButton, CombatDifficultyRules> combatDiffBinding = combatDiff.ListBox.Children.BindToData(Rules.CombatDifficultyLevels, (CombatDifficultyRules cdr) =>
		{
			ListItem listItem = new ListItem();
			listItem.TextProvider = cdr.NameKey;
			listItem.ToolTips.TextProvider = cdr.TipKey;
			return listItem;
		});
		combatDiff.SelectedWidget = combatDiffBinding.GetWidgetForData(_mode.CombatDifficulty);
		difficultyBox.AddChild(UITools.WrapInLabeledBox(combatDiff, Strings.KeyString("CareerModeConfig/CombatDifficulty"), 45f));
		combatDiff.ListBox.SelectionManager.WidgetSelected += delegate
		{
			_combatDifficulty = combatDiffBinding.GetDataForWidget(combatDiff.SelectedWidget).ID;
		};
		DropList econDiff = new DropList();
		econDiff.SelfInputActive = _mode.Game.NetManager.IsHost && !_mode.IsIronmanModeEnabled;
		econDiff.ToolTips.TextProvider = Strings.KeyString("CareerModeConfig/EconDifficultyTip");
		econDiff.ToolTips.InputDisabledTextProvider = (_mode.IsIronmanModeEnabled ? Strings.KeyString("Settings/CurrentGame/IronmanMode") : Strings.KeyString("Settings/CurrentGame/OnlyHostChangeable"));
		DataBinder<SelectableButton, EconDifficultyRules> econDiffBinding = econDiff.ListBox.Children.BindToData(Rules.EconDifficultyLevels, (EconDifficultyRules edr) =>
		{
			ListItem listItem = new ListItem();
			listItem.TextProvider = edr.NameKey;
			listItem.ToolTips.TextProvider = edr.TipKey;
			return listItem;
		});
		econDiff.SelectedWidget = econDiffBinding.GetWidgetForData(_mode.EconDifficulty);
		difficultyBox.AddChild(UITools.WrapInLabeledBox(econDiff, Strings.KeyString("CareerModeConfig/EconDifficulty"), 45f));
		econDiff.ListBox.SelectionManager.WidgetSelected += delegate
		{
			_econDifficulty = econDiffBinding.GetDataForWidget(econDiff.SelectedWidget).ID;
		};
		LayoutBox advancedBox = SettingsTab.CreateCategoryBox(page, Strings.KeyString("CareerModeConfig/Advanced"), expanded: false);
		Label infoLbl = new Label();
		infoLbl.TextProvider = Strings.KeyString("CareerModeConfig/AdvancedInfo");
		infoLbl.AutoSize.AutoHeightMode = AutoSizeMode.Enable;
		infoLbl.TextRenderer.Padding = new Borders(0f, 0f, 0f, 10f);
		advancedBox.AddChild(infoLbl);
		DropList crewScarcity = new DropList();
		crewScarcity.SelfInputActive = _mode.Game.NetManager.IsHost;
		crewScarcity.ToolTips.TextProvider = Strings.KeyString("CareerModeConfig/CrewScarcityTip");
		crewScarcity.ToolTips.InputDisabledTextProvider = Strings.KeyString("Settings/CurrentGame/OnlyHostChangeable");
		DataBinder<SelectableButton, CrewScarcityRules> crewScarcityBinding = crewScarcity.ListBox.Children.BindToData(Rules.CrewScarcityLevels, (CrewScarcityRules csr) =>
		{
			ListItem listItem = new ListItem();
			listItem.TextProvider = csr.NameKey;
			listItem.ToolTips.TextProvider = csr.TipKey;
			return listItem;
		});
		crewScarcity.SelectedWidget = crewScarcityBinding.GetWidgetForData(_mode.CrewScarcity);
		advancedBox.AddChild(UITools.WrapInLabeledBox(crewScarcity, Strings.KeyString("CareerModeConfig/CrewScarcity"), 45f));
		crewScarcity.ListBox.SelectionManager.WidgetSelected += delegate
		{
			_crewScarcity = crewScarcityBinding.GetDataForWidget(crewScarcity.SelectedWidget).ID;
		};
		ToggleButton disableCrewConstruction = new ToggleButton(ToggleButton.Style.Check);
		disableCrewConstruction.TextProvider = Strings.KeyString("CareerModeConfig/DisableCrewConstruction");
		disableCrewConstruction.ToolTips.TextProvider = Strings.KeyString("CareerModeConfig/DisableCrewConstructionTip");
		disableCrewConstruction.ToolTips.InputDisabledTextProvider = Strings.KeyString("Settings/CurrentGame/OnlyHostChangeable");
		disableCrewConstruction.Height = 32f;
		disableCrewConstruction.SelfInputActive = _mode.Game.NetManager.IsHost;
		disableCrewConstruction.IsSelected = _disableCrewConstruction;
		advancedBox.AddChild(disableCrewConstruction);
		disableCrewConstruction.SelectionChanged += delegate
		{
			_disableCrewConstruction = disableCrewConstruction.IsSelected;
		};
		ToggleButton disableSalvaging = new ToggleButton(ToggleButton.Style.Check);
		disableSalvaging.TextProvider = Strings.KeyString("CareerModeConfig/DisableSalvaging");
		disableSalvaging.ToolTips.TextProvider = Strings.KeyString("CareerModeConfig/DisableSalvagingTip");
		disableSalvaging.Height = 32f;
		if (_mode.Game.NetManager.IsHost)
		{
			disableSalvaging.ToolTips.InputDisabledTextProvider = Strings.KeyString("CareerModeConfig/CantDisableSalvagingTip");
			disableSalvaging.SelectedDisabledNineSlice.CopySettingsFrom(disableSalvaging.DeselectedDisabledNineSlice);
			disableSalvaging.SelfInputActive = disableCrewConstruction.IsSelected;
			disableSalvaging.IsSelected = _disableSalvaging;
			disableSalvaging.SelectionChanged += delegate
			{
				_disableSalvaging = disableSalvaging.IsSelected;
			};
			disableCrewConstruction.Selected += delegate
			{
				disableSalvaging.SelfInputActive = true;
			};
			disableCrewConstruction.Deselected += delegate
			{
				disableSalvaging.SelfInputActive = false;
			};
		}
		else
		{
			disableSalvaging.ToolTips.InputDisabledTextProvider = Strings.KeyString("Settings/CurrentGame/OnlyHostChangeable");
			disableSalvaging.SelfInputActive = false;
			disableSalvaging.IsSelected = _disableSalvaging && _disableCrewConstruction;
		}
		advancedBox.AddChild(disableSalvaging);
		ToggleButton disableExploration = new ToggleButton(ToggleButton.Style.Check);
		disableExploration.TextProvider = Strings.KeyString("CareerModeConfig/DisableExploration");
		disableExploration.ToolTips.TextProvider = Strings.KeyString("CareerModeConfig/DisableExplorationTip");
		disableExploration.ToolTips.InputDisabledTextProvider = Strings.KeyString("Settings/CurrentGame/OnlyHostChangeable");
		disableExploration.Height = 32f;
		disableExploration.SelfInputActive = _mode.Game.NetManager.IsHost;
		disableExploration.IsSelected = _disableExploration;
		advancedBox.AddChild(disableExploration);
		disableExploration.SelectionChanged += delegate
		{
			_disableExploration = disableExploration.IsSelected;
		};
		ToggleButton disableNebulas = new ToggleButton(ToggleButton.Style.Check);
		disableNebulas.TextProvider = Strings.KeyString("CareerModeConfig/DisableNebulas");
		disableNebulas.ToolTips.TextProvider = Strings.KeyString("CareerModeConfig/DisableNebulasTip");
		disableNebulas.ToolTips.InputDisabledTextProvider = Strings.KeyString("Settings/CurrentGame/OnlyHostChangeable");
		disableNebulas.Height = 32f;
		disableNebulas.SelfInputActive = _mode.Game.NetManager.IsHost;
		disableNebulas.IsSelected = _disableNebulas;
		advancedBox.AddChild(disableNebulas);
		disableNebulas.SelectionChanged += delegate
		{
			_disableNebulas = disableNebulas.IsSelected;
		};
		try
		{
			Label galaxySeed = new Label();
			galaxySeed.TextProvider = Strings.KeyStringFmt("Settings/CurrentGame/GalaxySeedFmt", _mode.Init.RandSeed);
			galaxySeed.ToolTips.TextProvider = Strings.KeyString("CareerModeConfig/GalaxySeedTip");
			galaxySeed.Height = 32f;
			galaxySeed.TextRenderer.XmlFormatting = true;
			advancedBox.AddChild(galaxySeed);
			galaxySeed.ConfigureAltClick(Inputs.General.UIAltClick, delegate
			{
				ContextMenu contextMenu = new ContextMenu();
				contextMenu.AddItem(Strings.KeyString("Settings/CurrentGame/CopyGalaxySeed"), null, delegate
				{
					App.Platform.SetClipboardText(_mode.Init.RandSeed.ToString());
				});
				contextMenu.ShowNearCursor(galaxySeed.Root);
			}, WidgetRules.Instance.RightClickCursor);
		}
		catch
		{
		}
		WidgetRules.AddChildrenLocationTweens(page.Children);
		WidgetRules.AddChildrenLocationTweens(difficultyBox.Children);
	}
}
