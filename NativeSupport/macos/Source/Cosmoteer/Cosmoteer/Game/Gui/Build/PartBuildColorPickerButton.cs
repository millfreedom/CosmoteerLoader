using System;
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
using Halfling.Gui.Triggers.TweenTriggers;

namespace Cosmoteer.Game.Gui.Build;

/// <summary>
/// Allows the player to customize a part's color.
/// </summary>
internal class PartBuildColorPickerButton : ImageButton
{
	private readonly ColorPicker _colorPicker;

	private readonly AlphaPicker? _alphaPicker;

	/// <summary>
	/// Gets the rules for this PartColorPickerButton.
	/// </summary>
	public PartColorGuiRules Rules { get; }

	/// <summary>
	/// Gets or sets the color displayed on this PartBuildColorPickerButton.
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
				ColorChanged?.Invoke(this, EventArgs.Empty);
			}
		}
	} = Color.White;

	/// <summary>
	/// Invoked when the color is being changed.
	/// </summary>
	public event EventHandler<EventArgs>? ColorChanged;

	/// <summary>
	/// Invoked when the color change is committed.
	/// </summary>
	public event EventHandler<EventArgs>? ColorChangeCommitted;

	/// <summary>
	/// Creates a new PartBuildColorPickerButton.
	/// </summary>
	public PartBuildColorPickerButton(GameGui gameGui, PartColorGuiRules rules)
		: base(rules.ColoredSprite, WidgetRules.Instance.PopoutButton)
	{
		if (rules == null)
		{
			throw new ArgumentNullException("rules");
		}
		Size = new Vector2(50f, 50f);
		TextProvider = rules.ButtonTextKey;
		ToolTips.TextProvider = rules.ButtonToolTipKey;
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
		_colorPicker = new ColorPicker(gameGui.Game, Color);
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
			_alphaPicker = new AlphaPicker(gameGui.Game, Color.A);
			_alphaPicker.Size = new Vector2(32f, 150f);
			_alphaPicker.NineSlice.Flags = NineSliceFlags.None;
			_alphaPicker.AlphaRange = rules.AlphaRange;
			_alphaPicker.AlphaChanged += OnColorChanged;
			_alphaPicker.AlphaChangeCommitted += OnColorCommitted;
			popoutBox.AddChild(_alphaPicker);
		}
	}

	/// <summary>
	/// Called when the player is changing the color.
	/// </summary>
	private void OnColorChanged(object? sender, EventArgs e)
	{
		Color = GetNewColor();
	}

	/// <summary>
	/// Called when the player has finished changing the color.
	/// </summary>
	private void OnColorCommitted(object? sender, EventArgs e)
	{
		Color = GetNewColor();
		ColorChangeCommitted?.Invoke(this, EventArgs.Empty);
		if (Rules.ColorChangeSound != null)
		{
			App.Audio.Play(Rules.ColorChangeSound, AudioGroups.Interface);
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
}
