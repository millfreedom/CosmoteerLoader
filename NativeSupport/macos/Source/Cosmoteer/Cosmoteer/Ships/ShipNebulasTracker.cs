using System;
using System.Collections.Generic;
using Cosmoteer.Data;
using Cosmoteer.Nebulas;
using Cosmoteer.Ships.Buffs;
using Halfling;
using Halfling.Physics2D.Dynamics.Drag;
using Halfling.Pooling;

namespace Cosmoteer.Ships;

/// <summary>
/// Tracks the nebulas in which a ship currently exists.
/// </summary>
internal class ShipNebulasTracker : SimpleShipComponent, SimNebulasManager.IShipNebulasTrackerMembers, IDragFactorSource
{
	private record struct NebulaState(NebulaTypeRules Type, float Strength, int ContiguityIndex, SimpleWholeShipBuffProvider[]? BuffProviders);

	private readonly List<NebulaState> _currentNebulas = new List<NebulaState>();

	/// <summary>
	/// Gets the number of nebulas in which this ship currently exists.
	/// </summary>
	public int Count => _currentNebulas.Count;

	/// <summary>
	/// Gets the type and strength of the nebula at the specified list index.
	/// </summary>
	public (NebulaTypeRules Type, float Strength) this[int i]
	{
		get
		{
			NebulaState state = _currentNebulas[i];
			return (Type: state.Type, Strength: state.Strength);
		}
	}

	/// <summary>
	/// Gets the nebula type, if any, with the strongest strength that is affecting this ship.
	/// </summary>
	public NebulaTypeRules? DominantType
	{
		get
		{
			NebulaTypeRules type = null;
			float strength = 0f;
			for (int i = 0; i < _currentNebulas.Count; i++)
			{
				NebulaState state = _currentNebulas[i];
				if (state.Strength > strength)
				{
					type = state.Type;
					strength = state.Strength;
				}
			}
			return type;
		}
	}

	/// <summary>
	/// Gets the factor by which the ship's nebulas should multiply its sight range.
	/// </summary>
	public float SightRangeFactor
	{
		get
		{
			float ret = 1f;
			for (int i = 0; i < _currentNebulas.Count; i++)
			{
				NebulaState state = _currentNebulas[i];
				ret *= Mathx.Lerp(1f, state.Type.SightRangeFactor, state.Strength);
			}
			return ret;
		}
	}

	/// <summary>
	/// Gets the factor by which the ship's nebulas should multiply its radar range.
	/// </summary>
	public float RadarRangeFactor
	{
		get
		{
			float ret = 1f;
			for (int i = 0; i < _currentNebulas.Count; i++)
			{
				NebulaState state = _currentNebulas[i];
				ret *= Mathx.Lerp(1f, state.Type.RadarRangeFactor, state.Strength);
			}
			return ret;
		}
	}

	/// <summary>
	/// Gets the factor by which the ship's nebulas should multiply its linear damping
	/// </summary>
	public float LinearDampingFactor
	{
		get
		{
			float ret = 1f;
			for (int i = 0; i < _currentNebulas.Count; i++)
			{
				NebulaState state = _currentNebulas[i];
				ret *= Mathx.Lerp(1f, state.Type.LinearDampingFactor, state.Strength);
			}
			return ret;
		}
	}

	float IDragFactorSource.LinearDragFactor => LinearDampingFactor;

	/// <summary>
	/// Gets the factor by which the ship's nebulas should multiply its angular damping
	/// </summary>
	public float AngularDampingFactor
	{
		get
		{
			float ret = 1f;
			for (int i = 0; i < _currentNebulas.Count; i++)
			{
				NebulaState state = _currentNebulas[i];
				ret *= Mathx.Lerp(1f, state.Type.AngularDampingFactor, state.Strength);
			}
			return ret;
		}
	}

	float IDragFactorSource.AngularDragFactor => AngularDampingFactor;

	/// <summary>
	/// Gets whether this ship's nebulas should hide it to outside observers not within the same index number.
	/// </summary>
	public int? HidesToOutsideObservers
	{
		get
		{
			for (int i = 0; i < _currentNebulas.Count; i++)
			{
				NebulaState state = _currentNebulas[i];
				float? hidesToOutsideObserversThreshold = state.Type.HidesToOutsideObserversThreshold;
				if (hidesToOutsideObserversThreshold.HasValue)
				{
					float threshold = hidesToOutsideObserversThreshold.GetValueOrDefault();
					if (state.Strength >= threshold)
					{
						return state.ContiguityIndex;
					}
				}
			}
			return null;
		}
	}

	/// <summary>
	/// Gets whether this ship's nebulas should hide its radar signature to outside observers not within the same index number.
	/// </summary>
	public int? HidesRadarToOutsideObservers
	{
		get
		{
			for (int i = 0; i < _currentNebulas.Count; i++)
			{
				NebulaState state = _currentNebulas[i];
				float? hidesRadarToOutsideObserversThreshold = state.Type.HidesRadarToOutsideObserversThreshold;
				if (hidesRadarToOutsideObserversThreshold.HasValue)
				{
					float threshold = hidesRadarToOutsideObserversThreshold.GetValueOrDefault();
					if (state.Strength >= threshold)
					{
						return state.ContiguityIndex;
					}
				}
			}
			return null;
		}
	}

	/// <summary>
	/// Gets whether this ship's nebulas should prohibit other ships from jumping in to it.
	/// </summary>
	public bool ProhibitFtlJumpIn
	{
		get
		{
			for (int i = 0; i < _currentNebulas.Count; i++)
			{
				NebulaState state = _currentNebulas[i];
				float? prohibitFtlJumpInThreshold = state.Type.ProhibitFtlJumpInThreshold;
				if (prohibitFtlJumpInThreshold.HasValue)
				{
					float threshold = prohibitFtlJumpInThreshold.GetValueOrDefault();
					if (state.Strength >= threshold)
					{
						return true;
					}
				}
			}
			return false;
		}
	}

	/// <summary>
	/// Gets whether this ship's nebulas should prohibit it from making FTL jumps.
	/// </summary>
	public bool ProhibitFtlJumpOut
	{
		get
		{
			for (int i = 0; i < _currentNebulas.Count; i++)
			{
				NebulaState state = _currentNebulas[i];
				float? prohibitFtlJumpOutThreshold = state.Type.ProhibitFtlJumpOutThreshold;
				if (prohibitFtlJumpOutThreshold.HasValue)
				{
					float threshold = prohibitFtlJumpOutThreshold.GetValueOrDefault();
					if (state.Strength >= threshold)
					{
						return true;
					}
				}
			}
			return false;
		}
	}

	/// <summary>
	/// Creates a new SimpleShipComponent associated with the specified ship.
	/// </summary>
	public ShipNebulasTracker(Ship ship)
		: base(ship)
	{
	}

	/// <summary>
	/// Returns the amount by which this ship is immersed in the specified type of nebula.
	/// 0.0 means the ship is not at all inside the nebula.
	/// 1.0 means the ship is fully inside the nebula.
	/// </summary>
	public float GetNebulaStrength(ID<NebulaTypeRules> type)
	{
		for (int i = 0; i < _currentNebulas.Count; i++)
		{
			NebulaState state = _currentNebulas[i];
			if (state.Type.ID == type)
			{
				return state.Strength;
			}
		}
		return 0f;
	}

	/// <summary>
	/// Sets the amount by which this ship is immersed in the specified type of nebula.
	/// 0.0 means the ship is not at all inside the nebula.
	/// 1.0 means the ship is fully inside the nebula.
	/// </summary>
	void SimNebulasManager.IShipNebulasTrackerMembers.SetNebulaStrength(NebulaTypeRules type, float strength, out float prevStrength, int? contiguityIndex)
	{
		if (type == null)
		{
			throw new ArgumentNullException("type");
		}
		if ((strength < 0f || strength > 1f) ? true : false)
		{
			throw new ArgumentOutOfRangeException("strength");
		}
		for (int i = 0; i < _currentNebulas.Count; i++)
		{
			NebulaState state = _currentNebulas[i];
			if (!(state.Type.ID == type.ID))
			{
				continue;
			}
			prevStrength = state.Strength;
			if (!prevStrength.Equals(strength) || contiguityIndex != state.ContiguityIndex)
			{
				if (strength <= 0f)
				{
					_RemoveBuffs(state.BuffProviders);
					_currentNebulas.RemoveAt(i);
					Ship.Sensors.ClearCaches();
				}
				else
				{
					state.Strength = strength;
					state.ContiguityIndex = contiguityIndex.Value;
					_currentNebulas[i] = state;
					_UpdateBuffs(state.BuffProviders);
					Ship.Sensors.ClearCaches();
				}
			}
			return;
		}
		prevStrength = 0f;
		if (strength > 0f)
		{
			_AddBuffs(out var buffProviders);
			_currentNebulas.Add(new NebulaState(type, strength, contiguityIndex.Value, buffProviders));
			Ship.Sensors.ClearCaches();
		}
		void _AddBuffs(out SimpleWholeShipBuffProvider[]? reference)
		{
			if (type.Buffs != null)
			{
				reference = new SimpleWholeShipBuffProvider[type.Buffs.Length];
				for (int j = 0; j < reference.Length; j++)
				{
					NebulaBuffRules nbr = type.Buffs[j];
					BuffManager buffManager = Ship.Parts.GetBuffManager(nbr.BuffType);
					SimpleWholeShipBuffProvider buffProvider = new SimpleWholeShipBuffProvider(nbr.BuffAmount * strength, "Nebula");
					reference[j] = buffProvider;
					using TempList<IBuffReceiver> receivers = TempList<IBuffReceiver>.Alloc();
					buffManager.AddBuffProvider(buffProvider);
					buffManager.AddProviderArea(buffProvider, null, receivers);
					foreach (IBuffReceiver receiver in receivers)
					{
						buffManager.ProvideBuff(buffProvider, receiver);
					}
				}
			}
			else
			{
				reference = null;
			}
		}
		void _RemoveBuffs(SimpleWholeShipBuffProvider[]? array)
		{
			if (array != null)
			{
				for (int j = 0; j < array.Length; j++)
				{
					BuffManager buffManager = Ship.Parts.GetBuffManager(type.Buffs[j].BuffType);
					buffManager.RemoveBuffProvider(array[j]);
				}
			}
		}
		void _UpdateBuffs(SimpleWholeShipBuffProvider[]? array)
		{
			if (array != null)
			{
				for (int j = 0; j < array.Length; j++)
				{
					array[j].BuffValue = type.Buffs[j].BuffAmount * strength;
				}
			}
		}
	}

	/// <summary>
	/// Sets all nebula strengths to 0.
	/// </summary>
	void SimNebulasManager.IShipNebulasTrackerMembers.Clear()
	{
		while (_currentNebulas.Count > 0)
		{
			((SimNebulasManager.IShipNebulasTrackerMembers)this).SetNebulaStrength(_currentNebulas[0].Type, 0f, out float _, (int?)null);
		}
	}
}
