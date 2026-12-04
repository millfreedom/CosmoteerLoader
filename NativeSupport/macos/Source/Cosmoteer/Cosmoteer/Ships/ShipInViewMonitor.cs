using System;
using System.Runtime.CompilerServices;
using Cosmoteer.Simulation;
using Halfling.Scene2D;

namespace Cosmoteer.Ships;

/// <summary>
/// Allows callers to subscribe for callbacks when a ship enters or leaves the local player's screen and sight range.
/// This is intended to control when media effects are played and is NOT deterministic.
/// </summary>
internal class ShipInViewMonitor : ShipComponent
{
	private static readonly ConditionalWeakTable<Ship, ShipInViewMonitor> s_monitors = new ConditionalWeakTable<Ship, ShipInViewMonitor>();

	private bool _inView;

	private Action<Ship, bool>? _onInViewChanged;

	/// <summary>
	/// Creates a new ShipInViewMonitor.
	/// </summary>
	private ShipInViewMonitor()
	{
		UpdateBucket = 2;
	}

	/// <summary>
	/// The specified callback will be called when the specified ship enters or leaves the local player's view.
	/// </summary>
	public static void Subscribe(Ship ship, Action<Ship, bool> onInViewChanged)
	{
		if (ship == null)
		{
			throw new ArgumentNullException("ship");
		}
		if (onInViewChanged == null)
		{
			throw new ArgumentNullException("onInViewChanged");
		}
		ShipInViewMonitor monitor = s_monitors.GetValue(ship, (Ship s) =>
		{
			ShipInViewMonitor shipInViewMonitor2 = new ShipInViewMonitor();
			s.Components.Add(shipInViewMonitor2);
			return shipInViewMonitor2;
		});
		lock (monitor)
		{
			ShipInViewMonitor shipInViewMonitor = monitor;
			shipInViewMonitor._onInViewChanged = (Action<Ship, bool>)Delegate.Combine(shipInViewMonitor._onInViewChanged, onInViewChanged);
			SimRoot sim = monitor.Sim;
			if (sim != null)
			{
				sim.EnqueueNonDeterministic(() =>
				{
					if (monitor._onInViewChanged != null)
					{
						monitor.UpdatingEnabled = true;
					}
				});
			}
			else
			{
				monitor.UpdatingEnabled = true;
			}
		}
	}

	/// <summary>
	/// The specified callback will no longer be called when the specified ship enters or leaves the local player's view.
	/// </summary>
	public static void Unsubscribe(Ship ship, Action<Ship, bool> onInViewChanged)
	{
		if (ship == null)
		{
			throw new ArgumentNullException("ship");
		}
		if (onInViewChanged == null)
		{
			throw new ArgumentNullException("onInViewChanged");
		}
		if (!s_monitors.TryGetValue(ship, out ShipInViewMonitor monitor))
		{
			return;
		}
		lock (monitor)
		{
			ShipInViewMonitor shipInViewMonitor = monitor;
			shipInViewMonitor._onInViewChanged = (Action<Ship, bool>)Delegate.Remove(shipInViewMonitor._onInViewChanged, onInViewChanged);
			if (monitor._onInViewChanged != null)
			{
				return;
			}
			SimRoot sim = monitor.Sim;
			if (sim != null)
			{
				sim.EnqueueNonDeterministic(() =>
				{
					if (monitor._onInViewChanged == null)
					{
						monitor.UpdatingEnabled = false;
					}
				});
			}
			else
			{
				monitor.UpdatingEnabled = false;
			}
		}
	}

	/// <summary>
	/// Called when this SceneComponent has been activated.
	/// This method will be called before events are fired.
	/// </summary>
	protected sealed override void OnComponentActivated()
	{
		_inView = Ship.IsInView;
	}

	/// <summary>
	/// Updates this component's logic. By overriding this method, this component will be automatically
	/// inserted into the SceneRoot's Updateables collection.
	/// </summary>
	protected override void Update(SceneRoot root)
	{
		bool inView = Ship.IsInView;
		if (inView != _inView)
		{
			_inView = inView;
			_onInViewChanged?.Invoke(Ship, inView);
		}
	}
}
