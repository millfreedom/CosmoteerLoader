using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Runtime.CompilerServices;
using System.Text;
using Cosmoteer.Data;
using Cosmoteer.Game.Multiplayer;
using Halfling.Collections;
using Halfling.Gui.Quick;
using Halfling.Scene2D;
using Halfling.Serialization;
using Halfling.Serialization.Generic;
using Halfling.Timing;

namespace Cosmoteer.Ships.Parts.Logic;

/// <summary>
/// A part sub-component that triggers after a certain amount of time.
/// </summary>
internal class PartTimer : OperationalPartComponent, IPartComponentTrigger, IComponentTriggerProvider, IPartComponentToggle, IComponentToggleProvider, IPartComponentValue, IComponentValueProvider
{
	/// <summary>
	/// Manages all of the PartTimer components on a particular ship.
	/// </summary>
	private class PartTimerManager : ShipComponent, IComparer<PartTimer>
	{
		private readonly MinQueue<PartTimer> _timerQueue;

		/// <summary>
		/// Creates a new PartTimerManager.
		/// </summary>
		public PartTimerManager(Ship ship)
		{
			_timerQueue = new MinQueue<PartTimer>(this);
			FixedUpdateBucket = -26;
		}

		/// <summary>
		/// Enqueues the specified PartTimer to trigger once in the future at the time indicated by its _triggerTime field.
		/// </summary>
		public void EnqueueTimer(PartTimer timer)
		{
			_timerQueue.Enqueue(timer);
			if (!FixedUpdatingEnabled)
			{
				Sim.EnqueueDeterministic(timer.Ship.UniqueID, this, (object? self) =>
				{
					((PartTimerManager)self).FixedUpdatingEnabled = true;
				});
			}
		}

		/// <summary>
		/// Removes the specified PartTimer from the queue.
		/// </summary>
		public void RemoveQueuedTimer(PartTimer timer)
		{
			_timerQueue.Remove(timer);
		}

		/// <summary>
		/// Compares the specified PartTimer objects for order in the timer queue.
		/// </summary>
		int IComparer<PartTimer>.Compare(PartTimer? x, PartTimer? y)
		{
			return x._triggerTime.CompareTo(y._triggerTime);
		}

		/// <summary>
		/// Updates this component at a fixed rate. By overriding this method, this component will be automatically
		/// inserted into the SceneRoot's FixedUpdateables collection.
		/// </summary>
		protected sealed override void FixedUpdate(FixedUpdater fixedUpdater, SceneRoot root)
		{
			Time time = Sim.LogicalTime;
			PartTimer timer;
			while (_timerQueue.TryPeek(out timer) && time >= timer._triggerTime)
			{
				_timerQueue.Dequeue().OnTimerTriggered(this);
			}
			if (_timerQueue.Count == 0)
			{
				Sim.EnqueueDeterministic(Ship.UniqueID, this, (object? self) =>
				{
					((PartTimerManager)self).FixedUpdatingEnabled = false;
				});
			}
		}
	}

	private class IsRunningToggleProvider : IComponentToggleProvider, IDebugGuiProvider
	{
		private readonly PartTimer _timer;

		public bool IsToggleOn => _timer.IsRunning;

		public bool IsToggleOnAnticipated => IsToggleOn;

		public event EventHandler<EventArgs>? ToggleChanged;

		public IsRunningToggleProvider(PartTimer timer)
		{
			_timer = timer;
		}

		public void NotifyToggleChanged()
		{
			ToggleChanged?.Invoke(this, EventArgs.Empty);
		}

		public void DoDebugGui(QuickGui gui, string? prefix = null)
		{
			prefix = PartDebugger.DecoratePrefix(prefix);
			string id = PartTimerRules.IsRunningID.ToString();
			StringBuilder sb = new StringBuilder(prefix + "\"" + id + "\" => ");
			PartDebugger.GetInlineToggleInfo(sb, IsToggleOn, IsToggleOnAnticipated);
			StringBuilder stringBuilder = sb;
			StringBuilder.AppendInterpolatedStringHandler handler = new StringBuilder.AppendInterpolatedStringHandler(3, 1, stringBuilder);
			handler.AppendLiteral(" @ ");
			handler.AppendFormatted(PartDebugger.GetComponentLabelText(_timer, includeInlineInfo: false));
			stringBuilder.Append(ref handler);
			PartDebugger.Expandable(gui, sb.ToString(), _timer.Rules.ID.ToString() + id + prefix, () =>
			{
				DoInnerDebugGui(gui);
			});
		}

		private void DoInnerDebugGui(QuickGui gui)
		{
			gui.Label($"<white>Toggle ID:</white> {PartTimerRules.IsRunningID}");
			gui.Label($"<white>Toggled On:</white> {IsToggleOn}");
			PartDebugger.DoExpandableComponentGui(gui, _timer, "Source");
		}
	}

	private static readonly ConditionalWeakTable<Ship, PartTimerManager> s_managers = new ConditionalWeakTable<Ship, PartTimerManager>();

	private IComponentTriggerProvider? _startTrigger;

	private IComponentTriggerProvider? _stopTrigger;

	private IComponentTriggerProvider? _resetTrigger;

	private Time _triggerTime = Time.NegativeInfinity;

	private IsRunningToggleProvider? _isRunningToggleProvider;

	private EventHandler<EventArgs>? e_toggleChanged;

	private bool p_isRunning;

	/// <summary>
	/// Gets the rules for this timer component.
	/// </summary>
	public new PartTimerRules Rules
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return Unsafe.As<PartTimerRules>(base.Rules);
		}
	}

	/// <summary>
	/// Gets or sets whether the timer is counting down.
	/// The count will only go down if the timer is also operational.
	/// </summary>
	[Serialize(Optional = true)]
	public bool IsRunning
	{
		get
		{
			return p_isRunning;
		}
		private set
		{
			if (value == p_isRunning)
			{
				return;
			}
			p_isRunning = value;
			if (IsOperational)
			{
				PartTimerManager manager = GetManager();
				if (p_isRunning)
				{
					_triggerTime += Sim.LogicalTime;
					manager.EnqueueTimer(this);
				}
				else
				{
					_triggerTime -= Sim.LogicalTime;
					manager.RemoveQueuedTimer(this);
				}
			}
			_isRunningToggleProvider?.NotifyToggleChanged();
		}
	}

	/// <summary>
	/// Gets the amount of time remaining until this timer triggers.
	/// </summary>
	public Time TimeRemaining
	{
		get
		{
			if (_triggerTime == Time.NegativeInfinity)
			{
				return Time.PositiveInfinity;
			}
			if (IsOperational && IsRunning)
			{
				return _triggerTime - Sim.LogicalTime;
			}
			return _triggerTime;
		}
	}

	/// <summary>
	/// Gets whether this toggle is currently on.
	/// </summary>
	bool IComponentToggleProvider.IsToggleOn => TimeRemaining <= Time.Zero != Rules.InvertToggle;

	/// <summary>
	/// Gets whether it is anticipated for the toggle to be on in the near future.
	/// </summary>
	bool IComponentToggleProvider.IsToggleOnAnticipated => ((IsOperational && IsRunning) || TimeRemaining <= Time.Zero) != Rules.InvertToggle;

	/// <summary>
	/// Gets the current value.
	/// </summary>
	float IComponentValueProvider.Value => TimeRemaining / Rules.Duration.GetValue(Part, 1f);

	/// <summary>
	/// Gets whether this component has state that should be saved and loaded.
	/// </summary>
	public override bool HasSaveState => true;

	/// <summary>
	/// Invoked when any listening components should trigger their actions.
	/// </summary>
	public event EventHandler<TriggerEventArgs>? Triggered;

	/// <summary>
	/// Invoked when the IsToggleOn property changes.
	/// </summary>
	event EventHandler<EventArgs> IComponentToggleProvider.ToggleChanged
	{
		add
		{
			e_toggleChanged = (EventHandler<EventArgs>)Delegate.Combine(e_toggleChanged, value);
		}
		remove
		{
			e_toggleChanged = (EventHandler<EventArgs>)Delegate.Remove(e_toggleChanged, value);
		}
	}

	/// <summary>
	/// Invoked when the Value property changes.
	/// </summary>
	event EventHandler<EventArgs> IComponentValueProvider.ValueChanged
	{
		add
		{
			throw new NotSupportedException("Cannot register/unregister for the PartTimer.ValueChanged event.");
		}
		remove
		{
			throw new NotSupportedException("Cannot register/unregister for the PartTimer.ValueChanged event.");
		}
	}

	/// <summary>
	/// Creates a new timer part component.
	/// </summary>
	public PartTimer(PartTimerRules rules)
		: base(rules)
	{
	}

	/// <summary>
	/// Writes the state of this PartComponent to the specified GenericSerialWriter.
	/// </summary>
	public override void WriteTo(GenericSerialWriter writer)
	{
		base.WriteTo(writer);
		Time remainingTime = ((IsOperational && IsRunning) ? (_triggerTime - Sim.LogicalTime) : _triggerTime);
		writer.WriteToPath("RemainingTime", remainingTime);
	}

	/// <summary>
	/// Reads the state of this PartComponent from the specified GenericSerialReader.
	/// </summary>
	public override void ReadFrom(GenericSerialReader reader)
	{
		base.ReadFrom(reader);
		bool wasToggleOn = ((IComponentToggleProvider)this).IsToggleOn;
		Time remainingTime = reader.ReadOptionalFromPath("RemainingTime", Time.NegativeInfinity);
		_triggerTime = ((IsOperational && IsRunning) ? (Sim.LogicalTime + remainingTime) : remainingTime);
		bool isToggleOn = ((IComponentToggleProvider)this).IsToggleOn;
		if (wasToggleOn != isToggleOn)
		{
			e_toggleChanged?.Invoke(this, EventArgs.Empty);
		}
	}

	/// <summary>
	/// Generates the integrity hash for this PartComponent.
	/// </summary>
	public override void GetIntegrityHash(IntegrityHash iHash)
	{
		_triggerTime.GetIntegrityHash(iHash);
		IsRunning.GetIntegrityHash(iHash);
	}

	bool IPartComponentToggle.TryGetToggleProvider(ID<IComponentToggleProvider> toggleID, [NotNullWhen(true)] out IComponentToggleProvider? provider)
	{
		if (toggleID == PartTimerRules.IsRunningID)
		{
			provider = _isRunningToggleProvider ?? (_isRunningToggleProvider = new IsRunningToggleProvider(this));
			return true;
		}
		provider = null;
		return false;
	}

	/// <summary>
	/// Will be called to display any additional expanded debugging UI for this component in the part debugger.
	/// </summary>
	public override void DoExpandedDebugGui(QuickGui gui)
	{
		base.DoExpandedDebugGui(gui);
		gui.Label($"<white>Is Running:</white> {IsRunning}");
		gui.Label($"<white>Time Remaining:</white> {TimeRemaining}");
		if (gui.Button("Start/Restart"))
		{
			OnStartTriggered(null, null);
		}
		if (gui.Button("Stop"))
		{
			OnStopTriggered(null, null);
		}
	}

	/// <summary>
	/// Called when this component is added to a part.
	/// </summary>
	protected sealed override void OnAddedToPart2(Part part)
	{
		if (Rules.StartTrigger != null)
		{
			_startTrigger = Rules.StartTrigger.Get(part);
			_startTrigger.Triggered += OnStartTriggered;
		}
		if (Rules.StopTrigger != null)
		{
			_stopTrigger = Rules.StopTrigger.Get(part);
			_stopTrigger.Triggered += OnStopTriggered;
		}
		if (Rules.ResetTrigger != null)
		{
			_resetTrigger = Rules.ResetTrigger.Get(part);
			_resetTrigger.Triggered += OnResetTriggered;
		}
	}

	/// <summary>
	/// Called when this component is removed from its part.
	/// </summary>
	protected sealed override void OnRemovedFromPart2(Part part)
	{
		if (_startTrigger != null)
		{
			_startTrigger.Triggered -= OnStartTriggered;
			_startTrigger = null;
		}
		if (_stopTrigger != null)
		{
			_stopTrigger.Triggered -= OnStopTriggered;
			_stopTrigger = null;
		}
		if (_resetTrigger != null)
		{
			_resetTrigger.Triggered -= OnResetTriggered;
			_resetTrigger = null;
		}
	}

	/// <summary>
	/// Called when this component becomes operational.
	/// </summary>
	protected sealed override void OnOperational()
	{
		bool wasToggleOn = ((IComponentToggleProvider)this).IsToggleOn;
		if (IsRunning)
		{
			_triggerTime += Sim.LogicalTime;
			GetManager().EnqueueTimer(this);
		}
		else if (_triggerTime == Time.NegativeInfinity)
		{
			if (Rules.StartExpired)
			{
				_triggerTime = 0f;
			}
			if (Rules.AutoStart)
			{
				StartTimer(resetIfZero: false);
			}
		}
		bool isToggleOn = ((IComponentToggleProvider)this).IsToggleOn;
		if (wasToggleOn != isToggleOn)
		{
			e_toggleChanged?.Invoke(this, EventArgs.Empty);
		}
	}

	/// <summary>
	/// Called when this component becomes non-operational.
	/// </summary>
	protected sealed override void OnNonOperational()
	{
		if (IsRunning)
		{
			GetManager().RemoveQueuedTimer(this);
			_triggerTime -= Sim.LogicalTime;
		}
	}

	/// <summary>
	/// Starts the timer running, resetting its countdown if already at 0.
	/// </summary>
	private void StartTimer(bool resetIfZero)
	{
		if (IsRunning)
		{
			return;
		}
		if ((resetIfZero && _triggerTime <= Time.Zero) || _triggerTime == Time.NegativeInfinity)
		{
			_triggerTime = Rules.Duration.GetValue(Part, 1f);
			if (_triggerTime != Time.NegativeInfinity)
			{
				e_toggleChanged?.Invoke(this, EventArgs.Empty);
			}
		}
		IsRunning = true;
		if (Rules.TriggerWhenStarted)
		{
			Triggered?.Invoke(this, TriggerEventArgs.Default);
		}
	}

	/// <summary>
	/// Called when the timer should be triggered.
	/// </summary>
	private void OnTimerTriggered(PartTimerManager manager)
	{
		Triggered?.Invoke(this, TriggerEventArgs.Default);
		if (IsOperational && IsRunning)
		{
			if (Rules.Repeats)
			{
				_triggerTime += Rules.Duration.GetValue(Part, 1f);
				manager.EnqueueTimer(this);
				return;
			}
			p_isRunning = false;
			_isRunningToggleProvider?.NotifyToggleChanged();
			_triggerTime -= Sim.LogicalTime;
			e_toggleChanged?.Invoke(this, EventArgs.Empty);
		}
	}

	/// <summary>
	/// Called when the trigger should be started.
	/// </summary>
	private void OnStartTriggered(object? sender, EventArgs? e)
	{
		StartTimer(resetIfZero: true);
	}

	/// <summary>
	/// Called when the trigger should be stopped.
	/// </summary>
	private void OnStopTriggered(object? sender, EventArgs? e)
	{
		IsRunning = false;
	}

	/// <summary>
	/// Called when the trigger should be reset.
	/// </summary>
	private void OnResetTriggered(object? sender, EventArgs e)
	{
		bool wasToggleOn = ((IComponentToggleProvider)this).IsToggleOn;
		_triggerTime = Rules.DurationAfterResetTrigger?.GetValue(Part, 1f) ?? ((float)Rules.Duration.GetValue(Part, 1f));
		if (IsOperational && IsRunning)
		{
			GetManager().RemoveQueuedTimer(this);
			_triggerTime += Sim.LogicalTime;
			GetManager().EnqueueTimer(this);
		}
		if (wasToggleOn != ((IComponentToggleProvider)this).IsToggleOn)
		{
			e_toggleChanged?.Invoke(this, EventArgs.Empty);
		}
	}

	/// <summary>
	/// Returns the PartTimerManager for this PartTimer's ship.
	/// </summary>
	private PartTimerManager GetManager()
	{
		if (!s_managers.TryGetValue(Ship, out PartTimerManager manager))
		{
			manager = new PartTimerManager(Ship);
			Sim.EnqueueDeterministic(Ship.UniqueID, Ship, (object? d) =>
			{
				Unsafe.As<Ship>(d).Components.Add(manager);
			});
			s_managers.Add(Ship, manager);
		}
		return manager;
	}
}
