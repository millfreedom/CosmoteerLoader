using System;
using Halfling;
using Halfling.Geometry;
using Halfling.Graphics;
using Halfling.Gui;
using Halfling.Gui.Components;

namespace Cosmoteer.Game.Gui;

/// <summary>
/// A widget component that automatically fades in/out depending on a lerp value.
/// </summary>
internal class WidgetFader : WidgetComponent
{
	private readonly Func<float> _getLerpValue;

	/// <summary>
	/// Gets or sets whether this WidgetFader will control the active state of the attached widget.
	/// </summary>
	public bool ControlActiveState { get; set; } = true;

	/// <summary>
	/// Gets or sets whether this WidgetFader will control the opacity of the attached widget.
	/// </summary>
	public bool ControlOpacity { get; set; } = true;

	/// <summary>
	/// Gets or sets the offset that will be applied to the widget as it fades out.
	/// </summary>
	public Vector2 FadeOutOffset { get; set; }

	/// <summary>
	/// Creates a new WidgetFader component.
	/// </summary>
	public WidgetFader(Func<float> getLerpValue)
	{
		if (getLerpValue == null)
		{
			throw new ArgumentNullException("getLerpValue");
		}
		_getLerpValue = getLerpValue;
	}

	/// <summary>
	/// Called when this WidgetComponent has been attached to a Widget.
	/// This method will be called before events are fired.
	/// </summary>
	protected override void OnComponentAttached(Widget widget)
	{
		widget.BeforeFrameInput += OnBeforeInput;
	}

	/// <summary>
	/// Called when this WidgetComponent is about to be detached from a Widget.
	/// This method will be called after events are fired.
	/// </summary>
	protected override void OnComponentDetaching(Widget widget)
	{
		widget.BeforeFrameInput -= OnBeforeInput;
	}

	/// <summary>
	/// Called every frame before input to update the state of the attached widget.
	/// </summary>
	private void OnBeforeInput(object? sender, EventArgs e)
	{
		float t = _getLerpValue();
		if (ControlActiveState)
		{
			Widget.SelfActive = t > 0f;
		}
		if (ControlOpacity)
		{
			Widget.RenderSettings.ColorScale = new Color(1f, 1f, 1f, Mathx.Pow(t, 10f));
		}
		if (FadeOutOffset != Vector2.Zero)
		{
			Widget.RenderSettings.LocationOffset = FadeOutOffset * (1f - t);
		}
	}

	/// <summary>
	/// Returns a new WidgetFader that shows the attached widget when the galaxy map is displayed.
	/// </summary>
	public static WidgetFader ShowWhenMapDisplayed(GameRoot game, bool controlActiveState = true, bool controlOpacity = true, Vector2 fadeOutOffset = default(Vector2), Func<float>? lerpValueFactor = null)
	{
		if (game == null)
		{
			throw new ArgumentNullException("game");
		}
		return new WidgetFader(() => game.MapDisplayFactor * (lerpValueFactor?.Invoke() ?? 1f))
		{
			ControlActiveState = controlActiveState,
			ControlOpacity = controlOpacity,
			FadeOutOffset = fadeOutOffset
		};
	}

	/// <summary>
	/// Returns a new WidgetFader that shows the attached widget when the galaxy map is hidden.
	/// </summary>
	public static WidgetFader ShowWhenMapHidden(GameRoot game, bool controlActiveState = true, bool controlOpacity = true, Vector2 fadeOutOffset = default(Vector2), Func<float>? lerpValueFactor = null)
	{
		if (game == null)
		{
			throw new ArgumentNullException("game");
		}
		return new WidgetFader(() => (1f - game.MapDisplayFactor) * (lerpValueFactor?.Invoke() ?? 1f))
		{
			ControlActiveState = controlActiveState,
			ControlOpacity = controlOpacity,
			FadeOutOffset = fadeOutOffset
		};
	}
}
