using System;
using Halfling.Windows;

namespace Halfling.Application;

/// <summary>
/// Exposes a standard set of methods called by the controller.
/// </summary>
public interface IAppState
{
	/// <summary>
	/// Gets whether this state should be held "in limbo", meaning it has been popped by the application but continues to render, update, and handle input.
	/// This is primarily used for "animating off" states after they have been popped.
	/// </summary>
	bool KeepInLimbo { get; }

	/// <summary>
	/// Gets whether this state should always be updated even when it's not the top state on the stack and isn't explicitly updated by its parent state.
	/// This is primarily used to keep gameplay logic running even when dialogs are displayed.
	/// </summary>
	bool AlwaysUpdate { get; }

	/// <summary>
	/// Called immediately when this state is pushed onto the stack.
	/// This will be called before the Director.PushState() method returns.
	/// </summary>
	void Pushed();

	/// <summary>
	/// Called immediately when this state is popped off of the stack.
	/// This will be called before the Director.PopState() method returns.
	/// </summary>
	void Popped();

	/// <summary>
	/// Called soon after this state is pushed onto the stack, sometime before the next input, update, or draw operation.
	/// </summary>
	void PushedDelayed();

	/// <summary>
	/// Called soon after this state is popped off of the stack, sometime before the next input, update, or draw operation.
	/// </summary>
	void PoppedDelayed();

	/// <summary>
	/// Called soon after this state becomes the top state in the stack, sometime before the next input, update, or draw operation.
	/// </summary>
	void ActivatedDelayed();

	/// <summary>
	/// Called soon after this state loses its top position in the stack, sometime before the next input, update, or draw operation.
	/// </summary>
	void DeactivatedDelayed();

	/// <summary>
	/// Called when the application should handle user input.
	/// </summary>
	/// <param name="inputParent">Invoke this delegate to call the parent state's Input method.</param>
	void Input(Action inputParent);

	/// <summary>
	/// Called when the application should draw itself to the screen.
	/// </summary>
	/// <param name="drawParent">Invoke this delegate to call the parent state's Draw method.</param>
	void Draw(Action drawParent);

	/// <summary>
	/// Called when the application should update its logic.
	/// </summary>
	/// <param name="updateParent">Invoke this delegate to call the parent state's Update method.</param>
	void Update(Action updateParent);

	/// <summary>
	/// Returns the cursor to display to the user, or null to use the default cursor.
	/// </summary>
	/// <param name="getParentCursor">Invoke this delegate to call the parent state's GetCursor method.</param>
	Cursor? GetCursor(Func<Cursor?> getParentCursor);

	/// <summary>
	/// Returns the additional debug text to be printed by the Director, or null to print no additional debug text.
	/// </summary>
	/// <param name="getParentDebugText">Invoke this delegate to call the parent state's GetDebugText method.</param>
	string? GetDebugText(Func<string?> getParentDebugText);
}
