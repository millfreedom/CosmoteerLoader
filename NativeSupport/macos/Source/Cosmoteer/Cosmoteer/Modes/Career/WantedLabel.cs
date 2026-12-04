using System;
using Cosmoteer.Gui;
using Cosmoteer.Localization;
using Halfling;
using Halfling.Geometry;
using Halfling.Graphics;
using Halfling.Graphics.Text;
using Halfling.Gui;
using Halfling.Gui.Components.Graphics;

namespace Cosmoteer.Modes.Career;

/// <summary>
/// Displays the "WANTED" text to the player when appropriate.
/// </summary>
internal class WantedLabel : SimpleBox
{
	private readonly CareerGameModeManager _mode;

	private readonly Label _bright;

	private readonly Label _dim;

	private float _baseAlpha;

	private float _timeRemainingT;

	/// <summary>
	/// Creates the WantedLabel.
	/// </summary>
	public WantedLabel(CareerGameModeManager mode)
	{
		if (mode == null)
		{
			throw new ArgumentNullException("mode");
		}
		_mode = mode;
		SelfActive = false;
		NineSlice.Flags = NineSliceFlags.None;
		AnchorRect = AnchorPresets.TopCenter;
		Y = 90f;
		AutoSize.AutoHeightMode = AutoSizeMode.Enable;
		AutoSize.AutoWidthMode = AutoSizeMode.Enable;
		AutoSize.Anchor = new Vector2(0.5f, 0f);
		InputBlockMode = InputBlockMode.Never;
		_bright = new Label();
		_bright.TextProvider = Strings.KeyString("CareerMode/Wanted");
		_bright.TextRenderer.Color = WidgetRules.Instance.BadTextColor;
		_bright.TextRenderer.Font = WidgetRules.Instance.ShadowGlowFont;
		_bright.TextRenderer.FontSize = 32;
		_bright.TextRenderer.HAlignment = HAlignment.Center;
		_bright.TextRenderer.VAlignment = VAlignment.Top;
		_bright.TextRenderer.OversizeMode = OversizeMode.None;
		_bright.TextRenderer.Clip = false;
		_bright.AutoSize.AutoHeightMode = AutoSizeMode.Enable;
		_bright.AutoSize.AutoWidthMode = AutoSizeMode.Enable;
		AddChild(_bright);
		_dim = new Label(_bright);
		WidgetTextRenderer textRenderer = _dim.TextRenderer;
		textRenderer.Color *= new Color(1f, 1f, 1f, 0.5f);
		AddChild(_dim);
		BeforeFrameDraw += OnBeforeDraw;
	}

	/// <summary>
	/// Called every frame before the UI is rendered.
	/// </summary>
	private void OnBeforeDraw(object? sender, EventArgs e)
	{
		float targetTimeRemainingT;
		if (_mode.SimMode.Wanted.IsLocalPlayerWanted)
		{
			_baseAlpha = Mathx.MoveToward(_baseAlpha, 1f, App.Clock.DeltaTime);
			targetTimeRemainingT = _mode.SimMode.Wanted.GetLocalPlayerWantedTimeFractionRemaining();
		}
		else
		{
			_baseAlpha = Mathx.MoveToward(_baseAlpha, 0f, App.Clock.DeltaTime);
			targetTimeRemainingT = 0f;
		}
		bool wasActive = SelfActive;
		SelfActive = _baseAlpha > 0f;
		if (SelfActive)
		{
			RenderSettings.ColorScale = new Color(1f, 1f, 1f, _baseAlpha * (1f - _mode.Game.MapDisplayFactor));
			float a = 1f + Mathx.Wave(App.Clock.Time, 1f) * 0.75f;
			_bright.RenderSettings.ColorScale = new Color(1f, 1f, 1f, a);
			if (!wasActive)
			{
				Animator.TweenScaleFrom(new Vector2(2f), 0.5f, Mathx.EaseIn);
				App.Audio.Play(_mode.Rules.Wanted.WantedAlertSound, AudioGroups.Interface);
				_timeRemainingT = targetTimeRemainingT;
			}
			else
			{
				_timeRemainingT = Mathx.MoveToward(_timeRemainingT, targetTimeRemainingT, (float)App.Clock.DeltaTime * 2f);
			}
			if (_timeRemainingT < 1f)
			{
				Rect brightClipper = _bright.ScreenRect;
				brightClipper.Width *= _timeRemainingT;
				_bright.RenderSettings.Clipper = brightClipper;
				Rect dimClipper = _dim.ScreenRect;
				dimClipper.Left = Mathx.Lerp(dimClipper.Left, dimClipper.Right, _timeRemainingT);
				_dim.RenderSettings.Clipper = dimClipper;
				_dim.SelfActive = true;
			}
			else
			{
				_bright.RenderSettings.Clipper = null;
				_dim.SelfActive = false;
			}
		}
	}
}
