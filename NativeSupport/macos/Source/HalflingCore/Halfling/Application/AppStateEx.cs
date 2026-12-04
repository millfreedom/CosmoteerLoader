using System;
using System.Threading.Tasks;
using Halfling.Async;
using Halfling.Timing;
using Halfling.Windows;

namespace Halfling.Application;

/// <summary>
/// Implements the IAppState interface with a built-in FixedUpdater and Until*() async methods.
/// </summary>
public class AppStateEx : IAppState
{
	private readonly UntilValueTaskQueue<int> _inputTasks = new UntilValueTaskQueue<int>();

	private readonly UntilValueTaskQueue<int> _afterInputTasks = new UntilValueTaskQueue<int>();

	private readonly UntilValueTaskQueue<int> _drawTasks = new UntilValueTaskQueue<int>();

	private readonly UntilValueTaskQueue<int> _afterDrawTasks = new UntilValueTaskQueue<int>();

	private readonly UntilValueTaskQueue<int> _updateTasks = new UntilValueTaskQueue<int>();

	private readonly UntilValueTaskQueue<int> _afterUpdateTasks = new UntilValueTaskQueue<int>();

	private readonly UntilValueTaskQueue<int> _fixedUpdateTasks = new UntilValueTaskQueue<int>();

	private readonly UntilValueTaskQueue<int> _afterFixedUpdateTasks = new UntilValueTaskQueue<int>();

	private readonly Action _handleFixedUpdate;

	private Cursor? _cursor;

	/// <summary>
	/// Gets the FixedUpdater used to control fixed-rate updates.
	/// </summary>
	public FixedUpdater FixedUpdater { get; }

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
	/// Creates a new AppStateEx object whose FixedUpdate method is called at the specified rate.
	/// </summary>
	/// <param name="fixedUpdateIntervalSeconds">The number of seconds between each fixed update event.</param>
	public AppStateEx(float fixedUpdateIntervalSeconds = 0.016666f)
	{
		FixedUpdater = new FixedUpdater(fixedUpdateIntervalSeconds);
		_handleFixedUpdate = HandleFixedUpdate;
	}

	/// <summary>
	/// Returns a Task that is completed when the specified number of Input() calls are made.
	/// </summary>
	public Task UntilInput(int count = 1)
	{
		return _inputTasks.UntilDelta(count);
	}

	/// <summary>
	/// Returns a Task that is completed after the specified number of Input() calls are made.
	/// </summary>
	public Task UntilAfterInput(int count = 1)
	{
		return _afterInputTasks.UntilDelta(count);
	}

	/// <summary>
	/// Returns a Task that is completed when the specified number of Draw() calls are made.
	/// </summary>
	public Task UntilDraw(int count = 1)
	{
		return _drawTasks.UntilDelta(count);
	}

	/// <summary>
	/// Returns a Task that is completed after the specified number of Draw() calls are made.
	/// </summary>
	public Task UntilAfterDraw(int count = 1)
	{
		return _afterDrawTasks.UntilDelta(count);
	}

	/// <summary>
	/// Returns a Task that is completed when the specified number of Update() calls are made.
	/// </summary>
	public Task UntilUpdate(int count = 1)
	{
		return _updateTasks.UntilDelta(count);
	}

	/// <summary>
	/// Returns a Task that is completed after the specified number of Update() calls are made.
	/// </summary>
	public Task UntilAfterUpdate(int count = 1)
	{
		return _afterUpdateTasks.UntilDelta(count);
	}

	/// <summary>
	/// Returns a Task that is completed when the specified number of FixedUpdate() calls are made.
	/// </summary>
	public Task UntilFixedUpdate(int count = 1)
	{
		return _fixedUpdateTasks.UntilDelta(count);
	}

	/// <summary>
	/// Returns a Task that is completed after the specified number of FixedUpdate() calls are made.
	/// </summary>
	public Task UntilAfterFixedUpdate(int count = 1)
	{
		return _afterFixedUpdateTasks.UntilDelta(count);
	}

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
		_cursor = null;
		_inputTasks.Value++;
		Input(inputParent);
		_afterInputTasks.Value++;
	}

	/// <summary>
	/// Called when the application should draw itself to the screen.
	/// </summary>
	/// <param name="drawParent">Invoke this delegate to call the parent state's Draw method.</param>
	void IAppState.Draw(Action drawParent)
	{
		_drawTasks.Value++;
		Draw(drawParent);
		_afterDrawTasks.Value++;
	}

	/// <summary>
	/// Called when the application should update its logic.
	/// </summary>
	/// <param name="updateParent">Invoke this delegate to call the parent state's Update method.</param>
	void IAppState.Update(Action updateParent)
	{
		FixedUpdater.Advance(App.Clock.DeltaTime, _handleFixedUpdate);
		_updateTasks.Value++;
		Update(updateParent);
		_afterUpdateTasks.Value++;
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
	/// Handles a single fixed update tick.
	/// </summary>
	private void HandleFixedUpdate()
	{
		_fixedUpdateTasks.Value++;
		FixedUpdate();
		_afterFixedUpdateTasks.Value++;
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
	/// Called inside AppStateEx.Update at a fixed rate.
	/// Extending classes should call base.Update() inside Update for this FixedUpdate method to be called.
	/// Extending classes should call base.FixedUpdate() for the "FixedUpdate" coroutine event to be sent.
	/// </summary>
	protected virtual void FixedUpdate()
	{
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
