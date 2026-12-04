using System;

namespace Halfling.Application;

/// <summary>
/// Defines a set of overridable methods called by the controller that, by default, invoke the parent state's equivalent method.
/// </summary>
public class TransparentAppState : AppState
{
	/// <summary>
	/// Called when the application should handle user input.
	/// </summary>
	/// <param name="inputParent">Invoke this delegate to call the parent state's Input method.</param>
	protected override void Input(Action inputParent)
	{
		inputParent();
	}

	/// <summary>
	/// Called when the application should draw itself to the screen.
	/// </summary>
	/// <param name="drawParent">Invoke this delegate to call the parent state's Draw method.</param>
	protected override void Draw(Action drawParent)
	{
		drawParent();
	}

	/// <summary>
	/// Called when the application should update its logic.
	/// </summary>
	/// <param name="updateParent">Invoke this delegate to call the parent state's Update method.</param>
	protected override void Update(Action updateParent)
	{
		updateParent();
	}

	/// <summary>
	/// Returns the additional debug text to be printed by the Director, or null to print no additional debug text.
	/// </summary>
	/// <param name="getParentDebugText">Invoke this delegate to call the parent state's GetDebugText method.</param>
	protected override string? GetDebugText(Func<string?> getParentDebugText)
	{
		return getParentDebugText();
	}
}
