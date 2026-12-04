using System;
using Cosmoteer.Modes.Creative.MPInputs;
using Cosmoteer.Simulation;
using Halfling;
using Halfling.Geometry;

namespace Cosmoteer.Modes.Creative.SelectionStates.SelectObjects;

/// <summary>
/// A widget that allows the player to scale a SimObject.
/// </summary>
internal class SOSScalerWidget : DraggableSOSWidget<ITransformableSimObject>
{
	private readonly Direction _objRelativeDir;

	private float _objDragStartScale;

	/// <summary>
	/// Creates a new SOSScalerWidget.
	/// </summary>
	public SOSScalerWidget(SelectObjectsState state, SOSWidgetRules rules, ITransformableSimObject obj, Direction objRelativeDir)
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
		Vector2 centerOffset = new Vector2(rr.Width + rr.Height, 0f).RotateAroundOrigin(_objRelativeDir + (float)_obj.WorldRotation);
		return rr.ClampPoint(rr.Center + centerOffset);
	}

	/// <summary>
	/// Returns the world-relative rotation of this widget.
	/// </summary>
	protected override Direction GetWorldRotation()
	{
		return _objRelativeDir + (float)_obj.WorldRotation - Angle.FromDegrees(45f);
	}

	/// <summary>
	/// Called when the player starts dragging this widget.
	/// </summary>
	protected override void OnStartDragging(Vector2 worldMouseLoc)
	{
		_objDragStartScale = _obj.WorldScale;
	}

	/// <summary>
	/// Called when the player is dragging this widget.
	/// </summary>
	protected override void OnDragging(Vector2 startWorldMouseLoc, Vector2 curWorldMouseLoc)
	{
		float newScale = GetDragScale(startWorldMouseLoc, curWorldMouseLoc);
		SimObject sobj = (SimObject)_obj;
		sobj.Game.NetManager.EnqueueInput(new MPTransformObjectsInput(sobj, _obj.WorldCenter, _obj.WorldRotation, newScale));
	}

	/// <summary>
	/// Draws an underlay the represents where the object will end up while dragging. (Useful for lag-delayed situations.)
	/// </summary>
	protected override void DrawDragUnderlay(float pixelToWorldScale, Vector2 startWorldMouseLoc, Vector2 curWorldMouseLoc)
	{
		float newScale = GetDragScale(startWorldMouseLoc, curWorldMouseLoc);
		newScale = Mathx.Clamp(newScale, _obj.MinWorldScale, _obj.MaxWorldScale);
		_obj.DrawGhost(_obj.WorldCenter, _obj.WorldRotation, newScale, GameApp.Rules.CreativeMode.Gui.ObjectGhostColor);
	}

	/// <summary>
	/// Gets the scale that the object should be at while dragging.
	/// </summary>
	private float GetDragScale(Vector2 startWorldMouseLoc, Vector2 curWorldMouseLoc)
	{
		float distToStartLoc = _obj.WorldCenter.DistanceTo(in startWorldMouseLoc);
		float distToCurLoc = _obj.WorldCenter.DistanceTo(in curWorldMouseLoc);
		return _objDragStartScale * (distToCurLoc / distToStartLoc);
	}
}
