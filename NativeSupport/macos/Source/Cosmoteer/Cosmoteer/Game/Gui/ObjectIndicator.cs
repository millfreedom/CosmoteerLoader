using System;
using Cosmoteer.Game.Multiplayer;
using Cosmoteer.Gui;
using Cosmoteer.Input;
using Cosmoteer.Localization;
using Cosmoteer.Simulation;
using Halfling;
using Halfling.Geometry;
using Halfling.Graphics;
using Halfling.Graphics.Text;
using Halfling.Gui;
using Halfling.Gui.Components.Audio;
using Halfling.Gui.Components.Graphics;
using Halfling.Gui.Components.Hierarchy;
using Halfling.Gui.Components.Input;
using Halfling.Gui.Components.Toggles;
using Halfling.Timing;

namespace Cosmoteer.Game.Gui;

/// <summary>
/// A UI widget that represents an in-world object that is either within view or off-screen.
/// </summary>
internal class ObjectIndicator : Widget, IComparable<ObjectIndicator>
{
	private readonly GameGui _gui;

	private readonly WidgetInputStateController _isc;

	private readonly WidgetSingleSprite _normalSprite;

	private readonly WidgetSingleSprite _highlightedSprite;

	private readonly WidgetSingleSprite _pressedSprite;

	private readonly SimpleToggle _spriteToggle;

	private readonly WidgetTextRenderer _normalText;

	private readonly WidgetTextRenderer _highlightedText;

	private readonly WidgetTextRenderer _distanceText;

	private readonly WidgetDelegatedRenderer _pulse;

	private readonly WidgetDelegatedRenderer _arrow;

	private readonly WidgetDelegatedRenderer _customIcon;

	private Vector2 _arrowLoc;

	private Direction _arrowRot;

	private ISprite? _normalIcon;

	private ISprite? _highlightedIcon;

	private ISprite? _pressedIcon;

	private Color _sourceColor = Color.White;

	private Direction _sourceRot;

	private byte _textAlign;

	/// <summary>
	/// Gets the rules for this indicator.
	/// </summary>
	public ObjectIndicatorRules Rules => _gui.Rules.ObjectIndicators;

	/// <summary>
	/// Gets the ObjectIndicatorSource that is represented by this indicator.
	/// </summary>
	public ObjectIndicatorSource Source { get; }

	/// <summary>
	/// Gets whether this indicator is currently pointing to an object off-screen.
	/// </summary>
	public bool IsOffScreen { get; private set; }

	/// <summary>
	/// Creates an ObjectIndicator for the specified source.
	/// </summary>
	public ObjectIndicator(GameGui gui, ObjectIndicatorSource source)
	{
		if (gui == null)
		{
			throw new ArgumentNullException("gui");
		}
		if (source == null)
		{
			throw new ArgumentNullException("source");
		}
		_gui = gui;
		Source = source;
		_isc = new WidgetInputStateController();
		_isc.CopySettingsFrom(Button.Default.InputStateController);
		Components.Add(_isc);
		WidgetInputStateAudio iscAudio = new WidgetInputStateAudio(_isc);
		iscAudio.CopySettingsFrom(Button.Default.InputStateAudio);
		Components.Add(iscAudio);
		WidgetClickController clickController = new WidgetClickController(_isc);
		clickController.CopySettingsFrom(Button.Default.ClickController);
		Components.Add(clickController);
		clickController.Clicked += delegate
		{
			if (Source.Sim != null)
			{
				ISelectionState? selectionState = _gui.GetSelectionState();
				if (selectionState == null || selectionState.AllowIndicatorInteractions == IndicatorInteractionsMode.Full)
				{
					Source.OnClicked();
				}
			}
		};
		WidgetTriggeredAudio clickAudio = new WidgetTriggeredAudio(clickController);
		clickAudio.CopySettingsFrom(Button.Default.ClickAudio);
		Components.Add(clickAudio);
		_spriteToggle = new SimpleToggle(isOn: false);
		_normalSprite = new WidgetSingleSprite(this);
		Components.Add(_normalSprite);
		ComponentToggles[_normalSprite] = new AndToggle(_spriteToggle, new InputStateToggle(_isc, InputState.Normal | InputState.Disabled | InputState.Inactive | InputState.InactiveDisabled));
		_highlightedSprite = new WidgetSingleSprite(this);
		Components.Add(_highlightedSprite);
		ComponentToggles[_highlightedSprite] = new AndToggle(_spriteToggle, new InputStateToggle(_isc, InputState.Highlighted));
		_pressedSprite = new WidgetSingleSprite(this);
		Components.Add(_pressedSprite);
		ComponentToggles[_pressedSprite] = new AndToggle(_spriteToggle, new InputStateToggle(_isc, InputState.Pressed | InputState.HotkeyPressed));
		_normalText = new WidgetTextRenderer(this);
		_normalText.CopySettingsFrom(Button.Default.StateNormalTextRenderer);
		_normalText.Font = WidgetRules.Instance.ShadowFont;
		_normalText.OversizeMode = OversizeMode.None;
		_normalText.XmlFormatting = true;
		Components.Add(_normalText);
		ComponentToggles[_normalText] = new InputStateToggle(_isc, InputState.Normal | InputState.Disabled | InputState.Inactive | InputState.InactiveDisabled);
		_highlightedText = new WidgetTextRenderer(this);
		_highlightedText.CopySettingsFrom(Button.Default.StateHighlightedTextRenderer);
		_highlightedText.Font = WidgetRules.Instance.ShadowFont;
		_highlightedText.OversizeMode = OversizeMode.None;
		_highlightedText.XmlFormatting = true;
		Components.Add(_highlightedText);
		ComponentToggles[_highlightedText] = new InputStateToggle(_isc, InputState.Highlighted | InputState.Pressed | InputState.HotkeyPressed);
		_distanceText = new WidgetTextRenderer(this);
		_distanceText.CopySettingsFrom(Button.Default.StateNormalTextRenderer);
		_distanceText.Font = WidgetRules.Instance.ShadowFont;
		_distanceText.OversizeMode = OversizeMode.None;
		_distanceText.XmlFormatting = true;
		Components.Add(_distanceText);
		ComponentToggles[_distanceText] = new SimpleToggle(isOn: true);
		Components.Insert(0, _pulse = new WidgetDelegatedRenderer(OnRenderPulse, this));
		Components.Insert(1, _arrow = new WidgetDelegatedRenderer(OnRenderArrow, this));
		Components.Insert(2, _customIcon = new WidgetDelegatedRenderer(OnRenderCustomIcon, this));
		CustomShapeFunc = ShapeFunc;
		ConfigureAltClick(Inputs.General.UIFocusClick, delegate
		{
			if (Source.Sim != null)
			{
				ISelectionState? selectionState = _gui.GetSelectionState();
				if (selectionState == null || selectionState.AllowIndicatorInteractions != IndicatorInteractionsMode.None)
				{
					Source.OnFocusClicked();
				}
			}
		});
	}

	/// <summary>
	/// Updates the position and visual state of this ship indicator.
	/// </summary>
	public void Update(Vector2 uiCenter, float uiSize, Rect guiBounds, RotRect worldBounds, bool isOffScreen, bool gameGuiAllowIndicatorInteractions)
	{
		IsOffScreen = isOffScreen;
		bool allowInteraction = (SelfInputActive = gameGuiAllowIndicatorInteractions && Source.AllowInteractions);
		InputBlockMode = ((!allowInteraction) ? InputBlockMode.Never : InputBlockMode.Auto);
		_pulse.SelfActive = Source.ShowPulse;
		Vector2 size = new Vector2(uiSize, uiSize);
		if (isOffScreen)
		{
			Vector2 viewCenter = guiBounds.Center;
			Segment seg = new Segment(in uiCenter, in viewCenter);
			Vector2 toCenter = (viewCenter - uiCenter).Normalize();
			Segment intersection = guiBounds.FindIntersection(in seg) ?? seg;
			Vector2 edgePos = uiCenter.FindClosest(in intersection.Point1, in intersection.Point2);
			_gui.AdjustShipIndicatorLocation(ref edgePos, viewCenter);
			_arrowLoc = edgePos + toCenter * Rules.ArrowDistFromEdge;
			_arrowRot = viewCenter.DirectionTo(in _arrowLoc);
			ScreenRect = Rect.CenteredOn(edgePos + toCenter * (Rules.OffScreenDistFromEdge + uiSize / 2f), in size);
			_arrow.SelfActive = true;
			if (Source.ShowDistance)
			{
				float dist = Mathx.Max(worldBounds.DistanceTo(Source.WorldLocation) - Source.WorldRadius, 0f);
				float km = dist / 1000f;
				_distanceText.Text = Strings.FormatText("Hud/IndicatorDistFmt", km);
				_distanceText.Color = Source.TextColor;
			}
			else
			{
				_distanceText.Text = "";
			}
		}
		else
		{
			ScreenRect = Rect.CenteredOn(in uiCenter, in size);
			_arrow.SelfActive = false;
			_distanceText.Text = "";
		}
		bool hasDefaultIcon = Source.HasDefaultIcon;
		_spriteToggle.IsOn = hasDefaultIcon;
		if (hasDefaultIcon)
		{
			Source.GetIcons(out ISprite normalIcon, out ISprite highlightedIcon, out ISprite pressedIcon);
			if (normalIcon != _normalIcon)
			{
				_normalSprite.CopySpriteFrom(normalIcon);
				_normalIcon = normalIcon;
			}
			if (highlightedIcon != _highlightedIcon)
			{
				_highlightedSprite.CopySpriteFrom(highlightedIcon);
				_highlightedIcon = highlightedIcon;
			}
			if (pressedIcon != _pressedIcon)
			{
				_pressedSprite.CopySpriteFrom(pressedIcon);
				_pressedIcon = pressedIcon;
			}
			Color color = Source.Color;
			if (color != _sourceColor)
			{
				_normalSprite.VertexColor = _normalIcon.VertexColor * color;
				_highlightedSprite.VertexColor = _highlightedIcon.VertexColor * color;
				_pressedSprite.VertexColor = _pressedIcon.VertexColor * color;
				_sourceColor = color;
			}
			Direction rot = Source.IconRotation;
			if (rot != _sourceRot)
			{
				_normalSprite.Rotation = rot;
				_highlightedSprite.Rotation = rot;
				_pressedSprite.Rotation = rot;
				_sourceRot = rot;
			}
		}
		_customIcon.SelfActive = Source.HasCustomIcon;
		if (_normalText.IsActive)
		{
			_normalText.Text = Source.GetNonMouseoverText() ?? "";
		}
		if (_highlightedText.IsActive)
		{
			_highlightedText.Text = (_gui.Reacted ? (Source.GetMouseoverText() ?? "") : "");
		}
		if (uiCenter.Y < _gui.ScaledBoundsProvider.ScreenRect.Bottom - Height * 2f)
		{
			if (_textAlign != 1)
			{
				_normalText.VAlignment = VAlignment.Top;
				_normalText.Padding = new Borders(0f, Rules.TextOffset, 0f, 0f);
				_highlightedText.VAlignment = VAlignment.Top;
				_highlightedText.Padding = new Borders(0f, Rules.TextOffset, 0f, 0f);
				_textAlign = 1;
			}
		}
		else if (_textAlign != 2)
		{
			_normalText.VAlignment = VAlignment.Bottom;
			_normalText.Padding = new Borders(0f, 0f, 0f, Rules.TextOffset);
			_highlightedText.VAlignment = VAlignment.Bottom;
			_highlightedText.Padding = new Borders(0f, 0f, 0f, Rules.TextOffset);
			_textAlign = 2;
		}
	}

	/// <summary>
	/// Shows a ping around this indicator.
	/// </summary>
	public void ShowPing(bool sound, bool autoSlow)
	{
		Time startTime = App.Clock.Time;
		WidgetDelegatedRenderer renderer = null;
		renderer = new WidgetDelegatedRenderer(_OnDrawPing, this);
		Components.Add(renderer);
		if (sound)
		{
			if (Source.IsEnemy)
			{
				if (Settings.PlayEnemyPings)
				{
					App.Audio.Play(Rules.EnemyPingSound, AudioGroups.Interface);
				}
			}
			else if (Settings.PlayFriendlyPings)
			{
				App.Audio.Play(Rules.PingSound, AudioGroups.Interface);
			}
		}
		if (!autoSlow)
		{
			return;
		}
		if (Settings.AutoSlowWhenEnemySpotted > 0f)
		{
			if (Source.Sim.ClockScale.Displayed > Settings.AutoSlowWhenEnemySpotted)
			{
				Source.Game.NetManager.EnqueueInput(new MPSetClockScaleInput(Settings.AutoSlowWhenEnemySpotted));
			}
		}
		else
		{
			Source.Game.NetManager.EnqueueInput(new MPSetPausedInput(paused: true));
		}
		void _OnDrawPing(GraphicsManager gfx, IntRect pixelRect, Rect uiScreenRect, Color colorScale)
		{
			float t = Mathx.InverseLerp(startTime, startTime + Rules.PingDuration, App.Clock.Time);
			if (t >= 1f)
			{
				Root.AddOneTimePreInputOrDrawCallback((IGuiRoot _) =>
				{
					Components.Remove(renderer);
				}, 0);
			}
			else
			{
				Color pingColor = Source.Color * colorScale;
				pingColor.A *= Mathx.Lerp(Rules.PingAlphaRange, t);
				float scale = Mathx.Lerp(Rules.PingScaleRange, t);
				Rect r = Rect.CenteredOn(uiScreenRect.Center, Rules.PingSprite.Size * scale);
				gfx.SetToMaterial(Rules.PingSprite);
				gfx.Draw<Quad>(new Quad(r, pingColor, Rules.PingSprite.UVRect));
			}
		}
	}

	/// <summary>
	/// Compares this ObjectIndicator to the specified other ObjectIndicator using their source's sort values.
	/// </summary>
	public int CompareTo(ObjectIndicator? other)
	{
		if (other == null)
		{
			return 1;
		}
		int ret = Source.Sort.CompareTo(other.Source.Sort);
		if (ret == 0)
		{
			return Source.SortTiebreaker.CompareTo(other.Source.SortTiebreaker);
		}
		return ret;
	}

	/// <summary>
	/// Called when the pulse should be rendered.
	/// </summary>
	private void OnRenderPulse(GraphicsManager gfx, IntRect pixelRect, Rect uiScreenRect, Color colorScale)
	{
		float t = Mathx.Wrap(App.Clock.Time, 0f, Rules.PulseInterval);
		Color pulseColor = Source.Color * colorScale;
		pulseColor.A *= Mathx.Lerp(Rules.PulseAlphaRange, t);
		float scale = Mathx.Lerp(Source.HasCustomIcon ? Rules.CustomIconPulseScaleRange : Rules.PulseScaleRange, t);
		Rect r = Rect.CenteredOn(uiScreenRect.Center, Rules.PulseSprite.Size * scale);
		gfx.SetToMaterial(Rules.PulseSprite);
		gfx.Draw<Quad>(new Quad(r, pulseColor, Rules.PulseSprite.UVRect));
	}

	/// <summary>
	/// Called when the arrow should be rendered.
	/// </summary>
	private void OnRenderArrow(GraphicsManager gfx, IntRect pixelRect, Rect uiScreenRect, Color colorScale)
	{
		Color arrowColor = Rules.ArrowSprite.VertexColor * Source.ArrowColor * colorScale;
		Rect r = Rect.CenteredOn(in _arrowLoc, Rules.ArrowSprite.Size);
		gfx.SetToMaterial(Rules.ArrowSprite);
		gfx.Draw<Quad>(new Quad(r, _arrowRot, arrowColor, Rules.ArrowSprite.UVRect));
	}

	/// <summary>
	/// Called when the custom icon, if any, should be rendered.
	/// </summary>
	private void OnRenderCustomIcon(GraphicsManager gfx, IntRect pixelRect, Rect uiScreenRect, Color colorScale)
	{
		Source.DrawCustomIcon(gfx, pixelRect, uiScreenRect, colorScale, _isc.InputState, IsOffScreen);
	}

	/// <summary>
	/// Given the specified UI mouse location, returns whether it should be considered "inside of" this widget.
	/// </summary>
	private bool ShapeFunc(Widget widget, Vector2 uiMouseLoc)
	{
		return new Circle(ScreenRect.Center, Width / 2f).Contains(in uiMouseLoc);
	}
}
