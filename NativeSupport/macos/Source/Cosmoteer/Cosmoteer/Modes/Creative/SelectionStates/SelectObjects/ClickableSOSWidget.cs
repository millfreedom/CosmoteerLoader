using Cosmoteer.Simulation;
using Halfling.Geometry;

namespace Cosmoteer.Modes.Creative.SelectionStates.SelectObjects;

/// <summary>
/// The base class for SelectObjectsState widgets that can be clicked to perform an action.
/// </summary>
internal abstract class ClickableSOSWidget<TObj> : SOSWidget<TObj> where TObj : ISelectableSimObject
{
	/// <summary>
	/// Initializes a new ClickableSOSWidget.
	/// </summary>
	protected ClickableSOSWidget(SelectObjectsState state, SOSWidgetRules rules, TObj obj)
		: base(state, rules, obj)
	{
	}

	/// <summary>
	/// Handles player input.
	/// </summary>
	/// <returns>Whether this widget reacted to player input.</returns>
	public override bool Input(float pixelToWorldScale, Vector2 worldMouseLoc, bool alreadyReacted)
	{
		bool wasDown = _isMouseDown;
		bool ret = base.Input(pixelToWorldScale, worldMouseLoc, alreadyReacted);
		if (wasDown && !_isMouseDown && _isMouseOver)
		{
			OnClicked();
		}
		return ret;
	}

	/// <summary>
	/// Called when this widget is clicked by the player.
	/// </summary>
	protected abstract void OnClicked();
}
