using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Halfling.Async;
using Halfling.Geometry;
using Halfling.Graphics;
using Halfling.Graphics.Text;
using Halfling.Gui;
using Halfling.Input;
using Halfling.Logging;
using Halfling.Timing;
using Halfling.Windows;

namespace Halfling.Application;

/// <summary>
/// Directs the execution and timing of the main game loop, maintaining the various core Halfling components,
/// and manages the application state stack.
/// </summary>
public class Director
{
	/// <summary>
	/// Wraps a state together with its pop task.
	/// </summary>
	private class StateWrapper
	{
		public readonly IAppState AppState;

		public readonly TaskCompletionSource CompletionSource = new TaskCompletionSource();

		public readonly PopTaskMode PopTaskMode;

		public bool Updated;

		public StateWrapper(IAppState state, PopTaskMode popTaskMode)
		{
			AppState = state;
			PopTaskMode = popTaskMode;
		}
	}

	private readonly RealTimeClock _fpsClock = new RealTimeClock();

	private readonly Stack<StateWrapper> _stateStack = new Stack<StateWrapper>();

	private readonly Stack<StateWrapper> _devStateStack = new Stack<StateWrapper>();

	private Stack<StateWrapper> _curStateStack = new Stack<StateWrapper>();

	private readonly List<StateWrapper> _limboStates = new List<StateWrapper>();

	private IAppState? _oldTopState;

	private IAppState? _oldTopDevState;

	private bool _stateChanged;

	private bool _gcQueued;

	private readonly Action _callUpdate;

	private readonly Action _callInput;

	private readonly Action _callDraw;

	private InputManager? _frameStepInput;

	private readonly UntilValueTaskQueue<int> _inputTasks = new UntilValueTaskQueue<int>();

	private readonly UntilValueTaskQueue<int> _afterInputTasks = new UntilValueTaskQueue<int>();

	private readonly UntilValueTaskQueue<int> _drawTasks = new UntilValueTaskQueue<int>();

	private readonly UntilValueTaskQueue<int> _afterDrawTasks = new UntilValueTaskQueue<int>();

	private readonly UntilValueTaskQueue<int> _updateTasks = new UntilValueTaskQueue<int>();

	private readonly UntilValueTaskQueue<int> _afterUpdateTasks = new UntilValueTaskQueue<int>();

	private readonly UntilValueTaskQueue<int> _newFrameTasks = new UntilValueTaskQueue<int>();

	private readonly UntilValueTaskQueue<int> _endFrameTasks = new UntilValueTaskQueue<int>();

	/// <summary>
	/// Gets the number of states on the state stack.
	/// </summary>
	public int StateCount => _stateStack.Count;

	/// <summary>
	/// Enumerates the current app states in top-to-bottom order.
	/// </summary>
	public IEnumerable<IAppState> States
	{
		get
		{
			foreach (StateWrapper sw in _stateStack)
			{
				yield return sw.AppState;
			}
		}
	}

	/// <summary>
	/// Gets the number of states on the developer state stack.
	/// </summary>
	public int DevStateCount => _devStateStack.Count;

	/// <summary>
	/// Enumerates the current developer app states in top-to-bottom order.
	/// </summary>
	public IEnumerable<IAppState> DevStates
	{
		get
		{
			foreach (StateWrapper sw in _devStateStack)
			{
				yield return sw.AppState;
			}
		}
	}

	/// <summary>
	/// Gets or sets the detail level of debug output.
	/// </summary>
	public DebugMode DebugMode
	{
		get;
		set
		{
			if (!Enum.IsDefined(value))
			{
				throw new InvalidEnumArgumentException("value", (int)value, typeof(DebugMode));
			}
			field = value;
		}
	}

	/// <summary>
	/// Gets or sets the order in which the various parts of the game loop are executed.
	/// </summary>
	public GameLoopOrder GameLoopOrder
	{
		get;
		set
		{
			if (!Enum.IsDefined(value))
			{
				throw new InvalidEnumArgumentException("value", (int)value, typeof(GameLoopOrder));
			}
			field = value;
		}
	}

	/// <summary>
	/// Gets or sets whether the application will be automatically paused when it loses focus.
	/// </summary>
	public bool AutoPause { get; set; }

	/// <summary>
	/// Gets the number of frames that have been completed since the application was started.
	/// </summary>
	public long FrameCount { get; private set; }

	/// <summary>
	/// Gets the current rate at which the application is running, in frames per second.
	/// </summary>
	public float Fps { get; private set; }

	/// <summary>
	/// Gets whether this Director will exit at the end of the next frame.
	/// </summary>
	public bool IsExiting { get; private set; }

	/// <summary>
	/// Gets whether this Director is currently paused because the application has lost focus.
	/// </summary>
	public bool Paused { get; private set; }

	/// <summary>
	/// Gets or sets the cursor to which the window will be reset at the beginning of every frame.
	/// If this property is null, then the window's cursor will not be reset.
	/// </summary>
	public Cursor? DefaultCursor { get; set; }

	/// <summary>
	/// Gets the main thread that is running the main application loop, or null if the main loop is not running.
	/// </summary>
	public Thread? MainThread { get; private set; }

	/// <summary>
	/// Gets the SynchronizationContext used to handle async callbacks. This is exposed in case
	/// you want to pump it manually while the Director isn't running or if you want to manually post things to it.
	/// </summary>
	public QueueingSyncContext SynchronizationContext { get; } = new QueueingSyncContext();

	/// <summary>
	/// Gets the rectangle bounding the rendered debug text, if any.
	/// </summary>
	public Rect? DebugTextRect { get; private set; }

	/// <summary>
	/// Gets or sets whether frames will only be advanced when pressing the tilde key.
	/// </summary>
	public bool EnableFrameStepMode { get; set; }

	/// <summary>
	/// Invoked to retrieve any additional debug text.
	/// </summary>
	public event EventHandler<DebugTextEventArgs>? RetrievingDebugText;

	/// <summary>
	/// Invoked as a new frame is starting, after the previous frame's present.
	/// </summary>
	public event EventHandler<EventArgs>? FrameStarting;

	/// <summary>
	/// Invoked after a frame has ended, before its present.
	/// </summary>
	public event EventHandler<EventArgs>? FrameEnded;

	/// <summary>
	/// Invoked before the state's Update method is called.
	/// </summary>
	public event EventHandler<EventArgs>? UpdateStarting;

	/// <summary>
	/// Invoked after the state's Update method is called.
	/// </summary>
	public event EventHandler<EventArgs>? UpdateEnded;

	/// <summary>
	/// Invoked before the state's Input method is called.
	/// </summary>
	public event EventHandler<EventArgs>? InputStarting;

	/// <summary>
	/// Invoked after the state's Input method is called.
	/// </summary>
	public event EventHandler<EventArgs>? InputEnded;

	/// <summary>
	/// Invoked before the state's Draw method is called.
	/// </summary>
	public event EventHandler<EventArgs>? DrawStarting;

	/// <summary>
	/// Invoked after the state's Draw method is called.
	/// </summary>
	public event EventHandler<EventArgs>? DrawEnded;

	/// <summary>
	/// Invoked when the user has requested to exit the application by attempting to close the window.
	/// If unhandled, will cause the application to exit. If handled and the CancelEventArgs' Cancel
	/// property is set to true, then the application will not exit.
	/// </summary>
	public event EventHandler<CancelEventArgs>? ExitRequested;

	/// <summary>
	/// Creates a controller that manages the specified devices and objects.
	/// </summary>
	public Director()
	{
		_callUpdate = CallUpdate;
		_callInput = CallInput;
		_callDraw = CallDraw;
		App.Window.Minimized += OnWindowLostFocus;
		App.Window.Restored += OnWindowGainedFocus;
		App.Window.Closing += OnRequestExit;
		App.Window.Closed += OnExit;
		App.Window.Activated += OnWindowGainedFocus;
		App.Window.Deactivated += OnWindowLostFocus;
	}

	/// <summary>
	/// Returns an iterator that runs the application as it is looped through.
	/// </summary>
	public IEnumerable<ApplicationMainIterationResult> GetRunIterator()
	{
		if (_stateStack.Count == 0)
		{
			throw new InvalidOperationException("No state was specified.");
		}
		MainThread = Thread.CurrentThread;
		SynchronizationContext oldSyncContext = System.Threading.SynchronizationContext.Current;
		System.Threading.SynchronizationContext.SetSynchronizationContext(SynchronizationContext);
		_stateChanged = true;
		Paused = false;
		FrameCount = 0L;
		int totalFpsFrames = 0;
		Time totalFpsTime = Time.Zero;
		Time lastFpsTime = Time.Zero;
		while (!IsExiting && _stateStack.Count > 0)
		{
			while (EnableFrameStepMode)
			{
				if (_frameStepInput == null)
				{
					_frameStepInput = App.Platform.CreateInputManager(App.Window);
				}
				_frameStepInput.Poll();
				if (_frameStepInput.Keyboard.HotkeyPressed(ViKey.TildeBacktick))
				{
					break;
				}
				if (_frameStepInput.Keyboard.HotkeyPressed(ViKey.Shift, ViKey.TildeBacktick))
				{
					EnableFrameStepMode = false;
					break;
				}
				Thread.Sleep(0);
				yield return new ApplicationMainIterationResult
				{
					DontPresent = true
				};
			}
			_newFrameTasks.Value++;
			FrameStarting?.Invoke(this, EventArgs.Empty);
			UpdateStates();
			if (App.Clock != null)
			{
				App.Clock.AdvanceRealTime();
			}
			_fpsClock.AdvanceRealTime();
			Time fpsTime = _fpsClock.Time;
			totalFpsTime += _fpsClock.DeltaTime;
			totalFpsFrames++;
			if (fpsTime > lastFpsTime + Time.FromSeconds(1.0))
			{
				Fps = totalFpsFrames / totalFpsTime;
				totalFpsTime = Time.Zero;
				totalFpsFrames = 0;
				lastFpsTime = fpsTime;
			}
			if (App.Audio != null)
			{
				App.Audio.HandleEvents();
			}
			SynchronizationContext.HandleQueue();
			UpdateStates();
			if (_gcQueued)
			{
				GC.Collect();
				_gcQueued = false;
			}
			switch (GameLoopOrder)
			{
			case GameLoopOrder.InputUpdateDrawPresent:
				DoInput();
				DoUpdate();
				DoDraw();
				break;
			case GameLoopOrder.UpdateInputDrawPresent:
				DoUpdate();
				DoInput();
				DoDraw();
				break;
			case GameLoopOrder.InputDrawUpdatePresent:
				DoInput();
				DoDraw();
				DoUpdate();
				break;
			case GameLoopOrder.UpdateDrawInputPresent:
				DoUpdate();
				DoDraw();
				DoInput();
				break;
			case GameLoopOrder.DrawInputUpdatePresent:
				DoDraw();
				DoInput();
				DoUpdate();
				break;
			case GameLoopOrder.DrawUpdateInputPresent:
				DoDraw();
				DoUpdate();
				DoInput();
				break;
			default:
				throw new ArgumentOutOfRangeException();
			}
			if (App.Window != null && DefaultCursor != null)
			{
				App.Window.Cursors.CurrentCursor = CallGetCursor() ?? DefaultCursor;
			}
			FrameCount++;
			FrameEnded?.Invoke(this, EventArgs.Empty);
			_endFrameTasks.Value++;
			yield return default;
			while (Paused && !IsExiting && _stateStack.Count > 0)
			{
				yield return default;
			}
		}
		if (_stateStack.Count == 0)
		{
			Logger.Log("Exiting due to no states on state stack.");
		}
		ClearStates();
		ClearDevStates();
		UpdateStates();
		SynchronizationContext.HandleQueue();
		System.Threading.SynchronizationContext.SetSynchronizationContext(oldSyncContext);
		MainThread = null;
	}

	/// <summary>
	/// Returns an iterator that runs the application as it is looped through.
	/// </summary>
	public IEnumerable<ApplicationMainIterationResult> GetRunIterator(IAppState state)
	{
		SetState(state);
		return GetRunIterator();
	}

	/// <summary>
	/// Clears the stack and pushes the specified state onto it.
	/// </summary>
	/// <returns>A Task that is completed once the specified state is popped off the state stack.</returns>
	public Task SetState(IAppState state)
	{
		if (state == null)
		{
			throw new ArgumentNullException("state");
		}
		ClearStates();
		return PushState(state);
	}

	/// <summary>
	/// Removes the current top state from the stack and replaces it with the specified state.
	/// </summary>
	/// <returns>A Task that is completed once the specified state is popped off the state stack.</returns>
	public Task SwitchState(IAppState state)
	{
		if (state == null)
		{
			throw new ArgumentNullException("state");
		}
		if (StateCount > 0)
		{
			PopState();
		}
		return PushState(state);
	}

	/// <summary>
	/// Pushes the specified state onto the stack.
	/// </summary>
	/// <param name="popTaskMode">Controls when the returned Task will be "completed".</param>
	/// <returns>A Task that is completed once the specified state is popped off the state stack.</returns>
	public Task PushState(IAppState state, PopTaskMode popTaskMode = PopTaskMode.Immediate)
	{
		if (state == null)
		{
			throw new ArgumentNullException("state");
		}
		StateWrapper sw = new StateWrapper(state, popTaskMode);
		_stateStack.Push(sw);
		_stateChanged = true;
		state.Pushed();
		return sw.CompletionSource.Task;
	}

	/// <summary>
	/// Pops the topmost state off the stack and returns it.
	/// </summary>
	public IAppState PopState()
	{
		StateWrapper sw = _stateStack.Pop();
		_stateChanged = true;
		sw.AppState.Popped();
		if (sw.PopTaskMode == PopTaskMode.Immediate)
		{
			sw.CompletionSource.SetResult();
		}
		return sw.AppState;
	}

	/// <summary>
	/// Pops the specified topmost state off the stack.
	/// Throws an InvalidOperationException if the specified state is not the topmost state.
	/// </summary>
	public void PopState(IAppState topState)
	{
		if (topState == null)
		{
			throw new ArgumentNullException("topState");
		}
		if (topState != PeekState())
		{
			throw new InvalidOperationException($"The specified state ({topState}) to pop is not the topmost state (which is {PeekState()}).");
		}
		PopState();
	}

	/// <summary>
	/// Pops every state off the stack until the specified state is the top state or is itself popped, depending on the 'including' parameter.
	/// </summary>
	/// <param name="including">If true, the specified state will be popped. If false, it will be left at the top of the stack.</param>
	public void PopStatesUntil(IAppState state, bool including)
	{
		if (state == null)
		{
			throw new ArgumentNullException("state");
		}
		if (including)
		{
			while (PopState() != state)
			{
			}
			return;
		}
		while (PeekState() != state)
		{
			PopState();
		}
	}

	/// <summary>
	/// Pops every state off the stack until the specified state is the top state or is itself popped, depending on the 'including' parameter.
	/// </summary>
	/// <param name="including">If true, the specified state will be popped. If false, it will be left at the top of the stack.</param>
	public void PopStatesUntil(Predicate<IAppState> condition, bool including)
	{
		if (condition == null)
		{
			throw new ArgumentNullException("condition");
		}
		if (including)
		{
			while (!condition(PopState()))
			{
			}
			return;
		}
		while (!condition(PeekState()))
		{
			PopState();
		}
	}

	/// <summary>
	/// Attempts to pop the specified topmost state off the stack.
	/// </summary>
	/// <returns>Whether the specified state was the topmost state in the stack and thus was popped.</returns>
	public bool TryPopState(IAppState topState)
	{
		if (topState == null)
		{
			throw new ArgumentNullException("topState");
		}
		if (StateCount > 0 && PeekState() == topState)
		{
			PopState(topState);
			return true;
		}
		return false;
	}

	/// <summary>
	/// Returns the topmost state on the stack without removing it.
	/// </summary>
	public IAppState PeekState()
	{
		return _stateStack.Peek().AppState;
	}

	/// <summary>
	/// Clears the state stack. If no additional states are pushed back on, then the application will exit.
	/// </summary>
	public void ClearStates()
	{
		while (StateCount > 0)
		{
			PopState();
		}
	}

	/// <summary>
	/// Returns whether the specified state is currently on the stack.
	/// </summary>
	public bool ContainsState(IAppState state)
	{
		return _stateStack.Any((StateWrapper sw) => sw.AppState == state);
	}

	/// <summary>
	/// Clears the developer stack and pushes the specified state onto it.
	/// </summary>
	/// <returns>A Task that is completed once the specified state is popped off the developer state stack.</returns>
	public Task SetDevState(IAppState state)
	{
		if (state == null)
		{
			throw new ArgumentNullException("state");
		}
		ClearDevStates();
		return PushDevState(state);
	}

	/// <summary>
	/// Removes the current top state from the developer stack and replaces it with the specified state.
	/// </summary>
	/// <returns>A Task that is completed once the specified state is popped off the developer state stack.</returns>
	public Task SwitchDevState(IAppState state)
	{
		if (state == null)
		{
			throw new ArgumentNullException("state");
		}
		if (DevStateCount > 0)
		{
			PopDevState();
		}
		return PushDevState(state);
	}

	/// <summary>
	/// Pushes the specified state onto the developer stack.
	/// </summary>
	/// <param name="popTaskMode">Controls when the returned Task will be "completed".</param>
	/// <returns>A Task that is completed once the specified state is popped off the state stack.</returns>
	public Task PushDevState(IAppState state, PopTaskMode popTaskMode = PopTaskMode.Immediate)
	{
		if (state == null)
		{
			throw new ArgumentNullException("state");
		}
		StateWrapper sw = new StateWrapper(state, popTaskMode);
		_devStateStack.Push(sw);
		_stateChanged = true;
		state.Pushed();
		return sw.CompletionSource.Task;
	}

	/// <summary>
	/// Pops the topmost state off the developer stack and returns it.
	/// </summary>
	public IAppState PopDevState()
	{
		StateWrapper sw = _devStateStack.Pop();
		_stateChanged = true;
		sw.AppState.Popped();
		if (sw.PopTaskMode == PopTaskMode.Immediate)
		{
			sw.CompletionSource.SetResult();
		}
		return sw.AppState;
	}

	/// <summary>
	/// Pops the specified topmost state off the developer stack.
	/// Throws an InvalidOperationException if the specified state is not the topmost developer state.
	/// </summary>
	public void PopDevState(IAppState topState)
	{
		if (topState == null)
		{
			throw new ArgumentNullException("topState");
		}
		if (topState != PeekDevState())
		{
			throw new InvalidOperationException("The specified state to pop is not the topmost developer state.");
		}
		PopDevState();
	}

	/// <summary>
	/// Pops every state off the developer stack until the specified state is the top state or is itself popped, depending on the 'including' parameter.
	/// </summary>
	/// <param name="including">If true, the specified state will be popped. If false, it will be left at the top of the developer stack.</param>
	public void PopDevStatesUntil(IAppState state, bool including)
	{
		if (state == null)
		{
			throw new ArgumentNullException("state");
		}
		if (including)
		{
			while (PopDevState() != state)
			{
			}
			return;
		}
		while (PeekDevState() != state)
		{
			PopDevState();
		}
	}

	/// <summary>
	/// Pops every state off the developer stack until the specified state is the top state or is itself popped, depending on the 'including' parameter.
	/// </summary>
	/// <param name="including">If true, the specified state will be popped. If false, it will be left at the top of the developer stack.</param>
	public void PopDevStatesUntil(Predicate<IAppState> condition, bool including)
	{
		if (condition == null)
		{
			throw new ArgumentNullException("condition");
		}
		if (including)
		{
			while (!condition(PopDevState()))
			{
			}
			return;
		}
		while (!condition(PeekDevState()))
		{
			PopDevState();
		}
	}

	/// <summary>
	/// Attempts to pop the specified topmost state off the developer stack.
	/// </summary>
	/// <returns>Whether the specified state was the topmost state in the developer stack and thus was popped.</returns>
	public bool TryPopDevState(IAppState topState)
	{
		if (topState == null)
		{
			throw new ArgumentNullException("topState");
		}
		if (DevStateCount > 0 && PeekDevState() == topState)
		{
			PopDevState(topState);
			return true;
		}
		return false;
	}

	/// <summary>
	/// Returns the topmost state on the developer stack without removing it.
	/// </summary>
	public IAppState PeekDevState()
	{
		return _devStateStack.Peek().AppState;
	}

	/// <summary>
	/// Clears the developer state stack.
	/// </summary>
	public void ClearDevStates()
	{
		while (DevStateCount > 0)
		{
			PopDevState();
		}
	}

	/// <summary>
	/// Returns whether the specified state is currently on the developer stack.
	/// </summary>
	public bool ContainsDevState(IAppState state)
	{
		return _devStateStack.Any((StateWrapper sw) => sw.AppState == state);
	}

	/// <summary>
	/// Causes the application to exit at the end of the next frame.
	/// </summary>
	public void Exit()
	{
		IsExiting = true;
		Paused = false;
		Logger.Log("Director received exit call.");
	}

	/// <summary>
	/// If the current thread is the main application loop thread, then immediately executes to the specified action.
	/// If the current thread is another thread, then queues the specified action to be run on the main thread.
	/// </summary>
	public void ExecuteOnMainThread(Action action)
	{
		if (action == null)
		{
			throw new ArgumentNullException("action");
		}
		if (Thread.CurrentThread == MainThread)
		{
			action();
		}
		else
		{
			SynchronizationContext.Post(action);
		}
	}

	/// <summary>
	/// Queues a full garbage collection to happen at the beginning of the next frame (after states are pushed/popped).
	/// </summary>
	public void QueueGC()
	{
		_gcQueued = true;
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
	/// Returns a Task that is completed when the specified number of new frames begin.
	/// </summary>
	public Task UntilNewFrame(int count = 1)
	{
		return _newFrameTasks.UntilDelta(count);
	}

	/// <summary>
	/// Returns a Task that is completed when the specified number of frames end.
	/// </summary>
	public Task UntilEndOfFrame(int count = 1)
	{
		return _endFrameTasks.UntilDelta(count);
	}

	/// <summary>
	/// Called between frames to update the _curStateStack as well as calling IState's Pushed(), Popped(), Activated(), and Deactivated() methods.
	/// </summary>
	private void UpdateStates()
	{
		_limboStates.RemoveAll((StateWrapper stateWrapper) =>
		{
			if (!stateWrapper.AppState.KeepInLimbo)
			{
				if (stateWrapper.PopTaskMode == PopTaskMode.AfterLimbo)
				{
					stateWrapper.CompletionSource.SetResult();
				}
				return true;
			}
			return false;
		});
		if (!_stateChanged)
		{
			return;
		}
		List<StateWrapper> pushedStates = new List<StateWrapper>();
		List<StateWrapper> poppedStates = new List<StateWrapper>();
		foreach (StateWrapper sw in _stateStack.Where((StateWrapper item) => !_curStateStack.Contains(item)).Reverse())
		{
			pushedStates.Add(sw);
		}
		foreach (StateWrapper sw2 in _devStateStack.Where((StateWrapper item) => !_curStateStack.Contains(item)).Reverse())
		{
			pushedStates.Add(sw2);
		}
		IAppState newTopState = ((_stateStack.Count > 0) ? _stateStack.Peek().AppState : null);
		IAppState newTopDevState = ((_devStateStack.Count > 0) ? _devStateStack.Peek().AppState : null);
		foreach (StateWrapper sw3 in _curStateStack.Where((StateWrapper stateWrapper) => _stateStack.All((StateWrapper stateWrapper2) => stateWrapper2 != stateWrapper) && _devStateStack.All((StateWrapper stateWrapper2) => stateWrapper2 != stateWrapper)))
		{
			poppedStates.Add(sw3);
		}
		Stack<StateWrapper> temp = new Stack<StateWrapper>(_stateStack.Count + _devStateStack.Count);
		foreach (StateWrapper sw4 in _devStateStack)
		{
			temp.Push(sw4);
		}
		foreach (StateWrapper sw5 in _stateStack)
		{
			temp.Push(sw5);
		}
		_curStateStack = new Stack<StateWrapper>(temp);
		_stateChanged = false;
		if (newTopState != _oldTopState)
		{
			_oldTopState?.DeactivatedDelayed();
		}
		if (newTopDevState != _oldTopDevState)
		{
			_oldTopDevState?.DeactivatedDelayed();
		}
		foreach (StateWrapper sw6 in poppedStates)
		{
			sw6.AppState.PoppedDelayed();
			if (sw6.AppState.KeepInLimbo)
			{
				_limboStates.Insert(0, sw6);
				if (sw6.PopTaskMode == PopTaskMode.EndOfFrame)
				{
					sw6.CompletionSource.SetResult();
				}
			}
			else if (sw6.PopTaskMode != PopTaskMode.Immediate)
			{
				sw6.CompletionSource.SetResult();
			}
		}
		foreach (StateWrapper sw7 in pushedStates)
		{
			sw7.AppState.PushedDelayed();
		}
		if (newTopDevState != _oldTopDevState)
		{
			newTopDevState?.ActivatedDelayed();
		}
		if (newTopState != _oldTopState)
		{
			newTopState?.ActivatedDelayed();
		}
		_oldTopState = newTopState;
		_oldTopDevState = newTopDevState;
	}

	/// <summary>
	/// Performs input-related game loop tasks.
	/// </summary>
	private void DoInput()
	{
		if (App.Input != null)
		{
			App.Input.Poll();
		}
		_inputTasks.Value++;
		InputStarting?.Invoke(this, EventArgs.Empty);
		CallInput();
		InputEnded?.Invoke(this, EventArgs.Empty);
		_afterInputTasks.Value++;
		UpdateStates();
	}

	/// <summary>
	/// Performs update-related game loop tasks.
	/// </summary>
	private void DoUpdate()
	{
		_updateTasks.Value++;
		UpdateStarting?.Invoke(this, EventArgs.Empty);
		CallUpdate();
		for (int i = _limboStates.Count - 1; i >= 0; i--)
		{
			StateWrapper sw = _limboStates[i];
			if (!sw.Updated)
			{
				if (sw.AppState.AlwaysUpdate)
				{
					sw.AppState.Update(() =>
					{
					});
				}
			}
			else
			{
				sw.Updated = false;
			}
		}
		foreach (StateWrapper sw2 in _curStateStack)
		{
			if (!sw2.Updated)
			{
				if (sw2.AppState.AlwaysUpdate)
				{
					sw2.AppState.Update(() =>
					{
					});
				}
			}
			else
			{
				sw2.Updated = false;
			}
		}
		UpdateEnded?.Invoke(this, EventArgs.Empty);
		_afterUpdateTasks.Value++;
		UpdateStates();
	}

	/// <summary>
	/// Performs draw-related game loop tasks.
	/// </summary>
	private void DoDraw()
	{
		GraphicsManager graphics = App.Graphics;
		if (graphics != null && graphics.CanRender)
		{
			using (App.Graphics.BeginDraw())
			{
				if (App.Clock != null)
				{
					App.Graphics.SetFloat(BuiltinShaderConstantIDs.Time, App.Clock.Time);
				}
				App.Graphics.SetVector2(BuiltinShaderConstantIDs.ScreenSize, App.Window.Size);
				_drawTasks.Value++;
				DrawStarting?.Invoke(this, EventArgs.Empty);
				CallDraw();
				DrawEnded?.Invoke(this, EventArgs.Empty);
				_afterDrawTasks.Value++;
				DrawDebugText();
			}
		}
		UpdateStates();
	}

	/// <summary>
	/// Calls the Input method on the top state.
	/// </summary>
	private void CallInput()
	{
		if (_limboStates.Count > 0)
		{
			int index = _limboStates.Count - 1;
			StateWrapper top = _limboStates[index];
			_limboStates.RemoveAt(index);
			top.AppState.Input(_callInput);
			_limboStates.Add(top);
		}
		else if (_curStateStack.Count > 0)
		{
			StateWrapper top2 = _curStateStack.Pop();
			top2.AppState.Input(_callInput);
			_curStateStack.Push(top2);
		}
	}

	/// <summary>
	/// Calls the Draw method on the top state.
	/// </summary>
	private void CallDraw()
	{
		if (_limboStates.Count > 0)
		{
			int index = _limboStates.Count - 1;
			StateWrapper top = _limboStates[index];
			_limboStates.RemoveAt(index);
			top.AppState.Draw(_callDraw);
			_limboStates.Add(top);
		}
		else if (_curStateStack.Count > 0)
		{
			StateWrapper top2 = _curStateStack.Pop();
			top2.AppState.Draw(_callDraw);
			_curStateStack.Push(top2);
		}
	}

	/// <summary>
	/// Calls the Update method on the top state.
	/// </summary>
	private void CallUpdate()
	{
		if (_limboStates.Count > 0)
		{
			int index = _limboStates.Count - 1;
			StateWrapper top = _limboStates[index];
			_limboStates.RemoveAt(index);
			top.AppState.Update(_callUpdate);
			top.Updated = true;
			_limboStates.Add(top);
		}
		else if (_curStateStack.Count > 0)
		{
			StateWrapper top2 = _curStateStack.Pop();
			top2.AppState.Update(_callUpdate);
			top2.Updated = true;
			_curStateStack.Push(top2);
		}
	}

	/// <summary>
	/// Calls the GetDebugText method on the top state.
	/// </summary>
	private string? CallGetDebugText()
	{
		if (_limboStates.Count > 0)
		{
			int index = _limboStates.Count - 1;
			StateWrapper top = _limboStates[index];
			_limboStates.RemoveAt(index);
			string ret = top.AppState.GetDebugText(CallGetDebugText);
			_limboStates.Add(top);
			return ret;
		}
		if (_curStateStack.Count > 0)
		{
			StateWrapper top2 = _curStateStack.Pop();
			string ret2 = top2.AppState.GetDebugText(CallGetDebugText);
			_curStateStack.Push(top2);
			return ret2;
		}
		return null;
	}

	/// <summary>
	/// Calls the GetCursor method on the top state.
	/// </summary>
	private Cursor? CallGetCursor()
	{
		if (_limboStates.Count > 0)
		{
			int index = _limboStates.Count - 1;
			StateWrapper top = _limboStates[index];
			_limboStates.RemoveAt(index);
			Cursor ret = top.AppState.GetCursor(CallGetCursor);
			_limboStates.Add(top);
			return ret;
		}
		if (_curStateStack.Count > 0)
		{
			StateWrapper top2 = _curStateStack.Pop();
			Cursor ret2 = top2.AppState.GetCursor(CallGetCursor);
			_curStateStack.Push(top2);
			return ret2;
		}
		return null;
	}

	/// <summary>
	/// Draws the debug text according to the current debug mode.
	/// </summary>
	private void DrawDebugText()
	{
		if (App.Graphics == null)
		{
			return;
		}
		if (EnableFrameStepMode)
		{
			DebugTextRect = Font.Default.DrawText(App.Graphics, "FRAME STEP MODE ENABLED\nPress ~ to advance one frame.\nPress shift-~ to disable.", IntVector2.Zero, Color.Red, new Color(0f, 0f, 0f, 0.4f), (int)(16f * GuiRoot.GlobalUIScale), 1f, FontStyle.Regular, 0f, orthographic: true);
			return;
		}
		switch (DebugMode)
		{
		case DebugMode.FpsInCorner:
			DebugTextRect = Font.Default.DrawText(App.Graphics, Fps.ToString("N"), IntVector2.Zero, Color.White, new Color(0f, 0f, 0f, 0.4f), (int)(16f * GuiRoot.GlobalUIScale), 1f, FontStyle.Regular, 0f, orthographic: true);
			break;
		case DebugMode.FpsFollowsCursor:
		{
			IntVector2 pos = App.Mouse.Location;
			if (App.Window != null)
			{
				Cursor cursor = App.Window.Cursors.CurrentCursor;
				pos += (IntVector2)ILSpyHelper_AsRefReadOnly((Vector2)cursor.Size * cursor.CreateParams.Scale * GuiRoot.GlobalUIScale);
			}
			else
			{
				pos.X += 32;
				pos.Y += 32;
			}
			DebugTextRect = Font.Default.DrawText(App.Graphics, Fps.ToString("N"), pos, Color.White, new Color(0f, 0f, 0f, 0.4f), (int)(16f * GuiRoot.GlobalUIScale), 1f, FontStyle.Regular, 0f, orthographic: true);
			break;
		}
		case DebugMode.Full:
		{
			StringBuilder text = new StringBuilder("");
			text.Append("Director\n");
			StringBuilder stringBuilder;
			StringBuilder.AppendInterpolatedStringHandler handler;
			if (App.Clock != null)
			{
				stringBuilder = text;
				StringBuilder stringBuilder2 = stringBuilder;
				handler = new StringBuilder.AppendInterpolatedStringHandler(14, 2, stringBuilder);
				handler.AppendLiteral("  fps: ");
				handler.AppendFormatted(Fps, "N");
				handler.AppendLiteral(" (");
				handler.AppendFormatted(1000f / Fps, "N");
				handler.AppendLiteral(" ms)\n");
				stringBuilder2.Append(ref handler);
			}
			stringBuilder = text;
			StringBuilder stringBuilder3 = stringBuilder;
			handler = new StringBuilder.AppendInterpolatedStringHandler(16, 1, stringBuilder);
			handler.AppendLiteral("  frame count: ");
			handler.AppendFormatted(FrameCount);
			handler.AppendLiteral("\n");
			stringBuilder3.Append(ref handler);
			stringBuilder = text;
			StringBuilder stringBuilder4 = stringBuilder;
			handler = new StringBuilder.AppendInterpolatedStringHandler(15, 3, stringBuilder);
			handler.AppendLiteral("  GC count: ");
			handler.AppendFormatted(GC.CollectionCount(0));
			handler.AppendLiteral("/");
			handler.AppendFormatted(GC.CollectionCount(1));
			handler.AppendLiteral("/");
			handler.AppendFormatted(GC.CollectionCount(2));
			handler.AppendLiteral("\n");
			stringBuilder4.Append(ref handler);
			if (App.Platform != null)
			{
				text.Append(App.Platform.GetDebugText());
			}
			if (App.Window != null)
			{
				text.Append(App.Window.GetDebugText());
			}
			text.Append(App.Graphics.GetDebugText());
			if (App.Audio != null)
			{
				text.Append(App.Audio.GetDebugText());
			}
			if (App.Input != null)
			{
				text.Append(App.Input.GetDebugText());
			}
			if (App.Clock != null)
			{
				text.Append(App.Clock.GetDebugText());
			}
			text.Append(CallGetDebugText() ?? "");
			if (RetrievingDebugText != null)
			{
				DebugTextEventArgs e = new DebugTextEventArgs();
				RetrievingDebugText(this, e);
				text.Append(e.GetDebugText());
			}
			DebugTextRect = Font.Default.DrawText(App.Graphics, text.ToString(), IntVector2.Zero, Color.White, new Color(0f, 0f, 0f, 0.4f), (int)(16f * GuiRoot.GlobalUIScale), 1f, FontStyle.Regular, 0f, orthographic: true);
			break;
		}
		default:
			DebugTextRect = null;
			break;
		}
		static ref readonly T ILSpyHelper_AsRefReadOnly<T>(in T temp)
		{
			//ILSpy generated this function to help ensure overload resolution can pick the overload using 'in'
			return ref temp;
		}
	}

	/// <summary>
	/// Called when the user requests to exit the application and invokes the ExitRequested CallSet delegate.
	/// </summary>
	/// <returns>True if the exit has been canceled.</returns>
	private void OnRequestExit(object? sender, CancelEventArgs e)
	{
		e.Cancel = true;
		if (!IsExiting && _stateStack.Count > 0)
		{
			CancelEventArgs args = new CancelEventArgs(cancel: false);
			ExitRequested?.Invoke(this, args);
			if (!args.Cancel)
			{
				Exit();
			}
		}
	}

	/// <summary>
	/// Called when the window is closed and exits the game.
	/// </summary>
	private void OnExit(object? sender, EventArgs e)
	{
		Exit();
	}

	/// <summary>
	/// Called when the window has lost focus and pauses the game.
	/// </summary>
	private void OnWindowLostFocus(object? sender, EventArgs e)
	{
		if (AutoPause)
		{
			Paused = true;
		}
	}

	/// <summary>
	/// Called when the window has regained focus and unpauses the game.
	/// </summary>
	private void OnWindowGainedFocus(object? sender, EventArgs e)
	{
		if (AutoPause)
		{
			Paused = false;
		}
	}
}
