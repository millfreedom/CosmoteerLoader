using Cosmoteer.Simulation;
using Halfling.Geometry;

namespace Cosmoteer.Modes.Creative.SelectionStates.SelectObjects;

/// <summary>
/// A widget that allows the player to click to configure a SimObject.
/// </summary>
internal class SOSConfigWidget : ClickableSOSWidget<IConfigurableSimObject>
{
	/// <summary>
	/// Creates a new SOSConfigWidget.
	/// </summary>
	public SOSConfigWidget(SelectObjectsState state, SOSWidgetRules rules, IConfigurableSimObject obj)
		: base(state, rules, obj)
	{
	}

	/// <summary>
	/// Returns the world-relative location of this widget.
	/// </summary>
	protected override Vector2 GetWorldLocation()
	{
		RotRect rr = _state.GetSelectionRect(_obj);
		Vector2 rayStart = rr.Center + new Vector2(0f, rr.Width + rr.Height);
		return new Ray(in rayStart, rr.Center).FindIntersection(in rr).Value.FindClosestPoint(in rayStart);
	}

	/// <summary>
	/// Returns the world-relative rotation of this widget.
	/// </summary>
	protected override Direction GetWorldRotation()
	{
		return Direction.Zero;
	}

	/// <summary>
	/// Called when this widget is clicked by the player.
	/// </summary>
	protected override void OnClicked()
	{
		_obj.ShowConfigWindow();
	}
}
