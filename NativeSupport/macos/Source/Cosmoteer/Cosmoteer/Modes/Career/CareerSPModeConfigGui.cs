using System;
using System.Linq;
using Cosmoteer.Game;
using Cosmoteer.Game.Multiplayer;
using Cosmoteer.Gui;
using Cosmoteer.Input;
using Cosmoteer.Localization;
using Cosmoteer.Ships;
using Halfling;
using Halfling.Collections;
using Halfling.Geometry;
using Halfling.Graphics;
using Halfling.Graphics.Text;
using Halfling.Gui;
using Halfling.Gui.Components.DataBinding;
using Halfling.Gui.Dialogs;
using Halfling.IO;

namespace Cosmoteer.Modes.Career;

/// <summary>
/// Configures and creates a new career mode game.
/// </summary>
[SPGameModeConfig("CareerMode", "CareerModeConfig/Name", "CareerModeConfig/Description", "LargeIcon", SortOrder = -2)]
internal class CareerSPModeConfigGui : SPModeConfigGui
{
	/// <summary>
	/// Displays advanced game configuration options.
	/// </summary>
	private class AdvancedOptionsDialog : DialogBase
	{
		public readonly DropList MapSize;

		public readonly DropList CrewScarcity;

		public readonly ToggleButton DisableCrewConstruction;

		public readonly ToggleButton DisableSalvaging;

		public readonly ToggleButton DisableExploration;

		public readonly ToggleButton DisableNebulas;

		public readonly ToggleButton EnableIronmanMode;

		public readonly ULongEditField GalaxySeed;

		/// <summary>
		/// Creates a new AdvancedOptionsDialog.
		/// </summary>
		public AdvancedOptionsDialog()
		{
			ToolTipBox toolTip = new ToolTipBox();
			AddDropTarget(toolTip);
			ToolTipDisplay = toolTip;
			LayoutBox box = new LayoutBox(WidgetRules.Instance.MaskedLayoutBox);
			box.AnchorRect = AnchorPresets.Center;
			box.Left = -275f;
			box.Right = 275f;
			box.AutoSize.AutoHeightMode = AutoSizeMode.Enable;
			box.AutoSize.Anchor = new Vector2(0.5f, 0.5f);
			box.Children.BorderPadding = new Borders(10f);
			box.Children.WidgetPadding = new Vector2(10f, 10f);
			box.Children.LayoutAlgorithm = LayoutAlgorithms.StretchTopToBottom;
			AddChild(box);
			SimpleBox topBox = new SimpleBox();
			topBox.DockMode = DockMode.Top;
			topBox.AutoSize.AutoHeightMode = AutoSizeMode.Enable;
			topBox.NineSlice.Flags = NineSliceFlags.Bottom | NineSliceFlags.Center;
			box.DockedChildren.Add(topBox);
			Label infoLbl = new Label();
			infoLbl.TextProvider = Strings.KeyString("CareerModeConfig/AdvancedInfo");
			infoLbl.AnchorRect = AnchorPresets.TopStretch;
			infoLbl.AutoSize.AutoHeightMode = AutoSizeMode.Enable;
			infoLbl.TextRenderer.Padding = new Borders(10f);
			topBox.AddChild(infoLbl);
			MapSize = new DropList();
			MapSize.ToolTips.TextProvider = Strings.KeyString("CareerModeConfig/MapSizeTip");
			MapSize.ListBox.Children.BindToData(Rules.MapSizes, (MapSize mapSize) =>
			{
				ListItem listItem = new ListItem();
				listItem.TextProvider = mapSize.NameKey;
				listItem.ToolTips.TextProvider = mapSize.TipKey;
				return listItem;
			});
			MapSize.ListBox.Children[Mathx.Clamp(Settings.DefaultCareerModeMapSize, 0, MapSize.ListBox.Children.Count - 1)].IsSelected = true;
			SPModeConfigGui.WrapInLabeledBox(MapSize, box, Strings.KeyString("CareerModeConfig/MapSize"), 45f);
			CrewScarcity = new DropList();
			CrewScarcity.ToolTips.TextProvider = Strings.KeyString("CareerModeConfig/CrewScarcityTip");
			CrewScarcity.ListBox.Children.BindToData(Rules.CrewScarcityLevels, (CrewScarcityRules csr) =>
			{
				ListItem listItem = new ListItem();
				listItem.TextProvider = csr.NameKey;
				listItem.ToolTips.TextProvider = csr.TipKey;
				return listItem;
			});
			if (Settings.DefaultCareerModeCrewScarcity >= 0)
			{
				CrewScarcity.ListBox.Children[Mathx.Clamp(Settings.DefaultCareerModeCrewScarcity, 0, CrewScarcity.ListBox.Children.Count - 1)].IsSelected = true;
			}
			else
			{
				CrewScarcity.ListBox.Children[Rules.CrewScarcityLevels.FindIndex((CrewScarcityRules csr) => csr.IsDefault)].IsSelected = true;
			}
			SPModeConfigGui.WrapInLabeledBox(CrewScarcity, box, Strings.KeyString("CareerModeConfig/CrewScarcity"), 45f);
			DisableCrewConstruction = new ToggleButton(ToggleButton.Style.Check);
			DisableCrewConstruction.TextProvider = Strings.KeyString("CareerModeConfig/DisableCrewConstruction");
			DisableCrewConstruction.ToolTips.TextProvider = Strings.KeyString("CareerModeConfig/DisableCrewConstructionTip");
			DisableCrewConstruction.IsSelected = Settings.DefaultCareerModeDisableCrewConstruction;
			box.AddChild(DisableCrewConstruction);
			DisableSalvaging = new ToggleButton(ToggleButton.Style.Check);
			DisableSalvaging.TextProvider = Strings.KeyString("CareerModeConfig/DisableSalvaging");
			DisableSalvaging.ToolTips.TextProvider = Strings.KeyString("CareerModeConfig/DisableSalvagingTip");
			DisableSalvaging.ToolTips.InputDisabledTextProvider = Strings.KeyString("CareerModeConfig/CantDisableSalvagingTip");
			DisableSalvaging.SelectedDisabledNineSlice.CopySettingsFrom(DisableSalvaging.DeselectedDisabledNineSlice);
			DisableSalvaging.IsSelected = Settings.DefaultCareerModeDisableSalvaging;
			DisableSalvaging.SelfInputActive = DisableCrewConstruction.IsSelected;
			box.AddChild(DisableSalvaging);
			DisableCrewConstruction.Selected += delegate
			{
				DisableSalvaging.SelfInputActive = true;
			};
			DisableCrewConstruction.Deselected += delegate
			{
				DisableSalvaging.SelfInputActive = false;
			};
			DisableExploration = new ToggleButton(ToggleButton.Style.Check);
			DisableExploration.TextProvider = Strings.KeyString("CareerModeConfig/DisableExploration");
			DisableExploration.ToolTips.TextProvider = Strings.KeyString("CareerModeConfig/DisableExplorationTip");
			DisableExploration.IsSelected = Settings.DefaultCareerModeDisableExploration;
			box.AddChild(DisableExploration);
			DisableNebulas = new ToggleButton(ToggleButton.Style.Check);
			DisableNebulas.TextProvider = Strings.KeyString("CareerModeConfig/DisableNebulas");
			DisableNebulas.ToolTips.TextProvider = Strings.KeyString("CareerModeConfig/DisableNebulasTip");
			DisableNebulas.IsSelected = Settings.DefaultCareerModeDisableNebulas;
			box.AddChild(DisableNebulas);
			EnableIronmanMode = new ToggleButton(ToggleButton.Style.Check);
			EnableIronmanMode.TextProvider = Strings.KeyString("CareerModeConfig/IronmanMode");
			EnableIronmanMode.ToolTips.TextProvider = Strings.KeyString("CareerModeConfig/IronmanModeTip");
			EnableIronmanMode.IsSelected = false;
			box.AddChild(EnableIronmanMode);
			GalaxySeed = new ULongEditField();
			GalaxySeed.ToolTips.TextProvider = Strings.KeyString("CareerModeConfig/GalaxySeedTip");
			if (GameApp.IsDeveloperMode && Settings.DevModeUseStaticCareerSeed)
			{
				GalaxySeed.Value = Settings.DevModeStaticCareerSeed;
			}
			else
			{
				GalaxySeed.Value = App.Rand.UInt64();
			}
			SPModeConfigGui.WrapInLabeledBox(GalaxySeed, box, Strings.KeyString("CareerModeConfig/GalaxySeed"), 45f);
			SimpleBox bottomBox = new SimpleBox();
			bottomBox.DockMode = DockMode.Bottom;
			bottomBox.Height = 60f;
			bottomBox.NineSlice.Flags = NineSliceFlags.Top | NineSliceFlags.Center;
			bottomBox.Children.BorderPadding = new Borders(10f);
			box.DockedChildren.Add(bottomBox);
			Button okayBtn = new Button(WidgetRules.Instance.OkayButton);
			okayBtn.PercentileRect = new Rect(35f, 0f, 30f, 100f);
			okayBtn.TextProvider = Strings.KeyString("Misc/Okay");
			okayBtn.Hotkey = Inputs.General.Confirm;
			okayBtn.Clicked += delegate
			{
				App.Director.PopState(this);
			};
			bottomBox.AddChild(okayBtn);
			WidgetRules.AddDialogTweens(this);
			WidgetRules.AddBlur(box);
		}
	}

	private readonly DropList _combatDifficulty;

	private readonly DropList _econDifficulty;

	private readonly DataBinder<SelectableButton, EconDifficultyRules> _econDifficultyBinding;

	private readonly AdvancedOptionsDialog _advanced;

	private int _shipIndex;

	private ShipFile? _customShip;

	private int _shipCost;

	private readonly Image _shipImage;

	private readonly Label _shipDescription;

	/// <summary>
	/// Gets the career mode rules.
	/// </summary>
	public static CareerModeRules Rules => GameApp.Rules.CareerMode;

	/// <summary>
	/// Gets whether a new game can be started with the current settings.
	/// </summary>
	public override bool CanStartNewGame
	{
		get
		{
			EconDifficultyRules difficulty = _econDifficultyBinding.GetDataForWidget(_econDifficulty.ListBox.SelectedWidget);
			return _shipCost <= difficulty.StartingMoney;
		}
	}

	/// <summary>
	/// Gets whether ironman mode has been toggled in advanced options
	/// </summary>
	public bool IsIronmanModeEnabled => _advanced.EnableIronmanMode.IsSelected;

	/// <summary>
	/// Initialized save name for Ironman mode
	/// </summary>
	public AbsolutePath? IronmanSavePath { get; set; }

	/// <summary>
	/// Gets the large icon variant for this game mode.
	/// </summary>
	public static ISprite LargeIcon => GameApp.Rules.CareerMode.LargeIcon;

	/// <summary>
	/// Creates a new CareerSPModeConfigGui.
	/// </summary>
	public CareerSPModeConfigGui()
	{
		Children.LayoutAlgorithm = LayoutAlgorithms.StretchTopToBottom;
		Children.BorderPadding = new Borders(10f);
		Children.WidgetPadding = new Vector2(10f, 10f);
		_combatDifficulty = new DropList();
		_combatDifficulty.ToolTips.TextProvider = Strings.KeyString("CareerModeConfig/CombatDifficultyTip");
		_combatDifficulty.ListBox.Children.BindToData(Rules.CombatDifficultyLevels, (CombatDifficultyRules cdr) =>
		{
			ListItem listItem = new ListItem();
			listItem.TextProvider = cdr.NameKey;
			listItem.ToolTips.TextProvider = cdr.TipKey;
			return listItem;
		});
		if (Settings.DefaultCareerModeCombatDifficulty >= 0)
		{
			_combatDifficulty.ListBox.Children[Mathx.Clamp(Settings.DefaultCareerModeCombatDifficulty, 0, _combatDifficulty.ListBox.Children.Count - 1)].IsSelected = true;
		}
		else
		{
			_combatDifficulty.ListBox.Children[Rules.CombatDifficultyLevels.FindIndex((CombatDifficultyRules cdr) => cdr.IsDefault)].IsSelected = true;
		}
		SPModeConfigGui.WrapInLabeledBox(_combatDifficulty, this, Strings.KeyString("CareerModeConfig/CombatDifficulty"), 45f);
		_econDifficulty = new DropList();
		_econDifficulty.ToolTips.TextProvider = Strings.KeyString("CareerModeConfig/EconDifficultyTip");
		_econDifficultyBinding = _econDifficulty.ListBox.Children.BindToData(Rules.EconDifficultyLevels, (EconDifficultyRules edr) =>
		{
			ListItem listItem = new ListItem();
			listItem.TextProvider = edr.NameKey;
			listItem.ToolTips.TextProvider = edr.TipKey;
			return listItem;
		});
		if (Settings.DefaultCareerModeEconDifficulty >= 0)
		{
			_econDifficulty.ListBox.Children[Mathx.Clamp(Settings.DefaultCareerModeEconDifficulty, 0, _econDifficulty.ListBox.Children.Count - 1)].IsSelected = true;
		}
		else
		{
			_econDifficulty.ListBox.Children[Rules.EconDifficultyLevels.FindIndex((EconDifficultyRules edr) => edr.IsDefault)].IsSelected = true;
		}
		SPModeConfigGui.WrapInLabeledBox(_econDifficulty, this, Strings.KeyString("CareerModeConfig/EconDifficulty"), 45f);
		_econDifficulty.ListBox.SelectionManager.WidgetSelected += delegate
		{
			RefreshShipInfo();
		};
		_advanced = new AdvancedOptionsDialog();
		_advanced.EnableIronmanMode.Selected += delegate
		{
			int index = Rules.CombatDifficultyLevels.FindIndex((CombatDifficultyRules CombatDifficultyLevels) => !CombatDifficultyLevels.DisabledInIronmanMode);
			_ = -1;
			foreach (CombatDifficultyRules current in Rules.CombatDifficultyLevels.Where((CombatDifficultyRules rule) => rule.DisabledInIronmanMode))
			{
				int index2 = Rules.CombatDifficultyLevels.IndexOf(current, null);
				_combatDifficulty.ListBox.Children[index2].SelfActive = false;
				if (_combatDifficulty.ListBox.Children[index2].IsSelected)
				{
					_combatDifficulty.ListBox.Children[index].IsSelected = true;
				}
			}
			index = Rules.EconDifficultyLevels.FindIndex((EconDifficultyRules EconDifficultyLevels) => !EconDifficultyLevels.DisabledInIronmanMode);
			_ = -1;
			foreach (EconDifficultyRules current2 in Rules.EconDifficultyLevels.Where((EconDifficultyRules rule) => rule.DisabledInIronmanMode))
			{
				int index3 = Rules.EconDifficultyLevels.IndexOf(current2, null);
				_econDifficulty.ListBox.Children[index3].SelfActive = false;
				if (_econDifficulty.ListBox.Children[index3].IsSelected)
				{
					_econDifficulty.ListBox.Children[index].IsSelected = true;
				}
			}
		};
		_advanced.EnableIronmanMode.Deselected += delegate
		{
			foreach (CombatDifficultyRules current in Rules.CombatDifficultyLevels.Where((CombatDifficultyRules rule) => rule.DisabledInIronmanMode))
			{
				int index = Rules.CombatDifficultyLevels.IndexOf(current, null);
				_combatDifficulty.ListBox.Children[index].SelfActive = true;
			}
			foreach (EconDifficultyRules current2 in Rules.EconDifficultyLevels.Where((EconDifficultyRules rule) => rule.DisabledInIronmanMode))
			{
				int index2 = Rules.EconDifficultyLevels.IndexOf(current2, null);
				_econDifficulty.ListBox.Children[index2].SelfActive = true;
			}
		};
		Button advancedBtn = new Button();
		advancedBtn.Height = 32f;
		advancedBtn.TextProvider = Strings.KeyString("CareerModeConfig/Advanced");
		advancedBtn.Clicked += delegate
		{
			App.Director.PushState(_advanced);
		};
		AddChild(advancedBtn);
		LayoutBox shipBox = new LayoutBox();
		shipBox.NineSlice.Flags = NineSliceFlags.None;
		shipBox.Height = 285f;
		shipBox.Children.ClipChildren = true;
		AddChild(shipBox);
		_shipImage = new Image();
		_shipImage.PercentileRect = new Rect(0f, 0f, 50f, 100f);
		_shipImage.Bottom -= 28f;
		_shipImage.Sprite.ScaleMode = SpriteScaleMode.FillMaintainAspect;
		shipBox.AddChild(_shipImage);
		ScrollBox descBox = new ScrollBox();
		descBox.NineSlice.Flags = NineSliceFlags.None;
		descBox.PercentileRect = new Rect(50f, 0f, 50f, 100f);
		descBox.ScrollBarController.ShowHorizontal = ScrollBarShowMode.Never;
		descBox.ScrollBarController.ShowVertical = ScrollBarShowMode.WhenNeeded;
		shipBox.AddChild(descBox);
		_shipDescription = new Label();
		_shipDescription.PercentileRect = new Rect(0f, 0f, 100f, 0f);
		_shipDescription.AutoSize.AutoHeightMode = AutoSizeMode.Enable;
		_shipDescription.TextRenderer.HAlignment = HAlignment.Left;
		_shipDescription.TextRenderer.VAlignment = VAlignment.Top;
		_shipDescription.TextRenderer.XmlFormatting = true;
		_shipDescription.TextRenderer.Padding = new Borders(0f, 10f, 0f, 0f);
		descBox.AddChild(_shipDescription);
		ImageButton prevShipBtn = new ImageButton(ScrollBar.DefaultHorizontal.DecrementButton.ImageSprite)
		{
			AnchorRect = new Rect(0.25f, 1f, 0f, 0f),
			Rect = new Rect(-50f, -28f, 48f, 28f)
		};
		shipBox.AddChild(prevShipBtn);
		prevShipBtn.Clicked += delegate
		{
			_customShip = null;
			if (_shipIndex <= 0)
			{
				_shipIndex = Rules.StarterShips.Length - 1;
			}
			else
			{
				_shipIndex--;
			}
			RefreshShipInfo();
		};
		ImageButton nextShipBtn = new ImageButton(ScrollBar.DefaultHorizontal.IncrementButton.ImageSprite)
		{
			AnchorRect = new Rect(0.25f, 1f, 0f, 0f),
			Rect = new Rect(2f, -28f, 48f, 28f)
		};
		shipBox.AddChild(nextShipBtn);
		nextShipBtn.Clicked += delegate
		{
			_customShip = null;
			if (_shipIndex < Rules.StarterShips.Length - 1)
			{
				_shipIndex++;
			}
			else
			{
				_shipIndex = 0;
			}
			RefreshShipInfo();
		};
		MenuCategory shipMenu = new MenuCategory(WidgetRules.Instance.HamburgerButtonDown);
		shipMenu.AnchorRect = AnchorPresets.TopRight;
		shipMenu.Rect = new Rect(-33f, 10f, 28f, 28f);
		shipMenu.MenuBoxRectController.SourceCorner = Corner.BottomRight;
		shipMenu.MenuBoxRectController.TargetCorner = Corner.TopRight;
		descBox.AddChild(shipMenu);
		shipMenu.AddItem(Strings.KeyString("CareerModeConfig/LoadShip"), null, async delegate
		{
			EconDifficultyRules difficulty = _econDifficultyBinding.GetDataForWidget(_econDifficulty.ListBox.SelectedWidget);
			int maxCost = ((difficulty.ConstructionMode == ConstructionMode.InstantFree) ? int.MaxValue : difficulty.StartingMoney);
			string path = await ShipLibraryDialog.Show(ShipDialogMode.Buy, null, 0, maxCost, includeTechsCost: true);
			if (path != null)
			{
				_customShip = new ShipFile(new AbsolutePath(path));
				if (RefreshShipInfo())
				{
					_shipIndex = -1;
				}
				else
				{
					_customShip = null;
					OneButtonDialog.Show(Strings.GetText("GameSetupScreen/InvalidShip"));
				}
			}
		});
		_shipIndex = Mathx.Clamp(Settings.DefaultCareerModeStarterShip, 0, Rules.StarterShips.Length - 1);
		RenderingActivated += delegate
		{
			RefreshShipInfo();
		};
		RenderingDeactivated += delegate
		{
			_shipImage.Sprite.Texture?.Dispose();
			_shipImage.Sprite.Texture = null;
		};
	}

	/// <summary>
	/// Creates and returns a new GameRoot using this mode and its current settings.
	/// </summary>
	public override GameRoot CreateGame()
	{
		ShipFile starterShip = _customShip ?? Rules.StarterShips[_shipIndex].Ship;
		string shipName = starterShip.ShipName;
		byte[] shipData = Ship.LoadBytes(starterShip.FilePath);
		CareerInit init = new CareerInit(null, _advanced.MapSize.ListBox.Children.IndexOf(_advanced.MapSize.SelectedWidget), _combatDifficulty.ListBox.Children.IndexOf(_combatDifficulty.SelectedWidget), _econDifficulty.ListBox.Children.IndexOf(_econDifficulty.SelectedWidget), _advanced.CrewScarcity.ListBox.Children.IndexOf(_advanced.CrewScarcity.SelectedWidget), _advanced.DisableCrewConstruction.IsSelected, _advanced.DisableExploration.IsSelected, _advanced.DisableSalvaging.IsSelected && _advanced.DisableCrewConstruction.IsSelected, _advanced.DisableNebulas.IsSelected, _advanced.EnableIronmanMode.IsSelected, IronmanSavePath, _advanced.GalaxySeed.Value, (shipName, shipData));
		Settings.DefaultCareerModeMapSize = init.MapSizeIndex;
		Settings.DefaultCareerModeCombatDifficulty = init.CombatDifficultyIndex;
		Settings.DefaultCareerModeEconDifficulty = init.EconDifficultyIndex;
		Settings.DefaultCareerModeCrewScarcity = init.CrewScarcityIndex;
		Settings.DefaultCareerModeDisableCrewConstruction = init.DisableCrewConstruction;
		Settings.DefaultCareerModeDisableExploration = init.DisableExploration;
		Settings.DefaultCareerModeDisableSalvaging = init.DisableSalvaging;
		Settings.DefaultCareerModeDisableNebulas = init.DisableNebulas;
		Settings.DefaultCareerModeStarterShip = _shipIndex;
		return init.CreateGame(SPManager.Create);
	}

	/// <summary>
	/// Refreshes the information for the currently-selected ship.
	/// </summary>
	private bool RefreshShipInfo()
	{
		ShipFile starterShip = _customShip ?? Rules.StarterShips[_shipIndex].Ship;
		using Ship ship = starterShip.LoadShipBlueprints();
		if (!Rules.IsShipDesignLegal(ship))
		{
			return false;
		}
		_shipImage.Sprite.Texture?.Dispose();
		TextureFactory textures = App.Graphics.Textures;
		string? filepath = starterShip.FilePath;
		int? mipLevels = 1;
		CompressionFormat? compression = CompressionFormat.None;
		TextureSampleMode? sampleMode = TextureSampleMode.Linear;
		bool? useExisting = false;
		Texture tex = textures.Load(filepath, mipLevels, null, null, null, compression, sampleMode, null, null, null, null, useExisting);
		_shipImage.Sprite.CopySpriteFrom(tex);
		App.Clock.ResetThisFrameElapsedTime();
		EconDifficultyRules difficulty = _econDifficultyBinding.GetDataForWidget(_econDifficulty.ListBox.SelectedWidget);
		if (difficulty.ConstructionMode == ConstructionMode.InstantFree)
		{
			_shipCost = 0;
		}
		else
		{
			_shipCost = ship.GetTotalBlueprintCost() + Rules.GetTotalTechsCost(ship);
		}
		int remainingFunds = difficulty.StartingMoney - _shipCost;
		string shipName = StringTools.EscapeForXml(Ship.GetNameFromFilename(starterShip.FilePath));
		string remainingStr = ((remainingFunds >= 0) ? remainingFunds.ToXmlCostString() : WidgetRules.Instance.BadTextColor.FormatWithXml(remainingFunds.ToXmlMoneyString()));
		if (_customShip == null)
		{
			_shipDescription.Text = Strings.FormatText("CareerModeConfig/ShipInfoFmt", shipName, Rules.StarterShips[_shipIndex].DescriptionKey, remainingStr);
		}
		else
		{
			_shipDescription.Text = Strings.FormatText("CareerModeConfig/CustomShipInfoFmt", shipName, remainingStr);
		}
		InvokeCanStartNewGameRefreshed();
		return true;
	}
}
