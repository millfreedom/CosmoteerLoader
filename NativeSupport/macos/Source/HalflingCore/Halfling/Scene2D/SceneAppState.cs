using System;
using Halfling.Application;
using Halfling.Windows;

namespace Halfling.Scene2D;

/// <summary>
/// Extends the base AppState class to manage a SceneRoot, camera, and SceneViewport.
/// </summary>
public class SceneAppState : SceneRoot, IAppState
{
	private Cursor? _cursor;

	/// <summary>
	/// Gets the camera component that controls what in the scene can be seen.
	/// </summary>
	public SceneCamera Camera { get; protected set; }

	/// <summary>
	/// Gets the SceneViewport into the scene.
	/// </summary>
	public SceneViewport Viewport { get; protected set; }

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
	/// Creates a new SceneAppState.
	/// </summary>
	/// <param name="fixedUpdateIntervalSeconds">The number of seconds between each fixed update event.</param>
	public SceneAppState(string name = "unnamed root", float fixedUpdateIntervalSeconds = 0.016666f)
		: base(name, fixedUpdateIntervalSeconds)
	{
		SceneNode cameraNode = new SceneNode("Camera")
		{
			Components = { (SceneComponent)(Camera = new SceneCamera()) }
		};
		Root.Children.Add(cameraNode);
		Viewport = new SceneViewport(null, Camera);
	}

	/// <summary>
	/// Called immediately when this state is pushed onto the stack.
	/// This will be called before the Director.PushState() method returns.
	/// </summary>
	void IAppState.Pushed()
	{
		AppStatePushed();
	}

	/// <summary>
	/// Called immediately when this state is popped off of the stack.
	/// This will be called before the Director.PopState() method returns.
	/// </summary>
	void IAppState.Popped()
	{
		AppStatePopped();
	}

	/// <summary>
	/// Called soon after this state is pushed onto the stack, sometime before the next input, update, or draw operation.
	/// </summary>
	void IAppState.PushedDelayed()
	{
		AppStatePushedDelayed();
	}

	/// <summary>
	/// Called soon after this state is popped off of the stack, sometime before the next input, update, or draw operation.
	/// </summary>
	void IAppState.PoppedDelayed()
	{
		AppStatePoppedDelayed();
	}

	/// <summary>
	/// Called soon after this state becomes the top state in the stack, sometime before the next input, update, or draw operation.
	/// </summary>
	void IAppState.ActivatedDelayed()
	{
		AppStateActivatedDelayed();
	}

	/// <summary>
	/// Called soon after this state loses its top position in the stack, sometime before the next input, update, or draw operation.
	/// </summary>
	void IAppState.DeactivatedDelayed()
	{
		AppStateDeactivatedDelayed();
	}

	/// <summary>
	/// Called when the application should handle user input.
	/// </summary>
	/// <param name="inputParent">Invoke this delegate to call the parent state's Input method.</param>
	void IAppState.Input(Action inputParent)
	{
		AppStateInput(inputParent);
	}

	/// <summary>
	/// Called when the application should draw itself to the screen.
	/// </summary>
	/// <param name="drawParent">Invoke this delegate to call the parent state's Draw method.</param>
	void IAppState.Draw(Action drawParent)
	{
		AppStateDraw(drawParent);
	}

	/// <summary>
	/// Called when the application should update its logic.
	/// </summary>
	/// <param name="updateParent">Invoke this delegate to call the parent state's Update method.</param>
	void IAppState.Update(Action updateParent)
	{
		AppStateUpdate(updateParent);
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
	protected virtual void AppStatePushed()
	{
	}

	/// <summary>
	/// Called immediately when this state is popped off of the stack.
	/// This will be called before the Director.PopState() method returns.
	/// </summary>
	protected virtual void AppStatePopped()
	{
	}

	/// <summary>
	/// Called soon after this state is pushed onto the stack, sometime before the next input, update, or draw operation.
	/// </summary>
	protected virtual void AppStatePushedDelayed()
	{
	}

	/// <summary>
	/// Called soon after this state is popped off of the stack, sometime before the next input, update, or draw operation.
	/// </summary>
	protected virtual void AppStatePoppedDelayed()
	{
	}

	/// <summary>
	/// Called soon after this state becomes the top state in the stack, sometime before the next input, update, or draw operation.
	/// </summary>
	protected virtual void AppStateActivatedDelayed()
	{
	}

	/// <summary>
	/// Called soon after this state loses its top position in the stack, sometime before the next input, update, or draw operation.
	/// </summary>
	protected virtual void AppStateDeactivatedDelayed()
	{
	}

	/// <summary>
	/// Called when the application should handle user input.
	/// </summary>
	/// <param name="inputParent">Invoke this delegate to call the parent state's Input method.</param>
	protected virtual void AppStateInput(Action inputParent)
	{
		Viewport.Input();
	}

	/// <summary>
	/// Called when the application should draw itself to the screen.
	/// </summary>
	/// <param name="drawParent">Invoke this delegate to call the parent state's Draw method.</param>
	protected virtual void AppStateDraw(Action drawParent)
	{
		Viewport.Draw();
	}

	/// <summary>
	/// Called when the application should update its logic.
	/// </summary>
	/// <param name="updateParent">Invoke this delegate to call the parent state's Update method.</param>
	protected virtual void AppStateUpdate(Action updateParent)
	{
		Update();
	}

	/// <summary>
	/// Returns the cursor to display to the user, or null to use the default cursor.
	/// </summary>
	/// <param name="getParentCursor">Invoke this delegate to call the parent state's GetCursor method.</param>
	protected virtual Cursor? GetCursor(Func<Cursor?> getParentCursor)
	{
		return _cursor;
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

	/// <summary>
	/// Gets the cursor to display to the user, or null if the default cursor will be displayed.
	/// </summary>
	protected Cursor? GetStateCursor()
	{
		return _cursor;
	}

	/// <summary>
	/// Sets the cursor to display to the user, or null to use the default cursor.
	/// </summary>
	protected void SetStateCursor(Cursor? cursor)
	{
		_cursor = cursor;
	}
}
