using System;
using System.Collections.Generic;
using Cosmoteer.Crew;
using Cosmoteer.Game.Multiplayer;
using Cosmoteer.Ships.Commands;
using Cosmoteer.Ships.Construction;
using Cosmoteer.Ships.Parts;
using Cosmoteer.Ships.Parts.Crew;
using Cosmoteer.Ships.Roles;
using Cosmoteer.Simulation;
using Halfling;
using Halfling.Geometry;
using Halfling.Network;
using Halfling.Performance;
using Halfling.Pooling;
using Halfling.Scene2D;
using Halfling.Serialization;
using Halfling.Serialization.Generic;
using Halfling.Timing;

namespace Cosmoteer.Ships.Crew.Jobs;

/// <summary>
/// Manages all of the jobs available to be worked by crew on a ship.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
internal class JobManager : PermanentShipComponent
{
	/// <summary>
	/// Contains methods of Job that should only be called by JobManager.
	/// </summary>
	public interface IJobMembers
	{
		/// <summary>
		/// Gets or sets the index in the job queue where this job likely resides.
		/// Not guaranteed to be the actual index.
		/// </summary>
		int LikelyQueueIndex { get; set; }

		/// <summary>
		/// Should be called ONLY BY THE JOB MANAGER when this job is added to a ship.
		/// </summary>
		void OnAddedToShip(Ship ship);

		/// <summary>
		/// Should be called ONLY BY THE JOB MANAGER when this job is removed from its ship.
		/// </summary>
		void OnRemovingFromShip();

		/// <summary>
		/// Should be called ONLY BY THE JOB MANAGER when this job is added to a game simulation.
		/// </summary>
		void OnAddedToSim(SimRoot sim);

		/// <summary>
		/// Should be called ONLY BY THE JOB MANAGER when this job is removed from its game simulation.
		/// </summary>
		void OnRemovingFromSim();
	}

	/// <summary>
	/// Compares crew/priority pairs.
	/// </summary>
	private class CrewPriorityComparer : IComparer<int>
	{
		public static readonly CrewPriorityComparer Instance = new CrewPriorityComparer();

		private CrewPriorityComparer()
		{
		}

		public int Compare(int x, int y)
		{
			return y - x;
		}
	}

	/// <summary>
	/// Implements a queue that also allows quickly null-ing jobs inside it.
	/// </summary>
	private class JobQueue
	{
		private Job?[] _array = Array.Empty<Job>();

		private int _head;

		private int _tail;

		private int _size;

		/// <summary>
		/// Gets the number of jobs in the queue.
		/// </summary>
		public int Count => _size;

		/// <summary>
		/// Gets whether there are any active jobs in this queue.
		/// </summary>
		public bool HasActiveJobs
		{
			get
			{
				int capacity = _array.Length;
				for (int i = 0; i < _size; i++)
				{
					int ii = i + _head;
					if (ii >= capacity)
					{
						ii -= capacity;
					}
					Job job = _array[ii];
					if (job != null && !job.IsNonActive)
					{
						return true;
					}
				}
				return false;
			}
		}

		/// <summary>
		/// Adds a job to the queue.
		/// </summary>
		public void Enqueue(Job item)
		{
			if (_size == _array.Length)
			{
				Grow(_size + 1);
			}
			_array[_tail] = item;
			((IJobMembers)item).LikelyQueueIndex = _tail;
			MoveNext(ref _tail);
			_size++;
		}

		/// <summary>
		/// Removes the job at the head of the queue and returns it.
		/// </summary>
		public Job? Dequeue()
		{
			int head = _head;
			Job[] array = _array;
			if (_size == 0)
			{
				throw new InvalidOperationException("Job queue is empty.");
			}
			Job removed = array[head];
			array[head] = null;
			MoveNext(ref _head);
			_size--;
			return removed;
		}

		/// <summary>
		/// Should be called when the ship is added to the game.
		/// </summary>
		public void OnAddedToSim(SimRoot sim)
		{
			int capacity = _array.Length;
			for (int i = 0; i < _size; i++)
			{
				int ii = i + _head;
				if (ii >= capacity)
				{
					ii -= capacity;
				}
				((IJobMembers)_array[ii])?.OnAddedToSim(sim);
			}
		}

		/// <summary>
		/// Should be called when the ship is being removed from the game.
		/// </summary>
		public void OnRemovingFromSim()
		{
			int capacity = _array.Length;
			for (int i = 0; i < _size; i++)
			{
				int ii = i + _head;
				if (ii >= capacity)
				{
					ii -= capacity;
				}
				((IJobMembers)_array[ii])?.OnRemovingFromSim();
			}
		}

		/// <summary>
		/// If the specified job is in this queue, sets it to null.
		/// </summary>
		public void SetNull(Job job)
		{
			int likelyIndex = ((IJobMembers)job).LikelyQueueIndex;
			if (_array[likelyIndex] == job)
			{
				_array[likelyIndex] = null;
				return;
			}
			int capacity = _array.Length;
			for (int i = 0; i < _size; i++)
			{
				int ii = i + _head;
				if (ii >= capacity)
				{
					ii -= capacity;
				}
				if (_array[ii] == job)
				{
					_array[ii] = null;
					break;
				}
			}
		}

		/// <summary>
		/// Returns whether this JobQueue contains the specified job.
		/// </summary>
		public bool Contains(Job job)
		{
			int likelyIndex = ((IJobMembers)job).LikelyQueueIndex;
			if (_array[likelyIndex] == job)
			{
				return true;
			}
			int capacity = _array.Length;
			for (int i = 0; i < _size; i++)
			{
				int ii = i + _head;
				if (ii >= capacity)
				{
					ii -= capacity;
				}
				if (_array[ii] == job)
				{
					return true;
				}
			}
			return false;
		}

		/// <summary>
		/// Increments the index wrapping it if necessary.
		/// </summary>
		private void MoveNext(ref int index)
		{
			int tmp = index + 1;
			if (tmp == _array.Length)
			{
				tmp = 0;
			}
			index = tmp;
		}

		/// <summary>
		/// Grows the queue to fill the specified capacity.
		/// </summary>
		/// <param name="capacity"></param>
		private void Grow(int capacity)
		{
			int newcapacity = 2 * _array.Length;
			if ((uint)newcapacity > Array.MaxLength)
			{
				newcapacity = Array.MaxLength;
			}
			newcapacity = Math.Max(newcapacity, _array.Length + 4);
			if (newcapacity < capacity)
			{
				newcapacity = capacity;
			}
			SetCapacity(newcapacity);
		}

		/// <summary>
		/// Sets the capacity to the specified amount.
		/// </summary>
		private void SetCapacity(int capacity)
		{
			Job[] newarray = new Job[capacity];
			if (_size > 0)
			{
				if (_head < _tail)
				{
					Array.Copy(_array, _head, newarray, 0, _size);
				}
				else
				{
					Array.Copy(_array, _head, newarray, 0, _array.Length - _head);
					Array.Copy(_array, 0, newarray, _array.Length - _head, _tail);
				}
			}
			_array = newarray;
			_head = 0;
			_tail = ((_size != capacity) ? _size : 0);
		}
	}

	private readonly JobQueue _highQueue = new JobQueue();

	private readonly JobQueue _lowQueue = new JobQueue();

	private (Job Job, int RandCrewOffset)[] _jobsToProcess;

	private (Job Job, TempList<CrewSoul?>? Crew, TempHashSet<CrewSoul>? CrewHash)[] _foundCrews;

	private readonly Queue<Job> _tempInactiveJobs = new Queue<Job>();

	private int _foundCrewCount;

	private readonly Action _assignFoundCrewToJobs;

	private float _highAccumulatedAssignments;

	private float _lowAccumulatedAssignments;

	private bool _needsRefreshFixedUpdatingEnabled;

	[Serialize(Alias = "NextGlobalJobID", Optional = true, DefaultValue = 0)]
	private int _nextGlobalJobID = int.MinValue;

	[Serialize(Alias = "NextLocalJobID", Optional = true, DefaultValue = 0)]
	private int _nextLocalJobID = int.MinValue;

	/// <summary>
	/// Gets the rules for the ship's jobs.
	/// </summary>
	public CrewRules Rules => GameApp.Rules.Crew;

	/// <summary>
	/// Gets the IdleJob to which crew are assigned when they have nothing better to do.
	/// </summary>
	public IdleJob IdleJob { get; } = new IdleJob();

	/// <summary>
	/// Gets whether there are any active jobs in this JobManager, not counting displayed-only non-active jobs.
	/// </summary>
	public bool HasActiveJobs
	{
		get
		{
			if (!_highQueue.HasActiveJobs)
			{
				return _lowQueue.HasActiveJobs;
			}
			return true;
		}
	}

	/// <summary>
	/// Creates the job manager.
	/// </summary>
	public JobManager(Ship ship)
		: base(ship)
	{
		FixedUpdateBucket = -15;
		SetNeedsRefreshFixedUpdatingEnabled();
		_jobsToProcess = new (Job, int)[(int)(Rules.JobAssignmentsPerSecond / GameApp.Rules.Simulation.PhysicsUpdatesPerSecond)];
		_foundCrews = new (Job, TempList<CrewSoul>, TempHashSet<CrewSoul>)[_jobsToProcess.Length];
		_assignFoundCrewToJobs = AssignFoundCrewToJobs;
		((IJobMembers)IdleJob).OnAddedToShip(Ship);
		if (Sim != null)
		{
			((IJobMembers)IdleJob).OnAddedToSim(Sim);
		}
		ship.Rooted += OnShipRooted;
		ship.Unrooting += OnShipUnrooting;
		ship.StructureContiguity.ShipSplit += OnShipSplit;
		ship.Crew.CrewAssigned += delegate
		{
			SetNeedsRefreshFixedUpdatingEnabled();
		};
		ship.Crew.CrewUnassigned += delegate
		{
			SetNeedsRefreshFixedUpdatingEnabled();
		};
		ship.Resources.ManualJobAdded += delegate
		{
			SetNeedsRefreshFixedUpdatingEnabled();
		};
		ship.Components.Add(this);
	}

	/// <summary>
	/// Generates the integrity hash for this JobManager.
	/// </summary>
	public void GetIntegrityHash(IntegrityHash iHash)
	{
		FixedUpdatingEnabled.GetIntegrityHash(iHash);
		_highAccumulatedAssignments.GetIntegrityHash(iHash);
		_lowAccumulatedAssignments.GetIntegrityHash(iHash);
		_nextGlobalJobID.GetIntegrityHash(iHash);
	}

	/// <summary>
	/// Adds the specified job to the job manager, allowing crews to be assigned to it.
	/// </summary>
	public void AddJob(Job job)
	{
		if (job == null)
		{
			throw new ArgumentNullException("job");
		}
		if (job.Ship != null)
		{
			throw new InvalidOperationException("The specified job already belongs to a ship.");
		}
		(job.IsLowPriority ? _lowQueue : _highQueue).Enqueue(job);
		((IJobMembers)job).OnAddedToShip(Ship);
		if (Sim != null)
		{
			((IJobMembers)job).OnAddedToSim(Sim);
		}
		SetNeedsRefreshFixedUpdatingEnabled();
	}

	/// <summary>
	/// Removes the specified job from the job manager, preventing any more crews from being assigned to it.
	/// </summary>
	public void RemoveJob(Job job, bool unassignCrew)
	{
		if (job == null)
		{
			throw new ArgumentNullException("job");
		}
		if (job.Ship != Ship)
		{
			throw new InvalidOperationException("The specified job does not belong to the ship.");
		}
		if (unassignCrew)
		{
			while (job.AssignedCrew.Count > 0)
			{
				IReadOnlyList<CrewSoul> assignedCrew = job.AssignedCrew;
				job.UnassignCrew(assignedCrew[assignedCrew.Count - 1]);
			}
		}
		if (Sim != null)
		{
			((IJobMembers)job).OnRemovingFromSim();
		}
		((IJobMembers)job).OnRemovingFromShip();
		(job.IsLowPriority ? _lowQueue : _highQueue).SetNull(job);
	}

	/// <summary>
	/// Writes the current state of this ship component to the specified GenericSerialWriter.
	/// </summary>
	public void WriteTo(GenericSerialWriter writer)
	{
		if (writer == null)
		{
			throw new ArgumentNullException("writer");
		}
		writer.ReflectiveWrite(this);
		IdleJob.WriteTo(writer.GetWriterForPath("IdleJob"));
	}

	/// <summary>
	/// Reads the current state of this ship component from the specified GenericSerialReader.
	/// </summary>
	public void ReadFrom(GenericSerialReader reader)
	{
		if (reader == null)
		{
			throw new ArgumentNullException("reader");
		}
		reader.ReflectiveRead(this);
		if (reader.TryGetReaderForPath("IdleJob", out GenericSerialReader idleJobReader))
		{
			IdleJob.ReadFrom(idleJobReader);
		}
	}

	/// <summary>
	/// Assigns crew to the specified job.
	/// </summary>
	/// <returns>Whether any changes were made to the job's crew assignments.</returns>
	public bool AssignCrewToJob(Job job)
	{
		if (job == null)
		{
			throw new ArgumentNullException("job");
		}
		int desiredCrew = job.DesiredCrew;
		bool changed = false;
		if (desiredCrew > 0)
		{
			using TempList<CrewSoul> crew = TempList<CrewSoul>.Alloc();
			using TempHashSet<CrewSoul> crewHash = TempHashSet<CrewSoul>.Alloc();
			if (GetCrewForJob(job, crew, crewHash, desiredCrew, Rand.Int32(0, Mathx.Max(Ship.Crew.Assigned.Count - 1, 0))))
			{
				for (int i = job.AssignedCrew.Count - 1; i >= 0; i--)
				{
					CrewSoul c = job.AssignedCrew[i];
					if (!job.IsValidFor(c) || (!crewHash.Contains(c) && !job.IsCrewSticky(c)))
					{
						job.UnassignCrew(c);
						changed = true;
					}
				}
				for (int j = 0; j < crew.Count; j++)
				{
					CrewSoul c2 = crew[j];
					Job curJob = c2.Job;
					if (curJob != job)
					{
						curJob?.UnassignCrew(c2);
						job.AssignCrew(c2);
						changed = true;
					}
				}
			}
			crew.Clear();
			crewHash.Clear();
		}
		else
		{
			for (int i2 = job.AssignedCrew.Count - 1; i2 >= 0; i2--)
			{
				CrewSoul c3 = job.AssignedCrew[i2];
				if (!job.IsValidFor(c3) || !job.IsCrewSticky(c3))
				{
					job.UnassignCrew(c3);
					changed = true;
				}
			}
		}
		return changed;
	}

	/// <summary>
	/// Will be called when the ConstructionManager component for the ship is created.
	/// </summary>
	public void OnConstructionManagerCreated(ConstructionManager cm)
	{
		cm.AnyConstructionChanged += delegate
		{
			SetNeedsRefreshFixedUpdatingEnabled();
		};
		SetNeedsRefreshFixedUpdatingEnabled();
	}

	/// <summary>
	/// Should be called when a multiplayer game is resynced to copy any local data from the old JobManager as needed.
	/// </summary>
	public void OnResyncedFrom(JobManager from)
	{
		_nextLocalJobID = from._nextLocalJobID;
	}

	/// <summary>
	/// Allocates and returns a new CommandID that can be used for simulation-generated jobs.
	/// Will be unique within all jobs for this ship.
	/// </summary>
	public CommandID AllocGlobalJobID()
	{
		return new CommandID(null, _nextGlobalJobID++);
	}

	/// <summary>
	/// Allocates and returns a new CommandID that can be used for jobs generated by the local player.
	/// Will be unique within all jobs for this ship.
	/// </summary>
	public CommandID AllocLocalJobID()
	{
		return new CommandID(Game?.NetManager.LocalPlayerID ?? default(MessengerID), _nextLocalJobID++);
	}

	/// <summary>
	/// Should be called by a job when it becomes active.
	/// </summary>
	public void OnJobActivated(Job job)
	{
		if (!FixedUpdatingEnabled)
		{
			SetNeedsRefreshFixedUpdatingEnabled();
		}
	}

	/// <summary>
	/// Updates this component at a fixed rate. By overriding this method, this component will be automatically
	/// inserted into the SceneRoot's FixedUpdateables collection.
	/// </summary>
	protected override void FixedUpdate(FixedUpdater fixedUpdater, SceneRoot root)
	{
		_highAccumulatedAssignments += Rules.JobAssignmentsPerSecond * (float)fixedUpdater.Interval;
		_lowAccumulatedAssignments += Rules.LowPriorityJobAssignmentsPerSecond * (float)fixedUpdater.Interval;
		int highAssignments = (int)Mathx.Floor(_highAccumulatedAssignments);
		int lowAssignments = (int)Mathx.Floor(_lowAccumulatedAssignments);
		int totalAssignments = highAssignments + lowAssignments;
		if (highAssignments + lowAssignments <= 0)
		{
			return;
		}
		Util.EnsureCapacity(ref _jobsToProcess, totalAssignments, keepData: false);
		Util.EnsureCapacity(ref _foundCrews, totalAssignments, keepData: false);
		int jobsInArray = 0;
		int i = 0;
		while (i < highAssignments && _highQueue.Count > 0)
		{
			Job job = _highQueue.Dequeue();
			if (job != null)
			{
				if (!job.IsNonActive)
				{
					int randCrewOffset = ((Ship.Crew.Assigned.Count > 0) ? Rand.Int32(0, Ship.Crew.Assigned.Count - 1) : 0);
					_jobsToProcess[jobsInArray] = (Job: job, RandCrewOffset: randCrewOffset);
					jobsInArray++;
					i++;
				}
				else
				{
					_tempInactiveJobs.Enqueue(job);
				}
			}
		}
		int i2 = 0;
		while (i2 < lowAssignments && _lowQueue.Count > 0)
		{
			Job job2 = _lowQueue.Dequeue();
			if (job2 != null)
			{
				if (!job2.IsNonActive)
				{
					int randCrewOffset2 = ((Ship.Crew.Assigned.Count > 0) ? Rand.Int32(0, Ship.Crew.Assigned.Count - 1) : 0);
					_jobsToProcess[jobsInArray] = (Job: job2, RandCrewOffset: randCrewOffset2);
					jobsInArray++;
					i2++;
				}
				else
				{
					_tempInactiveJobs.Enqueue(job2);
				}
			}
		}
		FastParallel.For(0, jobsInArray, (int start, int end, object? data) =>
		{
			((JobManager)data).AsyncGetCrewForNextJob(start, end);
		}, this, copyStackData: false, null, "FixedUpdate");
		Array.Clear(_jobsToProcess);
		Job inactiveJob;
		while (_tempInactiveJobs.TryDequeue(out inactiveJob))
		{
			(inactiveJob.IsLowPriority ? _lowQueue : _highQueue).Enqueue(inactiveJob);
		}
		_highAccumulatedAssignments -= highAssignments;
		_lowAccumulatedAssignments -= lowAssignments;
		_foundCrewCount = jobsInArray;
		for (int i3 = 0; i3 < _foundCrewCount; i3++)
		{
			Job job3 = _foundCrews[i3].Job;
			(job3.IsLowPriority ? _lowQueue : _highQueue).Enqueue(job3);
		}
		if (_foundCrewCount > 0)
		{
			Sim.EnqueueDeterministic(Ship.UniqueID, _assignFoundCrewToJobs);
		}
		SetNeedsRefreshFixedUpdatingEnabled();
	}

	/// <summary>
	/// Synchronously assigns found crew to their jobs.
	/// </summary>
	private void AssignFoundCrewToJobs()
	{
		using TempHashSet<CrewSoul> newCrew = TempHashSet<CrewSoul>.Alloc();
		for (int i = 0; i < _foundCrewCount; i++)
		{
			var (job, crew, crewHash) = _foundCrews[i];
			if (!job.ExistsInSim(Sim))
			{
				continue;
			}
			if (crew != null)
			{
				if (crew.Count != 1 || crew[0] != null)
				{
					for (int j = job.AssignedCrew.Count - 1; j >= 0; j--)
					{
						CrewSoul c = job.AssignedCrew[j];
						if (!job.IsValidFor(c) || (!crewHash.Contains(c) && !job.IsCrewSticky(c)))
						{
							job.UnassignCrew(c);
						}
					}
					for (int k = 0; k < crew.Count; k++)
					{
						CrewSoul c2 = crew[k];
						Job curJob = c2.Job;
						if (curJob != job && newCrew.Add(c2))
						{
							curJob?.UnassignCrew(c2);
							job.AssignCrew(c2);
						}
					}
				}
				crew.Dispose();
				crewHash.Dispose();
				job.OnUpdatedCrew();
			}
			if (!job.ExistsInSim(Sim))
			{
				(job.IsLowPriority ? _lowQueue : _highQueue).SetNull(job);
			}
		}
		Array.Clear(_foundCrews);
	}

	/// <summary>
	/// Called in parallel to pull a job from the queue and find crew for it.
	/// </summary>
	private void AsyncGetCrewForNextJob(int startIndex, int endIndex)
	{
		for (int i = startIndex; i < endIndex; i++)
		{
			var (job, randCrewOffset) = _jobsToProcess[i];
			if (job.StaticCrewAssignments)
			{
				_foundCrews[i] = (Job: job, Crew: null, CrewHash: null);
				continue;
			}
			TempList<CrewSoul> crew = TempList<CrewSoul>.Alloc();
			TempHashSet<CrewSoul> crewHash = TempHashSet<CrewSoul>.Alloc();
			_foundCrews[i] = (Job: job, Crew: crew, CrewHash: crewHash);
			int desiredCrew = job.DesiredCrew;
			if (desiredCrew > 0 && !GetCrewForJob(job, crew, crewHash, desiredCrew, randCrewOffset))
			{
				crew.Clear();
				crew.Add(null);
				crewHash.Clear();
			}
		}
	}

	/// <summary>
	/// Fills the specified list with the crew best fitted for the specified job.
	/// </summary>
	/// <returns>Whether there are any changes to the job's crew.</returns>
	private bool GetCrewForJob(Job job, List<CrewSoul?> crew, HashSet<CrewSoul> crewHash, int desiredCrew, int randCrewOffset)
	{
		bool hasChanges = false;
		TempList<int> priorities = TempList<int>.Alloc();
		int maxPriority;
		TempList<Ship> additionalSearchShips;
		float distanceToOrigin;
		try
		{
			maxPriority = int.MinValue;
			int maxPriorityBonus = job.GetMaxPriorityBonus();
			for (int i = 0; i < Ship.Roles.Count; i++)
			{
				Role role = Ship.Roles[i];
				int? priority = job.GetPriority(role) + maxPriorityBonus;
				if (priority > maxPriority)
				{
					maxPriority = priority.Value;
				}
			}
			for (int j = 0; j < job.AssignedCrew.Count; j++)
			{
				CrewSoul c = job.AssignedCrew[j];
				int? priority2 = job.GetPriority(c, maybeBeingReplaced: true);
				if (priority2.HasValue)
				{
					int priority3 = priority2.GetValueOrDefault();
					_Insert(c, priority3);
				}
				else
				{
					hasChanges = true;
				}
			}
			if (_HasBestPossibleCrew())
			{
				return hasChanges;
			}
			additionalSearchShips = TempList<Cosmoteer.Ships.Ship>.Alloc();
			try
			{
				Ship originShip;
				Vector2 spacePoint2;
				if (job.GetSearchOrigin(out var origin, out distanceToOrigin, additionalSearchShips))
				{
					if (origin.HasValue)
					{
						Destination searchOrigin = origin.GetValueOrDefault();
						originShip = searchOrigin.Ship;
						if (originShip != null)
						{
							IntVector2? originCell = searchOrigin.ShipCell;
							IntRect originRect = (originCell.HasValue ? new IntRect(originCell.Value, in IntVector2.One) : searchOrigin.Part.PhysicalRect);
							NonContiguousCrewSearchMode nonContiguousMode = job.AllowNonContiguousCrewSearch;
							if (_SearchOnShip(originShip, originRect, nonContiguousMode))
							{
								return hasChanges;
							}
							if (nonContiguousMode != NonContiguousCrewSearchMode.Disabled && (nonContiguousMode == NonContiguousCrewSearchMode.EnabledWithoutAirlock || (originCell.HasValue ? Airlock.HasContiguousWith(searchOrigin.Part, originCell.Value) : Airlock.HasContiguousWith(searchOrigin.Part))))
							{
								if (_SearchOffShip(originShip, originShip.DetWorldCenter, float.MaxValue))
								{
									return hasChanges;
								}
								if (originShip != Ship && !additionalSearchShips.Contains(Ship))
								{
									additionalSearchShips.Add(Ship);
								}
								_SortAdditionalShips();
								for (int k = 0; k < additionalSearchShips.Count; k++)
								{
									Ship additionalSearchShip = additionalSearchShips[k];
									if (additionalSearchShip != originShip)
									{
										Airlock a = Airlock.GetNearestToShip(additionalSearchShip, originShip);
										if (a != null && _SearchOnShip(additionalSearchShip, a.Part.PhysicalRect, NonContiguousCrewSearchMode.EnabledWithoutAirlock, float.PositiveInfinity))
										{
											return hasChanges;
										}
									}
								}
							}
						}
						else
						{
							Vector2? spacePoint = searchOrigin.SpacePoint;
							if (spacePoint.HasValue)
							{
								spacePoint2 = spacePoint.GetValueOrDefault();
								if (_SearchOffShip(Ship, spacePoint2))
								{
									return hasChanges;
								}
								additionalSearchShips.Add(Ship);
								_SortAdditionalShips2();
								for (int l = 0; l < additionalSearchShips.Count; l++)
								{
									Ship additionalSearchShip2 = additionalSearchShips[l];
									Airlock a2 = Airlock.GetNearestOnShip(additionalSearchShip2, spacePoint2);
									if (a2 != null && _SearchOnShip(additionalSearchShip2, a2.Part.PhysicalRect, NonContiguousCrewSearchMode.EnabledWithoutAirlock, float.PositiveInfinity))
									{
										return hasChanges;
									}
								}
							}
						}
					}
					else
					{
						int crewCount = Ship.Crew.Assigned.Count;
						for (int m = 0; m < crewCount; m++)
						{
							int index = (m + randCrewOffset) % crewCount;
							CrewSoul c2 = Ship.Crew.Assigned[index];
							_TestAndInsert(c2, distanceToOrigin + Rules.EqualPriorityJobDistanceThreshold);
							if (_HasBestPossibleCrew())
							{
								return hasChanges;
							}
						}
					}
				}
				if (crew.Count > 0 && crew.Count < job.MinAssignedCrew)
				{
					crew.Clear();
					crewHash.Clear();
					hasChanges = job.AssignedCrew.Count > 0;
				}
				return hasChanges;
				void _SortAdditionalShips()
				{
					if (additionalSearchShips.Count >= 2)
					{
						Vector2 originCenter = originShip.DetWorldCenter;
						additionalSearchShips.Sort((Ship s1, Ship s2) =>
						{
							float num = s1.DetWorldBoundingCircle.DistanceTo(in originCenter);
							float value = s2.DetWorldBoundingCircle.DistanceTo(in originCenter);
							return num.CompareTo(value);
						});
					}
				}
				void _SortAdditionalShips2()
				{
					if (additionalSearchShips.Count >= 2)
					{
						additionalSearchShips.Sort((Ship s1, Ship s2) =>
						{
							float num = s1.DetWorldBoundingCircle.DistanceTo(in spacePoint2);
							float value = s2.DetWorldBoundingCircle.DistanceTo(in spacePoint2);
							return num.CompareTo(value);
						});
					}
				}
			}
			finally
			{
				if (additionalSearchShips != null)
				{
					((IDisposable)additionalSearchShips).Dispose();
				}
			}
		}
		finally
		{
			if (priorities != null)
			{
				((IDisposable)priorities).Dispose();
			}
		}
		bool _HasBestPossibleCrew()
		{
			if (priorities.Count >= desiredCrew)
			{
				TempList<int> tempList = priorities;
				return tempList[tempList.Count - 1] >= maxPriority;
			}
			return false;
		}
		void _Insert(CrewSoul item, int num)
		{
			if (priorities.Count != 0)
			{
				TempList<int> tempList = priorities;
				if (tempList[tempList.Count - 1] < num)
				{
					int index2 = priorities.BinarySearch(num, CrewPriorityComparer.Instance);
					if (index2 < 0)
					{
						index2 = ~index2;
					}
					crew.Insert(index2, item);
					priorities.Insert(index2, num);
					crewHash.Add(item);
					goto IL_009e;
				}
			}
			if (priorities.Count >= desiredCrew)
			{
				return;
			}
			crew.Add(item);
			priorities.Add(num);
			crewHash.Add(item);
			goto IL_009e;
			IL_009e:
			if (priorities.Count > desiredCrew)
			{
				HashSet<CrewSoul> hashSet = crewHash;
				List<CrewSoul?> list = crew;
				bool removed = hashSet.Remove(list[list.Count - 1]);
				crew.RemoveAt(desiredCrew);
				priorities.RemoveAt(desiredCrew);
			}
		}
		bool _SearchOffShip(Ship ship, Vector2 orderByDistanceTo, float? overrideDist = null)
		{
			TempList<(CrewSoul Crew, float SqrDist)> sorted = TempList<(CrewSoul, float)>.Alloc();
			try
			{
				_AddOffShipCrew(Ship);
				for (int n = 0; n < additionalSearchShips.Count; n++)
				{
					Ship additionalSearchShip3 = additionalSearchShips[n];
					if (additionalSearchShip3 != ship && additionalSearchShip3 != Ship)
					{
						_AddOffShipCrew(additionalSearchShip3);
					}
				}
				sorted.Sort(((CrewSoul Crew, float SqrDist) tuple2, (CrewSoul Crew, float SqrDist) tuple3) => tuple2.SqrDist.CompareTo(tuple3.SqrDist));
				for (int i2 = 0; i2 < sorted.Count; i2++)
				{
					(CrewSoul Crew, float SqrDist) tuple = sorted[i2];
					CrewSoul c3 = tuple.Crew;
					float dd = tuple.SqrDist;
					float dist = (c3.IsOnShip ? float.PositiveInfinity : (overrideDist ?? (Mathx.Sqrt(dd) + distanceToOrigin + Rules.OffShipEqualPriorityJobDistanceThreshold)));
					_TestAndInsert(c3, dist);
					if (_HasBestPossibleCrew())
					{
						return true;
					}
				}
				return false;
			}
			finally
			{
				if (sorted != null)
				{
					((IDisposable)sorted).Dispose();
				}
			}
			void _AddOffShipCrew(Ship crewOfShip)
			{
				IReadOnlyList<CrewSoul> possibleCrew = crewOfShip.Crew.OffShipAssigned;
				for (int num = 0; num < possibleCrew.Count; num++)
				{
					CrewSoul c4 = possibleCrew[num];
					ShipCrew sc = c4.ShipCrew;
					if (sc?.Ship != ship)
					{
						Part part = sc?.CurrentPart;
						if (part == null || Airlock.HasContiguousWith(part, sc.CurrentCell))
						{
							float sqrDist = c4.Form.DetWorldLocation.DistanceSquaredTo(in orderByDistanceTo);
							sorted.Add((c4, sqrDist));
						}
					}
				}
			}
		}
		bool _SearchOnShip(Ship ship, IntRect rect, NonContiguousCrewSearchMode nonContiguousCrewSearchMode, float? overrideDist = null)
		{
			foreach (var (c3, dist) in ship.Paths.SearchCrewFrom(rect, useTraffic: true, Rules.MaxCrewSearchIterations))
			{
				_TestAndInsert(c3.Soul, overrideDist ?? (dist + distanceToOrigin + Rules.EqualPriorityJobDistanceThreshold));
				if (_HasBestPossibleCrew())
				{
					return true;
				}
			}
			foreach (var (c4, iters) in ship.PathContiguity.SearchCrewFrom(rect.TopLeft))
			{
				if (!crewHash.Contains(c4.Soul))
				{
					float dist2 = overrideDist ?? ((float)(Mathx.Max(iters, 1) * 10) / ship.Rules.SlowestCrewSpeedFactor + distanceToOrigin + Rules.EqualPriorityJobDistanceThreshold);
					_TestAndInsert(c4.Soul, dist2);
					if (_HasBestPossibleCrew())
					{
						return true;
					}
				}
			}
			if (nonContiguousCrewSearchMode != NonContiguousCrewSearchMode.Disabled)
			{
				Part originPart = ship.Parts[rect.Location];
				if (nonContiguousCrewSearchMode == NonContiguousCrewSearchMode.EnabledWithoutAirlock || Airlock.HasContiguousWith(originPart, rect.Location))
				{
					using TempHashSet<int> searchedContiguityNums = TempHashSet<int>.Alloc();
					if (originPart.ContiguousPathSets != null)
					{
						foreach (var (set, subPart) in originPart.ContiguousPathSets)
						{
							if (subPart.IntersectsWith(in rect))
							{
								searchedContiguityNums.Add(set.ContiguityNumber);
							}
						}
					}
					foreach (Airlock a3 in Airlock.GetAllOnShip(ship))
					{
						if (a3.Part.ContiguousPathSets != null)
						{
							IntVector2 cell = Cosmoteer.Ships.Ship.GetCellFromShipLoc(a3.LocalEnterExitPoint);
							foreach (var (set2, subPart2) in a3.Part.ContiguousPathSets)
							{
								if (subPart2.Contains(in cell) && searchedContiguityNums.Add(set2.ContiguityNumber))
								{
									foreach (var item in ship.PathContiguity.SearchCrewFrom(cell))
									{
										ShipCrew c5 = item.crew;
										if (!crewHash.Contains(c5.Soul))
										{
											float dist3 = overrideDist ?? float.PositiveInfinity;
											_TestAndInsert(c5.Soul, dist3);
											if (_HasBestPossibleCrew())
											{
												return true;
											}
										}
									}
								}
							}
						}
					}
				}
			}
			return false;
		}
		void _TestAndInsert(CrewSoul crewSoul, float dist)
		{
			if (job.IsValidFor(crewSoul))
			{
				Job curJob = crewSoul.Job;
				if (curJob != job)
				{
					int? priority4 = job.GetPriority(crewSoul);
					if (priority4.HasValue)
					{
						int priority5 = priority4.GetValueOrDefault();
						if (priorities.Count >= desiredCrew)
						{
							TempList<int> tempList = priorities;
							if (tempList[tempList.Count - 1] >= priority5)
							{
								return;
							}
						}
						if (curJob != null)
						{
							priority4 = curJob.GetPriority(crewSoul);
							if (priority4.HasValue)
							{
								int curPriority = priority4.GetValueOrDefault();
								if (curPriority > priority5 || (curPriority == priority5 && curJob.GetRemainingDistance(crewSoul) <= dist))
								{
									return;
								}
							}
						}
						_Insert(crewSoul, priority5);
						hasChanges = true;
					}
				}
			}
		}
	}

	/// <summary>
	/// Called when the ship is rooted into the game simulation.
	/// </summary>
	private void OnShipRooted(object? sender, RootEventArgs e)
	{
		if (Sim != null)
		{
			_highQueue.OnAddedToSim(Sim);
			_lowQueue.OnAddedToSim(Sim);
		}
	}

	/// <summary>
	/// Called when the ship is unrooted from the game simulation.
	/// </summary>
	private void OnShipUnrooting(object? sender, RootEventArgs e)
	{
		if (Sim != null)
		{
			_highQueue.OnRemovingFromSim();
			_lowQueue.OnRemovingFromSim();
		}
	}

	/// <summary>
	/// Called when a ship splits into a new ship.
	/// </summary>
	private void OnShipSplit(Ship oldShip, Ship newShip)
	{
		newShip.Jobs._nextGlobalJobID = _nextGlobalJobID;
		newShip.Jobs._nextLocalJobID = _nextLocalJobID;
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
			int fixedUpdatingEnabled;
			if (HasActiveJobs)
			{
				if (Ship.Crew.Assigned.Count <= 0)
				{
					ConstructionManager? optionalConstructionManager = Ship.OptionalConstructionManager;
					if (optionalConstructionManager == null || !optionalConstructionManager.HasAnyQueued)
					{
						fixedUpdatingEnabled = (Ship.Resources.HasManualExternalTransferJobs() ? 1 : 0);
						goto IL_0052;
					}
				}
				fixedUpdatingEnabled = 1;
			}
			else
			{
				fixedUpdatingEnabled = 0;
			}
			goto IL_0052;
			IL_0052:
			FixedUpdatingEnabled = (byte)fixedUpdatingEnabled != 0;
			_needsRefreshFixedUpdatingEnabled = false;
		}
	}
}
