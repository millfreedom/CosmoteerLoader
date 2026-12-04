using System;
using System.Collections.Generic;
using Cosmoteer.Crew;
using Cosmoteer.Game.Multiplayer;
using Cosmoteer.Modes.Career.Missions;
using Cosmoteer.Ships.AI.CommsModules;
using Cosmoteer.Ships.Commands;
using Cosmoteer.Ships.Parts.Weapons;
using Halfling;
using Halfling.Geometry;
using Halfling.Pooling;
using Halfling.Scene2D;
using Halfling.Serialization;
using Halfling.Serialization.DefaultSerializers;
using Halfling.Serialization.Generic;
using Halfling.Timing;

namespace Cosmoteer.Ships.AI;

/// <summary>
/// Implements a ship's AI using a variety of small sub-modules.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
internal class ShipAI : ShipComponent, ICloneable<ShipAI>, ICloneable, IDisposable
{
	private readonly List<AIStrategyModule> _strategyModules = new List<AIStrategyModule>();

	private readonly List<AITacticsModule> _tacticsModules = new List<AITacticsModule>();

	private readonly List<AITargetingModule> _targetingModules = new List<AITargetingModule>();

	private readonly List<AICommsModule> _commsModules = new List<AICommsModule>();

	[Serialize(Alias = "NextUpdateTime", Optional = true)]
	private Time _nextUpdateTime = Time.MinValue;

	[Serialize(Alias = "Origin", Optional = true)]
	private Vector2? _origin;

	/// <summary>
	/// Gets the Rules for this ShipAI.
	/// </summary>
	public ShipAIRules Rules { get; }

	/// <summary>
	/// Gets or sets the AIParameters that were used to create this AI.
	/// </summary>
	[Serialize(Optional = true, OverrideSerializer = typeof(NullableSerializer), OverrideDeserializer = typeof(NullableSerializer))]
	public AIParameters? Parameters { get; set; }

	/// <summary>
	/// Gets the list of strategy modules that control the ship's overall strategy and basic commands.
	/// </summary>
	public IReadOnlyList<AIStrategyModule> StrategyModules => _strategyModules;

	/// <summary>
	/// Gets the list of tactics modules that control the ship's tactics during combat.
	/// </summary>
	public IReadOnlyList<AITacticsModule> TacticsModules => _tacticsModules;

	/// <summary>
	/// Gets the list of targeting modules that control the targets of individual weapons.
	/// </summary>
	public IReadOnlyList<AITargetingModule> TargetingModules => _targetingModules;

	/// <summary>
	/// Gets the list of comms module that controls how the ship communicates with the player.
	/// </summary>
	public IReadOnlyList<AICommsModule> CommsModules => _commsModules;

	/// <summary>
	/// Gets or sets the world-relative location at which the AI ship originated.
	/// </summary>
	public Vector2 Origin
	{
		get
		{
			return _origin ?? Ship.DetWorldCenter;
		}
		set
		{
			_origin = value;
		}
	}

	/// <summary>
	/// Gets the AI's prefered origin
	/// </summary>
	public Vector2 PreferredOrigin => Parameters?.PatrolOrigin ?? Origin;

	/// <summary>
	/// Creates a new ShipAI using the specified rules.
	/// </summary>
	public ShipAI(ShipAIRules rules, AIParameters? parameters = null)
	{
		if (rules == null)
		{
			throw new ArgumentNullException("rules");
		}
		Rules = rules;
		Parameters = parameters;
		FixedUpdateBucket = -19;
		foreach (AIStrategyModuleRules smr in rules.StrategyModules)
		{
			AddModule(smr.CreateModule(parameters));
		}
		foreach (AITacticsModuleRules tmr in rules.TacticsModules)
		{
			AddModule(tmr.CreateModule(parameters));
		}
		foreach (AITargetingModuleRules tmr2 in rules.TargetingModules)
		{
			AddModule(tmr2.CreateModule(parameters));
		}
		foreach (AICommsModuleRules cmr in rules.CommsModules)
		{
			AddModule(cmr.CreateModule(parameters));
		}
	}

	/// <summary>
	/// Creates a new ShipAI by copying it from the specified other ShipAI.
	/// </summary>
	private ShipAI(ShipAI copyFrom)
	{
		if (copyFrom == null)
		{
			throw new ArgumentNullException("copyFrom");
		}
		Rules = copyFrom.Rules;
		FixedUpdateBucket = -19;
		foreach (AIStrategyModule sm in copyFrom._strategyModules)
		{
			AddModule(sm.Clone(Parameters));
		}
		foreach (AITacticsModule tm in copyFrom._tacticsModules)
		{
			AddModule(tm.Clone(Parameters));
		}
		foreach (AITargetingModule tm2 in copyFrom._targetingModules)
		{
			AddModule(tm2.Clone(Parameters));
		}
		foreach (AICommsModule cm in copyFrom._commsModules)
		{
			AddModule(cm.Clone(Parameters));
		}
	}

	/// <summary>
	/// Releases any unmanaged resources allocated by this ShipAI.
	/// </summary>
	public void Dispose()
	{
		foreach (AIStrategyModule sm in _strategyModules)
		{
			sm.Dispose();
		}
		foreach (AITacticsModule tm in _tacticsModules)
		{
			tm.Dispose();
		}
		foreach (AITargetingModule tm2 in _targetingModules)
		{
			tm2.Dispose();
		}
		foreach (AICommsModule cm in _commsModules)
		{
			cm.Dispose();
		}
	}

	/// <summary>
	/// Generates the integrity hash for this AI.
	/// </summary>
	public void GetIntegrityHash(IntegrityHash iHash)
	{
		(_origin ?? new Vector2(float.MinValue, float.MinValue)).GetIntegrityHash(iHash);
		if (Parameters != null)
		{
			Parameters.GetIntegrityHash(iHash);
		}
		else
		{
			0.GetIntegrityHash(iHash);
		}
		foreach (AIStrategyModule sm in _strategyModules)
		{
			sm.GetIntegrityHash(iHash);
		}
		foreach (AITacticsModule tm in _tacticsModules)
		{
			tm.GetIntegrityHash(iHash);
		}
		foreach (AITargetingModule tm2 in _targetingModules)
		{
			tm2.GetIntegrityHash(iHash);
		}
		foreach (AICommsModule cm in _commsModules)
		{
			cm.GetIntegrityHash(iHash);
		}
	}

	/// <summary>
	/// Adds the specified AIStrategyModule to this AI.
	/// </summary>
	public void AddModule(AIStrategyModule module)
	{
		if (module == null)
		{
			throw new ArgumentNullException("module");
		}
		_strategyModules.Add(module);
		if (Ship != null)
		{
			module.OnAttached(Ship);
		}
	}

	/// <summary>
	/// Adds the specified AITacticsModule to this AI.
	/// </summary>
	public void AddModule(AITacticsModule module)
	{
		if (module == null)
		{
			throw new ArgumentNullException("module");
		}
		_tacticsModules.Add(module);
		if (Ship != null)
		{
			module.OnAttached(Ship);
		}
	}

	/// <summary>
	/// Adds the specified AITargetingModule to this AI.
	/// </summary>
	public void AddModule(AITargetingModule module)
	{
		if (module == null)
		{
			throw new ArgumentNullException("module");
		}
		_targetingModules.Add(module);
		if (Ship != null)
		{
			module.OnAttached(Ship);
		}
	}

	/// <summary>
	/// Adds the specified AICommsModule to this AI.
	/// </summary>
	public void AddModule(AICommsModule module)
	{
		if (module == null)
		{
			throw new ArgumentNullException("module");
		}
		_commsModules.Add(module);
		if (Ship != null)
		{
			module.OnAttached(Ship);
		}
	}

	/// <summary>
	/// Removes the specified AIStrategyModule from this AI.
	/// </summary>
	public void RemoveModule(AIStrategyModule module)
	{
		if (module == null)
		{
			throw new ArgumentNullException("module");
		}
		if (Ship != null)
		{
			module.OnDetaching(Ship);
		}
		bool removed = _strategyModules.Remove(module);
	}

	/// <summary>
	/// Removes the specified AITacticsModule from this AI.
	/// </summary>
	public void RemoveModule(AITacticsModule module)
	{
		if (module == null)
		{
			throw new ArgumentNullException("module");
		}
		if (Ship != null)
		{
			module.OnDetaching(Ship);
		}
		bool removed = _tacticsModules.Remove(module);
	}

	/// <summary>
	/// Removes the specified AITargetingModule from this AI.
	/// </summary>
	public void RemoveModule(AITargetingModule module)
	{
		if (module == null)
		{
			throw new ArgumentNullException("module");
		}
		if (Ship != null)
		{
			module.OnDetaching(Ship);
		}
		bool removed = _targetingModules.Remove(module);
	}

	/// <summary>
	/// Removes the specified AICommsModule from this AI.
	/// </summary>
	public void RemoveModule(AICommsModule module)
	{
		if (module == null)
		{
			throw new ArgumentNullException("module");
		}
		if (Ship != null)
		{
			module.OnDetaching(Ship);
		}
		bool removed = _commsModules.Remove(module);
	}

	/// <summary>
	/// Returns whether this ship can be called by the specified ship.
	/// </summary>
	public bool CanBeCalledBy(Ship caller)
	{
		if (caller == null)
		{
			throw new ArgumentNullException("caller");
		}
		return Ship.IsSignificant;
	}

	/// <summary>
	/// Returns whether this ship will answer a call from the specified ship.
	/// </summary>
	public bool WillAnswerCallFrom(Ship caller)
	{
		if (caller == null)
		{
			throw new ArgumentNullException("caller");
		}
		for (int i = _commsModules.Count - 1; i >= 0; i--)
		{
			bool? flag = _commsModules[i].WillAnswerCall(caller, Ship);
			if (flag.HasValue)
			{
				return flag == true;
			}
		}
		return false;
	}

	/// <summary>
	/// Returns whether this ship will trade with the specified ship.
	/// </summary>
	public bool WillTradeWith(Ship caller)
	{
		if (caller == null)
		{
			throw new ArgumentNullException("caller");
		}
		for (int i = _commsModules.Count - 1; i >= 0; i--)
		{
			bool? flag = _commsModules[i].WillTrade(caller, Ship);
			if (flag.HasValue)
			{
				return flag == true;
			}
		}
		return false;
	}

	/// <summary>
	/// Returns whether this ship will help with construction on the specified ship.
	/// </summary>
	public bool WillHelpWithConstruction(Ship caller)
	{
		if (caller == null)
		{
			throw new ArgumentNullException("caller");
		}
		for (int i = _commsModules.Count - 1; i >= 0; i--)
		{
			bool? flag = _commsModules[i].WillHelpWithConstruction(caller, Ship);
			if (flag.HasValue)
			{
				return flag == true;
			}
		}
		return false;
	}

	/// <summary>
	/// Returns whether the specified crew can refill its O2 at this ship's airlocks.
	/// </summary>
	public bool WillAllowO2Refill(CrewSoul crew)
	{
		if (crew == null)
		{
			throw new ArgumentNullException("crew");
		}
		for (int i = _commsModules.Count - 1; i >= 0; i--)
		{
			bool? flag = _commsModules[i].WillAllowO2Refill(Ship, crew);
			if (flag.HasValue)
			{
				return flag == true;
			}
		}
		return false;
	}

	/// <summary>
	/// Returns whether this ship will provide crew for hire to the specified ship.
	/// </summary>
	public bool WillProvideCrew(Ship? caller)
	{
		for (int i = _commsModules.Count - 1; i >= 0; i--)
		{
			bool? flag = _commsModules[i].WillProvideCrew(caller, Ship);
			if (flag.HasValue)
			{
				return flag == true;
			}
		}
		return false;
	}

	/// <summary>
	/// Returns whether this ship will provide missions to the specified ship.
	/// </summary>
	public bool WillProvideMissions(Ship? caller)
	{
		for (int i = _commsModules.Count - 1; i >= 0; i--)
		{
			bool? flag = _commsModules[i].WillProvideMissions(caller, Ship);
			if (flag.HasValue)
			{
				return flag == true;
			}
		}
		return false;
	}

	/// <summary>
	/// Returns whether this ship will provide part techs to the specified ship.
	/// </summary>
	public bool WillProvideTechs(Ship? caller)
	{
		for (int i = _commsModules.Count - 1; i >= 0; i--)
		{
			bool? flag = _commsModules[i].WillProvideTechs(caller, Ship);
			if (flag.HasValue)
			{
				return flag == true;
			}
		}
		return false;
	}

	/// <summary>
	/// Returns whether this ship will provide dialogue to the specified ship.
	/// </summary>
	public bool WillProvideDialogue(Ship caller)
	{
		for (int i = _commsModules.Count - 1; i >= 0; i--)
		{
			bool? flag = _commsModules[i].WillProvideDialogue(caller, Ship);
			if (flag.HasValue)
			{
				return flag == true;
			}
		}
		return false;
	}

	/// <summary>
	/// Returns the list of missions provided by this ship.
	/// This should only be called if WillProvideMissions() returns true.
	/// </summary>
	public MissionList? GetProvidedMissions(Ship? caller)
	{
		for (int i = _commsModules.Count - 1; i >= 0; i--)
		{
			if (_commsModules[i].WillProvideMissions(caller, Ship) == true)
			{
				MissionList ret = _commsModules[i].GetProvidedMissions(caller, Ship);
				if (ret == null)
				{
					throw new Exception("Comms module said it provided missions but did not actually return a mission list.");
				}
				return ret;
			}
		}
		return null;
	}

	/// <summary>
	/// Gets the first strategy module of the passed in type, or null if the shipai doesn't have one
	/// </summary>
	public T? GetStrategyModule<T>() where T : AIStrategyModule
	{
		for (int i = _strategyModules.Count - 1; i >= 0; i--)
		{
			if (_strategyModules[i] is T ret)
			{
				return ret;
			}
		}
		return null;
	}

	/// <summary>
	/// Gets the first comms module of the passed in type, or null if the shipai doesn't have one
	/// </summary>
	public T? GetCommsModule<T>() where T : AICommsModule
	{
		for (int i = _commsModules.Count - 1; i >= 0; i--)
		{
			if (_commsModules[i] is T ret)
			{
				return ret;
			}
		}
		return null;
	}

	/// <summary>
	/// Returns the list of missions with pending rewards given by this ship.
	/// This should only be called if WillProvideMissions() returns true.
	/// </summary>
	public MissionList GetPendingMissionRewards(Ship? caller)
	{
		for (int i = _commsModules.Count - 1; i >= 0; i--)
		{
			if (_commsModules[i].WillProvideMissions(caller, Ship) == true)
			{
				MissionList ret = _commsModules[i].GetPendingMissionRewards(caller, Ship);
				if (ret == null)
				{
					throw new Exception("Comms module said it provided missions but did not actually return a pending mission rewards list.");
				}
				return ret;
			}
		}
		throw new InvalidOperationException("GetPendingMissionRewards() was called but no modules actually provide any missions.");
	}

	/// <summary>
	/// Return the dialogue exchange that the AI wants to give to the player.
	/// </summary>
	public AIDialogueModule.DialogueExchange? GetDialogueExchange(Ship caller)
	{
		for (int i = _commsModules.Count - 1; i >= 0; i--)
		{
			if (_commsModules[i].WillProvideDialogue(caller, Ship) == true)
			{
				AIDialogueModule.DialogueExchange ret = _commsModules[i].GetDialogueExchange(caller, Ship);
				if (ret == null)
				{
					throw new Exception("Comms module said it provided dialogue but did not actually return a dialogue exchange.");
				}
				return ret;
			}
		}
		return null;
	}

	/// <summary>
	/// Reads the current state of this ShipAI from the specified GenericSerialReader.
	/// </summary>
	public void ReadFrom(GenericSerialReader reader)
	{
		if (reader == null)
		{
			throw new ArgumentNullException("reader");
		}
		reader.ReflectiveRead(this);
		Dictionary<Type, int> moduleTypeCounts = new Dictionary<Type, int>();
		foreach (AIStrategyModule sm in _strategyModules)
		{
			Type moduleType = sm.GetType();
			moduleTypeCounts.TryGetValue(moduleType, out var count);
			string name = $"{moduleType.Name}_{count}";
			if (reader.TryGetReaderForPath(name, out GenericSerialReader moduleReader))
			{
				sm.ReadFrom(moduleReader);
			}
			moduleTypeCounts[moduleType] = count + 1;
		}
		foreach (AITacticsModule tm in _tacticsModules)
		{
			Type moduleType2 = tm.GetType();
			moduleTypeCounts.TryGetValue(moduleType2, out var count2);
			string name2 = $"{moduleType2.Name}_{count2}";
			if (reader.TryGetReaderForPath(name2, out GenericSerialReader moduleReader2))
			{
				tm.ReadFrom(moduleReader2);
			}
			moduleTypeCounts[moduleType2] = count2 + 1;
		}
		foreach (AITargetingModule tm2 in _targetingModules)
		{
			Type moduleType3 = tm2.GetType();
			moduleTypeCounts.TryGetValue(moduleType3, out var count3);
			string name3 = $"{moduleType3.Name}_{count3}";
			if (reader.TryGetReaderForPath(name3, out GenericSerialReader moduleReader3))
			{
				tm2.ReadFrom(moduleReader3);
			}
			moduleTypeCounts[moduleType3] = count3 + 1;
		}
		foreach (AICommsModule cm in _commsModules)
		{
			Type moduleType4 = cm.GetType();
			moduleTypeCounts.TryGetValue(moduleType4, out var count4);
			string name4 = $"{moduleType4.Name}_{count4}";
			if (reader.TryGetReaderForPath(name4, out GenericSerialReader moduleReader4))
			{
				cm.ReadFrom(moduleReader4);
			}
			moduleTypeCounts[moduleType4] = count4 + 1;
		}
	}

	/// <summary>
	/// Writes the current state of this ShipAI to the specified GenericSerialWriter.
	/// </summary>
	public void WriteTo(GenericSerialWriter writer)
	{
		if (writer == null)
		{
			throw new ArgumentNullException("writer");
		}
		writer.ReflectiveWrite(this);
		Dictionary<Type, int> moduleTypeCounts = new Dictionary<Type, int>();
		foreach (AIStrategyModule sm in _strategyModules)
		{
			Type moduleType = sm.GetType();
			moduleTypeCounts.TryGetValue(moduleType, out var count);
			string name = $"{moduleType.Name}_{count}";
			sm.WriteTo(writer.GetWriterForPath(name));
			moduleTypeCounts[moduleType] = count + 1;
		}
		foreach (AITacticsModule tm in _tacticsModules)
		{
			Type moduleType2 = tm.GetType();
			moduleTypeCounts.TryGetValue(moduleType2, out var count2);
			string name2 = $"{moduleType2.Name}_{count2}";
			tm.WriteTo(writer.GetWriterForPath(name2));
			moduleTypeCounts[moduleType2] = count2 + 1;
		}
		foreach (AITargetingModule tm2 in _targetingModules)
		{
			Type moduleType3 = tm2.GetType();
			moduleTypeCounts.TryGetValue(moduleType3, out var count3);
			string name3 = $"{moduleType3.Name}_{count3}";
			tm2.WriteTo(writer.GetWriterForPath(name3));
			moduleTypeCounts[moduleType3] = count3 + 1;
		}
		foreach (AICommsModule cm in _commsModules)
		{
			Type moduleType4 = cm.GetType();
			moduleTypeCounts.TryGetValue(moduleType4, out var count4);
			string name4 = $"{moduleType4.Name}_{count4}";
			cm.WriteTo(writer.GetWriterForPath(name4));
			moduleTypeCounts[moduleType4] = count4 + 1;
		}
	}

	/// <summary>
	/// Will be called when this AI's ship is entering stasis.
	/// </summary>
	public void OnEnteringStasis()
	{
		foreach (AIStrategyModule sm in _strategyModules)
		{
			sm.OnEnteringStasis(Ship);
		}
		foreach (AITacticsModule tm in _tacticsModules)
		{
			tm.OnEnteringStasis(Ship);
		}
		foreach (AITargetingModule tm2 in _targetingModules)
		{
			tm2.OnEnteringStasis(Ship);
		}
		foreach (AICommsModule cm in _commsModules)
		{
			cm.OnEnteringStasis(Ship);
		}
	}

	/// <summary>
	/// Returns a copy of this ShipAI for use on a new ship.
	/// </summary>
	public ShipAI Clone()
	{
		return new ShipAI(this);
	}

	/// <summary>
	/// Returns a copy of this ShipAI for use on a new ship.
	/// </summary>
	object ICloneable.Clone()
	{
		return Clone();
	}

	/// <summary>
	/// Called when this SceneComponent has been attached to a SceneNode.
	/// This method will be called before events are fired.
	/// </summary>
	protected sealed override void OnComponentAttached(SceneNode node)
	{
		foreach (AIStrategyModule sm in _strategyModules)
		{
			sm.OnAttached(Ship);
		}
		foreach (AITacticsModule tm in _tacticsModules)
		{
			tm.OnAttached(Ship);
		}
		foreach (AITargetingModule tm2 in _targetingModules)
		{
			tm2.OnAttached(Ship);
		}
		foreach (AICommsModule cm in _commsModules)
		{
			cm.OnAttached(Ship);
		}
	}

	/// <summary>
	/// Called when this SceneComponent is about to be detached from a SceneNode.
	/// This method will be called after events are fired.
	/// </summary>
	protected sealed override void OnComponentDetaching(SceneNode node)
	{
		foreach (AIStrategyModule sm in _strategyModules)
		{
			sm.OnDetaching(Ship);
		}
		foreach (AITacticsModule tm in _tacticsModules)
		{
			tm.OnDetaching(Ship);
		}
		foreach (AITargetingModule tm2 in _targetingModules)
		{
			tm2.OnDetaching(Ship);
		}
		foreach (AICommsModule cm in _commsModules)
		{
			cm.OnDetaching(Ship);
		}
	}

	/// <summary>
	/// Updates this component at a fixed rate. By overriding this method, this component will be automatically
	/// inserted into the SceneRoot's FixedUpdateables collection.
	/// </summary>
	protected sealed override void FixedUpdate(FixedUpdater fixedUpdater, SceneRoot root)
	{
		Vector2 valueOrDefault = _origin.GetValueOrDefault();
		if (!_origin.HasValue)
		{
			valueOrDefault = Ship.DetWorldCenter;
			_origin = valueOrDefault;
		}
		if (Sim.LogicalTime < _nextUpdateTime)
		{
			return;
		}
		if (Ship.Commands.CanExecuteCommands)
		{
			int i = _strategyModules.Count - 1;
			while (i >= 0 && !_strategyModules[i].OnAITick(Ship, this))
			{
				i--;
			}
			if (Ship.Commands.CurConfirmedCommand is AttackCommand ac && ac.IsValid())
			{
				int i2 = _tacticsModules.Count - 1;
				while (i2 >= 0 && !_tacticsModules[i2].UpdateAttackAngle(ac, this))
				{
					i2--;
				}
				int i3 = _tacticsModules.Count - 1;
				while (i3 >= 0 && !_tacticsModules[i3].UpdateAttackRadiusAndRotation(ac, this))
				{
					i3--;
				}
			}
			using TempList<Weapon> weapons = TempList<Weapon>.Alloc(Ship.Weapons.GetShipWideTargetableWeapons(confirmed: true));
			int i4 = _targetingModules.Count - 1;
			while (i4 >= 0 && weapons.Count > 0)
			{
				_targetingModules[i4].TargetWeapons(Ship, this, weapons);
				i4--;
			}
		}
		for (int j = 0; j < _commsModules.Count; j++)
		{
			_commsModules[j].OnAITick(Ship, this);
		}
		_nextUpdateTime = Sim.LogicalTime + Ship.Rand.Time(Rules.UpdateInterval);
	}
}
