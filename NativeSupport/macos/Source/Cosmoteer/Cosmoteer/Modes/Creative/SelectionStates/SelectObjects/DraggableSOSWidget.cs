using Cosmoteer.Input;
using Cosmoteer.Simulation;
using Halfling.Geometry;

namespace Cosmoteer.Modes.Creative.SelectionStates.SelectObjects;

/// <summary>
/// The base class for SelectObjectsState widgets that can be dragged to adjust the object.
/// </summary>
internal abstract class DraggableSOSWidget<TObj> : SOSWidget<TObj> where TObj : ISelectableSimObject
{
	private Vector2? _startWorldMouseLoc;

	/// <summary>
	/// Initializes a new DraggableSOSWidget.
	/// </summary>
	protected DraggableSOSWidget(SelectObjectsState state, SOSWidgetRules rules, TObj obj)
		: base(state, rules, obj)
	{
	}

	/// <summary>
	/// Handles player input.
	/// </summary>
	/// <returns>Whether this widget reacted to player input.</returns>
	public override bool Input(float pixelToWorldScale, Vector2 worldMouseLoc, bool alreadyReacted)
	{
		bool ret = base.Input(pixelToWorldScale, worldMouseLoc, alreadyReacted);
		if (_isMouseDown)
		{
			if (Inputs.General.UIClick.WasPressed)
			{
				_startWorldMouseLoc = worldMouseLoc;
				OnStartDragging(worldMouseLoc);
			}
			else if (_startWorldMouseLoc.HasValue)
			{
				OnDragging(_startWorldMouseLoc.Value, worldMouseLoc);
			}
		}
		else if (_startWorldMouseLoc.HasValue && !Inputs.General.UIClick)
		{
			OnEndDragging(_startWorldMouseLoc.Value, worldMouseLoc);
			_startWorldMouseLoc = null;
		}
		return ret;
	}

	/// <summary>
	/// Draws this widget's underlays to the screen.
	/// </summary>
	public override void DrawUnderlays(float pixelToWorldScale, Vector2 worldMouseLoc)
	{
		base.DrawUnderlays(pixelToWorldScale, worldMouseLoc);
		if (_startWorldMouseLoc.HasValue)
		{
			DrawDragUnderlay(pixelToWorldScale, _startWorldMouseLoc.Value, worldMouseLoc);
		}
	}

	/// <summary>
	/// Called when the player starts dragging this widget.
	/// </summary>
	protected virtual void OnStartDragging(Vector2 worldMouseLoc)
	{
	}

	/// <summary>
	/// Called when the player is dragging this widget.
	/// </summary>
	protected virtual void OnDragging(Vector2 startWorldMouseLoc, Vector2 curWorldMouseLoc)
	{
	}

	/// <summary>
	/// Called when the player stop dragging this widget.
	/// </summary>
	protected virtual void OnEndDragging(Vector2 startWorldMouseLoc, Vector2 curWorldMouseLoc)
	{
	}

	/// <summary>
	/// Draws an underlay the represents where the object will end up while dragging. (Useful for lag-delayed situations.)
	/// </summary>
	protected virtual void DrawDragUnderlay(float pixelToWorldScale, Vector2 startWorldMouseLoc, Vector2 curWorldMouseLoc)
	{
	}
}
