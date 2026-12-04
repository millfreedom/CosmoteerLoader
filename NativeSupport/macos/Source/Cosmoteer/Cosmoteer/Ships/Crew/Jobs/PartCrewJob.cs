using System;
using System.Collections.Generic;
using System.Linq;
using Cosmoteer.Crew;
using Cosmoteer.Data;
using Cosmoteer.Localization;
using Cosmoteer.Ships.Parts;
using Cosmoteer.Ships.Parts.Crew;
using Cosmoteer.Ships.Roles;
using Halfling.Collections;
using Halfling.Geometry;
using Halfling.Pooling;
using Halfling.Serialization.Generic;
using Halfling.Timing;

namespace Cosmoteer.Ships.Crew.Jobs;

/// <summary>
/// A job that sends crews to work a particular part.
/// </summary>
internal class PartCrewJob : Job
{
	/// <summary>
	/// Stores a connection between a single crew and a CrewLocation.
	/// </summary>
	private class CrewLocationWrapper
	{
		private readonly ShipCrew _crew;

		private readonly CrewLocation _crewLoc;

		/// <summary>
		/// Creates a new CrewLocationWrapper, overriding the specified crew's location and rotation with those of the specified CrewLocation.
		/// </summary>
		public CrewLocationWrapper(ShipCrew crew, CrewLocation crewLoc)
		{
			_crew = crew;
			_crewLoc = crewLoc;
			_crew.OverrideApparentLocation = _crewLoc.ShipLocation;
			_crewLoc.LocationChanged += OnLocationChanged;
			if (_crewLoc.Rules.EnforceRotation)
			{
				_crew.OverrideApparentRotation = _crewLoc.Part.TransformDirectionFromRules(_crewLoc.RulesRotation - Angle.Ninety);
				_crewLoc.RotationChanged += OnRotationChanged;
			}
		}

		/// <summary>
		/// Destroys the relationship between the crew and its CrewLocation.
		/// </summary>
		public void Destroy(PartCrewJob pcj)
		{
			_crew.OverrideApparentLocation = null;
			_crewLoc.LocationChanged -= OnLocationChanged;
			if (_crewLoc.Rules.EnforceRotation)
			{
				_crew.OverrideApparentRotation = null;
				_crewLoc.RotationChanged -= OnRotationChanged;
			}
			pcj._unusedCrewLocations.Add(_crewLoc);
		}

		/// <summary>
		/// Called when the crew location has changed.
		/// </summary>
		private void OnLocationChanged(object? sender, EventArgs e)
		{
			_crew.OverrideApparentLocation = _crewLoc.ShipLocation;
		}

		/// <summary>
		/// Called when the crew rotation has changed.
		/// </summary>
		private void OnRotationChanged(object? sender, EventArgs e)
		{
			_crew.OverrideApparentRotation = _crewLoc.Part.TransformDirectionFromRules(_crewLoc.RulesRotation - Angle.Ninety);
		}
	}

	private readonly PartCrew _partCrew;

	private readonly List<CrewSoul> _arrivedCrew = new List<CrewSoul>();

	private readonly Dictionary<CrewSoul, int> _crewDestinationIndexes = new Dictionary<CrewSoul, int>();

	private readonly Dictionary<CrewSoul, Time>? _nextCrewDestTimes;

	private readonly List<CrewLocation> _unusedCrewLocations = new List<CrewLocation>();

	private readonly Dictionary<CrewSoul, CrewLocationWrapper> _usedCrewLocations = new Dictionary<CrewSoul, CrewLocationWrapper>();

	private Time _timeWithoutPrerequisiteMet = Time.NegativeInfinity;

	private Time _timeWithoutHighPriorityPrerequisiteMet;

	private Time? _lastUpdateCrewTime;

	/// <summary>
	/// Gets the part that owns this job, or null if it is not owned by a part.
	/// </summary>
	public override Part? Part => _partCrew.Part;

	/// <summary>
	/// Gets the number of crew that are desired by this job.
	/// </summary>
	public override int DesiredCrew
	{
		get
		{
			if (!ArePrerequisitesMet)
			{
				return 0;
			}
			return _partCrew.Rules.Crew;
		}
	}

	/// <summary>
	/// Gets the minimum number of crew that should be assigned to this job.
	/// If less than this number are available, none should be assigned.
	/// </summary>
	public override int MinAssignedCrew => DesiredCrew;

	/// <summary>
	/// Gets whether the crewing prerequisites are currently met.
	/// </summary>
	public bool ArePrerequisitesMet => _timeWithoutPrerequisiteMet < _partCrew.Rules.PrerequisitesUnmetAbandonDelay;

	/// <summary>
	/// Gets whether the prerequisites for crewing this part at high priority are currently met.
	/// </summary>
	public bool AreHighPriorityPrerequisitesMet => _timeWithoutHighPriorityPrerequisiteMet < _partCrew.Rules.PrerequisitesUnmetAbandonDelay;

	/// <summary>
	/// Gets the collection of crew that have arrived at the part.
	/// </summary>
	public IReadOnlyList<CrewSoul> ArrivedCrew => _arrivedCrew;

	/// <summary>
	/// Gets whether this job is allowed to search for crew in areas of the ship that are only accessible via airlock.
	/// </summary>
	public override NonContiguousCrewSearchMode AllowNonContiguousCrewSearch
	{
		get
		{
			if (!Ship.AllowAutoCrewExit)
			{
				return NonContiguousCrewSearchMode.Disabled;
			}
			if (CrewSource.GetPartTargeters(Part).Any((CrewSource cs) => !cs.Part.HasPathTo(Part)))
			{
				return NonContiguousCrewSearchMode.EnabledRequireAirlock;
			}
			return NonContiguousCrewSearchMode.Disabled;
		}
	}

	/// <summary>
	/// Invoked when a crew that had arrived at the part has left the job.
	/// </summary>
	public event Action<Job, CrewSoul>? CrewLeft;

	/// <summary>
	/// Called when this job has gained the minimum number of crews.
	/// </summary>
	public event EventHandler<EventArgs>? GainedMinCrew;

	/// <summary>
	/// Called when this job has lost the minimum number of crews.
	/// </summary>
	public event EventHandler<EventArgs>? LostMinCrew;

	/// <summary>
	/// Creates a new PartCrewJob that sends crews to work the specified part.
	/// </summary>
	public PartCrewJob(PartCrew partCrew)
	{
		if (partCrew == null)
		{
			throw new ArgumentNullException("partCrew");
		}
		_partCrew = partCrew;
		if (partCrew.Rules.CrewLocations != null)
		{
			ID<PartComponentRules>[] crewLocations = partCrew.Rules.CrewLocations;
			foreach (ID<PartComponentRules> crewLocID in crewLocations)
			{
				CrewLocation crewLoc = partCrew.Part.GetComponent<CrewLocation>(crewLocID);
				_unusedCrewLocations.Add(crewLoc);
			}
		}
		if (partCrew.Rules.SwitchLocationInterval.HasValue)
		{
			_nextCrewDestTimes = new Dictionary<CrewSoul, Time>();
		}
	}

	/// <summary>
	/// Returns whether this job is currently valid for the specified crew.
	/// </summary>
	public override bool IsValidFor(CrewSoul crew)
	{
		if (!base.IsValidFor(crew))
		{
			return false;
		}
		if (!Ship.AllowAutoCrewExit)
		{
			ShipCrew sc = crew.ShipCrew;
			if (sc != null)
			{
				Part curPart = sc.CurrentPart;
				if (curPart != null && !_arrivedCrew.Contains(crew) && !Part.HasPathTo(curPart, sc.CurrentCell))
				{
					return false;
				}
			}
		}
		return true;
	}

	/// <summary>
	/// Called after this job's crew has been updated.
	/// </summary>
	public override void OnUpdatedCrew()
	{
		Time now = Sim.LogicalTime;
		Time? lastUpdateCrewTime = _lastUpdateCrewTime;
		if (lastUpdateCrewTime.HasValue)
		{
			Time lastTime = lastUpdateCrewTime.GetValueOrDefault();
			Time dt = now - lastTime;
			if (_partCrew.IsPrerequisiteBeforeCrewingMet)
			{
				_timeWithoutPrerequisiteMet = 0f;
			}
			else if (_timeWithoutPrerequisiteMet >= Time.Zero)
			{
				_timeWithoutPrerequisiteMet += dt;
			}
			else
			{
				_timeWithoutPrerequisiteMet = Time.PositiveInfinity;
			}
			if (_partCrew.IsHighPriorityPrerequisiteMet)
			{
				_timeWithoutHighPriorityPrerequisiteMet = 0f;
			}
			else
			{
				_timeWithoutHighPriorityPrerequisiteMet += dt;
			}
		}
		_lastUpdateCrewTime = now;
	}

	/// <summary>
	/// Returns whether the specified crew should stick around at this job even if better crew have been found.
	/// </summary>
	public override bool IsCrewSticky(CrewSoul crew)
	{
		if (_arrivedCrew.Count <= _partCrew.Rules.Crew && _arrivedCrew.Contains(crew) && AssignedCrew.Count >= MinAssignedCrew && GetBaseRolePriority(crew.Role).HasValue)
		{
			return !_IsAssignedToOther();
		}
		return false;
		bool _IsAssignedToOther()
		{
			CrewSource source = crew.CrewSource;
			if (source != null)
			{
				IReadOnlyCollection<Part>? targetedParts = source.TargetedParts;
				if (targetedParts != null && targetedParts.Count > 0 && Part != null)
				{
					return !source.IsTargetingPart(Part);
				}
			}
			return false;
		}
	}

	/// <summary>
	/// Returns the destination for the specified crew.
	/// </summary>
	public override Destination GetDestination(CrewSoul crew)
	{
		if (crew == null)
		{
			throw new ArgumentNullException("crew");
		}
		if (!AssignedCrew.Contains(crew))
		{
			throw new InvalidOperationException("The specified crew is not assigned to this job.");
		}
		if (_arrivedCrew.Contains(crew))
		{
			if (_nextCrewDestTimes != null && (!_nextCrewDestTimes.TryGetValue(crew, out var switchTime) || Sim.LogicalTime >= switchTime))
			{
				if (_usedCrewLocations.Remove(crew, out CrewLocationWrapper clw))
				{
					clw.Destroy(this);
				}
				int index = GetCrewDestinationIndex();
				_crewDestinationIndexes[crew] = index;
				_nextCrewDestTimes.Remove(crew);
				return new Destination(_partCrew.Part, _partCrew.Part.TransformPointFromRules(_partCrew.Rules.CrewDestinations[index]));
			}
			return default;
		}
		if (_crewDestinationIndexes.TryGetValue(crew, out var crewIndex))
		{
			int i = crewIndex % _partCrew.Rules.CrewDestinations.Length;
			return new Destination(_partCrew.Part, _partCrew.Part.TransformPointFromRules(_partCrew.Rules.CrewDestinations[i]));
		}
		IntRect r = _partCrew.Part.PhysicalRect;
		return new Destination(_partCrew.Part, new Vector2(Rand.Single((float)r.Left + 0.01f, (float)r.Right - 0.01f), Rand.Single((float)r.Top + 0.01f, (float)r.Bottom - 0.01f)));
	}

	/// <summary>
	/// Should be called when the specified crew assigned to this job has arrived at its destination.
	/// </summary>
	public override void OnCrewArrived(CrewSoul crew, Time dt, out Destination newDest)
	{
		if (crew == null)
		{
			throw new ArgumentNullException("crew");
		}
		if (!_arrivedCrew.Contains(crew))
		{
			_arrivedCrew.Add(crew);
			if (_arrivedCrew.Count == _partCrew.Rules.Crew)
			{
				GainedMinCrew?.Invoke(this, EventArgs.Empty);
			}
			while (_arrivedCrew.Count > _partCrew.Rules.Crew)
			{
				int preferDestIndex = _crewDestinationIndexes.GetValueOrDefault(crew, -1);
				CrewSoul c = GetLowestPriorityArrivedCrew(preferDestIndex);
				UnassignCrew(c);
			}
		}
		if (crew.Job == this)
		{
			CrewLocation crewLoc = ((crew.ShipCrew != null) ? GetBestCrewLocation(crew.ShipCrew.Location) : null);
			if (crewLoc != null)
			{
				if (_usedCrewLocations.Remove(crew, out CrewLocationWrapper clw))
				{
					clw.Destroy(this);
				}
				_unusedCrewLocations.Remove(crewLoc);
				_usedCrewLocations.Add(crew, new CrewLocationWrapper(crew.ShipCrew, crewLoc));
			}
			if (_nextCrewDestTimes != null && Sim != null && !_nextCrewDestTimes.ContainsKey(crew))
			{
				_nextCrewDestTimes.Add(crew, Sim.LogicalTime + Rand.Time(_partCrew.Rules.SwitchLocationInterval.Value));
			}
		}
		newDest = default;
	}

	/// <summary>
	/// Outputs the origin location from which searches for crew to work this job should start.
	/// If null, the crew will be searched in arbitrary order.
	/// </summary>
	/// <param name="distanceToOrigin">The distance from the returned origin to where the crew will have to travel.</param>
	/// <param name="additionalSearchShips">Any additional ships to search for available crew.</param>
	/// <returns>False if no search for additional/replacement crew should be performed.</returns>
	public override bool GetSearchOrigin(out Destination? origin, out float distanceToOrigin, List<Ship> additionalSearchShips)
	{
		origin = new Destination(_partCrew.Part);
		distanceToOrigin = 0f;
		return true;
	}

	/// <summary>
	/// Writes the current state of this Job to the specified GenericSerialWriter.
	/// </summary>
	public void WriteTo(GenericSerialWriter writer)
	{
		WriteAssignedCrew(writer);
		writer.WriteToPath("ArrivedCrew", _arrivedCrew);
		writer.WriteToPath("CrewDestinationIndexes", _crewDestinationIndexes);
		if (_nextCrewDestTimes != null)
		{
			writer.WriteToPath("NextCrewDestTimes", _nextCrewDestTimes);
		}
	}

	/// <summary>
	/// Reads the current state of this Job from the specified GenericSerialReader.
	/// </summary>
	public void ReadFrom(GenericSerialReader reader)
	{
		reader.TryReadContentFromPath("CrewDestinationIndexes", _crewDestinationIndexes);
		if (_nextCrewDestTimes != null)
		{
			reader.TryReadContentFromPath("NextCrewDestTimes", _nextCrewDestTimes);
		}
		ReadAssignedCrew(reader);
		if (reader.TryReadFromPath<CrewSoul[]>("ArrivedCrew", out var arrivedCrew))
		{
			CrewSoul[] array = arrivedCrew;
			foreach (CrewSoul c in array)
			{
				OnCrewArrived(c, Time.Zero, out var _);
			}
		}
		_crewDestinationIndexes.RemoveAll((KeyValuePair<CrewSoul, int> kvp) => !AssignedCrew.Contains(kvp.Key));
		Dictionary<CrewSoul, Time>? nextCrewDestTimes = _nextCrewDestTimes;
		if (nextCrewDestTimes != null)
		{
			nextCrewDestTimes.RemoveAll((KeyValuePair<CrewSoul, Time> kvp) => !AssignedCrew.Contains(kvp.Key));
		}
	}

	/// <summary>
	/// Returns the string representation of this Job.
	/// </summary>
	public override string ToString()
	{
		return base.ToString() + " for " + _partCrew.Part;
	}

	/// <summary>
	/// Returns the name of this job to display for the specified crew.
	/// </summary>
	public override string GetJobName(CrewSoul c)
	{
		if (c.Destination.HasDestination)
		{
			return Strings.FormatText("Jobs/OperateTravelingFmt", Part.Rules.NameKey.Text);
		}
		return Strings.FormatText("Jobs/OperateArrivedFmt", Part.Rules.NameKey.Text);
	}

	/// <summary>
	/// Called when a crew is assigned to this job.
	/// </summary>
	protected sealed override void OnCrewAssigned(CrewSoul crew)
	{
		int? num = _partCrew.Rules.CrewDestinations?.Length;
		bool flag = ((!num.HasValue || num.GetValueOrDefault() == 0) ? true : false);
		if (!flag && Ship != null)
		{
			_crewDestinationIndexes.Add(crew, GetCrewDestinationIndex());
		}
	}

	/// <summary>
	/// Returns a random destination index, always preferring unused and lowest-priority indexes.
	/// </summary>
	private int GetCrewDestinationIndex()
	{
		using TempList<int> destIndexPriorities = TempList<int>.Alloc();
		for (int i = 0; i < _partCrew.Rules.CrewDestinations.Length; i++)
		{
			destIndexPriorities.Add(int.MinValue);
		}
		foreach (var (c, index) in _crewDestinationIndexes)
		{
			int? priority = GetPriority(c);
			if (priority.HasValue)
			{
				int priority2 = priority.GetValueOrDefault();
				int curPriority = destIndexPriorities[index];
				if (priority2 > curPriority)
				{
					destIndexPriorities[index] = priority2;
				}
			}
		}
		int lowestPriority = int.MaxValue;
		for (int j = 0; j < destIndexPriorities.Count; j++)
		{
			int p = destIndexPriorities[j];
			if (p < lowestPriority)
			{
				lowestPriority = p;
			}
		}
		using TempList<int> validIndexes = TempList<int>.Alloc();
		for (int k = 0; k < destIndexPriorities.Count; k++)
		{
			if (destIndexPriorities[k] <= lowestPriority)
			{
				validIndexes.Add(k);
			}
		}
		return Rand.SelectElement(validIndexes);
	}

	/// <summary>
	/// Called when a crew is unassigned from this job.
	/// </summary>
	protected sealed override void OnCrewUnassigned(CrewSoul crew)
	{
		_crewDestinationIndexes.Remove(crew);
		if (_arrivedCrew.Remove(crew))
		{
			if (_usedCrewLocations.Remove(crew, out CrewLocationWrapper clw))
			{
				clw.Destroy(this);
			}
			CrewLeft?.Invoke(this, crew);
			if (_arrivedCrew.Count == _partCrew.Rules.Crew - 1)
			{
				LostMinCrew?.Invoke(this, EventArgs.Empty);
			}
		}
		_nextCrewDestTimes?.Remove(crew);
	}

	/// <summary>
	/// Returns the unused CrewLocation that best matches the specified crew location.
	/// </summary>
	private CrewLocation? GetBestCrewLocation(Vector2 loc)
	{
		float bestSqrDist = float.MaxValue;
		CrewLocation bestCrewLoc = null;
		foreach (CrewLocation crewLoc in _unusedCrewLocations)
		{
			float sqrDist = crewLoc.ShipLocation.DistanceSquaredTo(in loc);
			if (sqrDist < bestSqrDist)
			{
				bestSqrDist = sqrDist;
				bestCrewLoc = crewLoc;
			}
		}
		return bestCrewLoc;
	}

	/// <summary>
	/// Returns the arrived crew of lowest job priority.
	/// </summary>
	private CrewSoul? GetLowestPriorityArrivedCrew(int preferDestIndex)
	{
		CrewSoul found = null;
		int priority = int.MaxValue;
		foreach (CrewSoul c in _arrivedCrew)
		{
			int? priority2 = GetPriority(c);
			if (priority2.HasValue)
			{
				int p = priority2.GetValueOrDefault();
				if (p < priority || (p == priority && _crewDestinationIndexes.TryGetValue(c, out var i) && i == preferDestIndex))
				{
					found = c;
					priority = p;
				}
				continue;
			}
			return c;
		}
		return found;
	}

	/// <summary>
	/// Gets the priority with which crews of the specified role should work this job,
	/// or null if they should not work this job.
	/// </summary>
	public override int? GetBaseRolePriority(Role? role)
	{
		if (role == null || !role.Priorities.TryGetValue(_partCrew.Rules.PriorityKey, out var p))
		{
			p = _partCrew.Rules.DefaultPriority;
		}
		if (p > 0)
		{
			if (ArePrerequisitesMet)
			{
				if (AreHighPriorityPrerequisitesMet)
				{
					return p;
				}
				return p - 10000;
			}
			return null;
		}
		return null;
	}

	/// <summary>
	/// Returns an integrity hash that represents the type of this job.
	/// </summary>
	protected override int GetTypeIntegrityHash()
	{
		return 543256;
	}
}
