using Cosmoteer.Modes.Creative.MPInputs;
using Cosmoteer.Simulation;
using Halfling.Geometry;

namespace Cosmoteer.Modes.Creative.SelectionStates.SelectObjects;

/// <summary>
/// A widget that allows the player to move a SimObject.
/// </summary>
internal class SOSMoverWidget : DraggableSOSWidget<ITransformableSimObject>
{
	private Vector2 _objDragStartCenter;

	/// <summary>
	/// Creates a new SOSMoverWidget.
	/// </summary>
	public SOSMoverWidget(SelectObjectsState state, SOSWidgetRules rules, ITransformableSimObject obj)
		: base(state, rules, obj)
	{
	}

	/// <summary>
	/// Returns the world-relative location of this widget.
	/// </summary>
	protected override Vector2 GetWorldLocation()
	{
		return _state.GetSelectionRect(_obj).Center;
	}

	/// <summary>
	/// Returns the world-relative rotation of this widget.
	/// </summary>
	protected override Direction GetWorldRotation()
	{
		return Direction.Zero;
	}

	/// <summary>
	/// Called when the player starts dragging this widget.
	/// </summary>
	protected override void OnStartDragging(Vector2 worldMouseLoc)
	{
		_objDragStartCenter = _obj.WorldCenter;
	}

	/// <summary>
	/// Called when the player is dragging this widget.
	/// </summary>
	protected override void OnDragging(Vector2 startWorldMouseLoc, Vector2 curWorldMouseLoc)
	{
		Vector2 diff = curWorldMouseLoc - startWorldMouseLoc;
		Vector2 newCenter = _objDragStartCenter + diff;
		SimObject sobj = (SimObject)_obj;
		sobj.Game.NetManager.EnqueueInput(new MPTransformObjectsInput(sobj, newCenter, _obj.WorldRotation, _obj.WorldScale));
	}

	/// <summary>
	/// Draws an underlay the represents where the object will end up while dragging. (Useful for lag-delayed situations.)
	/// </summary>
	protected override void DrawDragUnderlay(float pixelToWorldScale, Vector2 startWorldMouseLoc, Vector2 curWorldMouseLoc)
	{
		Vector2 diff = curWorldMouseLoc - startWorldMouseLoc;
		Vector2 newCenter = _objDragStartCenter + diff;
		_obj.DrawGhost(newCenter, _obj.WorldRotation, _obj.WorldScale, GameApp.Rules.CreativeMode.Gui.ObjectGhostColor);
	}
}
