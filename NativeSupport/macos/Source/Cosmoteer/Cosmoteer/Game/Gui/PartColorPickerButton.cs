using System;
using System.Collections.Generic;
using System.Linq;
using Cosmoteer.Game.Multiplayer.MPInputs;
using Cosmoteer.Gui;
using Cosmoteer.Ships;
using Cosmoteer.Ships.Parts;
using Cosmoteer.Ships.Parts.UI;
using Cosmoteer.Simulation;
using Halfling;
using Halfling.Geometry;
using Halfling.Graphics;
using Halfling.Gui;
using Halfling.Gui.Animation;
using Halfling.Gui.Components.Audio;
using Halfling.Gui.Components.Children;
using Halfling.Gui.Components.Droppers;
using Halfling.Gui.Components.Focus;
using Halfling.Gui.Components.Menus;
using Halfling.Gui.Triggers.TweenTriggers;
using Halfling.Pooling;

namespace Cosmoteer.Game.Gui;

/// <summary>
/// Allows the player to customize a part's color.
/// </summary>
internal class PartColorPickerButton : ImageButton
{
	private readonly ColorPicker _colorPicker;

	private readonly AlphaPicker? _alphaPicker;

	/// <summary>
	/// Gets the GameRoot that owns this PartColorPickerButton.
	/// </summary>
	public GameRoot Game { get; }

	/// <summary>
	/// Gets the current game simulation.
	/// </summary>
	public SimRoot Sim => Game.Sim;

	/// <summary>
	/// Gets the rules for this PartColorPickerButton.
	/// </summary>
	public PartColorGuiRules Rules { get; }

	/// <summary>
	/// Gets or sets the color displayed on this PartColorPickerButton.
	/// </summary>
	public Color Color
	{
		get;
		set
		{
			if (!value.Equals(in field))
			{
				field = value;
				_colorPicker.Color = value;
				if (_alphaPicker != null)
				{
					_alphaPicker.Alpha = value.A;
				}
				ImageSprite.VertexColor = value;
			}
		}
	} = Color.White;

	/// <summary>
	/// Creates a new PartColorPickerButton.
	/// </summary>
	public PartColorPickerButton(BaseCommandCard commandCard, GameGui gameGui, PartColorGuiRules rules)
		: base(rules.ColoredSprite, ShipGui.SHIP_POPOUT_BUTTON)
	{
		if (commandCard == null)
		{
			throw new ArgumentNullException("commandCard");
		}
		if (rules == null)
		{
			throw new ArgumentNullException("rules");
		}
		TextProvider = rules.ButtonTextKey;
		ToolTips.TextProvider = rules.ButtonToolTipKey;
		Game = commandCard.Game;
		Rules = rules;
		UserData = rules.SortOrder;
		StateNormalTextRenderer.XmlFormatting = true;
		StateHighlightedTextRenderer.XmlFormatting = true;
		StatePressedTextRenderer.XmlFormatting = true;
		StateDisabledTextRenderer.XmlFormatting = true;
		ImageSprite.VertexColor = Color;
		LayoutBox popoutBox = new LayoutBox();
		popoutBox.AutoSize.AutoWidthMode = AutoSizeMode.Enable;
		popoutBox.AutoSize.AutoHeightMode = AutoSizeMode.Enable;
		popoutBox.AutoSize.Bounds = App.Window;
		popoutBox.Children.LayoutAlgorithm = LayoutAlgorithms.TileBottomLeftHorizontal;
		popoutBox.Children.BorderPadding = new Borders(10f);
		popoutBox.Children.WidgetPadding = new Vector2(10f, 10f);
		popoutBox.ToolTipDisplay = gameGui.ToolTipAbove;
		popoutBox.RenderSettings.TransformAnchor = new Vector2(0f, 1f);
		WidgetRules.AddBlur(popoutBox);
		popoutBox.Triggers.Add(new WidgetSelfActiveTweenTrigger((Widget widget, InfluencerWeightFunc weightFunc) =>
		{
			widget.Animator.AddActiveInfluencer(new ColorInfluencer(Color.TransparentWhite, () => 1f - weightFunc(), forceWidgetRendering: true));
			widget.Animator.AddActiveInfluencer(new ScaleInfluencer(new Vector2(0f, 0f), () => 1f - weightFunc(), forceWidgetRendering: true));
		})
		{
			InTime = 0.1f,
			OutTime = 0.1f,
			DontAnimateAtFull = true
		});
		Image popoutConnector = new Image(WidgetRules.Instance.PopoutConnector);
		popoutBox.Components.Add(new WidgetSingleChild<Image>(popoutBox, popoutConnector));
		WidgetRelativeRectController popoutBoxRectController = new WidgetRelativeRectController(this)
		{
			RestrictAutoSizeBounds = true,
			SourceCorner = Corner.TopLeft,
			TargetCorner = Corner.BottomLeft,
			PositionOffset = new Vector2(0f, -10f)
		};
		popoutBox.Components.Add(popoutBoxRectController);
		WidgetMenuFocusController popoutFocusController = new WidgetMenuFocusController(new FocusedWidgetManager(), popoutBox.Children)
		{
			ToggleTrigger = this,
			EnableClickInsideToFocus = false,
			EnableClickOutsideToDefocus = true,
			EnableClickInsideToDefocus = false,
			EnableChainedWidgetChecking = true
		};
		Components.Add(popoutFocusController);
		WidgetDropTargetController popoutDropTargetController = new WidgetDropTargetController(popoutFocusController)
		{
			DropTarget = popoutBox
		};
		Components.Add(popoutDropTargetController);
		WidgetFocusStateAudio popoutAudio = new WidgetFocusStateAudio(popoutFocusController);
		popoutAudio.CopySettingsFrom(WidgetRules.Instance.MenuCategory.FocusStateAudio);
		Components.Add(popoutAudio);
		_colorPicker = new ColorPicker(commandCard.Game, Color);
		_colorPicker.Size = new Vector2(150f, 150f);
		_colorPicker.NineSlice.Flags = NineSliceFlags.None;
		_colorPicker.HueRange = rules.HueRange;
		_colorPicker.SaturationRange = rules.SaturationRange;
		_colorPicker.ValueRange = rules.ValueRange;
		_colorPicker.ColorChanged += OnColorChanged;
		_colorPicker.ColorChangeCommitted += OnColorCommitted;
		popoutBox.AddChild(_colorPicker);
		if (rules.AllowAlpha)
		{
			_alphaPicker = new AlphaPicker(commandCard.Game, Color.A);
			_alphaPicker.Size = new Vector2(32f, 150f);
			_alphaPicker.NineSlice.Flags = NineSliceFlags.None;
			_alphaPicker.AlphaRange = rules.AlphaRange;
			_alphaPicker.AlphaChanged += OnColorChanged;
			_alphaPicker.AlphaChangeCommitted += OnColorCommitted;
			popoutBox.AddChild(_alphaPicker);
		}
		commandCard.BeforeInputWhileActive(OnUpdatingUIState);
	}

	/// <summary>
	/// Called when the player is changing the color.
	/// </summary>
	private void OnColorChanged(object? sender, EventArgs e)
	{
		Color newColor = GetNewColor();
		using TempList<PartUIColor> uiColors = TempList<PartUIColor>.Alloc();
		GetUIColors(uiColors, requireOperational: true);
		foreach (PartUIColor uiColor in uiColors)
		{
			uiColor.Color = newColor;
		}
	}

	/// <summary>
	/// Called when the player has finished changing the color.
	/// </summary>
	private void OnColorCommitted(object? sender, EventArgs e)
	{
		Color newColor = GetNewColor();
		using TempList<PartUIColor> uiColors = TempList<PartUIColor>.Alloc();
		GetUIColors(uiColors, requireOperational: true);
		MPSetUIColorsInput mpInput = new MPSetUIColorsInput();
		foreach (PartUIColor uiColor in uiColors)
		{
			uiColor.Color = newColor;
			mpInput.ColorValues.Add((uiColor, newColor));
		}
		Game.NetManager.EnqueueInput(mpInput);
		if (Rules.ColorChangeSound != null)
		{
			App.Audio.Play(Rules.ColorChangeSound, AudioGroups.Interface);
		}
	}

	/// <summary>
	/// Called ever frame to update the state of this PartColorPickerButton.
	/// </summary>
	private void OnUpdatingUIState(object? sender, EventArgs e)
	{
		using TempList<PartUIColor> uiColors = TempList<PartUIColor>.Alloc();
		GetUIColors(uiColors, requireOperational: false);
		if (uiColors.Count > 0)
		{
			SelfActive = true;
			Color totalColor = Color.Zero;
			bool hasOperational = false;
			foreach (PartUIColor uiColor in uiColors)
			{
				totalColor += uiColor.Color;
				if (uiColor.IsOperational)
				{
					hasOperational = true;
				}
			}
			if (hasOperational)
			{
				SelfInputActive = true;
				Color = totalColor / (float)uiColors.Count;
			}
			else
			{
				SelfInputActive = false;
				Color = Color.Gray;
			}
		}
		else
		{
			SelfActive = false;
		}
	}

	/// <summary>
	/// Returns the new color as picked from the color and alpha pickers.
	/// </summary>
	private Color GetNewColor()
	{
		Color color = _colorPicker.Color;
		color.A = _alphaPicker?.Alpha ?? Color.A;
		return color;
	}

	/// <summary>
	/// Fills the specified list with all of the PartUIColor components that should be modified.
	/// </summary>
	private void GetUIColors(List<PartUIColor> uiColors, bool requireOperational)
	{
		if (Sim.PlayerInput.SelectedParts.Count > 0)
		{
			foreach (Part part in Sim.PlayerInput.SelectedParts)
			{
				PartUIColor uiColor = PartUIColor.GetOnPart(part, Rules.ColorID);
				if (uiColor != null && _Validate(uiColor))
				{
					uiColors.Add(uiColor);
				}
			}
			return;
		}
		foreach (Ship ship in Sim.PlayerInput.SelectedShips)
		{
			using TempList<PartUIColor> allUIColors = TempList<PartUIColor>.Alloc();
			PartUIColor.GetAllOnShip(ship, Rules.ColorID, allUIColors);
			uiColors.AddRange(allUIColors.Where(_Validate));
		}
		bool _Validate(PartUIColor partUIColor)
		{
			if (!partUIColor.Ship.Commands.IsCommandableByLocalPlayer)
			{
				return false;
			}
			if (!partUIColor.Ship.Commands.CanExecuteCommandsFromLocalPlayer)
			{
				return false;
			}
			if (requireOperational && !partUIColor.IsOperational)
			{
				return false;
			}
			return true;
		}
	}
}
