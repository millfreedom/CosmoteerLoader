using System.Runtime.CompilerServices;
using Halfling;
using Halfling.Geometry;
using Halfling.Scene2D;
using Halfling.Timing;

namespace Cosmoteer.Ships.Parts.Weapons;

/// <summary>
/// A chainable component that oscillates back and forth when operational.
/// </summary>
internal class Oscillator : OperationalChainablePartComponent
{
	private Time _startTime;

	/// <summary>
	/// Gets the rules for this oscillator.
	/// </summary>
	public new OscillatorRules Rules
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return Unsafe.As<OscillatorRules>(base.Rules);
		}
	}

	/// <summary>
	/// Creates a new Oscillator.
	/// </summary>
	public Oscillator(OscillatorRules rules)
		: base(rules)
	{
	}

	/// <summary>
	/// Called when this component becomes operational.
	/// </summary>
	protected sealed override void OnOperational()
	{
		if (Rules.Interpolate)
		{
			Ship.Parts.RegisterUpdateCallback(7, OnUpdate);
		}
		else
		{
			Ship.Parts.RegisterFixedUpdateCallback(-22, OnFixedUpdate);
		}
		if (Rules.ResetWhenOperational)
		{
			_startTime = GetTime() - Rules.Interval / 4f;
			InvalidateRotation();
		}
		else
		{
			_startTime += GetTime();
		}
	}

	/// <summary>
	/// Called when this component becomes non-operational.
	/// </summary>
	protected sealed override void OnNonOperational()
	{
		if (Rules.Interpolate)
		{
			Ship.Parts.UnregisterUpdateCallback(7, OnUpdate);
		}
		else
		{
			Ship.Parts.UnregisterFixedUpdateCallback(-22, OnFixedUpdate);
		}
		if (Rules.ResetWhenNonOperational)
		{
			_startTime = Time.Zero;
			InvalidateRotation();
		}
		else
		{
			_startTime -= GetTime();
		}
	}

	/// <summary>
	/// Called every fixed update to deterministically update this oscillator's rotation.
	/// </summary>
	private void OnFixedUpdate(FixedUpdater fixedUpdater, SceneRoot root)
	{
		InvalidateRotation();
	}

	/// <summary>
	/// Called every update to non-deterministically update this oscillator's rotation.
	/// </summary>
	private void OnUpdate(SceneRoot root)
	{
		InvalidateRotation();
	}

	/// <summary>
	/// Called when necessary to recalculate the rules-relative rotation of this component.
	/// </summary>
	protected override Direction GetRulesRotation()
	{
		Direction baseRot = base.GetRulesRotation();
		Time time = (IsOperational ? GetTime() : Time.Zero);
		return baseRot - Mathx.MirrorWave(time - _startTime, Rules.Interval) * (float)Rules.Angle;
	}

	/// <summary>
	/// Gets the current time to use for the purpose of calculating rotation.
	/// </summary>
	private Time GetTime()
	{
		if (!Rules.Interpolate)
		{
			return Sim.LogicalTime;
		}
		return Sim.Clock.Time;
	}
}
