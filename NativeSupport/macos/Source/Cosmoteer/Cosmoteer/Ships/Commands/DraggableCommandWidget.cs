using Cosmoteer.Input;
using Halfling;
using Halfling.Geometry;
using Halfling.Timing;

namespace Cosmoteer.Ships.Commands;

/// <summary>
/// The base class for command widgets that can be dragged to adjust the command.
/// </summary>
internal abstract class DraggableCommandWidget : CommandWidget
{
	private Vector2 _startWorldMouseLoc;

	/// <summary>
	/// Initializes a new DraggableCommandWidget.
	/// </summary>
	protected DraggableCommandWidget(CommandWidgetRules rules, Command command)
		: base(rules, command)
	{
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
	public override bool Input(float pixelToWorldScale, Vector2 origin, Vector2 worldMouseLoc, ref Command? replacementCommand, bool alreadyReacted)
	{
		bool wasDown = IsMouseDown;
		bool ret = base.Input(pixelToWorldScale, origin, worldMouseLoc, ref replacementCommand, alreadyReacted);
		if (IsMouseDown)
		{
			if (Inputs.General.UIClick.WasPressed)
			{
				Command.AdjustmentCommand = Command.Clone(Command.Ship.Commands.AllocLocalCommandID());
				_startWorldMouseLoc = worldMouseLoc;
				OnStartDragging(origin, worldMouseLoc);
			}
			else if (Command.AdjustmentCommand != null)
			{
				OnDragging(origin, _startWorldMouseLoc, worldMouseLoc);
				Command adjustmentCommand = Command.AdjustmentCommand;
				Time? adjustingSince = adjustmentCommand.AdjustingSince;
				Time valueOrDefault = adjustingSince.GetValueOrDefault();
				if (!adjustingSince.HasValue)
				{
					valueOrDefault = App.Clock.Time;
					Time? adjustingSince2 = valueOrDefault;
					adjustmentCommand.AdjustingSince = adjustingSince2;
				}
			}
		}
		else if (wasDown && !IsMouseDown && Command.AdjustmentCommand != null)
		{
			OnEndDragging(origin, _startWorldMouseLoc, worldMouseLoc);
			replacementCommand = Command.AdjustmentCommand;
			Command.AdjustmentCommand = null;
		}
		return ret;
	}

	/// <summary>
	/// Called when the player starts dragging this widget.
	/// </summary>
	protected virtual void OnStartDragging(Vector2 origin, Vector2 worldMouseLoc)
	{
	}

	/// <summary>
	/// Called when the player is dragging this widget.
	/// </summary>
	protected virtual void OnDragging(Vector2 origin, Vector2 startWorldMouseLoc, Vector2 curWorldMouseLoc)
	{
	}

	/// <summary>
	/// Called when the player stop dragging this widget.
	/// </summary>
	protected virtual void OnEndDragging(Vector2 origin, Vector2 startWorldMouseLoc, Vector2 curWorldMouseLoc)
	{
	}
}
