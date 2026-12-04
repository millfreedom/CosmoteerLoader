using System;
using Cosmoteer.Modes.Creative.MPInputs;
using Cosmoteer.Simulation;
using Halfling.Geometry;

namespace Cosmoteer.Modes.Creative.SelectionStates.SelectObjects;

/// <summary>
/// A widget that allows the player to rotate a SimObject.
/// </summary>
internal class SOSRotatorWidget : DraggableSOSWidget<ITransformableSimObject>
{
	private readonly Direction _objRelativeDir;

	private Direction _objDragStartRot;

	/// <summary>
	/// Creates a new SOSRotatorWidget.
	/// </summary>
	public SOSRotatorWidget(SelectObjectsState state, SOSWidgetRules rules, ITransformableSimObject obj, Direction objRelativeDir)
		: base(state, rules, obj)
	{
		if (obj == null)
		{
			throw new ArgumentNullException("obj");
		}
		_objRelativeDir = objRelativeDir;
	}

	/// <summary>
	/// Returns the world-relative location of this widget.
	/// </summary>
	protected override Vector2 GetWorldLocation()
	{
		RotRect rr = _state.GetSelectionRect(_obj);
		Vector2 centerOffset = new Vector2(rr.Width + rr.Height, 0f).RotateAroundOrigin(GetWorldRotation());
		return rr.ClampPoint(rr.Center + centerOffset);
	}

	/// <summary>
	/// Returns the world-relative rotation of this widget.
	/// </summary>
	protected override Direction GetWorldRotation()
	{
		return _objRelativeDir + (float)_obj.WorldRotation;
	}

	/// <summary>
	/// Called when the player starts dragging this widget.
	/// </summary>
	protected override void OnStartDragging(Vector2 worldMouseLoc)
	{
		_objDragStartRot = _obj.WorldRotation;
	}

	/// <summary>
	/// Called when the player is dragging this widget.
	/// </summary>
	protected override void OnDragging(Vector2 startWorldMouseLoc, Vector2 curWorldMouseLoc)
	{
		Direction newRot = GetDragRotation(startWorldMouseLoc, curWorldMouseLoc);
		SimObject sobj = (SimObject)_obj;
		sobj.Game.NetManager.EnqueueInput(new MPTransformObjectsInput(sobj, _obj.WorldCenter, newRot, _obj.WorldScale));
	}

	/// <summary>
	/// Draws an underlay the represents where the object will end up while dragging. (Useful for lag-delayed situations.)
	/// </summary>
	protected override void DrawDragUnderlay(float pixelToWorldScale, Vector2 startWorldMouseLoc, Vector2 curWorldMouseLoc)
	{
		Direction newRot = GetDragRotation(startWorldMouseLoc, curWorldMouseLoc);
		_obj.DrawGhost(_obj.WorldCenter, newRot, _obj.WorldScale, GameApp.Rules.CreativeMode.Gui.ObjectGhostColor);
	}

	/// <summary>
	/// Gets the rotation that the object should be at while dragging.
	/// </summary>
	private Direction GetDragRotation(Vector2 startWorldMouseLoc, Vector2 curWorldMouseLoc)
	{
		Direction dirToStartLoc = _obj.WorldCenter.DirectionTo(in startWorldMouseLoc);
		Direction dirToCurLoc = _obj.WorldCenter.DirectionTo(in curWorldMouseLoc);
		return _objDragStartRot + dirToStartLoc.AngleTo(dirToCurLoc);
	}
}
