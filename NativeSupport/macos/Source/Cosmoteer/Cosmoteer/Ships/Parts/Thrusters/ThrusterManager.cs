using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using Cosmoteer.Game.Multiplayer;
using Halfling;
using Halfling.Geometry;
using Halfling.Physics2D.Dynamics;
using Halfling.Pooling;
using Halfling.Scene2D;
using Halfling.Timing;

namespace Cosmoteer.Ships.Parts.Thrusters;

/// <summary>
/// Manages all of the operational thrusters on a single ship.
/// </summary>
internal class ThrusterManager : PermanentShipComponent, IEnumerable<Thruster>, IEnumerable, Thruster.IThrusterManagerMembers
{
	/// <summary>
	/// Contains thruster and associated information.
	/// Sorts by its distance to the desired nfsrf.
	/// </summary>
	private readonly struct ThrusterInfo(Thruster thruster, Vector3 srf, Vector3 fsrf, Range<float> activationRange, float distToDesired) : IComparable<ThrusterInfo>
	{
		public readonly Thruster Thruster = thruster;

		public readonly Vector3 SRF = srf;

		public readonly Vector3 FSRF = fsrf;

		public readonly Range<float> ActivationRange = activationRange;

		private readonly float _distToDesired = distToDesired;

		public int CompareTo(ThrusterInfo st)
		{
			return _distToDesired.CompareTo(st._distToDesired);
		}
	}

	/// <summary>
	/// Stores temporary thruster calculation data.
	/// </summary>
	private class TempCalcData
	{
		public Vector3[] ThrusterSRFs = new Vector3[32];

		public Vector3[] ThrusterFSRFs = new Vector3[32];

		public Vector3[] ThrusterNFSRFs = new Vector3[32];

		public Range<float>[] ThrusterActivationRanges = new Range<float>[32];

		public void EnsureCapacity(int capacity)
		{
			Util.EnsureCapacity(ref ThrusterSRFs, capacity, keepData: false);
			Util.EnsureCapacity(ref ThrusterFSRFs, capacity, keepData: false);
			Util.EnsureCapacity(ref ThrusterNFSRFs, capacity, keepData: false);
			Util.EnsureCapacity(ref ThrusterActivationRanges, capacity, keepData: false);
		}
	}

	/// <summary>
	/// Specifies whether and how thruster activation ranges should be clamped when calculating thruster activation levels.
	/// </summary>
	public enum ActivationRangeType
	{
		/// <summary>
		/// The activation ranges will apply as normal.
		/// </summary>
		Normal,
		/// <summary>
		/// The activation ranges will not be applied.
		/// </summary>
		Unclamped,
		/// <summary>
		/// Only the subset of the activation range useful for deceleration will be allowed.
		/// </summary>
		Deceleration
	}

	private static readonly HashSet<Vector3> s_allowedCachedDirections;

	private readonly List<Thruster> _orderedThrusters = new List<Thruster>();

	private readonly List<Thruster> _orderedSoftOpThrusters = new List<Thruster>();

	private Time _lastCommandedTime = Time.MaxValue;

	private bool _needsRefreshFixedUpdatingEnabled;

	private Vector3 _magicSRF;

	private readonly Dictionary<(Vector3, Vector3, ActivationRangeType), (float Accel, Dictionary<Thruster, float> Activations)> _cachedAccelerations = new Dictionary<(Vector3, Vector3, ActivationRangeType), (float, Dictionary<Thruster, float>)>();

	/// <summary>
	/// Gets the number of operational thrusters on the ship.
	/// </summary>
	public int Count => _orderedThrusters.Count;

	/// <summary>
	/// Returns whether the ship is currently not undergoing any thrust.
	/// </summary>
	public bool HasZeroThrust => _orderedThrusters.All((Thruster t) => t.ActivationLevel.Equals(0f));

	/// <summary>
	/// Gets the world-relative linear acceleration due to thrusters.
	/// </summary>
	public Vector2 WorldLinearAcceleration { get; private set; }

	/// <summary>
	/// Gets the angular acceleration due to thrusters.
	/// </summary>
	public Angle AngularAcceleration { get; private set; }

	/// <summary>
	/// Initializes the ObjectPool.
	/// </summary>
	static ThrusterManager()
	{
		HashSet<Vector3> hashSet = new HashSet<Vector3>
		{
			new Vector3(1f, 0f, 0f),
			new Vector3(-1f, 0f, 0f),
			new Vector3(0f, 1f, 0f),
			new Vector3(0f, -1f, 0f),
			new Vector3(0f, 0f, 1f),
			new Vector3(0f, 0f, -1f)
		};
		foreach (Vector2 item in from d in Enum.GetValues<ShipFlightDirection>()
			select Vector2.FromAngle(d.ToDirection()))
		{
			hashSet.Add(item);
		}
		s_allowedCachedDirections = hashSet;
		ObjectPool<TempCalcData>.Allocator = () => new TempCalcData();
	}

	/// <summary>
	/// Creates a new thruster manager component.
	/// </summary>
	public ThrusterManager(Ship ship)
		: base(ship)
	{
		FixedUpdateBucket = -9;
		SetNeedsRefreshFixedUpdatingEnabled();
		ship.Parts.PartsChanged += delegate
		{
			_cachedAccelerations.Clear();
		};
		ship.Commands.CommandExecutionGained += delegate
		{
			SetNeedsRefreshFixedUpdatingEnabled();
		};
		ship.StructureContiguity.ShipSplitting += OnShipSplitting;
		ship.Components.Add(this);
	}

	/// <summary>
	/// Generates the integrity hash for the ship's thrusters.
	/// </summary>
	public void GetIntegrityHash(IntegrityHash iHash)
	{
		FixedUpdatingEnabled.GetIntegrityHash(iHash);
		_orderedThrusters.Count.GetIntegrityHash(iHash);
		for (int i = 0; i < _orderedThrusters.Count; i++)
		{
			_orderedThrusters[i].GetIntegrityHash(iHash);
		}
	}

	/// <summary>
	/// Calculates all thruster activation levels according to the desired ship-relative force.
	/// Call CommitActivationLevels to apply the calculated activations to the thrusters.
	/// </summary>
	/// <returns>The actual SRF to which the thrusters have been calculated.</returns>
	public Vector3 CalculateDesiredSRF(Vector3 desiredSRF, Time interval, Vector3 srfFactors, ActivationRangeType activationRangeType = ActivationRangeType.Normal, bool setMagicSRF = true)
	{
		Mathx.SinCos(Ship.FlightDirection, out var sinRot, out var cosRot);
		int count = _orderedSoftOpThrusters.Count;
		for (int i = 0; i < count; i++)
		{
			_orderedSoftOpThrusters[i].UncomittedActivationLevel = 0f;
		}
		if (desiredSRF == Vector3.Zero)
		{
			if (setMagicSRF)
			{
				_magicSRF = Vector3.Zero;
			}
			return Vector3.Zero;
		}
		Vector3 initialDesiredSRF = desiredSRF;
		TempCalcData calcData = ObjectPool<TempCalcData>.Alloc();
		calcData.EnsureCapacity(count);
		Vector3[] thrusterSRFs = calcData.ThrusterSRFs;
		Vector3[] thrusterFSRFs = calcData.ThrusterFSRFs;
		Vector3[] thrusterNFSRFs = calcData.ThrusterNFSRFs;
		Range<float>[] thrusterActivationRanges = calcData.ThrusterActivationRanges;
		for (int j = 0; j < count; j++)
		{
			Thruster t = _orderedSoftOpThrusters[j];
			thrusterSRFs[j] = t.GetSRF();
			thrusterFSRFs[j] = _RotateAndFactorSRF(thrusterSRFs[j]);
			thrusterNFSRFs[j] = thrusterFSRFs[j].Normalize();
			thrusterActivationRanges[j] = new Range<float>(t.MinActivation, t.MaxActivation);
			switch (activationRangeType)
			{
			case ActivationRangeType.Normal:
			{
				ref Range<float> range2 = ref thrusterActivationRanges[j];
				if (range2.Max > 0f)
				{
					range2.Max = Mathx.Min(range2.Max, Mathx.Max(Mathx.Max(t.ActivationLevel, 0f) + interval / t.ActivationIncreaseTime, t.ActivationRecoveryLevel));
				}
				if (range2.Min < 0f)
				{
					range2.Min = Mathx.Max(range2.Min, Mathx.Min(Mathx.Min(t.ActivationLevel, 0f) - interval / t.ActivationIncreaseTime, t.ActivationRecoveryLevel));
				}
				break;
			}
			case ActivationRangeType.Deceleration:
			{
				ref Range<float> range = ref thrusterActivationRanges[j];
				float activationIncreaseTime = t.ActivationIncreaseTime;
				if (activationIncreaseTime > 0f)
				{
					if (range.Max > 0f)
					{
						range.Max = Mathx.Min(range.Max, Mathx.Min(range.Max * activationIncreaseTime, Ship.Rules.MaxRampUpTimeForDeceleration) / activationIncreaseTime);
					}
					if (range.Min < 0f)
					{
						range.Min = Mathx.Max(range.Min, Mathx.Max(range.Min * activationIncreaseTime, 0f - Ship.Rules.MaxRampUpTimeForDeceleration) / activationIncreaseTime);
					}
				}
				break;
			}
			}
		}
		for (int iter = 0; iter < Ship.Rules.ThrusterSolverIterations; iter++)
		{
			bool zeroTorque = iter == 0;
			Vector3 desiredFSRF = _RotateAndFactorSRF(desiredSRF, zeroTorque);
			Vector3 desiredNFSRF = desiredFSRF.Normalize();
			using TempList<ThrusterInfo> thrusterInfos = TempList<ThrusterInfo>.Alloc();
			for (int k = 0; k < count; k++)
			{
				Thruster t2 = _orderedSoftOpThrusters[k];
				Vector3 srf = thrusterSRFs[k];
				Vector3 fsrf = zeroTorque ? _RotateAndFactorSRF(thrusterSRFs[k], true) : thrusterFSRFs[k];
				Vector3 nfsrf = thrusterNFSRFs[k];
				Range<float> activationRange = thrusterActivationRanges[k];
				float distToDesired = float.MaxValue;
				if (t2.UncomittedActivationLevel < activationRange.Max)
				{
					distToDesired = (nfsrf - desiredNFSRF).LengthSquared;
				}
				if (t2.UncomittedActivationLevel > activationRange.Min)
				{
					distToDesired = Mathx.Min(distToDesired, (-nfsrf - desiredNFSRF).LengthSquared);
				}
				thrusterInfos.Add(new ThrusterInfo(t2, srf, fsrf, activationRange, distToDesired));
			}
			thrusterInfos.Sort();
			foreach (ThrusterInfo item in thrusterInfos)
			{
				ThrusterInfo st = item;
				float oldActivation = st.Thruster.UncomittedActivationLevel;
				float activationDelta = desiredFSRF.Dot(in st.FSRF) / st.FSRF.LengthSquared;
				float newActivation = Mathx.Clamp(oldActivation + activationDelta, st.ActivationRange);
				float activationDiff = newActivation - oldActivation;
				st.Thruster.UncomittedActivationLevel = newActivation;
				desiredSRF -= activationDiff * st.SRF;
				desiredFSRF -= activationDiff * st.FSRF;
			}
		}
		ObjectPool<TempCalcData>.Recycle(calcData);
		Vector3 actualSRF = initialDesiredSRF - desiredSRF;
		if (setMagicSRF)
		{
			_magicSRF.XY = Vector2.Zero;
			if (Ship.Rules.MaxLinearMagicAcceleration > 0f)
			{
				Vector2 desiredLinearMagicSRF = desiredSRF.XY;
				if (desiredLinearMagicSRF != Vector2.Zero)
				{
					float maxLinearMagicSRF = Ship.Rules.MaxLinearMagicAcceleration * Ship.Physics.Body.Mass;
					if (actualSRF.XY.LengthSquared < maxLinearMagicSRF.Squared())
					{
						maxLinearMagicSRF = Mathx.Min(maxLinearMagicSRF - actualSRF.XY.Length, desiredLinearMagicSRF.Length);
						if (maxLinearMagicSRF > 0f)
						{
							_magicSRF.XY = maxLinearMagicSRF * desiredLinearMagicSRF.Normalize();
							actualSRF.XY += _magicSRF.XY;
						}
					}
				}
			}
			_magicSRF.Z = 0f;
			if (Ship.Rules.MaxAngularMagicAcceleration > 0f)
			{
				float desiredAngularSRF = desiredSRF.Z;
				if (desiredAngularSRF != 0f)
				{
					float maxAngularMagicSRF = Ship.Rules.MaxAngularMagicAcceleration * Ship.Physics.Body.Inertia;
					if (Mathx.Abs(actualSRF.Z) < maxAngularMagicSRF)
					{
						maxAngularMagicSRF = Mathx.Min(maxAngularMagicSRF - Mathx.Abs(actualSRF.Z), Mathx.Abs(desiredAngularSRF));
						if (maxAngularMagicSRF > 0f)
						{
							_magicSRF.Z = maxAngularMagicSRF * (float)Mathx.Sign(desiredAngularSRF);
							actualSRF.Z += _magicSRF.Z;
						}
					}
				}
			}
		}
		if (_RotateAndFactorSRF(actualSRF).Dot(_RotateAndFactorSRF(initialDesiredSRF)) < 0f)
		{
			return CalculateDesiredSRF(Vector3.Zero, interval, srfFactors, activationRangeType, setMagicSRF: false);
		}
		return actualSRF;
		Vector3 _RotateAndFactorSRF(Vector3 result, bool flag = false)
		{
			result.XY = new Vector2((result.X * cosRot - result.Y * sinRot) * srfFactors.X, (result.X * sinRot + result.Y * cosRot) * srfFactors.Y);
			result.Z = (flag ? 0f : (result.Z * srfFactors.Z));
			return result;
		}
	}

	/// <summary>
	/// Calculates all thruster activation levels according to the desired world-relative force.
	/// Call CommitActivationLevels to apply the calculated activations to the thrusters.
	/// </summary>
	/// <returns>The actual WRF to which the thrusters have been calculated.</returns>
	public Vector3 CalculateDesiredWRF(Vector3 desiredWRF, Time interval, Vector3 srfFactors, ActivationRangeType activationRangeType = ActivationRangeType.Normal)
	{
		float rot = 0f - (float)Ship.DetRotation;
		Mathx.SinCos(rot, out var cosRot, out var sinRot);
		Vector3 desiredSRF = new Vector3(desiredWRF.X * cosRot - desiredWRF.Y * sinRot, desiredWRF.X * sinRot + desiredWRF.Y * cosRot, desiredWRF.Z);
		Vector3 actualSRF = CalculateDesiredSRF(desiredSRF, interval, srfFactors, activationRangeType);
		Mathx.SinCos(0f - rot, out sinRot, out cosRot);
		return new Vector3(actualSRF.X * cosRot - actualSRF.Y * sinRot, actualSRF.X * sinRot + actualSRF.Y * cosRot, actualSRF.Z);
	}

	/// <summary>
	/// Calculates all thruster activation levels according to the desired ship-relative acceleration.
	/// Call CommitActivationLevels to apply the calculated activations to the thrusters.
	/// </summary>
	/// <returns>The actual SRA to which the thrusters have been calculated.</returns>
	public Vector3 CalculateDesiredSRA(Vector3 desiredSRA, Time interval, Vector3 srfFactors, ActivationRangeType activationRangeType = ActivationRangeType.Normal)
	{
		float mass = Ship.Physics.Body.Mass;
		float inertia = Ship.Physics.Body.IntertiaAboutCentroid;
		Vector3 desiredSRF = new Vector3(desiredSRA.X * mass, desiredSRA.Y * mass, desiredSRA.Z * inertia);
		Vector3 actualSRF = CalculateDesiredSRF(desiredSRF, interval, srfFactors, activationRangeType);
		return new Vector3(actualSRF.X / mass, actualSRF.Y / mass, actualSRF.Z / inertia);
	}

	/// <summary>
	/// Calculates all thruster activation levels according to the desired ship-relative acceleration.
	/// Call CommitActivationLevels to apply the calculated activations to the thrusters.
	/// </summary>
	/// <returns>The actual WRA to which the thrusters have been calculated.</returns>
	public Vector3 CalculateDesiredWRA(Vector3 desiredWRA, Time interval, Vector3 srfFactors, ActivationRangeType activationRangeType = ActivationRangeType.Normal)
	{
		float mass = Ship.Physics.Body.Mass;
		float inertia = Ship.Physics.Body.IntertiaAboutCentroid;
		Vector3 desiredWRF = new Vector3(desiredWRA.X * mass, desiredWRA.Y * mass, desiredWRA.Z * inertia);
		Vector3 actualWRF = CalculateDesiredWRF(desiredWRF, interval, srfFactors, activationRangeType);
		return new Vector3(actualWRF.X / mass, actualWRF.Y / mass, actualWRF.Z / inertia);
	}

	/// <summary>
	/// Calculates all thruster activation levels according to the desired ship-relative velocity.
	/// Call CommitActivationLevels to apply the calculated activations to the thrusters.
	/// </summary>
	public void CalculateDesiredSRV(Vector3 desiredSRV, Time interval, Vector3 srfFactors, ActivationRangeType activationRangeType = ActivationRangeType.Normal)
	{
		Vector3 desiredSRA = desiredSRV - GetCurrentSRV();
		CalculateDesiredSRA(desiredSRA, interval, srfFactors, activationRangeType);
	}

	/// <summary>
	/// Returns the current ship-relative velocity.
	/// </summary>
	public Vector3 GetCurrentSRV()
	{
		Vector3 curWRV = new Vector3((Vector2)Ship.Physics.Body.LinearVelocity, Ship.Physics.Body.AngularVelocity);
		float rot = 0f - (float)Ship.DetRotation;
		Mathx.SinCos(rot, out var sinRot, out var cosRot);
		return new Vector3(curWRV.X * cosRot - curWRV.Y * sinRot, curWRV.X * sinRot + curWRV.Y * cosRot, curWRV.Z);
	}

	/// <summary>
	/// Calculates all thruster activation levels according to the desired world-relative velocity.
	/// Call CommitActivationLevels to apply the calculated activations to the thrusters.
	/// </summary>
	public void CalculateDesiredWRV(Vector3 desiredWRV, Time interval, Vector3 srfFactors, ActivationRangeType activationRangeType = ActivationRangeType.Normal)
	{
		Vector3 desiredWRA = desiredWRV - new Vector3((Vector2)Ship.Physics.Body.LinearVelocity, Ship.Physics.Body.AngularVelocity);
		CalculateDesiredWRA(desiredWRA, interval, srfFactors, activationRangeType);
	}

	/// <summary>
	/// Must be called after calling a CalculateDesired* method to actually commit the calculated
	/// activation levels to the thrusters.
	/// </summary>
	public void CommitActivationLevels(Time interval)
	{
		int count = _orderedThrusters.Count;
		for (int i = 0; i < count; i++)
		{
			Thruster t = _orderedThrusters[i];
			float uncomitted = t.UncomittedActivationLevel;
			float activation = t.ActivationLevel;
			float recovery = t.ActivationRecoveryLevel;
			if (uncomitted >= 0f)
			{
				if (recovery < 0f)
				{
					recovery = 0f;
					activation = 0f;
				}
				if (uncomitted > activation)
				{
					float recoveryAmount = interval / t.ActivationIncreaseTime;
					recovery = Mathx.MoveToward(recovery, uncomitted, recoveryAmount);
					activation = Mathx.Min(uncomitted, recovery);
				}
				else
				{
					float activationAmount = interval / t.ActivationDecreaseTime;
					activation = Mathx.MoveToward(activation, uncomitted, activationAmount);
					float recoveryAmount2 = interval / t.ActivationRecoveryTime;
					recovery = Mathx.Max(Mathx.MoveToward(recovery, uncomitted, recoveryAmount2), activation);
				}
			}
			else
			{
				if (activation > 0f)
				{
					activation = 0f;
					recovery = 0f;
				}
				if (uncomitted < activation)
				{
					float recoveryAmount3 = interval / t.ActivationIncreaseTime;
					recovery = Mathx.MoveToward(recovery, uncomitted, recoveryAmount3);
					activation = Mathx.Max(uncomitted, recovery);
				}
				else
				{
					float activationAmount2 = interval / t.ActivationDecreaseTime;
					activation = Mathx.MoveToward(activation, uncomitted, activationAmount2);
					float recoveryAmount4 = interval / t.ActivationRecoveryTime;
					recovery = Mathx.Min(Mathx.MoveToward(recovery, uncomitted, recoveryAmount4), activation);
				}
			}
			t.ActivationRecoveryLevel = recovery;
			t.ActivationLevel = activation;
		}
	}

	/// <summary>
	/// Zeroes the activation levels of all thrusters. No need to call CommitActivationLevels().
	/// </summary>
	public void ZeroActivationLevels()
	{
		int count = _orderedThrusters.Count;
		for (int i = 0; i < count; i++)
		{
			Thruster t = _orderedThrusters[i];
			t.ActivationLevel = 0f;
			t.ActivationRecoveryLevel = 0f;
		}
		_magicSRF = Vector3.Zero;
	}

	/// <summary>
	/// Calculates the maximum acceleration of this ship in the specified direction.
	/// </summary>
	public float CalculateMaximumAcceleration(Vector3 direction, Time interval, Vector3 srfFactors, ActivationRangeType activationRangeType)
	{
		Vector3 v = direction * 1000f;
		return Mathx.Max(CalculateDesiredSRA(v, interval, srfFactors, activationRangeType).ScalarProjectOnto(in v), 0f);
	}

	/// <summary>
	/// Calculates the amount of time it will take for thrusters to ramp from their currently levels to their uncomitted levels.
	/// </summary>
	public void CalculateRampTimes(out float rampUpTime, out float rampDownTime)
	{
		float totalRampUpTime = 0f;
		float totalRampUpPower = 0f;
		float totalRampDownTime = 0f;
		float totalRampDownPower = 0f;
		int count = _orderedThrusters.Count;
		for (int i = 0; i < count; i++)
		{
			Thruster t = _orderedThrusters[i];
			if (t.UncomittedActivationLevel >= 0f)
			{
				float cur = Mathx.Max(Mathx.Max(t.ActivationLevel, t.ActivationRecoveryLevel), 0f);
				float power = Mathx.Max(t.UncomittedActivationLevel, cur) * t.Force;
				float delta = t.UncomittedActivationLevel - cur;
				if (delta >= 0f)
				{
					totalRampUpTime += delta * (float)t.ActivationIncreaseTime * power;
					totalRampUpPower += power;
				}
				else
				{
					totalRampDownTime += (0f - delta) * (float)t.ActivationDecreaseTime * power;
					totalRampDownPower += power;
				}
			}
			else
			{
				float cur2 = Mathx.Min(Mathx.Min(t.ActivationLevel, t.ActivationRecoveryLevel), 0f);
				float power2 = Mathx.Min(t.UncomittedActivationLevel, cur2) * (0f - t.Force);
				float delta2 = t.UncomittedActivationLevel - cur2;
				if (delta2 <= 0f)
				{
					totalRampUpTime += (0f - delta2) * (float)t.ActivationIncreaseTime * power2;
					totalRampUpPower += power2;
				}
				else
				{
					totalRampDownTime += delta2 * (float)t.ActivationDecreaseTime * power2;
					totalRampDownPower += power2;
				}
			}
		}
		rampUpTime = ((totalRampUpPower > 0f) ? (totalRampUpTime / totalRampUpPower) : 0f);
		rampDownTime = ((totalRampDownTime > 0f) ? (totalRampDownTime / totalRampDownPower) : 0f);
	}

	/// <summary>
	/// Calculates and returns the maximum acceleration and ramp times of this ship in the specified direction,
	/// caching the result for future calls of this method.
	/// </summary>
	public (float Accel, float RampUpTime, float RampDownTime) CalculateMaximumAccelerationAndRampTimeCached(Vector3 direction, Time interval, Vector3 srfFactors, ActivationRangeType activationRangeType)
	{
		(Vector3, Vector3, ActivationRangeType) key = (direction, srfFactors, activationRangeType);
		if (_cachedAccelerations.TryGetValue(key, out (float, Dictionary<Thruster, float>) pair))
		{
			foreach (var (t, activation) in pair.Item2)
			{
				t.UncomittedActivationLevel = activation;
			}
		}
		else
		{
			pair.Item1 = CalculateMaximumAcceleration(direction, interval, srfFactors, activationRangeType);
			pair.Item2 = new Dictionary<Thruster, float>();
			foreach (Thruster t2 in _orderedThrusters)
			{
				pair.Item2.Add(t2, t2.UncomittedActivationLevel);
			}
			if (s_allowedCachedDirections.Contains(direction))
			{
				_cachedAccelerations.Add(key, pair);
			}
		}
		CalculateRampTimes(out var rampUpTime, out var rampDownTime);
		return (Accel: pair.Item1, RampUpTime: rampUpTime, RampDownTime: rampDownTime);
	}

	/// <summary>
	/// Returns an enumerator that iterates through all of the operational thrusters on the ship.
	/// </summary>
	IEnumerator IEnumerable.GetEnumerator()
	{
		return GetEnumerator();
	}

	/// <summary>
	/// Returns an enumerator that iterates through all of the operational thrusters on the ship.
	/// </summary>
	IEnumerator<Thruster> IEnumerable<Thruster>.GetEnumerator()
	{
		return GetEnumerator();
	}

	/// <summary>
	/// Returns an enumerator that iterates through all of the operational thrusters on the ship.
	/// </summary>
	public List<Thruster>.Enumerator GetEnumerator()
	{
		return _orderedThrusters.GetEnumerator();
	}

	/// <summary>
	/// Clears all cached acceleration values.
	/// </summary>
	public void ClearCachedAccelerations()
	{
		_cachedAccelerations.Clear();
	}

	/// <summary>
	/// Should be called ONLY BY A THRUSTER when it becomes operational.
	/// </summary>
	void Thruster.IThrusterManagerMembers.OnThrusterOperational(Thruster thruster)
	{
		if (thruster == null)
		{
			throw new ArgumentNullException("thruster");
		}
		if (thruster.Ship != Ship)
		{
			throw new InvalidOperationException("The specified thruster does not belong to this manager's ship.");
		}
		int index = ~_orderedThrusters.BinarySearch(thruster);
		_orderedThrusters.Insert(index, thruster);
		_cachedAccelerations.Clear();
		SetNeedsRefreshFixedUpdatingEnabled();
	}

	/// <summary>
	/// Should be called ONLY BY A THRUSTER when it becomes non-operational.
	/// </summary>
	void Thruster.IThrusterManagerMembers.OnThrusterNonOperational(Thruster thruster)
	{
		if (thruster == null)
		{
			throw new ArgumentNullException("thruster");
		}
		int index = _orderedThrusters.BinarySearch(thruster);
		_orderedThrusters.RemoveAt(index);
		_cachedAccelerations.Clear();
		SetNeedsRefreshFixedUpdatingEnabled();
	}

	/// <summary>
	/// Should be called ONLY BY A THRUSTER when it becomes "soft" operational.
	/// </summary>
	void Thruster.IThrusterManagerMembers.OnThrusterSoftOperational(Thruster thruster)
	{
		if (thruster == null)
		{
			throw new ArgumentNullException("thruster");
		}
		if (thruster.Ship != Ship)
		{
			throw new InvalidOperationException("The specified thruster does not belong to this manager's ship.");
		}
		int index = ~_orderedSoftOpThrusters.BinarySearch(thruster);
		_orderedSoftOpThrusters.Insert(index, thruster);
		_cachedAccelerations.Clear();
	}

	/// <summary>
	/// Should be called ONLY BY A THRUSTER when it becomes non-"soft"-operational.
	/// </summary>
	void Thruster.IThrusterManagerMembers.OnThrusterNonSoftOperational(Thruster thruster)
	{
		if (thruster == null)
		{
			throw new ArgumentNullException("thruster");
		}
		int index = _orderedSoftOpThrusters.BinarySearch(thruster);
		_orderedSoftOpThrusters.RemoveAt(index);
		_cachedAccelerations.Clear();
	}

	/// <summary>
	/// Updates this component at a fixed rate. By overriding this method, this component will be automatically
	/// inserted into the SceneRoot's FixedUpdateables collection.
	/// </summary>
	protected override void FixedUpdate(FixedUpdater fixedUpdater, SceneRoot root)
	{
		Time now = Sim.LogicalTime;
		if (Ship.Commands.CanExecuteCommands || _lastCommandedTime == Time.MaxValue)
		{
			_lastCommandedTime = now;
		}
		else
		{
			if (now >= _lastCommandedTime + Ship.Rules.UncommandedThrusterShutdownDelay)
			{
				ZeroActivationLevels();
				SetNeedsRefreshFixedUpdatingEnabled();
				return;
			}
			ClampUncommandedActivations();
		}
		ApplyThrusterForces();
	}

	/// <summary>
	/// Clamps the activation levels of all thrusters to between their uncommanded min and max activations.
	/// </summary>
	private void ClampUncommandedActivations()
	{
		int count = _orderedThrusters.Count;
		for (int i = 0; i < count; i++)
		{
			Thruster t = _orderedThrusters[i];
			t.ActivationLevel = Mathx.Clamp(t.ActivationLevel, t.Rules.MinUncommandedActivation.GetValue(t.Part, 1f), t.Rules.MaxUncommandedActivation.GetValue(t.Part, 1f));
		}
	}

	/// <summary>
	/// Applies each thruster's force given its location and activation level to the ship.
	/// </summary>
	private void ApplyThrusterForces()
	{
		Body body = Ship.Physics.Body;
		Vector2 worldCenter = body.WorldCenter;
		Vector3 totalWrf = Vector3.Zero;
		using TempList<Thruster> thrusters = TempList<Thruster>.Alloc(_orderedThrusters);
		foreach (Thruster t in thrusters)
		{
			Vector2 thrusterLoc = t.DetWorldLocation;
			t.ApplyForce(out var wrfAtThruster);
			totalWrf += new Vector3(wrfAtThruster.X, wrfAtThruster.Y, wrfAtThruster.Y * (thrusterLoc.X - worldCenter.X) - wrfAtThruster.X * (thrusterLoc.Y - worldCenter.Y));
		}
		if (_orderedSoftOpThrusters.Count > 0)
		{
			if (_magicSRF.XY != Vector2.Zero)
			{
				Vector2 magicWRF = _magicSRF.XY.RotateAroundOrigin(Ship.DetRotation);
				body.ApplyForce(magicWRF, body.WorldCenter);
				totalWrf.XY += magicWRF;
			}
			if (_magicSRF.Z != 0f)
			{
				body.ApplyTorque(_magicSRF.Z);
				totalWrf.Z += _magicSRF.Z;
			}
		}
		WorldLinearAcceleration = totalWrf.XY / body.Mass;
		AngularAcceleration = totalWrf.Z / body.Inertia;
	}

	/// <summary>
	/// Asserts that all thrusters are in the correct order.
	/// </summary>
	[Conditional("DEBUG")]
	private void AssertThrustersInOrder()
	{
		for (int i = 0; i < _orderedThrusters.Count - 1; i++)
		{
			Thruster t1 = _orderedThrusters[i];
			Thruster t2 = _orderedThrusters[i + 1];
		}
		for (int j = 0; j < _orderedSoftOpThrusters.Count - 1; j++)
		{
			Thruster t3 = _orderedSoftOpThrusters[j];
			Thruster t4 = _orderedSoftOpThrusters[j + 1];
		}
	}

	/// <summary>
	/// Refreshes whether fixed updating is enabled or disabled.
	/// </summary>
	private void SetNeedsRefreshFixedUpdatingEnabled()
	{
		if (Sim == null)
		{
			_Refresh();
		}
		else if (!_needsRefreshFixedUpdatingEnabled)
		{
			_needsRefreshFixedUpdatingEnabled = true;
			Sim.EnqueueDeterministic(Ship.UniqueID, _Refresh);
		}
		void _Refresh()
		{
			FixedUpdatingEnabled = _orderedThrusters.Count > 0 && (Ship.Commands.CanExecuteCommands || Sim.LogicalTime < _lastCommandedTime + Ship.Rules.UncommandedThrusterShutdownDelay);
			if (!FixedUpdatingEnabled)
			{
				WorldLinearAcceleration = Vector2.Zero;
				AngularAcceleration = Angle.Zero;
			}
			_needsRefreshFixedUpdatingEnabled = false;
		}
	}

	/// <summary>
	/// Called when the ship is splitting into another ship.
	/// </summary>
	private void OnShipSplitting(Ship oldShip, Ship newShip)
	{
		newShip.Thrusters._lastCommandedTime = _lastCommandedTime;
	}
}
