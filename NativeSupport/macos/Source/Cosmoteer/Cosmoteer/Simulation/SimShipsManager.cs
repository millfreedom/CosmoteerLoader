using System;
using System.Collections;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using Cosmoteer.Factions;
using Cosmoteer.Game;
using Cosmoteer.Game.Multiplayer;
using Cosmoteer.Ships;
using Cosmoteer.Ships.Commands;
using Cosmoteer.Ships.Construction;
using Cosmoteer.Ships.Parts;
using Cosmoteer.Ships.Rendering;
using Cosmoteer.Simulation.MediaEffects;
using Halfling;
using Halfling.Events;
using Halfling.Geometry;
using Halfling.Geometry.Containers;
using Halfling.Geometry.Containers2D;
using Halfling.Physics2D.Dynamics;
using Halfling.Pooling;
using Halfling.Scene2D;
using Halfling.Scene2D.Physics;
using Halfling.Serialization.Generic;
using Halfling.Timing;

namespace Cosmoteer.Simulation;

/// <summary>
/// Manages all of the ships currently in the simulation.
/// </summary>
internal class SimShipsManager : SimComponent, IReadOnlyCollection<Ship>, IEnumerable<Ship>, IEnumerable
{
	/// <summary>
	/// Tracks the state of a team's sight circles.
	/// </summary>
	private class TeamSightCircles
	{
		private readonly Dictionary<object, SightCircle> _unCulledCircles = new Dictionary<object, SightCircle>();

		private readonly List<SightCircle> _culledCircles = new List<SightCircle>();

		public uint RefreshNum;

		public IReadOnlyList<SightCircle> Circles => _culledCircles;

		/// <summary>
		/// Refreshes these sight circles if necessary.
		/// </summary>
		public void Refresh(int team, SimRoot sim, List<Ship> ships, bool useRadar, uint refreshBuster, bool deterministic)
		{
			if (RefreshNum == refreshBuster)
			{
				return;
			}
			lock (this)
			{
				if (RefreshNum == refreshBuster)
				{
					return;
				}
				TempHashSet<object> marked = TempHashSet<object>.Alloc();
				if (useRadar ? sim.Mode.TeamHasUnlimitedRadar(team) : sim.Mode.TeamHasUnlimitedSightRange(team))
				{
					_AddOrUpdateCircle(new Circle(in Vector2.Zero, float.PositiveInfinity), null, SIGHT_CIRCLE_UNLIMITED_SOURCE, Time.MinValue);
				}
				using (TempList<(Circle, object)> modeCircles = TempList<(Circle, object)>.Alloc())
				{
					if (useRadar)
					{
						sim.Mode.GetCustomRadarCircles(team, modeCircles);
					}
					else
					{
						sim.Mode.GetCustomSightCircles(team, modeCircles);
					}
					for (int i = 0; i < modeCircles.Count; i++)
					{
						var (circle, source) = modeCircles[i];
						_AddOrUpdateCircle(circle, null, source);
					}
				}
				for (int j = 0; j < ships.Count; j++)
				{
					Ship ship = ships[j];
					if ((team == -3 || !ship.IsJunk) && ship.GivesSightFor(team) && sim.Mode.DoesShipHaveSight(ship))
					{
						if (useRadar)
						{
							_AddOrUpdateCircle(ship.Sensors.DetWorldRadarCircle, ship.RadarRevealsHidden, ship);
						}
						else
						{
							_AddOrUpdateCircle(ship.Sensors.DetWorldSightCircle, ship.SightRevealsHidden, ship);
						}
					}
				}
				using (TempList<object> toRemove = TempList<object>.Alloc())
				{
					foreach (SightCircle sc in _unCulledCircles.Values)
					{
						if (!marked.Contains(sc.Source))
						{
							if (deterministic || sc.Source == SIGHT_CIRCLE_UNLIMITED_SOURCE)
							{
								toRemove.Add(sc.Source);
								continue;
							}
							if (sc.DisappearTime.Equals(Time.MaxValue))
							{
								sc.DisappearTime = App.Clock.Time;
							}
							if (sc.Alpha <= 0f)
							{
								toRemove.Add(sc.Source);
							}
						}
						else
						{
							sc.DisappearTime = Time.MaxValue;
						}
					}
					foreach (object source2 in toRemove)
					{
						_unCulledCircles.Remove(source2);
					}
				}
				_culledCircles.Clear();
				foreach (SightCircle sc2 in _unCulledCircles.Values)
				{
					_culledCircles.Add(sc2);
				}
				if (deterministic)
				{
					_culledCircles.Sort();
				}
				for (int i2 = _culledCircles.Count - 1; i2 >= 0; i2--)
				{
					SightCircle sc3 = _culledCircles[i2];
					for (int k = 0; k < _culledCircles.Count; k++)
					{
						if (i2 != k)
						{
							SightCircle sc4 = _culledCircles[k];
							if (sc3.SeesHiddenIndex == sc4.SeesHiddenIndex && sc4.Circle.Contains(sc3.Circle))
							{
								_culledCircles.RemoveAt(i2);
								break;
							}
						}
					}
				}
				RefreshNum = refreshBuster;
				void _AddOrUpdateCircle(Circle circle2, int? seesHiddenIndex, object obj, Time? appearTime = null)
				{
					marked.Add(obj);
					if (_unCulledCircles.TryGetValue(obj, out SightCircle sc5))
					{
						sc5.PrevCenter = sc5.Circle.Center;
						sc5.Circle = circle2;
						sc5.SeesHiddenIndex = seesHiddenIndex;
					}
					else
					{
						_unCulledCircles.Add(obj, new SightCircle(circle2, seesHiddenIndex, obj, appearTime ?? App.Clock.Time));
					}
				}
			}
		}
	}

	private static readonly object SIGHT_CIRCLE_UNLIMITED_SOURCE = new object();

	private readonly List<Ship> _ships = new List<Ship>();

	private readonly GeoTree<Ship, Circle> _shipsTree = new GeoTree<Ship, Circle>();

	private readonly Dictionary<Ship, (int Key, Vector2 Loc, Direction Rot, Vector2 LocalCenter, int Layer)> _geoInfos = new Dictionary<Ship, (int, Vector2, Direction, Vector2, int)>();

	private readonly Dictionary<int, List<Ship>> _shipsByPlayer = new Dictionary<int, List<Ship>>();

	private readonly List<Ship> _awakeShips = new List<Ship>();

	private readonly ConcurrentDictionary<int, TeamSightCircles> _detSightCirclesByTeam = new ConcurrentDictionary<int, TeamSightCircles>();

	private readonly ConcurrentDictionary<int, TeamSightCircles> _visualSightCirclesByTeam = new ConcurrentDictionary<int, TeamSightCircles>();

	private readonly ConcurrentDictionary<int, TeamSightCircles> _detRadarCirclesByTeam = new ConcurrentDictionary<int, TeamSightCircles>();

	private readonly ConcurrentDictionary<int, TeamSightCircles> _visualRadarCirclesByTeam = new ConcurrentDictionary<int, TeamSightCircles>();

	private uint _sightCircleRefreshBuster = 1u;

	private uint _radarCircleRefreshBuster = 1u;

	private int _cullStartIndex;

	private int _shipsDoingLocalJump;

	/// <summary>
	/// Gets the number of ships currently in the game.
	/// </summary>
	public int Count => _ships.Count;

	/// <summary>
	/// Gets the ship at the specified index.
	/// </summary>
	public Ship this[int index] => _ships[index];

	/// <summary>
	/// Gets the ship that matches the specified ObjectID, or null if there is no such ship in the game simulation.
	/// </summary>
	public Ship? this[ObjectID id] => Sim[id] as Ship;

	/// <summary>
	/// Gets the ships in the game that are significant.
	/// </summary>
	public IEnumerable<Ship> SignificantShips => _ships.Where((Ship s) => s.IsSignificant);

	/// <summary>
	/// Gets the ships in the game that are owned by the local player.
	/// </summary>
	public IReadOnlyList<Ship> LocalPlayerShips
	{
		get
		{
			if (Game.LocalPlayerIndex == -4)
			{
				return _ships;
			}
			return GetShipsForPlayer(Game.LocalPlayerIndex);
		}
	}

	/// <summary>
	/// Gets the ships in the game that belong to the local player and are significant.
	/// </summary>
	public IEnumerable<Ship> LocalPlayerSignificantShips => LocalPlayerShips.Where((Ship s) => s.IsSignificant);

	/// <summary>
	/// Gets the ships in the game that are owned by one of the human players.
	/// </summary>
	public IEnumerable<Ship> HumanPlayerShips
	{
		get
		{
			if (Game.HumanPlayersIndexes.Contains(-4))
			{
				return _ships;
			}
			return _GetAllHumanPlayerShips();
			IEnumerable<Ship> _GetAllHumanPlayerShips()
			{
				foreach (int playerIndex in Game.HumanPlayersIndexes)
				{
					foreach (Ship item in GetShipsForPlayer(playerIndex))
					{
						yield return item;
					}
				}
			}
		}
	}

	/// <summary>
	/// Gets the ships in the game that belong to one of the human players and are significant.
	/// </summary>
	public IEnumerable<Ship> HumanPlayerSignificantShips => HumanPlayerShips.Where((Ship s) => s.IsSignificant);

	/// <summary>
	/// Gets whether there are any ships currently not in the simulation because they are doing a local FTL jump.
	/// </summary>
	public bool IsDoingLocalJump => _shipsDoingLocalJump > 0;

	/// <summary>
	/// Gets ALL of the ships in the simulation, including those that are currently jumping.
	/// </summary>
	public IEnumerable<Ship> AllShips => _ships.Union(FtlLocalJumpCommand.GetJumpingShips(Sim));

	/// <summary>
	/// Invoked when a ship is about to be added to the game.
	/// </summary>
	public event EventHandler<Ship>? Adding;

	/// <summary>
	/// Invoked when a ship is added to the game.
	/// </summary>
	public event EventHandler<Ship>? Added;

	/// <summary>
	/// Invoked when a ship is about to be removed from the game.
	/// </summary>
	public event EventHandler<Ship>? Removing;

	/// <summary>
	/// Invoked when a ship is removed from the game.
	/// </summary>
	public event EventHandler<Ship>? Removed;

	/// <summary>
	/// Creates the SimShipsManager.
	/// </summary>
	public SimShipsManager(SimRoot sim)
		: base(sim)
	{
		FixedUpdateBucket = 11;
		sim.Components.Add(this);
		sim.AfterPhysicsUpdate += (object? _, FixedUpdateEventArgs _) =>
		{
			UpdateShipsTree();
		};
	}

	/// <summary>
	/// Generates the integrity hash for all the ships in the game.
	/// </summary>
	public void GetIntegrityHash(IntegrityHash iHash)
	{
		_ships.Count.GetIntegrityHash(iHash);
		foreach (Ship ship in _ships)
		{
			if (Sim.Mode.IncludeInIntegrityHash(ship))
			{
				ship.GetIntegrityHash(iHash);
			}
			else
			{
				0.GetIntegrityHash(iHash);
			}
		}
		if (iHash.Phase != IntegrityHashPhase.FixedUpdate || iHash.Bucket != FixedUpdateBucket)
		{
			return;
		}
		using TempHashSet<int> teams = TempHashSet<int>.Alloc(from ps in Game.DetPlayerStates
			select ps.Team into t
			where t != -5
			select t);
		teams.Count.GetIntegrityHash(iHash);
		foreach (int team in teams.OrderBy((int t) => t))
		{
			team.GetIntegrityHash(iHash);
			IReadOnlyList<SightCircle> sightCircles = GetSightCirclesForTeam(team, deterministic: true);
			sightCircles.Count.GetIntegrityHash(iHash);
			for (int i = 0; i < sightCircles.Count; i++)
			{
				(sightCircles[i].Ship?.UniqueID ?? default(ObjectID)).GetIntegrityHash(iHash);
				sightCircles[i].Circle.GetIntegrityHash(iHash);
				(sightCircles[i].SeesHiddenIndex ?? (-1)).GetIntegrityHash(iHash);
			}
		}
	}

	/// <summary>
	/// Writes the current state of the game's ships to the specified GenericSerialWriter.
	/// </summary>
	public void WriteTo(GenericSerialWriter writer)
	{
		if (writer == null)
		{
			throw new ArgumentNullException("writer");
		}
		writer.Write(_ships);
	}

	/// <summary>
	/// Reads the current state of the game's ships from the specified GenericSerialReader.
	/// </summary>
	public void ReadFrom(GenericSerialReader reader)
	{
		if (reader == null)
		{
			throw new ArgumentNullException("reader");
		}
		Ship[] ships = reader.Read<Ship[]>();
		Ship[] array = ships;
		foreach (Ship ship in array)
		{
			if (ship != null)
			{
				Add(ship, giveDefaultCommand: false, reseedShipRand: false);
			}
		}
	}

	/// <summary>
	/// Adds the specified ship to the game.
	/// </summary>
	public void Add(Ship ship, bool giveDefaultCommand = false, bool reseedShipRand = true, bool didLocalJump = false)
	{
		if (ship == null)
		{
			throw new ArgumentNullException("ship");
		}
		if (ship.Root != null)
		{
			throw new InvalidOperationException("The specified ship is already part of another scene.");
		}
		Adding?.Invoke(this, ship);
		_ships.Add(ship);
		ship.Parent = Sim;
		ship.Physics.PhysicsWrapper.BodyAwake += OnShipBodyAwake;
		ship.Physics.PhysicsWrapper.BodyAsleep += OnShipBodyAsleep;
		Body? body = ship.Physics.Body;
		if (body != null && body.Awake)
		{
			_awakeShips.Add(ship);
		}
		Vector2 localCenter = ship.LocalCenter;
		Circle boundingCircle = new Circle(ship.DetTransformPointToWorld(localCenter), ship.WorldBoundingRadius);
		int layer = GetShipsTreeLayer(ship);
		int key = _shipsTree.AddGetKey(ship, boundingCircle, layer);
		_geoInfos.Add(ship, (key, ship.DetLocation, ship.DetRotation, localCenter, layer));
		if (!_shipsByPlayer.TryGetValue(ship.Metadata.PlayerIndex, out List<Ship> playerShips))
		{
			_shipsByPlayer.Add(ship.Metadata.PlayerIndex, playerShips = new List<Ship>());
		}
		playerShips.Add(ship);
		ship.Metadata.PlayerIndexChanged += OnShipPlayerIndexChanged;
		if (reseedShipRand)
		{
			ship.Rand.Reseed(Sim.Rand.UInt64());
		}
		if (giveDefaultCommand)
		{
			MoveCommand cmd = new MoveCommand(ship, ship.Commands.AllocGlobalCommandID(assertOnSceneThread: false), ship.DetWorldCenter, ship.DetRotation, CollisionAvoidanceFlags.None, isTentative: false);
			ship.Commands.EnqueueCommand(cmd, append: false, confirmed: true);
		}
		ship.Physics.ForceUpdateFixtures();
		InvalidateAllSightAndRadarCircles();
		if (Game?.Sim == Sim)
		{
			Game.GetPlayerState(ship.Metadata.PlayerIndex, deterministic: true);
		}
		if (didLocalJump)
		{
			_shipsDoingLocalJump--;
		}
		ship.ResetCaches();
		RefreshShipPosition(ship);
		Added?.Invoke(this, ship);
	}

	/// <summary>
	/// Removes the specified ship from the game.
	/// Ships can only be removed by the owner of the ship.
	/// </summary>
	/// <param name="dispose">If true, the ship will be disposed.</param>
	/// <param name="handleLostShip">If true, the ship may be saved as a lost ship.</param>
	public void Remove(Ship ship, bool dispose, bool handleLostShip, bool doingLocalJump = false)
	{
		if (ship == null)
		{
			throw new ArgumentNullException("ship");
		}
		if (ship.Root != Sim)
		{
			throw new InvalidOperationException("The specified ship is not part of this scene.");
		}
		Removing?.Invoke(this, ship);
		Sim.PlayerInput.DeselectShip(ship);
		Sim.PlayerInput.DeselectParts((Part p) => p.Ship == ship);
		ship.Metadata.PlayerIndexChanged -= OnShipPlayerIndexChanged;
		List<Ship> playerShips = _shipsByPlayer[ship.Metadata.PlayerIndex];
		bool removed = playerShips.Remove(ship);
		ship.Physics.PhysicsWrapper.BodyAwake -= OnShipBodyAwake;
		ship.Physics.PhysicsWrapper.BodyAsleep -= OnShipBodyAsleep;
		Body? body = ship.Physics.Body;
		if (body != null && body.Awake)
		{
			_awakeShips.Remove(ship);
		}
		_ships.Remove(ship);
		_shipsTree.Remove(_geoInfos[ship].Key);
		_geoInfos.Remove(ship);
		ship.Parent = null;
		ship.Physics.ForceUpdateFixtures();
		InvalidateAllSightAndRadarCircles();
		if (doingLocalJump)
		{
			_shipsDoingLocalJump++;
		}
		Removed?.Invoke(this, ship);
		if (handleLostShip)
		{
			LostShipSaver.OnShipPotentiallyLost(ship, Sim.Mode, dispose, asynchronous: true);
		}
		else if (dispose)
		{
			ship.Dispose();
		}
	}

	/// <summary>
	/// Returns an enumerator that iterates through all of the ships currently in the game.
	/// </summary>
	IEnumerator IEnumerable.GetEnumerator()
	{
		return _ships.GetEnumerator();
	}

	/// <summary>
	/// Returns an enumerator that iterates through all of the ships currently in the game.
	/// </summary>
	public IEnumerator<Ship> GetEnumerator()
	{
		return _ships.GetEnumerator();
	}

	/// <summary>
	/// Returns the ships that belong to the specified player.
	/// </summary>
	public IReadOnlyList<Ship> GetShipsForPlayer(int playerIndex)
	{
		if (!_shipsByPlayer.TryGetValue(playerIndex, out List<Ship> playerShips))
		{
			_shipsByPlayer.Add(playerIndex, playerShips = new List<Ship>());
		}
		return playerShips;
	}

	/// <summary>
	/// Outputs all of the ships that intersect with the specified deterministic-world-relative shape.
	/// </summary>
	public void DetFindIntersectingWith<TShape>(TShape detWorldShape, ICollection<Ship> found, bool approximate = false, bool? junk = null, Predicate<Ship>? condition = null) where TShape : IShape, IShapeMethods<Rect>, IShapeMethods<Circle>
	{
		if (found == null)
		{
			throw new ArgumentNullException("found");
		}
		using TempList<Geo<Ship, Circle>> ships = TempList<Geo<Ship, Circle>>.Alloc();
		_shipsTree.FindIntersectsWith(detWorldShape, ships, GetShipsTreeLayerMask(junk));
		for (int i = 0; i < ships.Count; i++)
		{
			Ship ship = ships[i].Object;
			if ((condition == null || condition(ship)) && (approximate || ship.Parts.DetIntersectsWithWorldShape(detWorldShape)))
			{
				found.Add(ship);
			}
		}
	}

	/// <summary>
	/// Outputs all of the ships that intersect with the specified visual-world-relative shape.
	/// </summary>
	public void FindIntersectingWith<TShape>(TShape worldShape, ICollection<Ship> found, bool approximate = false, Predicate<Ship>? condition = null) where TShape : IShape, IShapeMethods<Rect>
	{
		if (found == null)
		{
			throw new ArgumentNullException("found");
		}
		using TempList<Geo<IRenderableSceneObject, Rect>> objs = TempList<Geo<IRenderableSceneObject, Rect>>.Alloc();
		Sim.BoundedRenderables.FindIntersectsWith(worldShape, objs, 2u);
		for (int i = 0; i < objs.Count; i++)
		{
			Ship ship = (objs[i].Object as ShipRenderer)?.Ship;
			if (ship != null && (condition == null || condition(ship)) && (approximate || ship.Parts.IntersectsWithWorldShape(worldShape)))
			{
				found.Add(ship);
			}
		}
	}

	/// <summary>
	/// Returns whether there are any ships that intersect with the specified deterministic-world-relative shape.
	/// </summary>
	public bool DetHasIntersectingWith<TShape>(TShape worldShape, bool approximate = false, bool? junk = null, Predicate<Ship>? condition = null) where TShape : IShape, IShapeMethods<Rect>, IShapeMethods<Circle>
	{
		using TempList<Geo<Ship, Circle>> ships = TempList<Geo<Ship, Circle>>.Alloc();
		_shipsTree.FindIntersectsWith(worldShape, ships, GetShipsTreeLayerMask(junk));
		for (int i = 0; i < ships.Count; i++)
		{
			Ship ship = ships[i].Object;
			if ((condition == null || condition(ship)) && (approximate || ship.Parts.DetIntersectsWithWorldShape(worldShape)))
			{
				return true;
			}
		}
		return false;
	}

	/// <summary>
	/// Returns whether there are any ships that intersect with the specified visual-world-relative shape.
	/// </summary>
	public bool HasIntersectingWith<TShape>(TShape worldShape, bool approximate = false, Predicate<Ship>? condition = null) where TShape : IShape, IShapeMethods<Rect>
	{
		using TempList<Geo<IRenderableSceneObject, Rect>> objs = TempList<Geo<IRenderableSceneObject, Rect>>.Alloc();
		Sim.BoundedRenderables.FindIntersectsWith(worldShape, objs, 2u);
		for (int i = 0; i < objs.Count; i++)
		{
			Ship ship = (objs[i].Object as ShipRenderer)?.Ship;
			if (ship != null && (condition == null || condition(ship)) && (approximate || ship.Parts.IntersectsWithWorldShape(worldShape)))
			{
				return true;
			}
		}
		return false;
	}

	/// <summary>
	/// Returns the ship underneath the specified deterministic-world-relative point, or null if there is no ship there.
	/// </summary>
	public Ship? DetFindUnderPoint(Vector2 worldPoint, bool approximate = false, bool? junk = null, Predicate<Ship>? condition = null)
	{
		using TempList<Geo<Ship, Circle>> ships = TempList<Geo<Ship, Circle>>.Alloc();
		_shipsTree.FindIntersectsWith(worldPoint, ships, GetShipsTreeLayerMask(junk));
		for (int i = 0; i < ships.Count; i++)
		{
			Ship ship = ships[i].Object;
			if (condition != null && !condition(ship))
			{
				continue;
			}
			if (approximate)
			{
				if (ship.DetWorldBoundingCircle.Contains(in worldPoint))
				{
					return ship;
				}
			}
			else if (ship.Parts.DetIntersectsWithWorldShape(worldPoint))
			{
				return ship;
			}
		}
		return null;
	}

	/// <summary>
	/// Returns the ship underneath the specified world-relative point, or null if there is no ship there.
	/// </summary>
	public Ship? FindUnderPoint(Vector2 worldPoint, Predicate<Ship>? condition = null)
	{
		using TempList<Geo<IRenderableSceneObject, Rect>> objs = TempList<Geo<IRenderableSceneObject, Rect>>.Alloc();
		Sim.BoundedRenderables.FindIntersectsWith(worldPoint, objs, 2u);
		for (int i = 0; i < objs.Count; i++)
		{
			Ship ship = (objs[i].Object as ShipRenderer)?.Ship;
			if (ship != null && (condition == null || condition(ship)) && ship.Parts.IntersectsWithWorldShape(worldPoint))
			{
				return ship;
			}
		}
		return null;
	}

	/// <summary>
	/// Returns the ship closest to the specified visual-world-relative point.
	/// </summary>
	public (Ship? Ship, float Distance) GetClosest(Vector2 worldPoint, Predicate<Ship>? condition = null)
	{
		foreach (var geo in Sim.BoundedRenderables.FindClosest(worldPoint, 2u))
		{
			Ship ship = (geo.Geo.Object as ShipRenderer)?.Ship;
			if (ship != null && (condition == null || condition(ship)))
			{
				return (Ship: ship, Distance: geo.Distance);
			}
		}
		return (Ship: null, Distance: float.NaN);
	}

	/// <summary>
	/// Returns the ship closest to the specified visual-world-relative point deterministic.
	/// </summary>
	public (Ship? Ship, float Distance) DetGetClosest(Vector2 worldPoint, Predicate<Ship>? condition = null)
	{
		(Geo<Ship, Circle>, float)? res = ((condition == null) ? _shipsTree.FindSingleClosest(worldPoint) : _shipsTree.FindSingleClosest(worldPoint, uint.MaxValue, (Geo<Ship, Circle> geo) => condition(geo.Object)));
		if (res.HasValue)
		{
			return (Ship: res.Value.Item1.Object, Distance: res.Value.Item2);
		}
		return (Ship: null, Distance: float.NaN);
	}

	/// <summary>
	/// Outputs all of the ships that are currently on the screen.
	/// </summary>
	public void GetOnScreen(ICollection<Ship> found, Predicate<Ship>? condition = null)
	{
		FindIntersectingWith(Sim.WorldViewRect, found, approximate: true, condition);
	}

	/// <summary>
	/// Returns whether there are any ships (matching the specified condition, if specified) currently on the screen.
	/// </summary>
	public bool HasOnScreen(Predicate<Ship>? condition = null)
	{
		return HasIntersectingWith(Sim.WorldViewRect, approximate: true, condition);
	}

	/// <summary>
	/// Outputs all of the ships that are currently off of the screen.
	/// </summary>
	public void GetOffScreen(ICollection<Ship> found, Predicate<Ship>? condition = null)
	{
		for (int i = 0; i < _ships.Count; i++)
		{
			Ship ship = _ships[i];
			if ((condition == null || condition(ship)) && !ship.WorldBoundingCircle.IntersectsWith(Sim.WorldViewRect))
			{
				found.Add(ship);
			}
		}
	}

	/// <summary>
	/// Returns whether there are any ships (matching the specified condition, if specified) currently off of the screen.
	/// </summary>
	public bool HasOffScreen(Predicate<Ship>? condition = null)
	{
		for (int i = 0; i < _ships.Count; i++)
		{
			Ship ship = _ships[i];
			if ((condition == null || condition(ship)) && !ship.WorldBoundingCircle.IntersectsWith(Sim.WorldViewRect))
			{
				return true;
			}
		}
		return false;
	}

	/// <summary>
	/// Outputs all of the ships matching the specified condition that are in the specified control group.
	/// </summary>
	public void GetInControlGroup(MetadataPlayerKey player, int group, ICollection<Ship> found, Predicate<Ship>? condition = null)
	{
		if (found == null)
		{
			throw new ArgumentNullException("found");
		}
		foreach (Ship ship in _ships)
		{
			if (ship.Metadata.ControlGroupsByPlayer.TryGetValue(player, out HashSet<int> controlGroups) && controlGroups.Contains(group) && (condition == null || condition(ship)))
			{
				found.Add(ship);
			}
		}
	}

	/// <summary>
	/// Returns whether there are any ships matching the specified condition in the specified control group.
	/// </summary>
	public bool HasControlGroup(MetadataPlayerKey player, int group, Predicate<Ship>? condition = null)
	{
		foreach (Ship ship in _ships)
		{
			if (ship.Metadata.ControlGroupsByPlayer.TryGetValue(player, out HashSet<int> controlGroups) && controlGroups.Contains(group) && (condition == null || condition(ship)))
			{
				return true;
			}
		}
		return false;
	}

	/// <summary>
	/// Returns the sight circles for the local player.
	/// </summary>
	public IReadOnlyList<SightCircle> GetSightCirclesForLocalPlayer(bool deterministic)
	{
		return GetSightCirclesForTeam(Game?.LocalPlayerState.Team ?? 0, deterministic);
	}

	/// <summary>
	/// Returns the sight circles for the specified team.
	/// </summary>
	public IReadOnlyList<SightCircle> GetSightCirclesForTeam(int team, bool deterministic)
	{
		TeamSightCircles tsc = (deterministic ? _detSightCirclesByTeam : _visualSightCirclesByTeam).GetOrAdd(team, (int t) => new TeamSightCircles());
		tsc.Refresh(team, Sim, _ships, useRadar: false, _sightCircleRefreshBuster, deterministic);
		return tsc.Circles;
	}

	/// <summary>
	/// Returns whether any of the local player's sight circles contain the specified world-relative point.
	/// </summary>
	public bool LocalPlayerSightCirclesContains(Vector2 p, bool deterministic, int? requireSeesHidden = null)
	{
		return TeamSightCirclesContains(Game?.LocalPlayerState.Team ?? 0, p, deterministic, requireSeesHidden);
	}

	/// <summary>
	/// Returns whether the specified team's sight circles contain the specified world-relative point.
	/// </summary>
	public bool TeamSightCirclesContains(int team, Vector2 p, bool deterministic, int? requireSeesHidden = null)
	{
		IReadOnlyList<SightCircle> sightCircles = GetSightCirclesForTeam(team, deterministic);
		int count = sightCircles.Count;
		for (int i = 0; i < count; i++)
		{
			SightCircle sightCircle = sightCircles[i];
			if (requireSeesHidden.HasValue)
			{
				int hiddenIndex = requireSeesHidden.GetValueOrDefault();
				if (sightCircle.SeesHiddenIndex != hiddenIndex && !Sim.Mode.TeamSeesHiddenObjects(team))
				{
					continue;
				}
			}
			Circle circle = sightCircle.Circle;
			if (float.IsPositiveInfinity(circle.Radius))
			{
				return true;
			}
			if (!deterministic)
			{
				circle.Center = Vector2.Lerp(sightCircle.PrevCenter, in circle.Center, Sim.FixedUpdater.TValue);
			}
			if (circle.Contains(in p))
			{
				return true;
			}
		}
		return false;
	}

	/// <summary>
	/// Returns whether the specified faction's sight circles contain the specified world-relative point.
	/// </summary>
	public bool FactionSightCirclesContains(FactionRules faction, Vector2 p, bool deterministic, int? requireSeesHidden = null)
	{
		if (!TeamSightCirclesContains(Game.GetPlayerState(faction.MilitaryPlayerIndex, deterministic).Team, p, deterministic, requireSeesHidden))
		{
			return TeamSightCirclesContains(Game.GetPlayerState(faction.CivilianPlayerIndex, deterministic).Team, p, deterministic, requireSeesHidden);
		}
		return true;
	}

	/// <summary>
	/// Returns whether any of the local player's sight circles contain the specified world-relative point.
	/// </summary>
	public bool LocalPlayerSightCirclesContains(Circle c, bool deterministic, int? requireSeesHidden = null)
	{
		return TeamSightCirclesContains(Game?.LocalPlayerState.Team ?? 0, c, deterministic, requireSeesHidden);
	}

	/// <summary>
	/// Returns whether the specified team's sight circles contain the specified world-relative point.
	/// </summary>
	public bool TeamSightCirclesContains(int team, Circle c, bool deterministic, int? requireSeesHidden = null)
	{
		IReadOnlyList<SightCircle> sightCircles = GetSightCirclesForTeam(team, deterministic);
		int count = sightCircles.Count;
		for (int i = 0; i < count; i++)
		{
			SightCircle sightCircle = sightCircles[i];
			if (requireSeesHidden.HasValue)
			{
				int hiddenIndex = requireSeesHidden.GetValueOrDefault();
				if (sightCircle.SeesHiddenIndex != hiddenIndex && !Sim.Mode.TeamSeesHiddenObjects(team))
				{
					continue;
				}
			}
			Circle circle = sightCircle.Circle;
			if (float.IsPositiveInfinity(circle.Radius))
			{
				return true;
			}
			if (!deterministic)
			{
				circle.Center = Vector2.Lerp(sightCircle.PrevCenter, in circle.Center, Sim.FixedUpdater.TValue);
			}
			if (circle.Contains(in c))
			{
				return true;
			}
		}
		return false;
	}

	/// <summary>
	/// Returns whether the specified faction's sight circles contain the specified world-relative point.
	/// </summary>
	public bool FactionSightCirclesContains(FactionRules faction, Circle c, bool deterministic, int? requireSeesHidden = null)
	{
		if (!TeamSightCirclesContains(Game.GetPlayerState(faction.MilitaryPlayerIndex, deterministic).Team, c, deterministic, requireSeesHidden))
		{
			return TeamSightCirclesContains(Game.GetPlayerState(faction.CivilianPlayerIndex, deterministic).Team, c, deterministic, requireSeesHidden);
		}
		return true;
	}

	/// <summary>
	/// Returns whether any of the local player's sight circles intersect with the specified shape.
	/// </summary>
	public bool LocalPlayerSightCirclesIntersectWith<TShape>(TShape s, bool deterministic, int? requireSeesHidden = null) where TShape : IShapeMethods<Circle>
	{
		return TeamSightCirclesIntersectWith(Game?.LocalPlayerState.Team ?? 0, s, deterministic, requireSeesHidden);
	}

	/// <summary>
	/// Returns whether any of the specified team's sight circles intersect with the specified shape.
	/// </summary>
	public bool TeamSightCirclesIntersectWith<TShape>(int team, TShape s, bool deterministic, int? requireSeesHidden = null) where TShape : IShapeMethods<Circle>
	{
		IReadOnlyList<SightCircle> sightCircles = GetSightCirclesForTeam(team, deterministic);
		int count = sightCircles.Count;
		for (int i = 0; i < count; i++)
		{
			SightCircle sightCircle = sightCircles[i];
			if (requireSeesHidden.HasValue)
			{
				int hiddenIndex = requireSeesHidden.GetValueOrDefault();
				if (sightCircle.SeesHiddenIndex != hiddenIndex && !Sim.Mode.TeamSeesHiddenObjects(team))
				{
					continue;
				}
			}
			Circle circle = sightCircle.Circle;
			if (float.IsPositiveInfinity(circle.Radius))
			{
				return true;
			}
			if (!deterministic)
			{
				circle.Center = Vector2.Lerp(sightCircle.PrevCenter, in circle.Center, Sim.FixedUpdater.TValue);
			}
			if (s.IntersectsWith(in circle))
			{
				return true;
			}
		}
		return false;
	}

	/// <summary>
	/// Returns whether any of the local player's sight circles intersect with the specified shape.
	/// </summary>
	public bool LocalPlayerSightCirclesIntersectWith(ICustomEffectShape s, bool deterministic, int? requireSeesHidden = null)
	{
		return TeamSightCirclesIntersectWith(Game?.LocalPlayerState.Team ?? 0, s, deterministic, requireSeesHidden);
	}

	/// <summary>
	/// Returns whether any of the specified team's sight circles intersect with the specified segment.
	/// </summary>
	public bool TeamSightCirclesIntersectWith(int team, ICustomEffectShape s, bool deterministic, int? requireSeesHidden = null)
	{
		IReadOnlyList<SightCircle> sightCircles = GetSightCirclesForTeam(team, deterministic);
		int count = sightCircles.Count;
		for (int i = 0; i < count; i++)
		{
			SightCircle sightCircle = sightCircles[i];
			if (requireSeesHidden.HasValue)
			{
				int hiddenIndex = requireSeesHidden.GetValueOrDefault();
				if (sightCircle.SeesHiddenIndex != hiddenIndex && !Sim.Mode.TeamSeesHiddenObjects(team))
				{
					continue;
				}
			}
			Circle circle = sightCircle.Circle;
			if (float.IsPositiveInfinity(circle.Radius))
			{
				return true;
			}
			if (!deterministic)
			{
				circle.Center = Vector2.Lerp(sightCircle.PrevCenter, in circle.Center, Sim.FixedUpdater.TValue);
			}
			if (s.IntersectsWith(circle))
			{
				return true;
			}
		}
		return false;
	}

	/// <summary>
	/// Returns the radar circles for the local player.
	/// </summary>
	public IReadOnlyList<SightCircle> GetRadarCirclesForLocalPlayer(bool deterministic)
	{
		return GetRadarCirclesForTeam(Game?.LocalPlayerState.Team ?? 0, deterministic);
	}

	/// <summary>
	/// Returns the radar circles for the specified team.
	/// </summary>
	public IReadOnlyList<SightCircle> GetRadarCirclesForTeam(int team, bool deterministic)
	{
		TeamSightCircles tsc = (deterministic ? _detRadarCirclesByTeam : _visualRadarCirclesByTeam).GetOrAdd(team, (int t) => new TeamSightCircles());
		tsc.Refresh(team, Sim, _ships, useRadar: true, _radarCircleRefreshBuster, deterministic);
		return tsc.Circles;
	}

	/// <summary>
	/// Returns whether any of the local player's radar circles contain the specified world-relative point.
	/// </summary>
	public bool LocalPlayerRadarCirclesContains(Vector2 p, bool deterministic, int? requireSeesHidden = null)
	{
		return TeamRadarCirclesContains(Game?.LocalPlayerState.Team ?? 0, p, deterministic, requireSeesHidden);
	}

	/// <summary>
	/// Returns whether the specified team's radar circles contain the specified world-relative point.
	/// </summary>
	public bool TeamRadarCirclesContains(int team, Vector2 p, bool deterministic, int? requireSeesHidden = null)
	{
		IReadOnlyList<SightCircle> radarCircles = GetRadarCirclesForTeam(team, deterministic);
		int count = radarCircles.Count;
		for (int i = 0; i < count; i++)
		{
			SightCircle radarCircle = radarCircles[i];
			if (requireSeesHidden.HasValue)
			{
				int hiddenIndex = requireSeesHidden.GetValueOrDefault();
				if (radarCircle.SeesHiddenIndex != hiddenIndex && !Sim.Mode.TeamSeesHiddenObjects(team))
				{
					continue;
				}
			}
			Circle circle = radarCircle.Circle;
			if (float.IsPositiveInfinity(circle.Radius))
			{
				return true;
			}
			if (!deterministic)
			{
				circle.Center = Vector2.Lerp(radarCircle.PrevCenter, in circle.Center, Sim.FixedUpdater.TValue);
			}
			if (circle.Contains(in p))
			{
				return true;
			}
		}
		return false;
	}

	/// <summary>
	/// Returns whether any of the local player's radar circles contain the specified world-relative point.
	/// </summary>
	public bool LocalPlayerRadarCirclesContains(Circle c, bool deterministic, int? requireSeesHidden = null)
	{
		return TeamRadarCirclesContains(Game?.LocalPlayerState.Team ?? 0, c, deterministic, requireSeesHidden);
	}

	/// <summary>
	/// Returns whether the specified team's radar circles contain the specified world-relative point.
	/// </summary>
	public bool TeamRadarCirclesContains(int team, Circle c, bool deterministic, int? requireSeesHidden = null)
	{
		IReadOnlyList<SightCircle> radarCircles = GetRadarCirclesForTeam(team, deterministic);
		int count = radarCircles.Count;
		for (int i = 0; i < count; i++)
		{
			SightCircle radarCircle = radarCircles[i];
			if (requireSeesHidden.HasValue)
			{
				int hiddenIndex = requireSeesHidden.GetValueOrDefault();
				if (radarCircle.SeesHiddenIndex != hiddenIndex && !Sim.Mode.TeamSeesHiddenObjects(team))
				{
					continue;
				}
			}
			Circle circle = radarCircle.Circle;
			if (float.IsPositiveInfinity(circle.Radius))
			{
				return true;
			}
			if (!deterministic)
			{
				circle.Center = Vector2.Lerp(radarCircle.PrevCenter, in circle.Center, Sim.FixedUpdater.TValue);
			}
			if (circle.Contains(in c))
			{
				return true;
			}
		}
		return false;
	}

	/// <summary>
	/// Returns whether any of the local player's radar circles intersect with the specified shape.
	/// </summary>
	public bool LocalPlayerRadarCirclesIntersectWith<TShape>(TShape s, bool deterministic, int? requireSeesHidden = null) where TShape : IShapeMethods<Circle>
	{
		return TeamRadarCirclesIntersectWith(Game?.LocalPlayerState.Team ?? 0, s, deterministic, requireSeesHidden);
	}

	/// <summary>
	/// Returns whether any of the specified team's radar circles intersect with the specified shape.
	/// </summary>
	public bool TeamRadarCirclesIntersectWith<TShape>(int team, TShape s, bool deterministic, int? requireSeesHidden = null) where TShape : IShapeMethods<Circle>
	{
		IReadOnlyList<SightCircle> radarCircles = GetRadarCirclesForTeam(team, deterministic);
		int count = radarCircles.Count;
		for (int i = 0; i < count; i++)
		{
			SightCircle radarCircle = radarCircles[i];
			if (requireSeesHidden.HasValue)
			{
				int hiddenIndex = requireSeesHidden.GetValueOrDefault();
				if (radarCircle.SeesHiddenIndex != hiddenIndex && !Sim.Mode.TeamSeesHiddenObjects(team))
				{
					continue;
				}
			}
			Circle circle = radarCircle.Circle;
			if (float.IsPositiveInfinity(circle.Radius))
			{
				return true;
			}
			if (!deterministic)
			{
				circle.Center = Vector2.Lerp(radarCircle.PrevCenter, in circle.Center, Sim.FixedUpdater.TValue);
			}
			if (s.IntersectsWith(in circle))
			{
				return true;
			}
		}
		return false;
	}

	/// <summary>
	/// Returns whether any of the local player's radar circles intersect with the specified shape.
	/// </summary>
	public bool LocalPlayerRadarCirclesIntersectWith(ICustomEffectShape s, bool deterministic, int? requireSeesHidden = null)
	{
		return TeamRadarCirclesIntersectWith(Game?.LocalPlayerState.Team ?? 0, s, deterministic, requireSeesHidden);
	}

	/// <summary>
	/// Returns whether any of the specified team's radar circles intersect with the specified segment.
	/// </summary>
	public bool TeamRadarCirclesIntersectWith(int team, ICustomEffectShape s, bool deterministic, int? requireSeesHidden = null)
	{
		IReadOnlyList<SightCircle> radarCircles = GetRadarCirclesForTeam(team, deterministic);
		int count = radarCircles.Count;
		for (int i = 0; i < count; i++)
		{
			SightCircle radarCircle = radarCircles[i];
			if (requireSeesHidden.HasValue)
			{
				int hiddenIndex = requireSeesHidden.GetValueOrDefault();
				if (radarCircle.SeesHiddenIndex != hiddenIndex && !Sim.Mode.TeamSeesHiddenObjects(team))
				{
					continue;
				}
			}
			Circle circle = radarCircle.Circle;
			if (float.IsPositiveInfinity(circle.Radius))
			{
				return true;
			}
			if (!deterministic)
			{
				circle.Center = Vector2.Lerp(radarCircle.PrevCenter, in circle.Center, Sim.FixedUpdater.TValue);
			}
			if (s.IntersectsWith(circle))
			{
				return true;
			}
		}
		return false;
	}

	/// <summary>
	/// Invalidates the cached sight circles for all teams.
	/// </summary>
	public void InvalidateAllSightAndRadarCircles()
	{
		_sightCircleRefreshBuster++;
		_radarCircleRefreshBuster++;
	}

	/// <summary>
	/// Invalidates the cached sight circles for the specified team.
	/// </summary>
	public void InvalidateTeamSightAndRadarCircles(int team)
	{
		if (_detSightCirclesByTeam.TryGetValue(team, out TeamSightCircles tsc))
		{
			tsc.RefreshNum = 0u;
		}
		if (_visualSightCirclesByTeam.TryGetValue(team, out tsc))
		{
			tsc.RefreshNum = 0u;
		}
		if (_detRadarCirclesByTeam.TryGetValue(team, out tsc))
		{
			tsc.RefreshNum = 0u;
		}
		if (_visualRadarCirclesByTeam.TryGetValue(team, out tsc))
		{
			tsc.RefreshNum = 0u;
		}
	}

	/// <summary>
	/// Performs a hard reset of all sight and radar circles.
	/// </summary>
	public void HardResetAllSightAndRadarCircles()
	{
		_detSightCirclesByTeam.Clear();
		_visualSightCirclesByTeam.Clear();
		_detRadarCirclesByTeam.Clear();
		_visualRadarCirclesByTeam.Clear();
	}

	/// <summary>
	/// Should be called when the position of the specified ship is forced to a different position.
	/// </summary>
	public void RefreshShipPosition(Ship ship)
	{
		if (ship == null)
		{
			throw new ArgumentNullException("ship");
		}
		(int, Vector2, Direction, Vector2, int) info = _geoInfos[ship];
		ship.Parts.ForceUpdateBounds();
		Vector2 newLoc = ship.DetLocation;
		Direction newRot = ship.DetRotation;
		Vector2 newLocalCenter = ship.LocalCenter;
		int newLayer = GetShipsTreeLayer(ship);
		if (newLoc != info.Item2 || newRot != info.Item3 || newLocalCenter != info.Item4 || newLayer != info.Item5)
		{
			Circle newCircle = new Circle(ship.DetTransformPointToWorld(newLocalCenter), ship.WorldBoundingRadius);
			_shipsTree.Move(info.Item1, newCircle, newLayer);
			_geoInfos[ship] = (info.Item1, newLoc, newRot, newLocalCenter, newLayer);
			Sim.Nebulas.RefreshShipNebulas(ship);
		}
	}

	/// <summary>
	/// Updates this component at a fixed rate. By overriding this method, this component will be automatically
	/// inserted into the SceneRoot's FixedUpdateables collection.
	/// </summary>
	protected override void FixedUpdate(FixedUpdater fixedUpdater, SceneRoot root)
	{
		_sightCircleRefreshBuster++;
		_radarCircleRefreshBuster++;
		TempList<Ship> toRemove = null;
		int cullIncrement = (int)Mathx.Ceiling(Sim.Rules.PhysicsUpdatesPerSecond);
		_cullStartIndex = Mathx.Wrap(_cullStartIndex + 1, 0, Mathx.Max(cullIncrement, _ships.Count) - 1);
		for (int i = _cullStartIndex; i < _ships.Count; i += cullIncrement)
		{
			Ship ship = _ships[i];
			if (ship.ExistsInSim(Sim) || !Sim.Mode.AllowCullShip(ship))
			{
				continue;
			}
			if (ship.IsHumanPlayerShip)
			{
				if (!ship.ConstructionEqualsRebuild())
				{
					continue;
				}
				ConstructionManager? optionalConstructionManager = ship.OptionalConstructionManager;
				if (optionalConstructionManager != null && optionalConstructionManager.HasAnyQueued)
				{
					continue;
				}
			}
			if (toRemove == null)
			{
				toRemove = TempList<Ship>.Alloc();
			}
			toRemove.Add(ship);
		}
		if (toRemove != null)
		{
			foreach (Ship ship2 in toRemove)
			{
				Remove(ship2, dispose: true, handleLostShip: true);
			}
			toRemove.Dispose();
		}
		for (int j = 0; j < _ships.Count; j++)
		{
			Ship ship3 = _ships[j];
			ship3.ResetCaches();
		}
		for (int k = 0; k < _awakeShips.Count; k++)
		{
			Ship ship4 = _awakeShips[k];
			Vector2 loc = ship4.Physics.PhysicsWrapper.Location;
			if (loc.LengthSquared > 100000f.Squared())
			{
				ship4.Physics.PhysicsWrapper.Location = loc.Normalize() * 100000f;
				ship4.Physics.PhysicsWrapper.LinearVelocity = Vector2.Zero;
			}
		}
	}

	/// <summary>
	/// Called at a fixed rate to update the ships geo tree.
	/// </summary>
	private void UpdateShipsTree()
	{
		for (int i = 0; i < _awakeShips.Count; i++)
		{
			Ship ship = _awakeShips[i];
			RefreshShipPosition(ship);
		}
	}

	/// <summary>
	/// Returns the layer that should be used for the specified ship within the ships GeoTree.
	/// </summary>
	private static int GetShipsTreeLayer(Ship ship)
	{
		return ship.IsJunk ? 1 : 0;
	}

	/// <summary>
	/// Returns the layer mask to use when searching for ships within the GeoTree depending on whether junk ships should be returned.
	/// </summary>
	private static uint GetShipsTreeLayerMask(bool? junk)
	{
		if (junk.HasValue)
		{
			if (junk == true)
			{
				return 2u;
			}
			return 1u;
		}
		return 3u;
	}

	/// <summary>
	/// Called when a ship's player index has changed.
	/// </summary>
	private void OnShipPlayerIndexChanged(object? sender, ValueChangedEventArgs<int> e)
	{
		Ship ship = ((ShipMetadata)sender).Ship;
		List<Ship> playerShips = _shipsByPlayer[e.OldValue];
		bool removed = playerShips.Remove(ship);
		if (!_shipsByPlayer.TryGetValue(e.NewValue, out List<Ship> playerShips2))
		{
			_shipsByPlayer.Add(e.NewValue, playerShips2 = new List<Ship>());
		}
		playerShips2.Add(ship);
	}

	/// <summary>
	/// Called when a ship's physics body becomes awake.
	/// </summary>
	private void OnShipBodyAwake(object? sender, EventArgs e)
	{
		ScenePhysicsWrapper wrapper = (ScenePhysicsWrapper)sender;
		Ship ship = (Ship)wrapper.Node;
		_awakeShips.Add(ship);
	}

	/// <summary>
	/// Called when a ship's physics body goes to sleep.
	/// </summary>
	private void OnShipBodyAsleep(object? sender, EventArgs e)
	{
		ScenePhysicsWrapper wrapper = (ScenePhysicsWrapper)sender;
		Ship ship = (Ship)wrapper.Node;
		_awakeShips.Remove(ship);
	}
}
