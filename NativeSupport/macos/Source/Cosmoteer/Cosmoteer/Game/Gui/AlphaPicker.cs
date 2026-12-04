using System;
using Cosmoteer.Input;
using Cosmoteer.Simulation;
using Halfling;
using Halfling.Geometry;
using Halfling.Graphics;
using Halfling.Gui;
using Halfling.Gui.Components.Graphics;
using Halfling.Gui.Components.Input;

namespace Cosmoteer.Game.Gui;

/// <summary>
/// Allows the player to pick an alpha value by selecting it on a vertical bar.
/// </summary>
internal class AlphaPicker : StaticWidget
{
	private float _initAlpha;

	/// <summary>
	/// Gets the GameRoot that owns this AlphaPicker.
	/// </summary>
	private GameRoot Game { get; }

	/// <summary>
	/// Gets the current game simulation.
	/// </summary>
	public SimRoot Sim => Game.Sim;

	/// <summary>
	/// Gets or sets the current alpha value selection in the range of [0,1].
	/// </summary>
	public float Alpha
	{
		get;
		set
		{
			if (value < 0f || value > 1f)
			{
				throw new ArgumentOutOfRangeException("value");
			}
			field = value;
		}
	}

	/// <summary>
	/// Gets or sets the range of Alpha values that the user can pick.
	/// </summary>
	public Range<float> AlphaRange { get; set; } = new Range<float>(0f, 1f);

	/// <summary>
	/// Invoked when the user has started changing the alpha.
	/// </summary>
	public event EventHandler<AlphaEventArgs>? AlphaChangeStarted;

	/// <summary>
	/// Invoked every time the alpha value has been tweaked by the user, even if they haven't committed to an alpha yet.
	/// Setting the Alpha property will not invoke this event.
	/// </summary>
	public event EventHandler<AlphaEventArgs>? AlphaChanged;

	/// <summary>
	/// Invoked when the user has released the mouse button to commit an alpha change.
	/// </summary>
	public event EventHandler<AlphaEventArgs>? AlphaChangeCommitted;

	/// <summary>
	/// Creates a new AlphaPicker.
	/// </summary>
	public AlphaPicker(GameRoot game, float alpha)
	{
		if (game == null)
		{
			throw new ArgumentNullException("game");
		}
		Game = game;
		Alpha = alpha;
		Components.Add(new WidgetDelegatedRenderer(OnRender, NineSlice));
		RegisterMouseButtonPressed(Inputs.General.UIClick, OnMousePressed);
	}

	/// <summary>
	/// Called when the alpha picker is being rendered.
	/// </summary>
	private void OnRender(GraphicsManager gfx, IntRect pixelRect, Rect uiScreenRect, Color colorScale)
	{
		Quad q = new Quad(uiScreenRect);
		q.V1.Color = (q.V2.Color = (Color.White - new Color(AlphaRange.Max, AlphaRange.Max, AlphaRange.Max, 0f)) * colorScale);
		q.V3.Color = (q.V4.Color = (Color.White - new Color(AlphaRange.Min, AlphaRange.Min, AlphaRange.Min, 0f)) * colorScale);
		gfx.SetToMaterial(null);
		gfx.Draw(in q);
		float selX = uiScreenRect.Center.X;
		float selY = Mathx.Lerp(uiScreenRect.Bottom, uiScreenRect.Top, Mathx.InverseLerp(AlphaRange.Min, AlphaRange.Max, Alpha));
		Rect r = Rect.CenteredOn(new Vector2(selX, selY), new Vector2(uiScreenRect.Width + 4f, 4f));
		gfx.SetToMaterial(null);
		gfx.Draw<Quad>(new Quad(r, colorScale));
	}

	/// <summary>
	/// Called when the mouse button is pressed while over this widget.
	/// </summary>
	private void OnMousePressed(object? sender, InputButtonEventArgs e)
	{
		_initAlpha = Alpha;
		if (AlphaChangeStarted != null)
		{
			AlphaEventArgs aea = new AlphaEventArgs(_initAlpha, _initAlpha);
			AlphaChangeStarted(this, aea);
			_initAlpha = aea.InitAlpha;
		}
		AfterFrameInput += OnSelectingAlpha;
		Deactivated += OnSelectingAlpha;
		Sim.Camera.ViewController.DisablePanByMouse = true;
	}

	/// <summary>
	/// Called when the player is holding the left mouse button to select the alpha.
	/// </summary>
	private void OnSelectingAlpha(object? sender, EventArgs e)
	{
		if (!Inputs.General.UIClick || !IsActive)
		{
			Sim.Camera.ViewController.DisablePanByMouse = false;
			AlphaChangeCommitted?.Invoke(this, new AlphaEventArgs(_initAlpha, Alpha));
			AfterFrameInput -= OnSelectingAlpha;
			Deactivated -= OnSelectingAlpha;
			return;
		}
		Rect r = NineSlice.InnerScreenRect;
		float a = Alpha;
		Alpha = Mathx.Lerp(AlphaRange.Min, AlphaRange.Max, Mathx.InverseLerp(r.Bottom, r.Top, Root.UIMouseLocation.Y));
		if (!a.Equals(Alpha) && AlphaChanged != null)
		{
			AlphaEventArgs aea = new AlphaEventArgs(_initAlpha, Alpha);
			AlphaChanged(this, aea);
			_initAlpha = aea.InitAlpha;
		}
	}
}
