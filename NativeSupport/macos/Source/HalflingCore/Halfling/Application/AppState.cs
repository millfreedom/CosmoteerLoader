using System;
using Halfling.Windows;

namespace Halfling.Application;

/// <summary>
/// Defines a set of overridable methods called by the controller.
/// </summary>
public class AppState : IAppState
{
	/// <summary>
	/// Gets whether this state should be held "in limbo", meaning it has been popped by the application but continues to render, update, and handle input.
	/// This is primarily used for "animating off" states after they have been popped.
	/// </summary>
	bool IAppState.KeepInLimbo => KeepInLimbo();

	/// <summary>
	/// Gets whether this state should always be updated even when it's not the top state on the stack and isn't explicitly updated by its parent state.
	/// This is primarily used to keep gameplay logic running even when dialogs are displayed.
	/// </summary>
	bool IAppState.AlwaysUpdate => AlwaysUpdate();

	/// <summary>
	/// Called immediately when this state is pushed onto the stack.
	/// This will be called before the Director.PushState() method returns.
	/// </summary>
	void IAppState.Pushed()
	{
		Pushed();
	}

	/// <summary>
	/// Called immediately when this state is popped off of the stack.
	/// This will be called before the Director.PopState() method returns.
	/// </summary>
	void IAppState.Popped()
	{
		Popped();
	}

	/// <summary>
	/// Called soon after this state is pushed onto the stack, sometime before the next input, update, or draw operation.
	/// </summary>
	void IAppState.PushedDelayed()
	{
		PushedDelayed();
	}

	/// <summary>
	/// Called soon after this state is popped off of the stack, sometime before the next input, update, or draw operation.
	/// </summary>
	void IAppState.PoppedDelayed()
	{
		PoppedDelayed();
	}

	/// <summary>
	/// Called soon after this state becomes the top state in the stack, sometime before the next input, update, or draw operation.
	/// </summary>
	void IAppState.ActivatedDelayed()
	{
		ActivatedDelayed();
	}

	/// <summary>
	/// Called soon after this state loses its top position in the stack, sometime before the next input, update, or draw operation.
	/// </summary>
	void IAppState.DeactivatedDelayed()
	{
		DeactivatedDelayed();
	}

	/// <summary>
	/// Called when the application should handle user input.
	/// </summary>
	/// <param name="inputParent">Invoke this delegate to call the parent state's Input method.</param>
	void IAppState.Input(Action inputParent)
	{
		Input(inputParent);
	}

	/// <summary>
	/// Called when the application should draw itself to the screen.
	/// </summary>
	/// <param name="drawParent">Invoke this delegate to call the parent state's Draw method.</param>
	void IAppState.Draw(Action drawParent)
	{
		Draw(drawParent);
	}

	/// <summary>
	/// Called when the application should update its logic.
	/// </summary>
	/// <param name="updateParent">Invoke this delegate to call the parent state's Update method.</param>
	void IAppState.Update(Action updateParent)
	{
		Update(updateParent);
	}

	/// <summary>
	/// Returns the cursor to display to the user, or null to use the default cursor.
	/// </summary>
	/// <param name="getParentCursor">Invoke this delegate to call the parent state's GetCursor method.</param>
	Cursor? IAppState.GetCursor(Func<Cursor?> getParentCursor)
	{
		return GetCursor(getParentCursor);
	}

	/// <summary>
	/// Returns the additional debug text to be printed by the Director, or null to print no additional debug text.
	/// </summary>
	/// <param name="getParentDebugText">Invoke this delegate to call the parent state's GetDebugText method.</param>
	string? IAppState.GetDebugText(Func<string?> getParentDebugText)
	{
		return GetDebugText(getParentDebugText);
	}

	/// <summary>
	/// Called immediately when this state is pushed onto the stack.
	/// This will be called before the Director.PushState() method returns.
	/// </summary>
	protected virtual void Pushed()
	{
	}

	/// <summary>
	/// Called immediately when this state is popped off of the stack.
	/// This will be called before the Director.PopState() method returns.
	/// </summary>
	protected virtual void Popped()
	{
	}

	/// <summary>
	/// Called soon after this state is pushed onto the stack, sometime before the next input, update, or draw operation.
	/// </summary>
	protected virtual void PushedDelayed()
	{
	}

	/// <summary>
	/// Called soon after this state is popped off of the stack, sometime before the next input, update, or draw operation.
	/// </summary>
	protected virtual void PoppedDelayed()
	{
	}

	/// <summary>
	/// Called soon after this state becomes the top state in the stack, sometime before the next input, update, or draw operation.
	/// </summary>
	protected virtual void ActivatedDelayed()
	{
	}

	/// <summary>
	/// Called soon after this state loses its top position in the stack, sometime before the next input, update, or draw operation.
	/// </summary>
	protected virtual void DeactivatedDelayed()
	{
	}

	/// <summary>
	/// Called when the application should handle user input.
	/// </summary>
	/// <param name="inputParent">Invoke this delegate to call the parent state's Input method.</param>
	protected virtual void Input(Action inputParent)
	{
	}

	/// <summary>
	/// Called when the application should draw itself to the screen.
	/// </summary>
	/// <param name="drawParent">Invoke this delegate to call the parent state's Draw method.</param>
	protected virtual void Draw(Action drawParent)
	{
	}

	/// <summary>
	/// Called when the application should update its logic.
	/// </summary>
	/// <param name="updateParent">Invoke this delegate to call the parent state's Update method.</param>
	protected virtual void Update(Action updateParent)
	{
	}

	/// <summary>
	/// Returns the cursor to display to the user, or null to use the default cursor.
	/// </summary>
	/// <param name="getParentCursor">Invoke this delegate to call the parent state's GetCursor method.</param>
	protected virtual Cursor? GetCursor(Func<Cursor?> getParentCursor)
	{
		return null;
	}

	/// <summary>
	/// Returns the additional debug text to be printed by the Director, or null to print no additional debug text.
	/// </summary>
	/// <param name="getParentDebugText">Invoke this delegate to call the parent state's GetDebugText method.</param>
	protected virtual string? GetDebugText(Func<string?> getParentDebugText)
	{
		return null;
	}

	/// <summary>
	/// Returns whether this state should be held "in limbo", meaning it has been popped by the application but continues to render, update, and handle input.
	/// This is primarily used for "animating off" states after they have been popped.
	/// </summary>
	protected virtual bool KeepInLimbo()
	{
		return false;
	}

	/// <summary>
	/// Gets whether this state should always be updated even when it's not the top state on the stack and isn't explicitly updated by its parent state.
	/// This is primarily used to keep gameplay logic running even when dialogs are displayed.
	/// </summary>
	protected virtual bool AlwaysUpdate()
	{
		return false;
	}
}
