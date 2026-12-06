using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Diagnostics.CodeAnalysis;
using System.Linq;
using Cosmoteer.Crew;
using Cosmoteer.Game.Multiplayer;
using Cosmoteer.Ships.Crew.Jobs;
using Cosmoteer.Ships.Parts;
using Cosmoteer.Ships.Parts.Crew;
using Cosmoteer.Ships.Roles;
using Cosmoteer.Simulation;
using Halfling;
using Halfling.Geometry;
using Halfling.Performance;
using Halfling.Pooling;
using Halfling.Random;
using Halfling.Scene2D;
using Halfling.Serialization;
using Halfling.Serialization.Generic;
using Halfling.Timing;

namespace Cosmoteer.Ships.Crew;

/// <summary>
/// Manages all of the crew on a single ship.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
internal class ShipCrewManager : PermanentShipComponent, ShipCrew.IShipCrewManagerMembers
{
	/// <summary>
	/// Contains members of CrewSoul that should only be called by ShipCrewManager.
	/// </summary>
	public interface ICrewSoulMembers
	{
		/// <summary>
		/// Gets the ship that is this crew's home and assigns it jobs.
		/// </summary>
		Ship? HomeShip { get; set; }

		/// <summary>
		/// Called synchronously to update this crew's job.
		/// </summary>
		void UpdateJob(Rand rand);
	}

	/// <summary>
	/// Contains members of ShipCrew that should only be called by ShipCrewManager.
	/// </summary>
	public interface IShipCrewMembers
	{
		/// <summary>
		/// Sets the Ship on which this ShipCrew exists.
		/// </summary>
		Ship? Ship { set; }

		/// <summary>
		/// Tracks the "time" (as tracked by the ShipCrewManager, *not* the GameRoot.Clock) at which this crew will next update.
		/// </summary>
		double NextUpdateAt { get; set; }

		/// <summary>
		/// Called asynchronously to update this crew's destination and path.
		/// </summary>
		void UpdateDestinationAsync();

		/// <summary>
		/// Called asynchronously to update this crew's movement.
		/// </summary>
		void UpdateMovementAsync(float dt, ref ShipCrew.CrewUpdateData updateData);

		/// <summary>
		/// Called synchronously after UpdateMovementAsync() to handle any threading-sensitive updates.
		/// </summary>
		void UpdatePostMovement(ref ShipCrew.CrewUpdateData updateData);

		/// <summary>
		/// Called asynchronously to update this crew's quads.
		/// </summary>
		void UpdateQuadsAsync(double curCrewTime, ref ShipCrew.CrewUpdateData updateData);
	}

	private const int EXTEND_EDGE_BY = 5;

	private static readonly IReadOnlyList<ShipCrew> s_emptyCrewList = new List<ShipCrew>();

	private readonly List<ShipCrew> _onShip = new List<ShipCrew>();

	private readonly List<CrewSoul> _assigned = new List<CrewSoul>();

	private readonly List<CrewSoul> _offShip = new List<CrewSoul>();

	private readonly CustomFixedUpdateProxy _onPreFixedUpdateProxy;

	private Fast2DArray<TempList<ShipCrew>?>? _cellsToCrews;

	private IntVector2 _cellsToCrewsOffset;

	private int _nextCrewToUpdate;

	private ShipCrew.CrewUpdateData[] _crewUpdateData = new ShipCrew.CrewUpdateData[8];

	private int _updateStartIndex;

	private int _updateEndIndex;

	private int _nextAutoFillSource;

	/// <summary>
	/// Gets the crew currently on board the ship.
	/// </summary>
	public IReadOnlyList<ShipCrew> OnShip => _onShip;

	/// <summary>
	/// Gets the crew currently assigned to this ship, which may include crew not currently on board it.
	/// </summary>
	public IReadOnlyList<CrewSoul> Assigned => _assigned;

	/// <summary>
	/// Gets the crew currently on board the ship and also assigned to it (not belonging to another ship or homeless).
	/// </summary>
	public IEnumerable<ShipCrew> OnShipAssigned => _onShip.Where((ShipCrew c) => c.Soul.HomeShip == Ship);

	/// <summary>
	/// Gets the crew currently on board the ship that are NOT assigned to it (belong to another ship or are homeless).
	/// </summary>
	public IEnumerable<ShipCrew> OnShipUnassigned => _onShip.Where((ShipCrew c) => c.Soul.HomeShip != Ship);

	/// <summary>
	/// Gets the crew currently assigned to this ship but not on board it.
	/// </summary>
	public IReadOnlyList<CrewSoul> OffShipAssigned => _offShip;

	/// <summary>
	/// Returns the rules for the crew.
	/// </summary>
	public CrewRules Rules => GameApp.Rules.Crew;

	/// <summary>
	/// Gets the total number of crew slots provided by all parts.
	/// </summary>
	public int TotalCrewCapacity => Ship.Parts.TotalCrewCapacity;

	/// <summary>
	/// Gets the total number of crew slots provided by all parts including any expected capacity changes due to construction.
	/// </summary>
	public int TotalCrewCapacityWithConstruction => TotalCrewCapacity + (Ship.OptionalConstructionManager?.CrewCapacityDelta ?? 0);

	/// <summary>
	/// Gets the remaining number of crew slots that are not occupied by actual crews.
	/// This may be negative if there are more crew than there are slots.
	/// </summary>
	public int RemainingCrewCapacity => TotalCrewCapacity - _assigned.Count;

	/// <summary>
	/// Gets the remaining number of crew slots that are not occupied by actual crews, including any expected capacity changes due to construction.
	/// This may be negative if there are more crew than there are slots.
	/// </summary>
	public int RemainingCrewCapacityWithConstruction => TotalCrewCapacityWithConstruction - _assigned.Count;

	/// <summary>
	/// Gets the total hire value of the crew currently assigned to the ship.
	/// </summary>
	public int TotalMoneyValue => _assigned.Count * Rules.CostPerCrew;

	/// <summary>
	/// Gets or sets the number of number of crew that have been killed without being replaced.
	/// </summary>
	[Serialize]
	public int KilledCrew
	{
		get;
		set
		{
			field = Mathx.Max(0, value);
		}
	}

	/// <summary>
	/// Returns the crew-relative clock time.
	/// </summary>
	public double CrewTime { get; private set; }

	/// <summary>
	/// Returns the crew-relative clock time interpolated between fixed-update ticks.
	/// This is NOT deterministic!
	/// </summary>
	public double InterpolatedCrewTime
	{
		get
		{
			if (Sim != null)
			{
				return CrewTime + (double)(Sim.FixedUpdater.TValue * (float)Sim.FixedUpdater.Interval * (float)Rules.CrewUpdatesPerSecond);
			}
			return CrewTime;
		}
	}

	/// <summary>
	/// Invoked when a crew has been assigned to the ship.
	/// </summary>
	public event EventHandler<CrewSoul>? CrewAssigned;

	/// <summary>
	/// Invoked when a crew has been unassigned from the ship.
	/// </summary>
	public event EventHandler<CrewSoul>? CrewUnassigned;

	/// <summary>
	/// Creates the crew manager.
	/// </summary>
	public ShipCrewManager(Ship ship)
		: base(ship)
	{
		FixedUpdateBucket = -13;
		_onPreFixedUpdateProxy = new CustomFixedUpdateProxy(-14, OnPreFixedUpdate, ship);
		ship.Components.Add(_onPreFixedUpdateProxy);
		RefreshFixedUpdatingEnabled();
		ship.Components.Add(this);
	}

	/// <summary>
	/// Generates the integrity hash for this ShipCrewManager.
	/// </summary>
	public void GetIntegrityHash(IntegrityHash iHash)
	{
		FixedUpdatingEnabled.GetIntegrityHash(iHash);
		CrewTime.GetIntegrityHash(iHash);
		_nextCrewToUpdate.GetIntegrityHash(iHash);
		_onShip.Count.GetIntegrityHash(iHash);
		_assigned.Count.GetIntegrityHash(iHash);
	}

	/// <summary>
	/// Spawns the specified number of crews at the specified CrewSource.
	/// </summary>
	public void CreateCrewsAtSource(CrewSource source, int count, Queue<CrewSoul>? soulCache = null)
	{
		if (source == null)
		{
			throw new ArgumentNullException("source");
		}
		if (source.Ship != Ship)
		{
			throw new InvalidOperationException("The specified crew source does not belong to the ship.");
		}
		for (int i = 0; i < count; i++)
		{
			GetCrewSpawnLocRot(source, out var crewLoc, out var crewRot);
			ShipCrew c = CreateCrew(crewLoc, crewRot, soulCache);
			if (source.RemainingCapacity > 0)
			{
				source.AssignCrew(c.Soul);
			}
		}
	}

	/// <summary>
	/// Creates a new crew at the specified location and rotation.
	/// </summary>
	public ShipCrew CreateCrew(Vector2 loc, Direction rot, Queue<CrewSoul>? soulCache = null)
	{
		CrewSoul soul = ((soulCache != null && soulCache.Count > 0) ? soulCache.Dequeue() : new CrewSoul(null, Rand.UInt32(), Ship.Roles.DefaultRole.ID));
		AssignCrew(soul);
		ShipCrew crew = (ShipCrew)(soul.Form = new ShipCrew(soul, loc, rot));
		AddCrew(crew);
		return crew;
	}

	/// <summary>
	/// Creates the specified number of crews that will be spawned at random parts with crew capacity.
	/// </summary>
	/// <returns>The number of crew actually spawned, which may be less than the number requested due to insufficient capacity.</returns>
	public int CreateCrewsAtRandomParts(int count, Queue<CrewSoul>? soulCache = null)
	{
		if (count <= 0)
		{
			return 0;
		}
		SortedDictionary<int, IntRouletteWheel<CrewSource>> spawnSources = new SortedDictionary<int, IntRouletteWheel<CrewSource>>(Comparer<int>.Create((int a, int b) => b.CompareTo(a)));
		Dictionary<CrewSource, int> spawnedPerSource = new Dictionary<CrewSource, int>();
		foreach (CrewSource source in CrewSource.GetAllOnShip(Ship))
		{
			if (!spawnSources.TryGetValue(source.Role.AssignmentPriority, out var wheel))
			{
				spawnSources.Add(source.Role.AssignmentPriority, wheel = new IntRouletteWheel<CrewSource>());
			}
			wheel.Add(source, source.Rules.Crew - source.AssignedCrew.Count);
		}
		int originalCount = count;
		foreach (IntRouletteWheel<CrewSource> wheel2 in spawnSources.Values)
		{
			while (count > 0 && wheel2.Count > 0)
			{
				WeightedObject<CrewSource, int> wo = wheel2.RemoveRandom(Rand);
				spawnedPerSource.TryGetValue(wo.Object, out var countForThisPart);
				spawnedPerSource[wo.Object] = countForThisPart + 1;
				wo.Weight--;
				if (wo.Weight > 0)
				{
					wheel2.Add(wo);
				}
				count--;
			}
			if (count <= 0)
			{
				break;
			}
		}
		foreach (var (source2, countToSpawn) in spawnedPerSource)
		{
			CreateCrewsAtSource(source2, countToSpawn, soulCache);
		}
		return originalCount - count;
	}

	/// <summary>
	/// Assigns the specified crew to the ship, making it its home ship.
	/// </summary>
	public void AssignCrew(CrewSoul crew)
	{
		if (crew == null)
		{
			throw new ArgumentNullException("crew");
		}
		if (crew.HomeShip != null)
		{
			throw new InvalidOperationException("The specified crew is already assigned to a ship.");
		}
		if (Ship.Roles.GetRoleByID(crew.RoleID) == null)
		{
			crew.RoleID = Ship.Roles.DefaultRole.ID;
		}
		_assigned.Add(crew);
		((ICrewSoulMembers)crew).HomeShip = Ship;
		if (!crew.IsOnHomeShip)
		{
			_offShip.Add(crew);
		}
		CrewAssigned?.Invoke(this, crew);
	}

	/// <summary>
	/// Unassigns the specified crew from the ship, making it homeless.
	/// </summary>
	/// <param name="killed">If true, the count of killed crew will be incremented by one.</param>
	public void UnassignCrew(CrewSoul crew, bool killed, bool removeFromJob = true)
	{
		if (crew == null)
		{
			throw new ArgumentNullException("crew");
		}
		if (crew.HomeShip != Ship)
		{
			throw new InvalidOperationException("The specified crew is not assigned to the ship.");
		}
		if (removeFromJob)
		{
			crew.Job?.UnassignCrew(crew);
		}
		_assigned.Remove(crew);
		if (!crew.IsOnHomeShip)
		{
			_offShip.Remove(crew);
		}
		((ICrewSoulMembers)crew).HomeShip = null;
		crew.CrewSource?.UnassignCrew(crew);
		if (killed)
		{
			KilledCrew++;
		}
		CrewUnassigned?.Invoke(this, crew);
	}

	/// <summary>
	/// Adds the specified crew to the ship.
	/// </summary>
	public void AddCrew(ShipCrew crew, bool registerWithSim = true)
	{
		if (crew == null)
		{
			throw new ArgumentNullException("crew");
		}
		if (crew.Ship != null)
		{
			throw new InvalidOperationException("The specified crew is already on a ship.");
		}
		AddCrewToCell(crew, crew.CurrentCell);
		((IShipCrewMembers)crew).Ship = Ship;
		if (double.IsNaN(crew.NextUpdateAt))
		{
			((IShipCrewMembers)crew).NextUpdateAt = Rand.Double();
		}
		((IShipCrewMembers)crew).NextUpdateAt += CrewTime;
		InsertCrewIntoUpdateList(crew);
		if (crew.Soul.HomeShip == Ship)
		{
			_offShip.Remove(crew.Soul);
			if (_offShip.Count == 0 && Ship.IsSelected && Ship.Commands.CanExecuteCrewCommandsFromLocalPlayer && Game != null && !registerWithSim && !Ship.Weapons.HasNearbyEnemy)
			{
				App.Audio.Play(Game.Gui.Rules.AllCrewInsideSound, AudioGroups.Interface);
			}
		}
		if (registerWithSim)
		{
			Sim?.Crew.RegisterCrew(crew.Soul);
		}
	}

	/// <summary>
	/// Removes the specified crew from the ship.
	/// </summary>
	public void RemoveCrew(ShipCrew crew, bool unregisterWithSim = true)
	{
		if (crew == null)
		{
			throw new ArgumentNullException("crew");
		}
		if (crew.Ship != Ship)
		{
			throw new InvalidOperationException("The specified crew is not on the ship.");
		}
		if (unregisterWithSim)
		{
			Sim?.Crew.UnregisterCrew(crew.Soul);
		}
		if (crew.Soul.HomeShip == Ship)
		{
			_offShip.Add(crew.Soul);
			if (_offShip.Count == 1 && Ship.IsSelected && Ship.Commands.CanExecuteCrewCommandsFromLocalPlayer && Game != null && !unregisterWithSim && !Ship.Weapons.HasNearbyEnemy)
			{
				App.Audio.Play(Game.Gui.Rules.FirstCrewLeftSound, AudioGroups.Interface);
			}
		}
		((IShipCrewMembers)crew).Ship = null;
		if (!RemoveCrewFromCell(crew, crew.CurrentCell))
		{
			throw new Exception("Internal error: Crew was not present in the cells to crew map.");
		}
		RemoveCrewFromUpdateList(crew);
		((IShipCrewMembers)crew).NextUpdateAt -= CrewTime;
	}

	/// <summary>
	/// Deletes all crew assigned to the ship from the game.
	/// </summary>
	public void DeleteAllAssigned()
	{
		while (_assigned.Count > 0)
		{
			_assigned[0].Delete(killed: false);
		}
	}

	/// <summary>
	/// Deletes all crew on the ship from the game.
	/// </summary>
	public void DeleteAllOnShip()
	{
		while (_onShip.Count > 0)
		{
			_onShip[0].Soul.Delete(killed: false);
		}
	}

	/// <summary>
	/// Deletes the specified number of randomly-selected crew assigned to the ship from the game.
	/// </summary>
	/// <returns>The number of crew actually deleted, which may be less than the number requested if the ship does not have that many crew.</returns>
	public int DeleteRandomAssigned(int count)
	{
		int originalCount = count;
		while (count > 0 && _assigned.Count > 0)
		{
			CrewSoul crew = Rand.SelectElement(_assigned);
			crew.Delete(killed: false);
			count--;
		}
		return originalCount - count;
	}

	/// <summary>
	/// Increases or decreases the population of the ship's crew to match the crew capacity.
	/// </summary>
	public void AdjustCrewPopulation()
	{
		int needed = RemainingCrewCapacity;
		if (needed > 0)
		{
			CreateCrewsAtRandomParts(needed);
		}
		else if (needed < 0)
		{
			DeleteRandomAssigned(-needed);
		}
	}

	/// <summary>
	/// Returns the crews at the specified cell.
	/// </summary>
	public IReadOnlyList<ShipCrew> GetCrewAt(IntVector2 cell)
	{
		if (_cellsToCrews == null)
		{
			return s_emptyCrewList;
		}
		cell += _cellsToCrewsOffset;
		if (cell.X < 0 || cell.Y < 0 || cell.X >= _cellsToCrews.Width || cell.Y >= _cellsToCrews.Height)
		{
			return s_emptyCrewList;
		}
		IReadOnlyList<ShipCrew> readOnlyList = _cellsToCrews[cell];
		return readOnlyList ?? s_emptyCrewList;
	}

	/// <summary>
	/// Returns the crews at the specified column and row.
	/// </summary>
	public IReadOnlyList<ShipCrew> GetCrewAt(int column, int row)
	{
		return GetCrewAt(new IntVector2(column, row));
	}

	/// <summary>
	/// Returns the crews inside the specified rect.
	/// </summary>
	public IEnumerable<ShipCrew> GetCrewAt(IntRect rect)
	{
		for (int y = rect.Top; y < rect.Bottom; y++)
		{
			for (int x = rect.Left; x < rect.Right; x++)
			{
				foreach (ShipCrew item in GetCrewAt(x, y))
				{
					yield return item;
				}
			}
		}
	}

	/// <summary>
	/// Fills the specified list with the crew with the lowest-priority jobs, up to the specified number of crew.
	/// </summary>
	public void GetLowPriorityAssignedCrew(int count, List<CrewSoul> crew)
	{
		if (crew == null)
		{
			throw new ArgumentNullException("crew");
		}
		if (crew.Count > 0)
		{
			throw new ArgumentException("Crew list must be empty.", "crew");
		}
		using TempList<int> priorities = TempList<int>.Alloc();
		for (int i = 0; i < _assigned.Count; i++)
		{
			CrewSoul c = _assigned[i];
			int p = c.Job?.GetPriority(c) ?? int.MinValue;
			int index = priorities.BinarySearch(p);
			if (index < 0)
			{
				index = ~index;
			}
			if (index < count)
			{
				crew.Insert(index, c);
				priorities.Insert(index, p);
				if (crew.Count > count)
				{
					crew.RemoveAt(crew.Count - 1);
					priorities.RemoveAt(priorities.Count - 1);
				}
			}
		}
	}

	/// <summary>
	/// Writes the current state of the ship's crew to the specified GenericSerialWriter.
	/// </summary>
	public void WriteTo(GenericSerialWriter writer)
	{
		if (writer == null)
		{
			throw new ArgumentNullException("writer");
		}
		List<CrewSoul> assigned = new List<CrewSoul>(_assigned);
		assigned.Sort((CrewSoul c1, CrewSoul c2) => c1.UniqueID.CompareTo(c2.UniqueID));
		writer.WriteToPath("Assigned", assigned);
		List<CrewSoul> onShip = new List<CrewSoul>(_onShip.Select((ShipCrew c) => c.Soul));
		onShip.Sort((CrewSoul c1, CrewSoul c2) => c1.UniqueID.CompareTo(c2.UniqueID));
		writer.WriteToPath("OnShip", onShip);
		writer.ReflectiveWrite(this);
	}

	/// <summary>
	/// Reads the current state of the ship's crew from the specified GenericSerialReader.
	/// </summary>
	public void ReadFrom(GenericSerialReader reader)
	{
		if (reader == null)
		{
			throw new ArgumentNullException("reader");
		}
		CrewSoul[] assigned = reader.ReadFromPath<CrewSoul[]>("Assigned");
		CrewSoul[] array = assigned;
		foreach (CrewSoul c in array)
		{
			AssignCrew(c);
		}
		CrewSoul[] onShip = reader.ReadFromPath<CrewSoul[]>("OnShip");
		CrewSoul[] array2 = onShip;
		foreach (CrewSoul c2 in array2)
		{
			AddCrew(c2.ShipCrew);
		}
		reader.ReflectiveRead(this);
	}

	/// <summary>
	/// Fixes any crew without a value role ID to use the default role.
	/// </summary>
	public void FixCrewWithNoRoles()
	{
		int defaultRoleID = Ship.Roles.DefaultRole.ID;
		foreach (CrewSoul c in _assigned)
		{
			if (Ship.Roles.GetRoleByID(c.RoleID) == null)
			{
				c.RoleID = defaultRoleID;
			}
		}
	}

	/// <summary>
	/// Refreshes the graphics of all crew with the specified role.
	/// </summary>
	public void RefreshCrewGraphicsWithRole(Role role)
	{
		if (role == null)
		{
			throw new ArgumentNullException("role");
		}
		foreach (CrewSoul c in _assigned)
		{
			if (c.Role == role)
			{
				c.Form?.OnGraphicsRefreshNeeded();
			}
		}
	}

	/// <summary>
	/// Should be called by the crew when its current cell has changed.
	/// </summary>
	void ShipCrew.IShipCrewManagerMembers.OnCrewCellChanged(ShipCrew c, IntVector2 oldCell, IntVector2 newCell)
	{
		RemoveCrewFromCell(c, oldCell);
		AddCrewToCell(c, newCell);
	}

	/// <summary>
	/// Called when this SceneComponent has been activated.
	/// This method will be called before events are fired.
	/// </summary>
	protected sealed override void OnComponentActivated()
	{
		List<ShipCrew> toEject = null;
		foreach (ShipCrew c in _onShip)
		{
			Sim.Crew.RegisterCrew(c.Soul);
			if (c.CurrentPart == null)
			{
				if (toEject == null)
				{
					toEject = new List<ShipCrew>();
				}
				toEject.Add(c);
			}
		}
		if (toEject == null)
		{
			return;
		}
		foreach (ShipCrew c2 in toEject)
		{
			c2.ConvertToSpaceCrew();
		}
	}

	/// <summary>
	/// Called when this SceneComponent has been deactivated.
	/// This method will be called before events are fired.
	/// </summary>
	protected sealed override void OnComponentDeactivated()
	{
		foreach (ShipCrew c in _onShip)
		{
			Sim.Crew.UnregisterCrew(c.Soul);
			if (c.Soul.HomeShip != null && !c.IsOnHomeShip)
			{
				c.Soul.HomeShip.Crew.UnassignCrew(c.Soul, killed: false);
			}
		}
		using TempList<CrewSoul> assigned = TempList<CrewSoul>.Alloc(_assigned);
		foreach (CrewSoul c2 in assigned)
		{
			if (!c2.IsOnHomeShip)
			{
				UnassignCrew(c2, killed: false);
			}
		}
	}

	/// <summary>
	/// Inserts the specified crew into the correct location in the _onShip list.
	/// </summary>
	private void InsertCrewIntoUpdateList(ShipCrew c)
	{
		if (c == null)
		{
			throw new ArgumentNullException("c");
		}
		if (_onShip.Count == 0)
		{
			_onShip.Add(c);
		}
		else
		{
			double separatingTime = ((_nextCrewToUpdate > 0) ? _onShip[0].NextUpdateAt : 3.4028234663852886E+38);
			if (c.NextUpdateAt < separatingTime)
			{
				int insertIndex = _onShip.BinarySearch(_nextCrewToUpdate, _onShip.Count - _nextCrewToUpdate, c, ShipCrew.UpdateTimeComparer.Instance);
				if (insertIndex < 0)
				{
					insertIndex = ~insertIndex;
				}
				_onShip.Insert(insertIndex, c);
			}
			else
			{
				int insertIndex2 = _onShip.BinarySearch(0, _nextCrewToUpdate, c, ShipCrew.UpdateTimeComparer.Instance);
				if (insertIndex2 < 0)
				{
					insertIndex2 = ~insertIndex2;
				}
				_onShip.Insert(insertIndex2, c);
				_nextCrewToUpdate++;
			}
		}
		RefreshFixedUpdatingEnabled();
	}

	/// <summary>
	/// Removes the specified crew from the _onShip list.
	/// </summary>
	private void RemoveCrewFromUpdateList(ShipCrew c)
	{
		double separatingTime = ((_nextCrewToUpdate > 0) ? _onShip[0].NextUpdateAt : 3.4028234663852886E+38);
		if (c.NextUpdateAt < separatingTime)
		{
			int index = _onShip.BinarySearch(_nextCrewToUpdate, _onShip.Count - _nextCrewToUpdate, c, ShipCrew.UpdateTimeComparer.Instance);
			_onShip.RemoveAt(index);
			if (_nextCrewToUpdate >= _onShip.Count)
			{
				_nextCrewToUpdate = 0;
			}
		}
		else
		{
			int index2 = _onShip.BinarySearch(0, _nextCrewToUpdate, c, ShipCrew.UpdateTimeComparer.Instance);
			_onShip.RemoveAt(index2);
			_nextCrewToUpdate--;
		}
		RefreshFixedUpdatingEnabled();
	}

	/// <summary>
	/// In DEBUG builds, verify that the _crew list is in the correct order.
	/// </summary>
	[Conditional("DEBUG")]
	private void VerifyListOrder()
	{
		double lastTime = double.MinValue;
		for (int i = 0; i < _onShip.Count; i++)
		{
			ShipCrew c = _onShip[(i + _nextCrewToUpdate) % _onShip.Count];
			if (c.NextUpdateAt < lastTime)
			{
				throw new Exception("Invalid crew list order.");
			}
			lastTime = c.NextUpdateAt;
		}
	}

	/// <summary>
	/// Called before the FixedUpdate() step.
	/// </summary>
	private void OnPreFixedUpdate(FixedUpdater fixedUpdater, SceneRoot root)
	{
		CrewTime += (float)fixedUpdater.Interval * (float)Rules.CrewUpdatesPerSecond;
		_updateStartIndex = _nextCrewToUpdate;
		_updateEndIndex = _updateStartIndex;
		ShipCrew c;
		while ((c = _onShip[_nextCrewToUpdate]).NextUpdateAt <= CrewTime)
		{
			((IShipCrewMembers)c).NextUpdateAt = c.NextUpdateAt + 1.0;
			_nextCrewToUpdate = (_nextCrewToUpdate + 1) % _onShip.Count;
			_updateEndIndex++;
		}
		UpdateCrewJobs(_updateStartIndex, _updateEndIndex);
	}

	/// <summary>
	/// Updates this component at a fixed rate. By overriding this method, this component will be automatically
	/// inserted into the SceneRoot's FixedUpdateables collection.
	/// </summary>
	protected override void FixedUpdate(FixedUpdater fixedUpdater, SceneRoot root)
	{
		AutoFillCrewSources();
		Util.EnsureCapacity(ref _crewUpdateData, _updateEndIndex - _updateStartIndex, keepData: false, 2f);
		FastParallel.For(_updateStartIndex, _updateEndIndex, (int start, int end, object? data) =>
		{
			((ShipCrewManager)data).UpdateCrewAsync(start, end);
		}, this, copyStackData: false, null, "FixedUpdate");
		UpdateCrewPostMovement(_updateStartIndex, _updateEndIndex);
		FastParallel.For(_updateStartIndex, _updateEndIndex, (int start, int end, object? data) =>
		{
			((ShipCrewManager)data).UpdateCrewQuadsAsync(start, end);
		}, this, copyStackData: false, null, "FixedUpdate");
	}

	/// <summary>
	/// Automatically fills the next crew source from lower-priority sources if necessary.
	/// </summary>
	private void AutoFillCrewSources()
	{
		IReadOnlyList<CrewSource> sources = CrewSource.GetAllOnShip(Ship);
		if (sources.Count == 0)
		{
			return;
		}
		CrewSource source = sources[Mathx.Wrap(_nextAutoFillSource++, sources.Count)];
		int needed = source.RemainingCapacity;
		if (needed <= 0 || !source.Role.AutoFillFromLower)
		{
			return;
		}
		using TempList<CrewSource> eligibleSources = TempList<CrewSource>.Alloc();
		int ourPriority = source.Role.AssignmentPriority;
		foreach (CrewSource other in sources)
		{
			if (other != source && other.AssignedCrew.Count > 0 && other.Role.AssignmentPriority < ourPriority)
			{
				eligibleSources.Add(other);
			}
		}
		eligibleSources.Sort((CrewSource s1, CrewSource s2) => s1.Role.AssignmentPriority.CompareTo(s2.Role.AssignmentPriority));
		Part ourPart = source.Part;
		foreach (CrewSource other2 in eligibleSources)
		{
			if (other2.Part.HasPathTo(ourPart))
			{
				while (other2.AssignedCrew.Count > 0 && needed > 0)
				{
					CrewSoul c = other2.AssignedCrew[0];
					other2.UnassignCrew(c);
					source.AssignCrew(c);
					needed--;
				}
			}
		}
	}

	/// <summary>
	/// Called before updating crew asynchronously to perform any initial synchronous operations.
	/// </summary>
	private void UpdateCrewJobs(int startIndex, int endIndex)
	{
		int count = _onShip.Count;
		for (int i = startIndex; i < endIndex; i++)
		{
			ShipCrew crew = _onShip[i % count];
			Job crewJob = crew.Soul.Job;
			if (crew.IsOnHomeShip && (crewJob == null || crewJob.Ship == Ship))
			{
				((ICrewSoulMembers)crew.Soul).UpdateJob((Rand)Rand);
				continue;
			}
			Sim.EnqueueDeterministic(Ship.UniqueID, crew, (object? c) =>
			{
				CrewSoul soul = ((ShipCrew)c).Soul;
				((ICrewSoulMembers)soul).UpdateJob((Rand)soul.Sim.Rand);
			});
		}
	}

	/// <summary>
	/// Called asynchronously to update crew on multiple threads.
	/// </summary>
	private void UpdateCrewAsync(int startIndex, int endIndex)
	{
		int count = _onShip.Count;
		for (int i = startIndex; i < endIndex; i++)
		{
			((IShipCrewMembers)_onShip[i % count]).UpdateDestinationAsync();
		}
		float dt = 1f / (float)Rules.CrewUpdatesPerSecond;
		for (int j = startIndex; j < endIndex; j++)
		{
			((IShipCrewMembers)_onShip[j % count]).UpdateMovementAsync(dt, ref _crewUpdateData[j - _updateStartIndex]);
		}
	}

	/// <summary>
	/// Called after updating crew asynchronously to perform any final synchronous operations.
	/// </summary>
	private void UpdateCrewPostMovement(int startIndex, int endIndex)
	{
		int count = _onShip.Count;
		for (int i = startIndex; i < endIndex; i++)
		{
			((IShipCrewMembers)_onShip[i % count]).UpdatePostMovement(ref _crewUpdateData[i - startIndex]);
		}
	}

	/// <summary>
	/// Called asynchronously to update crew quads on multiple threads.
	/// </summary>
	private void UpdateCrewQuadsAsync(int startIndex, int endIndex)
	{
		int count = _onShip.Count;
		for (int i = startIndex; i < endIndex; i++)
		{
			((IShipCrewMembers)_onShip[i % count]).UpdateQuadsAsync(CrewTime, ref _crewUpdateData[i - _updateStartIndex]);
		}
	}

	/// <summary>
	/// Adds the specified crew to the list of crews in the specified cell.
	/// </summary>
	private void AddCrewToCell(ShipCrew crew, IntVector2 cell)
	{
		EnlargeToFit(new IntRect(in cell, in IntVector2.One));
		cell += _cellsToCrewsOffset;
		TempList<ShipCrew> list = _cellsToCrews[cell];
		if (list == null)
		{
			list = (_cellsToCrews[cell] = TempList<ShipCrew>.Alloc());
		}
		list.Add(crew);
	}

	/// <summary>
	/// Removes the specified crew fom the list of crews in the specified cell.
	/// </summary>
	private bool RemoveCrewFromCell(ShipCrew crew, IntVector2 cell)
	{
		if (_cellsToCrews == null)
		{
			return false;
		}
		cell += _cellsToCrewsOffset;
		TempList<ShipCrew> list = _cellsToCrews[cell];
		if (list != null)
		{
			bool ret = list.Remove(crew);
			if (list.Count == 0)
			{
				_cellsToCrews[cell] = null;
				list.Dispose();
			}
			return ret;
		}
		return false;
	}

	/// <summary>
	/// Enlarges the existing grid to fit the specified rect.
	/// </summary>
	[MemberNotNull("_cellsToCrews")]
	private void EnlargeToFit(IntRect rect)
	{
		if (_cellsToCrews == null)
		{
			IntRect newBounds = IntRect.FromEdges(rect.Left - 5, rect.Top - 5, rect.Right + 5, rect.Bottom + 5);
			_cellsToCrews = new Fast2DArray<TempList<ShipCrew>>(newBounds.Width, newBounds.Height);
			_cellsToCrewsOffset = -newBounds.Location;
			return;
		}
		IntRect oldBounds;
		IntRect intRect = (oldBounds = _GetCurBounds());
		if (intRect.Contains(in rect))
		{
			return;
		}
		IntRect newBounds2 = ExtendRect(oldBounds, rect);
		int boundsShiftLeft = oldBounds.X - newBounds2.X;
		int boundsShiftUp = oldBounds.Y - newBounds2.Y;
		Fast2DArray<TempList<ShipCrew>> newArray = new Fast2DArray<TempList<ShipCrew>>(newBounds2.Width, newBounds2.Height);
		for (int y = 0; y < oldBounds.Height; y++)
		{
			int newY = y + boundsShiftUp;
			for (int x = 0; x < oldBounds.Width; x++)
			{
				int newX = x + boundsShiftLeft;
				newArray[newX, newY] = _cellsToCrews[x, y];
			}
		}
		_cellsToCrews = newArray;
		_cellsToCrewsOffset = -newBounds2.Location;
		IntRect _GetCurBounds()
		{
			return new IntRect(-_cellsToCrewsOffset.X, -_cellsToCrewsOffset.Y, _cellsToCrews.Width, _cellsToCrews.Height);
		}
	}

	/// <summary>
	/// Extends the specified rect to fit the new rect, with additional padding.
	/// </summary>
	private static IntRect ExtendRect(IntRect curRect, IntRect newRect)
	{
		if (newRect.Left < curRect.Left)
		{
			curRect.Left = newRect.Left - 5;
		}
		if (newRect.Top < curRect.Top)
		{
			curRect.Top = newRect.Top - 5;
		}
		if (newRect.Right > curRect.Right)
		{
			curRect.Right = newRect.Right + 5;
		}
		if (newRect.Bottom > curRect.Bottom)
		{
			curRect.Bottom = newRect.Bottom + 5;
		}
		return curRect;
	}

	/// <summary>
	/// Returns a random location for a crew on the specified part.
	/// </summary>
	private void GetCrewSpawnLocRot(CrewSource source, out Vector2 loc, out Direction rot)
	{
		loc = source.GetIdleLocation();
		rot = Rand.Direction();
	}

	/// <summary>
	/// Refreshes whether fixed updating is enabled or disabled.
	/// </summary>
	private void RefreshFixedUpdatingEnabled()
	{
		bool enabled = (FixedUpdatingEnabled = _onShip.Count > 0);
		_onPreFixedUpdateProxy.FixedUpdatingEnabled = enabled;
	}
}
