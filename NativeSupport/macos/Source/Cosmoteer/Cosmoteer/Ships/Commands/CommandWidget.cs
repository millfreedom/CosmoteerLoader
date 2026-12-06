using System;
using Cosmoteer.Input;
using Halfling;
using Halfling.Geometry;
using Halfling.Graphics;
using Halfling.Gui;

namespace Cosmoteer.Ships.Commands;

/// <summary>
/// The base class for widgets attached to commands that allow the player to manipulate the command.
/// </summary>
internal abstract class CommandWidget
{
	/// <summary>
	/// Gets the rules governing this command widget.
	/// </summary>
	public CommandWidgetRules Rules { get; }

	/// <summary>
	/// Gets the Command that this widget adjusts.
	/// </summary>
	public Command Command { get; }

	/// <summary>
	/// Gets whether the mouse cursor is currently over this widget.
	/// </summary>
	public bool IsMouseOver { get; private set; }

	/// <summary>
	/// Gets whether the mouse cursor is currently being pressed while over this widget.
	/// </summary>
	public bool IsMouseDown { get; private set; }

	/// <summary>
	/// Creates a new command widget.
	/// </summary>
	protected CommandWidget(CommandWidgetRules rules, Command command)
	{
		if (rules == null)
		{
			throw new ArgumentNullException("rules");
		}
		if (command == null)
		{
			throw new ArgumentNullException("command");
		}
		Rules = rules;
		Command = command;
	}

	/// <summary>
	/// Returns whether this command widget should be displayed.
	/// </summary>
	public virtual bool ShouldShowWidget(bool widgetMode)
	{
		return widgetMode;
	}

	/// <summary>
	/// Handles player input.
	/// </summary>
	/// <param name="replacementCommand">
	/// The current command will be passed in.
	/// If changed from the current command, that command will be replaced with the new command.
	/// If changed to null, the current command will be removed.
	/// </param>
	/// <returns>Whether this widget reacted to player input.</returns>
	public virtual bool Input(float pixelToWorldScale, Vector2 origin, Vector2 worldMouseLoc, ref Command? replacementCommand, bool alreadyReacted)
	{
		if (alreadyReacted || (bool)Inputs.Game.Command || Inputs.Game.Command.WasReleased)
		{
			IsMouseOver = false;
			IsMouseDown = false;
			return false;
		}
		RotRect rr = GetRect(GetSprite().Size, pixelToWorldScale, origin);
		IsMouseOver = rr.Contains(in worldMouseLoc) && !Inputs.General.UIClick && (!Inputs.General.UIClick.WasReleased || IsMouseDown);
		IsMouseDown = ((bool)Inputs.General.UIClick && IsMouseDown) || (Inputs.General.UIClick.WasPressed && rr.Contains(in worldMouseLoc));
		if (!IsMouseOver)
		{
			return IsMouseDown;
		}
		return true;
	}

	/// <summary>
	/// Draws this command widget to the screen.
	/// </summary>
	public void Draw(float pixelToWorldScale, Vector2 origin)
	{
		ISprite sprite = GetSprite();
		RotRect rr = GetRect(sprite.Size, pixelToWorldScale, origin);
		Color c = sprite.VertexColor * GetColorFactor();
		App.Graphics.SetToMaterial(sprite);
		App.Graphics.Draw<Quad>(new Quad(rr, c, sprite.UVRect));
	}

	/// <summary>
	/// Resets the state of this CommandWidget.
	/// </summary>
	public virtual void Reset()
	{
		IsMouseOver = false;
		IsMouseDown = false;
	}

	/// <summary>
	/// Returns the factor by which this CommandWidgets should be colored.
	/// </summary>
	protected virtual Color GetColorFactor()
	{
		return Color.White;
	}

	/// <summary>
	/// Gets the sprite depending on the current input state.
	/// </summary>
	private ISprite GetSprite()
	{
		if (IsMouseDown)
		{
			return Rules.StateDownSprite;
		}
		if (IsMouseOver)
		{
			return Rules.StateOverSprite;
		}
		return Rules.StateNoneSprite;
	}

	/// <summary>
	/// Returns the unrotated rectangle for the widget sprite.
	/// </summary>
	private RotRect GetRect(Vector2 size, float pixelToWorldScale, Vector2 origin)
	{
		size *= pixelToWorldScale * GuiRoot.GlobalUIScale;
		float rotation = GetWorldRotation(origin);
		Vector2 pixelOffset = Rules.PixelOffset;
		if (Rules.MaxWorldSize != Vector2.Zero)
		{
			Vector2 oldSize = size;
			size.X = Mathx.Min(size.X, Rules.MaxWorldSize.X);
			size.Y = Mathx.Min(size.Y, Rules.MaxWorldSize.Y);
			pixelOffset.X *= size.X / oldSize.X;
			pixelOffset.Y *= size.Y / oldSize.Y;
		}
		if (Rules.MaxShipRelativeSize != Vector2.Zero)
		{
			Vector2 oldSize2 = size;
			size.X = Mathx.Min(size.X, Rules.MaxShipRelativeSize.X * Command.Ship.WorldBoundingRadius * 2f);
			size.Y = Mathx.Min(size.Y, Rules.MaxShipRelativeSize.Y * Command.Ship.WorldBoundingRadius * 2f);
			pixelOffset.X *= size.X / oldSize2.X;
			pixelOffset.Y *= size.Y / oldSize2.Y;
		}
		Vector2 offset = pixelOffset.RotateAroundOrigin(rotation) * pixelToWorldScale * GuiRoot.GlobalUIScale;
		Rect r = new Rect(in Vector2.Zero, in size);
		r.Center = GetWorldLocation(origin) + offset;
		return r.RotateAroundCenter(GetWorldRotation(origin));
	}

	/// <summary>
	/// Returns the world-relative location of this command widget.
	/// </summary>
	protected abstract Vector2 GetWorldLocation(Vector2 origin);

	/// <summary>
	/// Returns the world-relative rotation of this command widget.
	/// </summary>
	protected abstract Direction GetWorldRotation(Vector2 origin);
}
