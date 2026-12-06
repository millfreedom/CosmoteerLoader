using System;
using Cosmoteer.Game;
using Cosmoteer.Input;
using Cosmoteer.Simulation;
using Halfling;
using Halfling.Geometry;
using Halfling.Graphics;
using Halfling.Gui;

namespace Cosmoteer.Modes.Creative.SelectionStates.SelectObjects;

/// <summary>
/// The base class for SelectObjectsState widgets that allow the player to manipulate a SimObject.
/// </summary>
internal abstract class SOSWidget<TObj> : ISOSWidget where TObj : ISelectableSimObject
{
	protected readonly SelectObjectsState _state;

	protected readonly SOSWidgetRules _rules;

	protected readonly TObj _obj;

	protected bool _isMouseOver;

	protected bool _isMouseDown;

	/// <summary>
	/// Gets the GameRoot.
	/// </summary>
	public GameRoot Game => _state.Game;

	/// <summary>
	/// Gets the current SimRoot.
	/// </summary>
	public SimRoot Sim => _state.Sim;

	/// <summary>
	/// Initializes a new SOSWidget for the specified object.
	/// </summary>
	protected SOSWidget(SelectObjectsState state, SOSWidgetRules rules, TObj obj)
	{
		if (state == null)
		{
			throw new ArgumentNullException("state");
		}
		if (rules == null)
		{
			throw new ArgumentNullException("rules");
		}
		if (obj == null)
		{
			throw new ArgumentNullException("obj");
		}
		_state = state;
		_rules = rules;
		_obj = obj;
	}

	/// <summary>
	/// Handles player input.
	/// </summary>
	/// <returns>Whether this widget reacted to player input.</returns>
	public virtual bool Input(float pixelToWorldScale, Vector2 worldMouseLoc, bool alreadyReacted)
	{
		if (alreadyReacted || (bool)Inputs.Game.Command || Inputs.Game.Command.WasReleased)
		{
			_isMouseOver = false;
			_isMouseDown = false;
			return false;
		}
		RotRect rr = GetRect(GetSprite().Size, pixelToWorldScale);
		_isMouseOver = rr.Contains(in worldMouseLoc) && !Inputs.General.UIClick;
		_isMouseDown = ((bool)Inputs.General.UIClick && _isMouseDown) || (Inputs.General.UIClick.WasPressed && rr.Contains(in worldMouseLoc));
		if (!_isMouseOver)
		{
			return _isMouseDown;
		}
		return true;
	}

	/// <summary>
	/// Draws this widget's underlays to the screen.
	/// </summary>
	public virtual void DrawUnderlays(float pixelToWorldScale, Vector2 worldMouseLoc)
	{
	}

	/// <summary>
	/// Draws this widget's overlays to the screen.
	/// </summary>
	public virtual void DrawOverlays(float pixelToWorldScale, Vector2 worldMouseLoc)
	{
		ISprite sprite = GetSprite();
		RotRect rr = GetRect(sprite.Size, pixelToWorldScale);
		App.Graphics.SetToMaterial(sprite);
		App.Graphics.Draw<Quad>(new Quad(rr, sprite));
	}

	/// <summary>
	/// Gets the sprite depending on the current input state.
	/// </summary>
	private ISprite GetSprite()
	{
		if (_isMouseDown)
		{
			return _rules.StateDownSprite;
		}
		if (_isMouseOver)
		{
			return _rules.StateOverSprite;
		}
		return _rules.StateNoneSprite;
	}

	/// <summary>
	/// Returns the unrotated rectangle for the widget sprite.
	/// </summary>
	private RotRect GetRect(Vector2 size, float pixelToWorldScale)
	{
		size *= pixelToWorldScale * GuiRoot.GlobalUIScale;
		float rotation = GetWorldRotation();
		Vector2 pixelOffset = _rules.PixelOffset;
		if (_rules.MaxWorldSize != Vector2.Zero)
		{
			Vector2 oldSize = size;
			size.X = Mathx.Min(size.X, _rules.MaxWorldSize.X);
			size.Y = Mathx.Min(size.Y, _rules.MaxWorldSize.Y);
			pixelOffset.X *= size.X / oldSize.X;
			pixelOffset.Y *= size.Y / oldSize.Y;
		}
		if (_rules.MaxObjectRelativeSize != Vector2.Zero)
		{
			Vector2 oldSize2 = size;
			RotRect rr = _state.GetSelectionRect(_obj);
			float minRectDim = Mathx.Min(rr.Width, rr.Height);
			size.X = Mathx.Min(size.X, _rules.MaxObjectRelativeSize.X * minRectDim);
			size.Y = Mathx.Min(size.Y, _rules.MaxObjectRelativeSize.Y * minRectDim);
			pixelOffset.X *= size.X / oldSize2.X;
			pixelOffset.Y *= size.Y / oldSize2.Y;
		}
		Vector2 offset = pixelOffset.RotateAroundOrigin(rotation) * pixelToWorldScale * GuiRoot.GlobalUIScale;
		Rect r = new Rect(in Vector2.Zero, in size);
		r.Center = GetWorldLocation() + offset;
		return r.RotateAroundCenter(GetWorldRotation());
	}

	/// <summary>
	/// Returns the world-relative location of this widget.
	/// </summary>
	protected abstract Vector2 GetWorldLocation();

	/// <summary>
	/// Returns the world-relative rotation of this widget.
	/// </summary>
	protected abstract Direction GetWorldRotation();
}
