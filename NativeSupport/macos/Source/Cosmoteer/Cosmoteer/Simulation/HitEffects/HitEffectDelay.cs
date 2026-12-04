using System;
using System.Diagnostics.CodeAnalysis;
using System.Threading.Tasks;
using Cosmoteer.Ships;
using Halfling.Geometry;
using Halfling.Timing;

namespace Cosmoteer.Simulation.HitEffects;

/// <summary>
/// Performs a delay for a <see cref="T:Cosmoteer.Simulation.HitEffects.HitEffectRules" /> instance, storing the related data until overwritten.
/// </summary>
internal class HitEffectDelay
{
	private SimRoot? _sim;

	private Time _logicalTimeAtStart;

	private Time _delay;

	private Vector2 _worldPointAtStart;

	private Vector2 _anchorRelativeLocation;

	private Ship? _hitShip;

	/// <summary>
	/// Whether the delay is currently running.
	/// </summary>
	[MemberNotNullWhen(true, "_sim")]
	public bool IsRunning
	{
		[MemberNotNullWhen(true, "_sim")]
		get;
		[MemberNotNullWhen(true, "_sim")]
		private set;
	}

	/// <summary>
	/// The remaining time on the current delay. Returns 0 if no delay is running.
	/// </summary>
	public Time RemainingDelay
	{
		get
		{
			if (!IsRunning)
			{
				return 0f;
			}
			return _delay - (_sim.LogicalTime - _logicalTimeAtStart);
		}
	}

	/// <summary>
	/// The current world point of the hit effect.
	/// </summary>
	public Vector2 CurrentWorldPoint
	{
		get
		{
			if (!IsAnchoredToShip())
			{
				return _worldPointAtStart;
			}
			return _hitShip.DetTransformPointToWorld(_anchorRelativeLocation);
		}
	}

	/// <summary>
	/// Start the delay with a length specified by the <paramref name="delay" /> parameter, returning the adjusted <paramref name="worldPoint" /> on completion.
	/// </summary>
	/// <returns>The <paramref name="worldPoint" /> adjusted for the delay.</returns>
	/// <exception cref="T:System.InvalidOperationException">Thrown when delay is already running.</exception>
	public ValueTask<Vector2> StartDelay(SimRoot sim, Time delay, Vector2 worldPoint, Ship? hitShip)
	{
		if (IsRunning)
		{
			throw new InvalidOperationException("The delay is already running.");
		}
		SetupDelay(sim, delay, worldPoint, hitShip);
		return StartDelay();
	}

	/// <summary>
	/// Starts a new delay with a length specified by the <paramref name="delay" /> parameter, returning the adjusted <paramref name="worldPoint" /> on completion.
	/// </summary>
	/// <inheritdoc cref="M:Cosmoteer.Simulation.HitEffects.HitEffectDelay.StartDelay(Cosmoteer.Simulation.SimRoot,Halfling.Timing.Time,Halfling.Geometry.Vector2,Cosmoteer.Ships.Ship)" />
	public static ValueTask<Vector2> Delay(SimRoot sim, Time delay, Vector2 worldPoint, Ship? hitShip)
	{
		if (delay <= 0f)
		{
			return ValueTask.FromResult(worldPoint);
		}
		HitEffectDelay hitEffectDelay = new HitEffectDelay();
		return hitEffectDelay.StartDelay(sim, delay, worldPoint, hitShip);
	}

	/// <inheritdoc cref="M:Cosmoteer.Simulation.HitEffects.HitEffectDelay.Delay(Cosmoteer.Simulation.SimRoot,Halfling.Timing.Time,Halfling.Geometry.Vector2,Cosmoteer.Ships.Ship)" />
	/// <param name="hitEffectDelay">The <see cref="T:Cosmoteer.Simulation.HitEffects.HitEffectDelay" /> instance created for this delay.</param>
	public static ValueTask<Vector2> Delay(SimRoot sim, Time delay, Vector2 worldPoint, Ship? hitShip, out HitEffectDelay hitEffectDelay)
	{
		hitEffectDelay = new HitEffectDelay();
		return hitEffectDelay.StartDelay(sim, delay, worldPoint, hitShip);
	}

	[MemberNotNull("_sim")]
	private void SetupDelay(SimRoot sim, Time delay, Vector2 worldPoint, Ship? hitShip)
	{
		_sim = sim;
		_logicalTimeAtStart = _sim.LogicalTime;
		_delay = delay;
		_worldPointAtStart = worldPoint;
		_hitShip = hitShip;
	}

	private async ValueTask<Vector2> StartDelay()
	{
		_logicalTimeAtStart = _sim.LogicalTime;
		if (_delay <= 0f)
		{
			return _worldPointAtStart;
		}
		IsRunning = true;
		if (IsAnchoredToShip())
		{
			_anchorRelativeLocation = _hitShip.DetTransformPointFromWorld(_worldPointAtStart);
			await _sim.UntilLogicalTimeElapsed(_delay);
			IsRunning = false;
			return CurrentWorldPoint;
		}
		_anchorRelativeLocation = _worldPointAtStart;
		await _sim.UntilLogicalTimeElapsed(_delay);
		IsRunning = false;
		return _worldPointAtStart;
	}

	[MemberNotNullWhen(true, "_hitShip")]
	private bool IsAnchoredToShip()
	{
		if (_hitShip != null)
		{
			return _hitShip.ExistsInSim(_sim);
		}
		return false;
	}
}
