using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Cosmoteer.Data;
using Cosmoteer.Game;
using Cosmoteer.Game.Multiplayer;
using Cosmoteer.Generators.Simulation;
using Cosmoteer.Modes.Career;
using Cosmoteer.Modes.Career.Missions;
using Cosmoteer.Nebulas;
using Cosmoteer.Simulation.Doodads;
using Halfling;
using Halfling.Geometry;
using Halfling.Pooling;
using Halfling.Scene2D;
using Halfling.Serialization;
using Halfling.Serialization.Generic;
using Halfling.Timing;

namespace Cosmoteer.Simulation.Stasis;

/// <summary>
/// Spawns a simulation object once the stasis cell containing the spawn location is activated by the player.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[SerialBaseType]
[TrackMultipleReferences]
internal abstract class StasisSpawner : IGenericSerializable, SimStasisManager.IStasisSpawnerMembers
{
	/// <summary>
	/// Stores the state needed for destination avoidance.
	/// </summary>
	public struct DestAvoidanceState
	{
		public Time NextUpdate;

		public List<Circle>? AvoidCircles;

		public float AvoidExtentNear;

		public float AvoidExtentFar;

		public TriCoord? CachedAtTri;

		public bool Success;

		public Vector2? NextDestination;
	}

	/// <summary>
	/// Gets or sets the location at which the object will be spawned.
	/// </summary>
	[Serialize]
	public Vector2 Location
	{
		get;
		set
		{
			if (!value.Equals(in field))
			{
				Vector2 oldLoc = field;
				field = value;
				if (Node != null)
				{
					Node.Location = value;
				}
				LocationChanged?.Invoke(this, oldLoc, value);
			}
		}
	}

	/// <summary>
	/// Gets or sets the direction of the spawned object.
	/// Not used by all spawners.
	/// </summary>
	[Serialize(Optional = true)]
	public Direction Direction
	{
		get;
		set
		{
			field = value;
			if (Node != null)
			{
				Node.Rotation = value;
			}
		}
	}

	/// <summary>
	/// Gets the ObjectID that has been reserved for the spawned object.
	/// </summary>
	[Serialize]
	public ObjectID ReservedObjectID { get; set; }

	/// <summary>
	/// Gets the sort order in which this StasisSpawner should spawn relative to other spawners.
	/// </summary>
	public virtual int SpawnSortOrder => 0;

	/// <summary>
	/// Gets the name of the spawned object.
	/// </summary>
	public virtual string? ObjectName => null;

	/// <summary>
	/// Gets the difficulty tier of the spawned object.
	/// </summary>
	public virtual int? ObjectTier => null;

	/// <summary>
	/// Gets the fame awarded for destroying the spawned object.
	/// </summary>
	public virtual int ObjectFame => 0;

	/// <summary>
	/// Gets the maximum amount of total fame that the player should have after destroying the spawned object.
	/// </summary>
	public virtual int ObjectMaxFame => 0;

	/// <summary>
	/// Gets the allegiance index of the spawned object.
	/// </summary>
	public virtual int ObjectAllegiance
	{
		get
		{
			return -1;
		}
		set
		{
			throw new NotSupportedException();
		}
	}

	/// <summary>
	/// Gets whether this spawner supports preloading.
	/// </summary>
	public virtual bool SupportsPreloading => false;

	/// <summary>
	/// Gets whether this stasis spawner is currently preloaded (or in progress of being preloaded).
	/// </summary>
	public virtual bool IsPreloaded
	{
		get
		{
			throw new NotSupportedException();
		}
	}

	/// <summary>
	/// Gets whether this StasisSpawner's StasisUpdate() method should be called while it is active.
	/// If desired, this must be true *before* being added to the SimStasisManager and must not become false until removed.
	/// </summary>
	public virtual bool EnableStasisUpdating => false;

	/// <summary>
	/// Gets the SceneNode, if any, that will be automatically parented into the simulation along with this spawner.
	/// Its location and rotation will also automatically be set to match this spawner.
	/// </summary>
	public virtual SceneNode? Node => null;

	/// <summary>
	/// Gets whether this StasisSpawner should be spawned only when it is in precise spawn range.
	/// </summary>
	public abstract bool UsePreciseSpawnRange { get; }

	/// <summary>
	/// Invoked when the location of this StasisSpawner has been changed.
	/// </summary>
	public event Action<StasisSpawner, Vector2, Vector2>? LocationChanged;

	/// <summary>
	/// Initializes a new StasisSpawner.
	/// </summary>
	protected StasisSpawner(Vector2 loc)
	{
		Location = loc;
	}

	/// <summary>
	/// Reads a new StasisSpawner from the specified reader.
	/// </summary>
	protected StasisSpawner(GenericSerialReader reader)
	{
		reader.ReflectiveRead(this);
	}

	/// <summary>
	/// Gets the integrity hash for this StasisSpawner.
	/// </summary>
	public virtual void GetIntegrityHash(IntegrityHash iHash)
	{
		Location.GetIntegrityHash(iHash);
		Direction.GetIntegrityHash(iHash);
		if (SupportsPreloading)
		{
			IsPreloaded.GetIntegrityHash(iHash);
		}
	}

	/// <summary>
	/// *Might* be called sometime before Spawn() is called to pre-load the spawned object in the background.
	/// The SupportsPreloading property must be overridden to return true.
	/// </summary>
	public virtual void Preload(SimRoot sim)
	{
		throw new NotSupportedException();
	}

	/// <summary>
	/// Can be called sometime after Preload() to free any preloaded data if the object isn't actually going to be spawned soon.
	/// The SupportsPreloading property must be overridden to return true.
	/// </summary>
	public virtual void CancelPreload()
	{
		throw new NotSupportedException();
	}

	/// <summary>
	/// Spawns the object into the specified simulation.
	/// </summary>
	public abstract void Spawn(SimRoot sim);

	/// <summary>
	/// If EnableStasisUpdating is true, then this will be called every stasis tick while active in the SimStasisManager.
	/// </summary>
	public virtual void StasisUpdate(SimRoot sim, Time interval)
	{
	}

	/// <summary>
	/// Moves this StasisShipSpawner towards the specified destination point at the specified speed.
	/// </summary>
	/// <param name="avoidableDoodadBuffer">If not null, this spawner will try to avoid any avoidable doodads by this distance.</param>
	public void MoveTowards(Vector2 dest, float speed, SimRoot sim, Time interval, HashSet<ID<SimObjectSpawner>>? avoidDoodadTags, bool nebulaPathfinding, ref DestAvoidanceState state, float avoidableDoodadBuffer = 0f)
	{
		if (sim == null)
		{
			throw new ArgumentNullException("sim");
		}
		if (nebulaPathfinding)
		{
			AdjustDestForNebulaPathfinding(sim, ref dest, out var success, ref state, avoidDoodadTags);
			if (!success)
			{
				nebulaPathfinding = false;
			}
		}
		if (avoidDoodadTags != null)
		{
			AdjustDestForAvoidance(sim, ref dest, avoidDoodadTags, ref state, avoidableDoodadBuffer, nebulaPathfinding);
		}
		Vector2 newLoc = Location.TranslateToward(in dest, speed * (float)interval);
		if (newLoc != Location)
		{
			Direction = Location.DirectionTo(in newLoc);
			Location = newLoc;
		}
	}

	/// <summary>
	/// Returns whether and how this StasisSpawner is associated with any missions.
	/// </summary>
	public MissionAssociation GetMissionAssociation(GameRoot? game, out Mission? mission)
	{
		if (game?.Mode is CareerGameModeManager mode)
		{
			return mode.Missions.GetMissionAssociation(this, out mission);
		}
		mission = null;
		return MissionAssociation.None;
	}

	/// <summary>
	/// Writes this object to the specified GenericSerialWriter.
	/// </summary>
	void IGenericSerializable.WriteTo(GenericSerialWriter writer, ProgressTracker? progressTracker, MemberInfo? member)
	{
		WriteTo(writer);
	}

	/// <summary>
	/// Writes this object to the specified GenericSerialWriter.
	/// </summary>
	public virtual void WriteTo(GenericSerialWriter writer)
	{
		writer.ReflectiveWrite(this);
	}

	/// <summary>
	/// Called when this StasisSpawner is added to stasis in the specified simulation.
	/// </summary>
	void SimStasisManager.IStasisSpawnerMembers.OnAddedToStasis(SimRoot sim)
	{
		OnAddedToStasis(sim);
	}

	/// <summary>
	/// Called when this StasisSpawner is removed from stasis in the specified simulation.
	/// </summary>
	void SimStasisManager.IStasisSpawnerMembers.OnRemovedFromStasis(SimRoot sim)
	{
		OnRemovedFromStasis(sim);
	}

	/// <summary>
	/// Called when this StasisSpawner is added to stasis in the specified simulation.
	/// </summary>
	protected virtual void OnAddedToStasis(SimRoot sim)
	{
	}

	/// <summary>
	/// Called when this StasisSpawner is removed from stasis in the specified simulation.
	/// </summary>
	protected virtual void OnRemovedFromStasis(SimRoot sim)
	{
	}

	/// <summary>
	/// Adjusts the specified desired destination to navigate around nebulas as necessary.
	/// </summary>
	private void AdjustDestForNebulaPathfinding(SimRoot sim, ref Vector2 desiredDest, out bool success, ref DestAvoidanceState cache, HashSet<ID<SimObjectSpawner>>? avoidDoodadTags)
	{
		TriCoord startTri = sim.Nebulas.GetCoordUnderWorldPoint(Location);
		TriCoord value = startTri;
		TriCoord? cachedAtTri = cache.CachedAtTri;
		if (value == cachedAtTri || (sim.Nebulas.StasisPathfindsThisTick >= sim.Nebulas.Rules.MaxStasisPathfindsPerTick && cache.Success))
		{
			success = cache.Success;
			if (success)
			{
				Vector2? nextDestination = cache.NextDestination;
				if (nextDestination.HasValue)
				{
					Vector2 nextDest = nextDestination.GetValueOrDefault();
					desiredDest = nextDest;
				}
			}
			return;
		}
		cache.CachedAtTri = startTri;
		NebulaTypeRules destType = sim.Nebulas.GetDominantInsideType(desiredDest)?.TypeRules;
		if (!HasAvoidableNebulasOnPath(sim, desiredDest, destType))
		{
			cache.Success = true;
			cache.NextDestination = null;
			success = true;
			return;
		}
		using TempHashSet<NebulaTypeRules> treatAsPassable = TempHashSet<NebulaTypeRules>.Alloc();
		if (destType != null)
		{
			treatAsPassable.Add(destType);
		}
		foreach (ID<NebulaTypeRules> type in sim.Nebulas.Rules.StasisIgnoredNebulaTypes)
		{
			treatAsPassable.Add(GameApp.Rules.GetNebulaTypeRules(type));
		}
		using TempList<TriCoord> path = TempList<TriCoord>.Alloc();
		success = !float.IsPositiveInfinity(sim.Nebulas.FindShortestPath(Location, desiredDest, path, out var _, onlyIfExplored: false, treatAsPassable, avoidDoodadTags));
		sim.Nebulas.StasisPathfindsThisTick++;
		if (!success || path.Count <= 2)
		{
			cache.Success = success;
			cache.NextDestination = null;
			return;
		}
		int index = 1;
		float triSize = sim.Nebulas.TriangleSize;
		for (; index + 1 < path.Count; index++)
		{
			Vector2 center = path[index + 1].Center * triSize;
			if (HasAvoidableNebulasOnPath(sim, center, destType))
			{
				break;
			}
		}
		cache.Success = true;
		if (index < path.Count)
		{
			TriCoord nextTri = path[Mathx.Min(index, path.Count - 1)];
			TriCoord ourTri = sim.Nebulas.GetCoordUnderWorldPoint(Location);
			if (nextTri != ourTri)
			{
				cache.NextDestination = (desiredDest = nextTri.Center * triSize);
			}
			else
			{
				cache.NextDestination = null;
			}
		}
	}

	/// <summary>
	/// Makes any adjustments to the specified destination for doodad avoidance.
	/// </summary>
	private void AdjustDestForAvoidance(SimRoot sim, ref Vector2 dest, HashSet<ID<SimObjectSpawner>> tags, ref DestAvoidanceState state, float avoidableDoodadBuffer, bool avoidNebulas)
	{
		Segment path = new Segment(Location, in dest);
		if (sim.LogicalTime >= state.NextUpdate)
		{
			state.AvoidCircles?.Clear();
			state.AvoidExtentNear = 0f;
			state.AvoidExtentFar = 0f;
			TempList<Circle> remainingCircles = null;
			foreach (IAvoidableDoodad d in sim.Doodads.AvoidableDoodads)
			{
				if (!d.MatchesTags(tags))
				{
					continue;
				}
				Circle c = d.WorldCircle.Inflate(avoidableDoodadBuffer);
				if (!c.Contains(Location) && !c.Contains(in dest))
				{
					if (remainingCircles == null)
					{
						remainingCircles = TempList<Circle>.Alloc();
					}
					remainingCircles.Add(c);
				}
			}
			Vector2 perpNrmlToDest = (dest - Location).Perp().Normalize();
			if (avoidNebulas)
			{
				ref List<Circle> avoidCircles = ref state.AvoidCircles;
				if (avoidCircles == null)
				{
					avoidCircles = new List<Circle>();
				}
				GetAvoidableNebulasOnPath(sim, dest, state.AvoidCircles);
				for (int i = 0; i < state.AvoidCircles.Count; i++)
				{
					Circle c2 = state.AvoidCircles[i];
					float centerDist = (c2.Center - Location).Dot(in perpNrmlToDest);
					float nearSide = centerDist - c2.Radius;
					float farSide = centerDist + c2.Radius;
					state.AvoidExtentNear = Mathx.Max(state.AvoidExtentNear, 0f - nearSide);
					state.AvoidExtentNear = Mathx.Max(state.AvoidExtentNear, 0f - farSide);
					state.AvoidExtentFar = Mathx.Max(state.AvoidExtentFar, nearSide);
					state.AvoidExtentFar = Mathx.Max(state.AvoidExtentFar, farSide);
				}
			}
			if (remainingCircles != null)
			{
				int i2 = 0;
				while (i2 < remainingCircles.Count)
				{
					Circle c3 = remainingCircles[i2];
					if (c3.IntersectsWith(in path) || (state.AvoidCircles != null && state.AvoidCircles.Any((Circle circle) => c3.IntersectsWith(in circle))))
					{
						ref List<Circle> avoidCircles = ref state.AvoidCircles;
						if (avoidCircles == null)
						{
							avoidCircles = new List<Circle>();
						}
						state.AvoidCircles.Add(c3);
						float centerDist2 = (c3.Center - Location).Dot(in perpNrmlToDest);
						float nearSide2 = centerDist2 - c3.Radius;
						float farSide2 = centerDist2 + c3.Radius;
						state.AvoidExtentNear = Mathx.Max(state.AvoidExtentNear, 0f - nearSide2);
						state.AvoidExtentNear = Mathx.Max(state.AvoidExtentNear, 0f - farSide2);
						state.AvoidExtentFar = Mathx.Max(state.AvoidExtentFar, nearSide2);
						state.AvoidExtentFar = Mathx.Max(state.AvoidExtentFar, farSide2);
						remainingCircles.RemoveAt(i2);
						i2 = 0;
					}
					else
					{
						i2++;
					}
				}
				remainingCircles.Dispose();
			}
			state.NextUpdate = sim.LogicalTime + sim.Rand.Time(10f, 15f);
		}
		if (state.AvoidCircles == null)
		{
			return;
		}
		Arc? avoidArc = null;
		foreach (Circle avoidCircle in state.AvoidCircles)
		{
			Circle c4 = avoidCircle;
			Arc? arc = Arc.FromCircleTangents(Location, in c4);
			if (arc.HasValue)
			{
				Arc a = arc.GetValueOrDefault();
				avoidArc = ((!avoidArc.HasValue) ? new Arc?(a) : new Arc?(Arc.BoundArcs(in a, avoidArc.GetValueOrDefault())));
			}
		}
		if (avoidArc.HasValue)
		{
			Arc arc2 = avoidArc.GetValueOrDefault();
			arc2.NearEdge -= (float)Angle.FromDegrees(1f);
			ref Angle width = ref arc2.Width;
			width = (float)width + (float)Angle.FromDegrees(2f);
			Direction d2 = ((state.AvoidExtentNear < state.AvoidExtentFar) ? arc2.NearEdge : arc2.FarEdge);
			dest = Location + Vector2.FromAngle(d2) * Location.DistanceTo(in dest);
		}
	}

	/// <summary>
	/// Fills the specified set with all of the nebula coordinates from the ship's current location to the specified destination.
	/// </summary>
	protected void GetAvoidableNebulasOnPath(SimRoot sim, Vector2 dest, List<Circle> nebulas)
	{
		float nebSizeFactor = sim.Mode.GetNebulaSizeFactor();
		Vector2 start = Location;
		Vector2 raytraceOffset = (dest - start).Normalize() * sim.Nebulas.Rules.MaxDefaultAvoidDistance * nebSizeFactor;
		Vector2 raytracePerpOffset = raytraceOffset.Perp();
		using TempHashSet<TriCoord> coords = TempHashSet<TriCoord>.Alloc();
		sim.Nebulas.Raytrace(start + raytracePerpOffset, dest + raytraceOffset + raytracePerpOffset, coords);
		sim.Nebulas.Raytrace(start - raytracePerpOffset, dest + raytraceOffset - raytracePerpOffset, coords);
		NebulaTypeRules curType = sim.Nebulas.GetDominantInsideType(Location)?.TypeRules;
		NebulaTypeRules destType = sim.Nebulas.GetDominantInsideType(dest)?.TypeRules;
		foreach (TriCoord tri in coords)
		{
			NebulaTypeRules type = sim.Nebulas.GetTypeAt(tri);
			if (type != null && type != curType && type != destType)
			{
				float? defaultAvoidDistance = type.DefaultAvoidDistance;
				if (defaultAvoidDistance.HasValue)
				{
					float defaultAvoidDist = defaultAvoidDistance.GetValueOrDefault();
					Circle c = sim.Nebulas.GetAvoidanceCircle(tri, type.ID, start, dest);
					c.Radius += defaultAvoidDist * nebSizeFactor;
					nebulas.Add(c);
				}
			}
		}
	}

	/// <summary>
	/// Returns whether any of the nebulas between the ship's current location and the destination should be avoided.
	/// </summary>
	private bool HasAvoidableNebulasOnPath(SimRoot sim, Vector2 dest, NebulaTypeRules? destType)
	{
		float nebSizeFactor = sim.Mode.GetNebulaSizeFactor();
		Vector2 start = Location;
		Vector2 raytraceOffset = (dest - start).Normalize() * sim.Nebulas.Rules.MaxDefaultAvoidDistance * nebSizeFactor;
		Vector2 raytracePerpOffset = raytraceOffset.Perp();
		using TempHashSet<TriCoord> coords = TempHashSet<TriCoord>.Alloc();
		sim.Nebulas.Raytrace(start + raytracePerpOffset, dest + raytraceOffset + raytracePerpOffset, coords);
		sim.Nebulas.Raytrace(start - raytracePerpOffset, dest + raytraceOffset - raytracePerpOffset, coords);
		foreach (TriCoord tri in coords)
		{
			NebulaTypeRules type = sim.Nebulas.GetTypeAt(tri);
			if (type != null && type != destType && !sim.Nebulas.Rules.StasisIgnoredNebulaTypes.Contains(type.ID) && type.DefaultAvoidDistance.HasValue)
			{
				return true;
			}
		}
		return false;
	}
}
