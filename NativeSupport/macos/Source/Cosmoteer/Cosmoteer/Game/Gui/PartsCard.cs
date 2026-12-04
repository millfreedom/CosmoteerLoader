using System;
using System.Collections.Generic;
using System.Linq;
using Cosmoteer.Game.Multiplayer.MPInputs;
using Cosmoteer.Game.SelectionStates;
using Cosmoteer.Gui;
using Cosmoteer.Input;
using Cosmoteer.Localization;
using Cosmoteer.Ships;
using Cosmoteer.Ships.Commands;
using Cosmoteer.Ships.Parts;
using Cosmoteer.Ships.Parts.Thrusters;
using Cosmoteer.Ships.Parts.Weapons;
using Halfling;
using Halfling.Collections;
using Halfling.Geometry;
using Halfling.Graphics;
using Halfling.Graphics.Text;
using Halfling.Gui;
using Halfling.Gui.Components.AutoSizing;
using Halfling.Gui.Components.Graphics;
using Halfling.Gui.Components.Input;
using Halfling.Gui.Components.Masking;
using Halfling.Gui.Components.Rects;
using Halfling.Pooling;

namespace Cosmoteer.Game.Gui;

/// <summary>
/// The card in the lower-left corner that shows the list of selected parts.
/// </summary>
internal class PartsCard : BaseCommandCard
{
	private readonly LayoutBox _commandsBox;

	private readonly ToggledImageButton _interiorToggleBtn;

	private readonly ImageListItem _targetBtn;

	private readonly ImageListItem _adjustWeaponCoverageBtn;

	private readonly ImageButton _cancelTargetsBtn;

	private readonly ToggledImageButton _autoThrustBtn;

	private readonly Button _extraCmdBtn;

	private readonly MenuSubCategory _weaponBindingsCategory;

	private readonly MenuToggleItem[] _weaponBindingBtns;

	private readonly MenuToggleItem _weaponBindingNone;

	private readonly ScrollBox _partsBox;

	private readonly Dictionary<PartRules, ImageButton> _partButtons = new Dictionary<PartRules, ImageButton>();

	private readonly SimpleDesiredSizeProvider _partsBoxDesiredSizeProvider = new SimpleDesiredSizeProvider(0f, 0f, null);

	private readonly SimpleBox _infoBox;

	private readonly Label _partName;

	private readonly Label _partHealth;

	private float _damageFraction;

	private int _maxHealth;

	/// <summary>
	/// Gets the parts' dropdown menu.
	/// </summary>
	public MenuCategory Menu { get; }

	/// <summary>
	/// Creates the PartsCard.
	/// </summary>
	public PartsCard(GameRoot game, GameGui gameGui, IRectProvider bounds)
		: base(game)
	{
		AnchorRect = AnchorPresets.BottomLeft;
		X = 10f;
		Y = -129f;
		Height = 119f;
		AutoSize.AutoWidthMode = AutoSizeMode.Enable;
		AutoSize.Bounds = bounds;
		DockedChildren.BorderPadding = new Borders(5f, 0f, 0f, 0f);
		DockedChildren.RemainderPadding = new Borders(10f, 0f, 10f, 0f);
		_commandsBox = new LayoutBox();
		_commandsBox.NineSlice.Flags = NineSliceFlags.None;
		_commandsBox.DockMode = DockMode.Left;
		_commandsBox.Children.LayoutAlgorithm = LayoutAlgorithms.TileTopLeftVerticalWrap;
		_commandsBox.Children.BorderPadding = new Borders(0f, 5f, 10f, 5f);
		_commandsBox.Children.WidgetPadding = new Vector2(5f, 5f);
		_commandsBox.AutoSize.AutoWidthMode = AutoSizeMode.Enable;
		_commandsBox.ToolTipDisplay = gameGui.ToolTipAbove;
		DockedChildren.Add(_commandsBox);
		_targetBtn = new ImageListItem(Rules.TargetIcon, ShipGui.SHIP_COMMAND_SELECTABLE);
		_targetBtn.ToolTips.TextProvider = Strings.KeyString("Hud/TargetTip");
		_targetBtn.InputStateController.Hotkey = Inputs.Game.TargetWeapon;
		_targetBtn.SelectionController.SelectionManager = gameGui.StateSelectionManager;
		_targetBtn.SelectionController.DeselectWhenDeactivated = true;
		_targetBtn.SelectionController.EnableDeselect = true;
		_targetBtn.ClickController.HotkeyMode = ClickMode.OnPress;
		_commandsBox.AddChild(_targetBtn);
		gameGui.SelectionStates.Add(_targetBtn, new TargetWeaponsState(Game));
		_cancelTargetsBtn = new ImageButton(Rules.CancelTargetIcon, ShipGui.SHIP_COMMAND_BUTTON);
		_cancelTargetsBtn.ToolTips.TextProvider = Strings.KeyString("Hud/CancelTargetTip");
		_cancelTargetsBtn.ToolTips.InputDisabledTextProvider = Strings.KeyString("Hud/NoTargetsToCancel");
		_cancelTargetsBtn.InputStateController.Hotkey = Inputs.Game.CancelWeaponTargets;
		_cancelTargetsBtn.Clicked += OnCancelTargetsClicked;
		_cancelTargetsBtn.ClickController.HotkeyMode = ClickMode.OnPress;
		_commandsBox.AddChild(_cancelTargetsBtn);
		_adjustWeaponCoverageBtn = new ImageListItem(Rules.AdjustWeaponCoverage.CoverageIcon, ShipGui.SHIP_COMMAND_SELECTABLE);
		_adjustWeaponCoverageBtn.ToolTips.TextProvider = Strings.KeyString("Hud/AdjustWeaponCoverageTip");
		_adjustWeaponCoverageBtn.InputStateController.Hotkey = Inputs.Game.AdjustWeaponCoverage;
		_adjustWeaponCoverageBtn.SelectionController.SelectionManager = gameGui.StateSelectionManager;
		_adjustWeaponCoverageBtn.SelectionController.DeselectWhenDeactivated = true;
		_adjustWeaponCoverageBtn.SelectionController.EnableDeselect = true;
		_adjustWeaponCoverageBtn.ClickController.HotkeyMode = ClickMode.OnPress;
		_commandsBox.AddChild(_adjustWeaponCoverageBtn);
		gameGui.SelectionStates.Add(_adjustWeaponCoverageBtn, new AdjustWeaponCoverageState(Game));
		_adjustWeaponCoverageBtn.ConfigureAltClick(Inputs.General.UIAltClick, delegate
		{
			ContextMenu contextMenu = new ContextMenu();
			MenuItem menuItem = contextMenu.AddItem(Strings.KeyString("Hud/ResetCustomCoverages"), null, delegate
			{
				WeaponCoverageEditor.TryResetCustomWeaponCoverages(Game, Sim.PlayerInput.SelectedParts);
			});
			menuItem.ToolTips.TextProvider = Strings.KeyString("Hud/ResetCustomCoveragesTip");
			menuItem.ToolTips.InputDisabledTextProvider = Strings.KeyString("Hud/NoCustomCoveragesToReset");
			menuItem.SelfInputActive = WeaponCoverageEditor.HasResettableCustomWeaponCoverage(Game, Sim.PlayerInput.SelectedParts);
			contextMenu.SelfActivated += delegate
			{
				_adjustWeaponCoverageBtn.ToolTips.SelfActive = false;
			};
			contextMenu.SelfDeactivated += delegate
			{
				_adjustWeaponCoverageBtn.ToolTips.SelfActive = true;
			};
			contextMenu.ShowNear(Root, _adjustWeaponCoverageBtn.ScreenRect, Corner.TopLeft, Corner.BottomLeft);
		}, WidgetRules.Instance.RightClickCursor);
		_autoThrustBtn = new ToggledImageButton(Rules.AutoThrustOffIcon, ShipGui.SHIP_COMMAND_SWITCH);
		_autoThrustBtn.ToolTips.TextProvider = Strings.KeyString("Hud/AutoThrustOffTip");
		_autoThrustBtn.Hotkey = Inputs.Game.ToggleAutoThrust;
		_autoThrustBtn.SelectionController.EnableSelect = false;
		_autoThrustBtn.SelectionController.EnableDeselect = false;
		_autoThrustBtn.Clicked += delegate
		{
			SetAutoThrust(!_autoThrustBtn.IsSelected);
		};
		_autoThrustBtn.Selected += delegate
		{
			_autoThrustBtn.ImageSprite.CopySpriteFrom(Rules.AutoThrustOnIcon);
			_autoThrustBtn.ToolTips.TextProvider = Strings.KeyString("Hud/AutoThrustOnTip");
		};
		_autoThrustBtn.Deselected += delegate
		{
			_autoThrustBtn.ImageSprite.CopySpriteFrom(Rules.AutoThrustOffIcon);
			_autoThrustBtn.ToolTips.TextProvider = Strings.KeyString("Hud/AutoThrustOffTip");
		};
		_commandsBox.AddChild(_autoThrustBtn);
		CreatePartCommandButtons(gameGui, _commandsBox, requireShowWithShipCommands: false);
		_commandsBox.Children.Sort((Widget w1, Widget w2) => (w1.UserData as int?).GetValueOrDefault().CompareTo((w2.UserData as int?).GetValueOrDefault()));
		_extraCmdBtn = new ImageButton(ShipGui.SHIP_COMMAND_BUTTON);
		_extraCmdBtn.SelfInputActive = false;
		_extraCmdBtn.RenderSettings.ColorScale = new Color(1f, 1f, 1f, 0.25f);
		_commandsBox.AddChild(_extraCmdBtn);
		_partsBox = new ScrollBox();
		_partsBox.NineSlice.Flags = NineSliceFlags.None;
		_partsBox.PercentileRect = new Rect(0f, 0f, 100f, 100f);
		_partsBox.Children.LayoutAlgorithm = LayoutAlgorithms.TileTopLeftHorizontalWrap;
		_partsBox.Children.BorderPadding = new Borders(0f, 10f, 0f, 10f);
		_partsBox.Children.WidgetPadding = new Vector2(10f, 10f);
		_partsBox.ScrollBarController.ShowHorizontal = ScrollBarShowMode.Never;
		_partsBox.ScrollBarController.ShowVertical = ScrollBarShowMode.WhenNeeded;
		_partsBox.AutoSize.AutoWidthMode = AutoSizeMode.CalculateOnly;
		_partsBox.AutoSize.DesiredSizeProvider = new DesiredSizeMultiProvider(DesiredSizeMultiOperation.Add, _partsBox.NineSlice, _partsBox.DockedChildren, _partsBoxDesiredSizeProvider);
		AddChild(_partsBox);
		_infoBox = new SimpleBox();
		_infoBox.SelfActive = false;
		_infoBox.NineSlice.Flags = NineSliceFlags.None;
		_infoBox.DockMode = DockMode.Right;
		_infoBox.AutoSize.AutoWidthMode = AutoSizeMode.Enable;
		_infoBox.AutoSize.WidthPadding = 10f;
		_infoBox.AutoSize.MinWidth = 200f;
		DockedChildren.Add(_infoBox);
		_partName = new Label();
		_partName.Location = new Vector2(0f, 12f);
		_partName.AutoSize.AutoWidthMode = AutoSizeMode.Enable;
		_partName.AutoSize.AutoHeightMode = AutoSizeMode.Enable;
		_partName.TextRenderer.HAlignment = HAlignment.Left;
		_partName.TextRenderer.VAlignment = VAlignment.Top;
		_partName.TextRenderer.OversizeMode = OversizeMode.None;
		_partName.TextRenderer.FontSize = 20;
		_infoBox.AddChild(_partName);
		StaticWidget healthBar = new StaticWidget
		{
			PercentileRight = 100f,
			Left = 0f,
			Right = -10f,
			Top = 41f,
			Height = 16f
		};
		WidgetDelegatedRenderer healthBarRenderer = new WidgetDelegatedRenderer(OnDrawHealthBar, healthBar.NineSlice);
		healthBar.Components.Add(healthBarRenderer);
		NineSlicedMask healthBarMask = new NineSlicedMask(healthBar.NineSlice);
		healthBarMask.CopySettingsFrom(WidgetRules.Instance.MaskedSimpleBox.ChildMask);
		healthBar.AddMask(healthBarMask, healthBarRenderer);
		_infoBox.AddChild(healthBar);
		_partHealth = new Label();
		_partHealth.Location = new Vector2(healthBar.Left, healthBar.Bottom + 5f);
		_partHealth.TextRenderer.HAlignment = HAlignment.Left;
		_partHealth.TextRenderer.VAlignment = VAlignment.Top;
		_partHealth.TextRenderer.FontSize = 14;
		_partHealth.TextRenderer.OversizeMode = OversizeMode.None;
		_infoBox.AddChild(_partHealth);
		LayoutBox tinyButtonsbox = new LayoutBox();
		tinyButtonsbox.DockMode = DockMode.Right;
		tinyButtonsbox.NineSlice.Flags = NineSliceFlags.None;
		tinyButtonsbox.AutoSize.AutoWidthMode = AutoSizeMode.Enable;
		tinyButtonsbox.Children.LayoutAlgorithm = LayoutAlgorithms.TileTopRightVertical;
		tinyButtonsbox.Children.BorderPadding = new Borders(5f);
		tinyButtonsbox.Children.WidgetPadding = new Vector2(5f);
		DockedChildren.Insert(0, tinyButtonsbox);
		Menu = new MenuCategory(WidgetRules.Instance.HamburgerFlatButtonUp);
		Menu.Size = new Vector2(24f, 24f);
		Menu.MenuBoxRectController.SourceCorner = Corner.TopLeft;
		Menu.MenuBoxRectController.TargetCorner = Corner.BottomLeft;
		Menu.InputDeactivated += delegate
		{
			Menu.IconSprite.Shader = WidgetRules.Instance.DisabledIconShader;
		};
		Menu.InputActivated += delegate
		{
			Menu.IconSprite.Shader = WidgetRules.Instance.HamburgerFlatButtonUp.IconSprite.Shader;
		};
		tinyButtonsbox.AddChild(Menu);
		_interiorToggleBtn = new ToggledImageButton(Settings.ShowInteriors ? Rules.RoofToggleOffIcon : Rules.RoofToggleOnIcon);
		_interiorToggleBtn.CopySettingsFrom(WidgetRules.Instance.FlatButton);
		_interiorToggleBtn.StateNormalSelectedNineSlice.CopySettingsFrom(_interiorToggleBtn.StateNormalNineSlice);
		_interiorToggleBtn.StateHighlightedSelectedNineSlice.CopySettingsFrom(_interiorToggleBtn.StateHighlightedNineSlice);
		_interiorToggleBtn.StatePressedSelectedNineSlice.CopySettingsFrom(_interiorToggleBtn.StatePressedNineSlice);
		_interiorToggleBtn.StateDisabledSelectedNineSlice.CopySettingsFrom(_interiorToggleBtn.StateDisabledNineSlice);
		_interiorToggleBtn.Size = new Vector2(24f, 24f);
		_interiorToggleBtn.IsSelected = Settings.ShowInteriors;
		_interiorToggleBtn.SelectionController.EnableDeselect = true;
		_interiorToggleBtn.ToolTips.TextProvider = Strings.KeyString("Hud/InteriorTip");
		_interiorToggleBtn.ToolTips.InputDisabledTextProvider = Strings.KeyString("Hud/SelectShip");
		_interiorToggleBtn.InputStateController.Hotkey = Inputs.View.ToggleInteriors;
		tinyButtonsbox.AddChild(_interiorToggleBtn);
		_interiorToggleBtn.Selected += delegate
		{
			_interiorToggleBtn.ImageSprite.CopySpriteFrom(Rules.RoofToggleOffIcon);
			Settings.ShowInteriors = true;
		};
		_interiorToggleBtn.Deselected += delegate
		{
			_interiorToggleBtn.ImageSprite.CopySpriteFrom(Rules.RoofToggleOnIcon);
			Settings.ShowInteriors = false;
		};
		_weaponBindingsCategory = Menu.AddSubCategory(Strings.KeyString("Hud/WeaponBindings"));
		_weaponBindingBtns = new MenuToggleItem[Inputs.Game.DirectControlFireWeapons.Length];
		for (int i = 0; i < _weaponBindingBtns.Length; i++)
		{
			CustomInput input = Inputs.Game.DirectControlFireWeapons[i];
			MenuToggleItem item = _weaponBindingsCategory.AddToggleItem(ToggleButton.Style.Radio, Strings.KeyStringFmt("Hud/WeaponBindingFmt", i + 1, input));
			item.StateNormalTextRenderer.XmlFormatting = true;
			item.StateHighlightedTextRenderer.XmlFormatting = true;
			item.StatePressedTextRenderer.XmlFormatting = true;
			item.StateDisabledTextRenderer.XmlFormatting = true;
			_weaponBindingBtns[i] = item;
			int binding = i;
			item.Clicked += delegate
			{
				SetSelectedWeaponBindings(binding);
			};
		}
		_weaponBindingsCategory.AddSeparator();
		_weaponBindingNone = _weaponBindingsCategory.AddToggleItem(ToggleButton.Style.Radio, Strings.KeyString("Hud/WeaponBindingNone"));
		_weaponBindingNone.Clicked += delegate
		{
			SetSelectedWeaponBindings(null);
		};
		WidgetRules.AddBlur(this);
		this.BeforeInputWhileActive(OnUpdatingUIState);
		Deactivated += OnDeactivated;
	}

	/// <summary>
	/// Returns whether there are any parts that should be displayed by this PartsCard.
	/// </summary>
	public bool HasPartsToDisplay()
	{
		return Sim.PlayerInput.SelectedParts.Count > 0;
	}

	/// <summary>
	/// Called when the UI state should be updated.
	/// </summary>
	private void OnUpdatingUIState(object? sender, EventArgs e)
	{
		_interiorToggleBtn.SelfActive = Sim.PlayerInput.SelectedShips.Count > 0;
		_interiorToggleBtn.IsSelected = Settings.ShowInteriors;
		UpdateWeaponButtons();
		UpdateAutoThrustButtons();
		UpdatePartIcons();
		Menu.SelfInputActive = Menu.MenuBox.Children.Any((Widget w) => w.SelfActive);
		Part singlePart = Sim.PlayerInput.GetSingleSelectedPart();
		if (singlePart != null)
		{
			UpdateForSinglePart(singlePart);
		}
		else
		{
			UpdateForMultipleParts();
		}
		int commandBtnCount = Enumerable.Count(_commandsBox.Children, (Widget w) => w != _extraCmdBtn && w.SelfActive);
		_commandsBox.SelfActive = commandBtnCount > 0;
		_extraCmdBtn.SelfActive = (commandBtnCount & 1) == 1;
		if (!Inputs.Game.DirectControlToggle.WasReleased)
		{
			return;
		}
		Game.Gui.ShipGui.ShipsCard.ForceUpdateUIState();
		ToggledImageButton dcBtn = Game.Gui.ShipGui.ShipsCard.DirectControlBtn;
		if (dcBtn.SelfInputActive)
		{
			dcBtn.IsSelected = !dcBtn.IsSelected;
			if (dcBtn.ClickAudio.Sound != null)
			{
				App.Audio.Play(dcBtn.ClickAudio.Sound, dcBtn.ClickAudio.AudioGroup ?? Root.DefaultAudioGroup ?? GuiRoot.GlobalDefaultAudioGroup);
			}
		}
	}

	/// <summary>
	/// Called to update the weapon target buttons and other options.
	/// </summary>
	private void UpdateWeaponButtons()
	{
		bool[] bindings;
		using (TempArray<bool>.AllocExact(_weaponBindingBtns.Length, out bindings))
		{
			bool hasTargetableWeapons = false;
			bool hasCommandableTargetableWeapons = false;
			bool hasAdjustableWeaponCoverage = false;
			bool hasCommandableAdjustableWeaponCoverage = false;
			bool hasBindableWeapons = false;
			bool hasNoneBinding = false;
			foreach (Part part in Sim.PlayerInput.SelectedParts)
			{
				if (!part.Ship.Commands.IsCommandableByLocalPlayer)
				{
					continue;
				}
				foreach (Weapon w in Weapon.GetAllOnPart(part))
				{
					bool isTargetable = w.Rules.CanBeGivenExplicitTarget && w.Rules.ShowTargetButtons;
					bool isCommandable = w.Ship.Commands.CanExecuteCommandsFromLocalPlayer;
					if (w.Rules.CanEditCustomCoverage)
					{
						hasAdjustableWeaponCoverage = true;
						if (isCommandable)
						{
							hasCommandableAdjustableWeaponCoverage = true;
						}
					}
					if (isTargetable)
					{
						hasTargetableWeapons = true;
					}
					if (isTargetable & isCommandable)
					{
						hasCommandableTargetableWeapons = true;
					}
					if (isCommandable && w.Rules.AllowDirectControl)
					{
						hasBindableWeapons = true;
						if (!w.DirectControlBinding.HasValue)
						{
							hasNoneBinding = true;
						}
						else
						{
							bindings[w.DirectControlBinding.Value] = true;
						}
					}
				}
			}
			_targetBtn.SelfActive = hasTargetableWeapons;
			_targetBtn.SelfInputActive = hasCommandableTargetableWeapons;
			_adjustWeaponCoverageBtn.SelfActive = hasAdjustableWeaponCoverage;
			_adjustWeaponCoverageBtn.SelfInputActive = hasCommandableAdjustableWeaponCoverage;
			_cancelTargetsBtn.SelfActive = hasTargetableWeapons;
			if (_cancelTargetsBtn.SelfActive)
			{
				_cancelTargetsBtn.SelfInputActive = Sim.PlayerInput.HasSelectedWeapons((Weapon weapon) => weapon.ExplicitTargets.CurDisplayedTarget != null && weapon.Ship.Commands.CanExecuteCommandsFromLocalPlayer);
			}
			_weaponBindingsCategory.SelfActive = hasBindableWeapons;
			for (int i = 0; i < _weaponBindingBtns.Length; i++)
			{
				_weaponBindingBtns[i].IsSelected = bindings[i];
				_weaponBindingBtns[i].SelfInputActive = Inputs.Game.DirectControlFireWeapons[i].IsBounded;
			}
			_weaponBindingNone.IsSelected = hasNoneBinding;
		}
	}

	/// <summary>
	/// Called to update the auto-thrust buttons.
	/// </summary>
	private void UpdateAutoThrustButtons()
	{
		bool hasAnyThrusters = false;
		bool hasCommandableThrusters = false;
		bool hasAutoFiringThrusters = false;
		foreach (Part part in Sim.PlayerInput.SelectedParts)
		{
			if (!part.Ship.Commands.IsCommandableByLocalPlayer)
			{
				continue;
			}
			foreach (Thruster t in Thruster.GetAllOnPart(part))
			{
				hasAnyThrusters = true;
				if (t.Ship.Commands.CanExecuteCommandsFromLocalPlayer)
				{
					hasCommandableThrusters = true;
				}
				if (IsThrusterAutoFiring(t))
				{
					hasAutoFiringThrusters = true;
				}
			}
		}
		_autoThrustBtn.SelfActive = hasAnyThrusters;
		_autoThrustBtn.SelfInputActive = hasCommandableThrusters;
		_autoThrustBtn.IsSelected = hasAutoFiringThrusters;
	}

	/// <summary>
	/// Called to update the displayed part icons.
	/// </summary>
	private void UpdatePartIcons()
	{
		using TempDictionary<PartRules, int> partCounts = TempDictionary<PartRules, int>.Alloc();
		foreach (Part part in Sim.PlayerInput.SelectedParts)
		{
			partCounts.TryGetValue(part.Rules, out var count);
			partCounts[part.Rules] = count + 1;
		}
		using TempList<PartRules> toRemove = TempList<PartRules>.Alloc();
		foreach (PartRules rules in _partButtons.Keys)
		{
			partCounts.TryGetValue(rules, out var count2);
			if (count2 == 0)
			{
				toRemove.Add(rules);
			}
		}
		foreach (PartRules rules2 in toRemove)
		{
			_partsBox.Children.Remove(_partButtons[rules2]);
			_partButtons.Remove(rules2);
		}
		float buttonSize = Mathx.MultipleFloor(((IRectProvider)NineSlice).ScreenRect.Height - 20f, 2f);
		foreach (KeyValuePair<PartRules, int> item in partCounts)
		{
			var (rules3, count3) = item;
			if (!_partButtons.TryGetValue(rules3, out ImageButton btn))
			{
				btn = new ImageButton(rules3.EditorIcon);
				btn.Height = buttonSize;
				btn.Width = btn.Height;
				btn.StateNormalNineSlice.Flags = NineSliceFlags.None;
				btn.StateHighlightedNineSlice.Flags = NineSliceFlags.None;
				btn.StatePressedNineSlice.Flags = NineSliceFlags.None;
				btn.StateDisabledNineSlice.Flags = NineSliceFlags.None;
				btn.StateNormalTextRenderer.HAlignment = HAlignment.Right;
				btn.StateNormalTextRenderer.VAlignment = VAlignment.Bottom;
				btn.StateNormalTextRenderer.FontSize = 24;
				btn.StateNormalTextRenderer.Font = WidgetRules.Instance.ShadowFont;
				btn.StateHighlightedTextRenderer.CopySettingsFrom(btn.StateNormalTextRenderer);
				btn.StatePressedTextRenderer.CopySettingsFrom(btn.StateNormalTextRenderer);
				btn.StateDisabledTextRenderer.CopySettingsFrom(btn.StateNormalTextRenderer);
				btn.Clicked += delegate
				{
					if (_partButtons.Count == 1 || (bool)Inputs.View.FocusCursorMode)
					{
						Sim.Camera.ViewController.FocusOn(Sim.PlayerInput.SelectedParts, Inputs.Game.AppendSelection, playSound: true);
						Ship singleSelectedShip = Sim.PlayerInput.GetSingleSelectedShip();
						if (singleSelectedShip != null)
						{
							Sim.Camera.ViewController.SetFrameOfReference(singleSelectedShip);
							Sim.Camera.ViewController.SetFrameOfRotation(Inputs.View.FocusCursorMode ? singleSelectedShip : null, keepWorldRotation: true, Inputs.View.FocusCursorMode);
						}
					}
					else if ((bool)Inputs.Game.AppendSelection)
					{
						Sim.PlayerInput.DeselectParts((Part p) => p.Rules == rules3, playSound: true);
					}
					else
					{
						Sim.PlayerInput.DeselectParts((Part p) => p.Rules != rules3);
						App.Audio.Play(Sim.Rules.SimGui.PartSelectSound, AudioGroups.Interface);
					}
				};
				btn.ConfigureAltClick(Inputs.General.UIFocusClick, delegate
				{
					List<Part> parts = new List<Part>(Sim.PlayerInput.SelectedParts.Where((Part p) => p.Rules == rules3));
					Sim.Camera.ViewController.FocusOn(parts, Inputs.Game.AppendSelection, playSound: true);
					bool flag = parts.All((Part p) => p.Ship == parts[0].Ship);
					Sim.Camera.ViewController.SetFrameOfReference(flag ? parts[0].Ship : null);
					Sim.Camera.ViewController.SetFrameOfRotation((flag && (bool)Inputs.View.FocusCursorMode) ? parts[0].Ship : null, keepWorldRotation: true, flag && (bool)Inputs.View.FocusCursorMode);
				});
				_partsBox.AddChild(btn);
				_partButtons.Add(rules3, btn);
			}
			btn.Text = ((count3 > 1) ? $"x{count3} " : "");
			btn.ToolTips.TextProvider = ((_partButtons.Count > 1) ? Strings.KeyString("Hud/ClickToSelect") : Strings.KeyString("Hud/ClickToFocus"));
		}
		_partsBoxDesiredSizeProvider.DesiredScreenWidth = buttonSize * (float)_partButtons.Count + _partsBox.Children.WidgetPadding.X * (float)(_partButtons.Count - 1) + _partsBox.Children.BorderPadding.Left + _partsBox.Children.BorderPadding.Right;
	}

	/// <summary>
	/// Called when a single part is selected to update the UI for that part.
	/// </summary>
	private void UpdateForSinglePart(Part part)
	{
		_infoBox.SelfActive = true;
		_partName.Text = part.Rules.NameKey.Text;
		_partHealth.Text = Strings.FormatText("Hud/PartHealthFmt", part.Health, part.Rules.MaxHealth);
	}

	/// <summary>
	/// Called when zero or multiple parts are selected to update the UI state.
	/// </summary>
	private void UpdateForMultipleParts()
	{
		_infoBox.SelfActive = false;
	}

	/// <summary>
	/// Called when this widget is deactivated.
	/// </summary>
	private void OnDeactivated(object? sender, EventArgs e)
	{
		_partsBox.Children.Clear();
		_partButtons.Clear();
	}

	/// <summary>
	/// Returns whether the specified thruster is set to auto-fire.
	/// </summary>
	private static bool IsThrusterAutoFiring(Thruster thruster)
	{
		if (thruster.Ship.Commands.CurDisplayedCommand is AutoThrustCommand cmd)
		{
			return cmd.Thrusters.Contains(thruster.Part);
		}
		return false;
	}

	/// <summary>
	/// Called when the health bar should be rendered to the screen.
	/// </summary>
	private void OnDrawHealthBar(GraphicsManager gfx, IntRect pixelRect, Rect uiScreenRect, Color colorScale)
	{
		Part part = Sim.PlayerInput.GetSingleSelectedPart();
		_damageFraction = part?.DamageFraction ?? 0f;
		_maxHealth = part?.Rules.MaxHealth ?? 0;
		uiScreenRect.Width *= 1f - _damageFraction;
		Color color = new Color(Mathx.InverseLerp(0f, 0.5f, _damageFraction), Mathx.InverseLerp(1f, 0.5f, _damageFraction), 0f) * colorScale;
		float blocks = (float)_maxHealth / Sim.Rules.SimGui.HealthBarHPPerBlock;
		Rect innerUV = new Rect(0f, 0f, (1f - _damageFraction) * blocks, 1f).Inflate(-0.05f, 0f);
		App.Graphics.SetToMaterial(Sim.Rules.SimGui.HealthBarBlockSprite);
		App.Graphics.Draw<Quad>(new Quad(uiScreenRect, color, innerUV));
	}

	/// <summary>
	/// Turns on or off auto-thrust on the selected thrusters.
	/// </summary>
	private void SetAutoThrust(bool autoThrust)
	{
		Dictionary<Ship, HashSet<Part>> thrusters = new Dictionary<Ship, HashSet<Part>>();
		foreach (Part part in Sim.PlayerInput.SelectedParts)
		{
			foreach (Thruster t in Thruster.GetAllOnPart(part))
			{
				if (!thrusters.TryGetValue(t.Ship, out var list))
				{
					thrusters.Add(t.Ship, list = new HashSet<Part>());
				}
				list.Add(t.Part);
			}
		}
		foreach (var (ship2, list2) in thrusters)
		{
			HashSet<Part> allThrusters = new HashSet<Part>();
			if (ship2.Commands.CurDisplayedCommand is AutoThrustCommand atc)
			{
				allThrusters.AddRange(atc.Thrusters);
			}
			if (autoThrust)
			{
				bool changed = false;
				foreach (Part part2 in list2)
				{
					if (allThrusters.Add(part2))
					{
						changed = true;
					}
				}
				if (changed)
				{
					AutoThrustCommand cmd = new AutoThrustCommand(ship2, ship2.Commands.AllocLocalCommandID(), allThrusters, isTentative: false);
					Game.NetManager.EnqueueInput(new MPEnqueueCommandsInput(cmd, append: false, playLocalSound: false));
				}
				continue;
			}
			bool changed2 = false;
			foreach (Part part3 in list2)
			{
				if (allThrusters.Remove(part3))
				{
					changed2 = true;
				}
			}
			if (changed2)
			{
				if (allThrusters.Count > 0)
				{
					AutoThrustCommand cmd2 = new AutoThrustCommand(ship2, ship2.Commands.AllocLocalCommandID(), allThrusters, isTentative: false);
					Game.NetManager.EnqueueInput(new MPEnqueueCommandsInput(cmd2, append: false, playLocalSound: false));
				}
				else
				{
					Game.NetManager.EnqueueInput(MPRemoveCommandInput.ClearCommands(ship2, autoCancelSalvageJobs: true));
				}
			}
		}
	}

	/// <summary>
	/// Called when the player clicks to clear all weapon targets.
	/// </summary>
	private void OnCancelTargetsClicked(object? sender, EventArgs e)
	{
		using TempList<Weapon> weapons = TempList<Weapon>.Alloc();
		Sim.PlayerInput.GetSelectedWeapons(weapons);
		MPClearTargetsInput mpInput = new MPClearTargetsInput();
		foreach (Weapon w in weapons)
		{
			if (w.Ship.Commands.CanExecuteCommandsFromLocalPlayer)
			{
				mpInput.Weapons.Add(w);
			}
		}
		Game.NetManager.EnqueueInput(mpInput);
	}

	/// <summary>
	/// Sets the direct control bindings of the specified weapon to the specified binding.
	/// </summary>
	private void SetSelectedWeaponBindings(int? binding)
	{
		MPSetWeaponBindingsInput mpInput = new MPSetWeaponBindingsInput();
		foreach (Part part in Sim.PlayerInput.SelectedParts)
		{
			if (!part.Ship.Commands.CanExecuteCommandsFromLocalPlayer)
			{
				continue;
			}
			foreach (Weapon w in Weapon.GetAllOnPart(part))
			{
				if (w.Rules.AllowDirectControl)
				{
					mpInput.Bindings.Add((w, binding));
				}
			}
		}
		Game.NetManager.EnqueueInput(mpInput);
	}
}
