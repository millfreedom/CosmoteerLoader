using System;
using Cosmoteer.Data;
using Cosmoteer.Gui;
using Cosmoteer.Input;
using Cosmoteer.Localization;
using Cosmoteer.Ships;
using Cosmoteer.Ships.Paint;
using Halfling;
using Halfling.Events;
using Halfling.Geometry;
using Halfling.Graphics;
using Halfling.Gui;
using Halfling.Gui.Animation;
using Halfling.Gui.Components.Audio;
using Halfling.Gui.Components.Children;
using Halfling.Gui.Components.Droppers;
using Halfling.Gui.Components.Focus;
using Halfling.Gui.Components.Graphics;
using Halfling.Gui.Components.Menus;
using Halfling.Gui.Components.Rects;
using Halfling.Gui.Triggers.TweenTriggers;

namespace Cosmoteer.Game.Gui.Paint;

/// <summary>
/// Allows the player to select the size of a decal.
/// </summary>
internal class DecalSizePickerButton : ImageButton
{
	private const float TILE_SIZE = 48f;

	private readonly Button _button;

	private readonly SimpleBox _popoutBox;

	private readonly Widget _foregroundWidget;

	private ShipRules? _shipRules;

	private ID<Decal> _decalID;

	private int _rot;

	private bool _flipX;

	private bool _invert;

	private Color _color;

	/// <summary>
	/// Gets or sets the size of the decal before rotation is applied.
	/// </summary>
	public IntVector2 Rot0Size
	{
		get;
		set
		{
			if (field != value)
			{
				IntVector2 prev = value;
				field = value;
				Rot0SizeChanged?.Invoke(this, new ValueChangedEventArgs<IntVector2>(prev, value));
			}
		}
	}

	/// <summary>
	/// Gets whether the popout box is currently open.
	/// </summary>
	public bool IsPopoutOpen => _popoutBox.IsActive;

	/// <summary>
	/// Invoked when the size of the decal is changed.
	/// </summary>
	public event EventHandler<ValueChangedEventArgs<IntVector2>>? Rot0SizeChanged;

	/// <summary>
	/// Creates a new DecalSizePickerButton.
	/// </summary>
	public DecalSizePickerButton(GameGui gameGui)
		: base(WidgetRules.Instance.PopoutButton)
	{
		DecalSizePickerButton decalSizePickerButton = this;
		Size = new Vector2(50f, 50f);
		ToolTips.TextProvider = Strings.KeyString("PaintBox/DecalSizeTip");
		StateNormalTextRenderer.Color = WidgetRules.Instance.FameTextColor;
		StateNormalTextRenderer.Font = WidgetRules.Instance.GlowFont;
		StateNormalTextRenderer.FontSize = 20;
		StateHighlightedTextRenderer.Color = WidgetRules.Instance.FameTextColor;
		StateHighlightedTextRenderer.Font = WidgetRules.Instance.GlowFont;
		StateHighlightedTextRenderer.FontSize = 20;
		StatePressedTextRenderer.Color = WidgetRules.Instance.FameTextColor;
		StatePressedTextRenderer.Font = WidgetRules.Instance.GlowFont;
		StatePressedTextRenderer.FontSize = 20;
		StateDisabledTextRenderer.FontSize = 20;
		Hotkey = Inputs.Design.OpenDecalResizer;
		_popoutBox = new SimpleBox(WidgetRules.Instance.MaskedSimpleBox);
		_popoutBox.AutoSize.AutoWidthMode = AutoSizeMode.Enable;
		_popoutBox.AutoSize.AutoHeightMode = AutoSizeMode.Enable;
		_popoutBox.ToolTipDisplay = gameGui.ToolTipAbove;
		_popoutBox.RenderSettings.TransformAnchor = new Vector2(0f, 1f);
		WidgetRules.AddBlur(_popoutBox);
		_popoutBox.Triggers.Add(new WidgetSelfActiveTweenTrigger((Widget widget, InfluencerWeightFunc weightFunc) =>
		{
			widget.Animator.AddActiveInfluencer(new ColorInfluencer(Color.TransparentWhite, () => 1f - weightFunc(), forceWidgetRendering: true));
			widget.Animator.AddActiveInfluencer(new ScaleInfluencer(new Vector2(0f, 0f), () => 1f - weightFunc(), forceWidgetRendering: true));
		})
		{
			InTime = 0.1f,
			OutTime = 0.1f,
			DontAnimateAtFull = true
		});
		SimpleRectProvider popoutSourceRect = new SimpleRectProvider(default, this);
		Image popoutConnector = new Image(WidgetRules.Instance.PopoutConnector);
		_popoutBox.Components.Add(new WidgetSingleChild<Image>(_popoutBox, popoutConnector));
		WidgetRelativeRectController popoutBoxRectController = new WidgetRelativeRectController(popoutSourceRect);
		popoutBoxRectController.SourceCorner = Corner.TopLeft;
		popoutBoxRectController.TargetCorner = Corner.BottomLeft;
		popoutBoxRectController.PreferredHorizontalSpace = float.PositiveInfinity;
		popoutBoxRectController.PreferredVerticalSpace = float.PositiveInfinity;
		_popoutBox.Components.Add(popoutBoxRectController);
		WidgetMenuFocusController popoutFocusController = new WidgetMenuFocusController(new FocusedWidgetManager(), _popoutBox.Children);
		popoutFocusController.ToggleTrigger = this;
		popoutFocusController.EnableClickInsideToFocus = false;
		popoutFocusController.EnableClickOutsideToDefocus = true;
		popoutFocusController.EnableClickInsideToDefocus = false;
		popoutFocusController.EnableChainedWidgetChecking = true;
		Components.Add(popoutFocusController);
		WidgetDropTargetController popoutDropTargetController = new WidgetDropTargetController(popoutFocusController)
		{
			DropTarget = _popoutBox
		};
		Components.Add(popoutDropTargetController);
		WidgetFocusStateAudio popoutAudio = new WidgetFocusStateAudio(popoutFocusController);
		popoutAudio.CopySettingsFrom(WidgetRules.Instance.MenuCategory.FocusStateAudio);
		Components.Add(popoutAudio);
		Clicked += delegate
		{
			if (decalSizePickerButton.IsMouseOver)
			{
				popoutBoxRectController.PositionOffset = new Vector2(0f, -10f);
				popoutSourceRect.ScreenRect = decalSizePickerButton.ScreenRect;
				popoutConnector.SelfActive = true;
			}
			else
			{
				popoutBoxRectController.PositionOffset = new Vector2(-24f, 24f);
				popoutSourceRect.ScreenRect = new Rect(decalSizePickerButton.Root.UIMouseLocation, in Vector2.Zero);
				popoutConnector.SelfActive = false;
			}
		};
		_button = new Button();
		_button.StateNormalNineSlice.Flags = NineSliceFlags.Center;
		_button.StateHighlightedNineSlice.Flags = NineSliceFlags.Center;
		_button.StatePressedNineSlice.Flags = NineSliceFlags.Center;
		_button.StateDisabledNineSlice.Flags = NineSliceFlags.Center;
		_button.AnchorRect = AnchorPresets.BottomLeft;
		_button.AutoSize.IgnoreForParentAutoSize = true;
		_button.Clicked += OnSizeClicked;
		_button.Clicked += delegate
		{
			popoutFocusController.RelinquishFocus();
		};
		_popoutBox.AddChild(_button);
		_foregroundWidget = new Widget();
		_foregroundWidget.Components.Add(new WidgetDelegatedRenderer(OnRenderForeground, _foregroundWidget));
		_popoutBox.AddChild(_foregroundWidget);
		this.BeforeInputWhileActive(OnUpdatingUIState);
		_popoutBox.BeforeInputWhileActive(OnUpdatingPopoutUIState);
	}

	/// <summary>
	/// Configures this size picker to display the specified decal.
	/// </summary>
	public void SetDecalInfo(ShipRules shipRules, ID<Decal> decalID, IntVector2 rot0Size, int rot, bool flipX, bool invert, Color color)
	{
		if (shipRules == null)
		{
			throw new ArgumentNullException("shipRules");
		}
		_shipRules = shipRules;
		_decalID = decalID;
		_rot = rot;
		_flipX = flipX;
		_invert = invert;
		_color = color;
		RoofDecalInfo info = shipRules.Roofs.RoofDecals[decalID];
		rot0Size.X = ((rot0Size.X > 0) ? Mathx.Min(rot0Size.X, info.Rot0MaxSize.X) : info.Rot0MaxSize.X);
		rot0Size.Y = ((rot0Size.Y > 0) ? Mathx.Min(rot0Size.Y, info.Rot0MaxSize.Y) : info.Rot0MaxSize.Y);
		Rot0Size = rot0Size;
		IntVector2 displayedMaxSize = info.GetMaxSize(rot);
		_foregroundWidget.Size = (Vector2)displayedMaxSize * 48f;
	}

	/// <summary>
	/// Called every frame to update the state of the button.
	/// </summary>
	private void OnUpdatingUIState(object? sender, EventArgs e)
	{
		RoofDecalInfo info = _shipRules.Roofs.RoofDecals[_decalID];
		IntVector2 displayedMaxSize = info.GetMaxSize(_rot);
		IntVector2 displayedSize = GetCurDisplayedSize(info, displayedMaxSize);
		Text = Strings.FormatText("PaintBox/DecalSizeFmt", displayedSize.X, displayedSize.Y);
		IntVector2 newDisplayedSize = displayedSize;
		if (Inputs.Design.IncreaseDecalWidth.WasPressed)
		{
			newDisplayedSize.X = Mathx.Min(displayedSize.X + 1, displayedMaxSize.X);
		}
		if (Inputs.Design.DecreaseDecalWidth.WasPressed)
		{
			newDisplayedSize.X = Mathx.Max(displayedSize.X - 1, 1);
		}
		if (Inputs.Design.IncreaseDecalHeight.WasPressed)
		{
			newDisplayedSize.Y = Mathx.Min(displayedSize.Y + 1, displayedMaxSize.Y);
		}
		if (Inputs.Design.DecreaseDecalHeight.WasPressed)
		{
			newDisplayedSize.Y = Mathx.Max(displayedSize.Y - 1, 1);
		}
		if (newDisplayedSize != displayedSize)
		{
			SetRot0Size(newDisplayedSize);
		}
	}

	/// <summary>
	/// Called every frame to update the state of the popout.
	/// </summary>
	private void OnUpdatingPopoutUIState(object? sender, EventArgs e)
	{
		RoofDecalInfo info = _shipRules.Roofs.RoofDecals[_decalID];
		IntVector2 displayedMaxSize = info.GetMaxSize(_rot);
		IntVector2 displayedSize = GetCurDisplayedSize(info, displayedMaxSize);
		_button.Rect = Rect.FromEdges(0f, (float)(-displayedSize.Y) * 48f, (float)displayedSize.X * 48f, 0f);
	}

	/// <summary>
	/// Called every frame to render the foreground widget.
	/// </summary>
	private void OnRenderForeground(GraphicsManager gfx, IntRect pixelRect, Rect uiScreenRect, Color colorScale)
	{
		if (_shipRules != null)
		{
			RoofDecalInfo info = _shipRules.Roofs.RoofDecals[_decalID];
			IntVector2 displayedMaxSize = info.GetMaxSize(_rot);
			App.Graphics.SetToMaterial(null);
			Color c = new Color(1f, 1f, 1f, 0.2f) * colorScale;
			for (int i = 0; i < displayedMaxSize.X - 1; i++)
			{
				float increment = uiScreenRect.Width / (float)displayedMaxSize.X;
				float x = uiScreenRect.X + (float)(i + 1) * increment;
				App.Graphics.Draw<Seg>(new Seg(new Vector2(x, uiScreenRect.Top), new Vector2(x, uiScreenRect.Bottom), c));
			}
			for (int j = 0; j < displayedMaxSize.Y - 1; j++)
			{
				float increment2 = uiScreenRect.Height / (float)displayedMaxSize.Y;
				float y = uiScreenRect.Y + (float)(j + 1) * increment2;
				App.Graphics.Draw<Seg>(new Seg(new Vector2(uiScreenRect.Left, y), new Vector2(uiScreenRect.Right, y), c));
			}
			Rect rect = GetCurDisplayedScreenRect(info, displayedMaxSize, uiScreenRect);
			Quad quad = new Quad(rect, _color, info.UVRect);
			Decal.ModifyQuad(ref quad, _rot, _flipX, _invert);
			App.Graphics.SetToMaterial(_shipRules.Roofs.AtlasTextures[info.SubLayerIndex]);
			App.Graphics.Shader = _shipRules.Roofs.DecalsShader;
			App.Graphics.Draw(in quad);
		}
	}

	/// <summary>
	/// Called when the player clicks to set the decal size.
	/// </summary>
	private void OnSizeClicked(object? sender, EventArgs e)
	{
		RoofDecalInfo info = _shipRules.Roofs.RoofDecals[_decalID];
		IntVector2 displayedMaxSize = info.GetMaxSize(_rot);
		IntVector2 displayedSize = GetCurDisplayedSize(info, displayedMaxSize);
		SetRot0Size(displayedSize);
	}

	/// <summary>
	/// Returns the current size of the decal in tiles as it should be currently displayed,
	/// acounting for the set rot0 size or tile currently highlighted by the mouse cursor.
	/// </summary>
	private IntVector2 GetCurDisplayedSize(RoofDecalInfo info, IntVector2 displayedMaxSize)
	{
		if (_foregroundWidget.IsMouseOver)
		{
			float mouseX = (Root.UIMouseLocation.X - _foregroundWidget.ScreenRect.Left) / 48f;
			float mouseY = (_foregroundWidget.ScreenRect.Bottom - Root.UIMouseLocation.Y) / 48f;
			int x = Mathx.Clamp((int)Mathx.Ceiling(mouseX), 1, displayedMaxSize.X);
			int y = Mathx.Clamp((int)Mathx.Ceiling(mouseY), 1, displayedMaxSize.Y);
			return new IntVector2(x, y);
		}
		return info.GetSize(Rot0Size, _rot);
	}

	/// <summary>
	/// Returns the current screen-relative rect on which the decal preview should be displayed,
	/// acounting for the set rot0 size or tile currently highlighted by the mouse cursor.
	/// </summary>
	private Rect GetCurDisplayedScreenRect(RoofDecalInfo info, IntVector2 displayedMaxSize, Rect uiScreenRect)
	{
		IntVector2 displayedSize = GetCurDisplayedSize(info, displayedMaxSize);
		return Rect.FromEdges(uiScreenRect.Left, uiScreenRect.Bottom - (float)displayedSize.Y * 48f, uiScreenRect.Left + (float)displayedSize.X * 48f, uiScreenRect.Bottom);
	}

	/// <summary>
	/// Sets the zero-rotation size to match the specified displayed size.
	/// </summary>
	private void SetRot0Size(IntVector2 displayedSize)
	{
		switch (Mathx.Abs(_rot % 2))
		{
		case 0:
			Rot0Size = displayedSize;
			break;
		case 1:
			Rot0Size = new IntVector2(displayedSize.Y, displayedSize.X);
			break;
		default:
			throw new Exception("Internal error.");
		}
	}
}
