using System;
using System.Collections.Generic;
using Cosmoteer.Gui;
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
using Halfling.Gui.Components.Toggles;
using Halfling.Gui.Triggers.TweenTriggers;

namespace Cosmoteer.Game.Gui.Build;

/// <summary>
/// Allows the player to choose a part mode from a popout list.
/// </summary>
internal class PartPopoutBuildToggleButton : BasePartBuildToggleButton
{
	private readonly List<ListItem> _choiceButtons = new List<ListItem>();

	/// <summary>
	/// Creates a new PartPopoutBuildToggleButton.
	/// </summary>
	public PartPopoutBuildToggleButton(GameGui gameGui, PartToggleGuiRules rules)
		: base(rules, WidgetRules.Instance.PopoutButton)
	{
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
		ComponentToggles[ToolTips] = new FocusStateToggle(popoutFocusController, onWhenFocused: false);
		for (int i = 0; i < rules.Choices.Length; i++)
		{
			PartToggleChoice choice = rules.Choices[i];
			ImageListItem btn = new ImageListItem(choice.ButtonSprite, ShipGui.SHIP_COMMAND_SELECTABLE);
			if (choice.ButtonTextKey != null)
			{
				btn.TextProvider = choice.ButtonTextKey;
			}
			if (choice.ButtonToolTipKey != null)
			{
				btn.ToolTips.TextProvider = choice.ButtonToolTipKey;
			}
			btn.StateNormalTextRenderer.XmlFormatting = true;
			btn.StateHighlightedTextRenderer.XmlFormatting = true;
			btn.StatePressedTextRenderer.XmlFormatting = true;
			btn.StateDisabledTextRenderer.XmlFormatting = true;
			btn.SelectedTextRenderer.XmlFormatting = true;
			btn.SelectionController.EnableSelect = false;
			btn.SelectionController.EnableDeselect = false;
			btn.IsSelected = choice.ModeNum == Mode;
			popoutBox.AddChild(btn);
			_choiceButtons.Add(btn);
			btn.Clicked += delegate
			{
				Mode = choice.ModeNum;
				InvokeModeChanged();
			};
		}
		ModeChanged += OnModeChanged;
	}

	/// <summary>
	/// Sets multiple modes as selected.
	/// </summary>
	public override void SetMultipleSelected(HashSet<int> modes)
	{
		base.SetMultipleSelected(modes);
		for (int i = 0; i < _choiceButtons.Count; i++)
		{
			_choiceButtons[i].IsSelected = modes.Contains(Rules.Choices[i].ModeNum);
		}
	}

	/// <summary>
	/// Sets the currently-available mode choices.
	/// </summary>
	public override void SetAvailableChoices(HashSet<int> modes)
	{
		base.SetAvailableChoices(modes);
		for (int i = 0; i < _choiceButtons.Count; i++)
		{
			_choiceButtons[i].SelfActive = modes.Contains(Rules.Choices[i].ModeNum);
		}
	}

	/// <summary>
	/// Called when the selected mode has been changed.
	/// </summary>
	private void OnModeChanged(object? sender, EventArgs e)
	{
		for (int i = 0; i < _choiceButtons.Count; i++)
		{
			_choiceButtons[i].IsSelected = Mode == Rules.Choices[i].ModeNum;
		}
	}
}
