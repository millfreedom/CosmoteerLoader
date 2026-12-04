using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using Cosmoteer.Crew;
using Cosmoteer.Ships.Crew.Jobs;
using Cosmoteer.Ships.Parts.Logic;
using Cosmoteer.Ships.Statuses;
using Halfling.Geometry;
using Halfling.Gui.Quick;
using Halfling.Serialization.Generic;

namespace Cosmoteer.Ships.Parts.Crew;

/// <summary>
/// A part sub-component that controls the crew manning the part.
/// </summary>
internal class PartCrew : OperationalPartComponent, IPartComponentToggle, IComponentToggleProvider
{
	private PartCrewJob? _crewJob;

	private IComponentToggleProvider[]? _prerequisitesBeforeCrewing;

	private IComponentToggleProvider[]? _highPriorityPrerequisites;

	/// <summary>
	/// Gets the rules for this part crew component.
	/// </summary>
	public new PartCrewRules Rules
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return Unsafe.As<PartCrewRules>(base.Rules);
		}
	}

	/// <summary>
	/// Gets whether this toggle is currently on.
	/// </summary>
	public bool IsToggleOn
	{
		get
		{
			if (_crewJob != null)
			{
				return _crewJob.ArrivedCrew.Count >= Rules.Crew;
			}
			return false;
		}
	}

	/// <summary>
	/// Gets whether it is anticipated for the toggle to be on in the near future.
	/// </summary>
	public bool IsToggleOnAnticipated
	{
		get
		{
			if (_crewJob != null)
			{
				return _crewJob.AssignedCrew.Count >= Rules.Crew;
			}
			return false;
		}
	}

	/// <summary>
	/// Returns whether the prerequisite to crew this part is being met.
	/// </summary>
	public bool IsPrerequisiteBeforeCrewingMet
	{
		get
		{
			if (_prerequisitesBeforeCrewing == null)
			{
				return true;
			}
			if (IsToggleOnAnticipated)
			{
				for (int i = 0; i < _prerequisitesBeforeCrewing.Length; i++)
				{
					if (_prerequisitesBeforeCrewing[i].IsToggleOnAnticipated == Rules.PrerequisitesBeforeCrewing[i].Invert)
					{
						return false;
					}
				}
			}
			else
			{
				for (int j = 0; j < _prerequisitesBeforeCrewing.Length; j++)
				{
					if (_prerequisitesBeforeCrewing[j].IsToggleOn == Rules.PrerequisitesBeforeCrewing[j].Invert)
					{
						return false;
					}
				}
			}
			return true;
		}
	}

	/// <summary>
	/// Returns whether the prerequisite to crew this part at a high priority is being met.
	/// </summary>
	public bool IsHighPriorityPrerequisiteMet
	{
		get
		{
			if (_highPriorityPrerequisites == null)
			{
				return true;
			}
			if (IsToggleOnAnticipated)
			{
				for (int i = 0; i < _highPriorityPrerequisites.Length; i++)
				{
					if (_highPriorityPrerequisites[i].IsToggleOnAnticipated == Rules.HighPriorityPrerequisites[i].Invert)
					{
						return false;
					}
				}
			}
			else
			{
				for (int j = 0; j < _highPriorityPrerequisites.Length; j++)
				{
					if (_highPriorityPrerequisites[j].IsToggleOn == Rules.HighPriorityPrerequisites[j].Invert)
					{
						return false;
					}
				}
			}
			return true;
		}
	}

	/// <summary>
	/// Gets whether this component has state that should be saved and loaded.
	/// </summary>
	public override bool HasSaveState => true;

	/// <summary>
	/// Invoked when the IsToggleOn property changes.
	/// </summary>
	public event EventHandler<EventArgs>? ToggleChanged;

	/// <summary>
	/// Creates a new part crew component.
	/// </summary>
	public PartCrew(PartCrewRules rules)
		: base(rules)
	{
	}

	/// <summary>
	/// Writes the state of this PartComponent to the specified GenericSerialWriter.
	/// </summary>
	public override void WriteTo(GenericSerialWriter writer)
	{
		base.WriteTo(writer);
		_crewJob?.WriteTo(writer.GetWriterForPath("CrewJob"));
	}

	/// <summary>
	/// Reads the state of this PartComponent from the specified GenericSerialReader.
	/// </summary>
	public override void ReadFrom(GenericSerialReader reader)
	{
		base.ReadFrom(reader);
		_crewJob?.ReadFrom(reader.GetReaderForPath("CrewJob"));
	}

	/// <summary>
	/// Assigns the initial crew to this part.
	/// </summary>
	/// <returns>Whether any crew were assigned to this component.</returns>
	public bool AssignInitialCrew()
	{
		if (Sim == null && _crewJob.Ship == null)
		{
			Ship.Jobs.AddJob(_crewJob);
		}
		return Ship.Jobs.AssignCrewToJob(_crewJob);
	}

	/// <summary>
	/// Teleports any assigned crew to this job.
	/// </summary>
	public void TeleportAssignedCrew()
	{
		foreach (CrewSoul c in _crewJob.AssignedCrew)
		{
			Vector2? specificPoint = _crewJob.GetDestination(c).SpecificPoint;
			if (specificPoint.HasValue)
			{
				Vector2 dest = specificPoint.GetValueOrDefault();
				c.ShipCrew?.SetLocation(dest, lerpFromPrevious: false, queueGeometryRefresh: true, clearPath: true);
			}
		}
		if (Sim == null)
		{
			Ship.Jobs.RemoveJob(_crewJob, unassignCrew: false);
		}
	}

	/// <summary>
	/// Returns all of the jobs controlled by this PartComponent.
	/// </summary>
	public override IEnumerable<Job> GetJobs()
	{
		if (_crewJob != null)
		{
			yield return _crewJob;
		}
	}

	/// <summary>
	/// Will be called to display any additional expanded debugging UI for this component in the part debugger.
	/// </summary>
	public override void DoExpandedDebugGui(QuickGui gui)
	{
		gui.Label($"<white>Prerequisites Met:</white> {IsPrerequisiteBeforeCrewingMet}");
		if (_prerequisitesBeforeCrewing != null)
		{
			for (int i = 0; i < _prerequisitesBeforeCrewing.Length; i++)
			{
				PartDebugger.DoExpandableComponentGui(gui, (PartComponent)_prerequisitesBeforeCrewing[i], $"#{i}");
			}
		}
		gui.Label($"<white>High-Priority Prerequisites Met:</white> {IsHighPriorityPrerequisiteMet}");
		if (_highPriorityPrerequisites != null)
		{
			for (int j = 0; j < _highPriorityPrerequisites.Length; j++)
			{
				PartDebugger.DoExpandableComponentGui(gui, (PartComponent)_highPriorityPrerequisites[j], $"#{j}");
			}
		}
	}

	/// <summary>
	/// Called when this component is added to a part.
	/// </summary>
	protected sealed override void OnAddedToPart2(Part part)
	{
		PartMultiToggleRules.ToggleRules[] prerequisitesBeforeCrewing = Rules.PrerequisitesBeforeCrewing;
		if (prerequisitesBeforeCrewing != null && prerequisitesBeforeCrewing.Length > 0)
		{
			_prerequisitesBeforeCrewing = new IComponentToggleProvider[Rules.PrerequisitesBeforeCrewing.Length];
			for (int i = 0; i < _prerequisitesBeforeCrewing.Length; i++)
			{
				_prerequisitesBeforeCrewing[i] = Rules.PrerequisitesBeforeCrewing[i].Toggle.Get(part);
			}
		}
		prerequisitesBeforeCrewing = Rules.HighPriorityPrerequisites;
		if (prerequisitesBeforeCrewing != null && prerequisitesBeforeCrewing.Length > 0)
		{
			_highPriorityPrerequisites = new IComponentToggleProvider[Rules.HighPriorityPrerequisites.Length];
			for (int j = 0; j < _highPriorityPrerequisites.Length; j++)
			{
				_highPriorityPrerequisites[j] = Rules.HighPriorityPrerequisites[j].Toggle.Get(part);
			}
		}
		_crewJob = new PartCrewJob(this);
		_crewJob.GainedMinCrew += OnGainedMinCrew;
		_crewJob.LostMinCrew += OnLostMinCrew;
	}

	/// <summary>
	/// Called when this component is removed from its part.
	/// </summary>
	protected sealed override void OnRemovedFromPart2(Part part)
	{
		_prerequisitesBeforeCrewing = null;
		_highPriorityPrerequisites = null;
		_crewJob.GainedMinCrew -= OnGainedMinCrew;
		_crewJob.LostMinCrew -= OnLostMinCrew;
		_crewJob = null;
	}

	/// <summary>
	/// Called when this component becomes operational.
	/// </summary>
	protected sealed override void OnOperational()
	{
		if (_crewJob != null)
		{
			if (Rules.AbandonOnStatusSeverity.HasValue)
			{
				Part.StatusInfoPopulated += OnPartStatusPopulated;
				Part.StatusInfoEmptied += OnPartStatusEmptied;
			}
			if (!IsBlockedByStatuses())
			{
				Ship.Jobs.AddJob(_crewJob);
			}
		}
	}

	/// <summary>
	/// Called when this component becomes non-operational.
	/// </summary>
	protected sealed override void OnNonOperational()
	{
		if (_crewJob != null)
		{
			if (Rules.AbandonOnStatusSeverity.HasValue)
			{
				Part.StatusInfoPopulated -= OnPartStatusPopulated;
				Part.StatusInfoEmptied -= OnPartStatusEmptied;
			}
			if (_crewJob.Ship != null)
			{
				Ship.Jobs.RemoveJob(_crewJob, unassignCrew: false);
			}
		}
	}

	private void OnPartStatusPopulated(object? sender, StatusLocationEventArgs args)
	{
		if (_crewJob.Ship == null && IsInterruptedBy(args.LocationInfo.StatusType))
		{
			Ship.Jobs.RemoveJob(_crewJob, unassignCrew: true);
		}
	}

	private void OnPartStatusEmptied(object? sender, StatusLocationEventArgs args)
	{
		if (IsInterruptedBy(args.LocationInfo.StatusType) && !IsBlockedByStatuses())
		{
			Ship.Jobs.AddJob(_crewJob);
		}
	}

	private bool IsBlockedByStatuses()
	{
		if (Part.Statuses == null || !Rules.AbandonOnStatusSeverity.HasValue)
		{
			return false;
		}
		foreach (IStatusLocationInfo statusInfo in Part.Statuses.Values)
		{
			if (statusInfo.IsValueValid && IsInterruptedBy(statusInfo.StatusType))
			{
				return true;
			}
		}
		return false;
	}

	private bool IsInterruptedBy(StatusType status)
	{
		return status.JobInterruptionSeverity >= Rules.AbandonOnStatusSeverity;
	}

	/// <summary>
	/// Called when this component now has the minimum number of workers.
	/// </summary>
	private void OnGainedMinCrew(object? sender, EventArgs e)
	{
		ToggleChanged?.Invoke(this, EventArgs.Empty);
	}

	/// <summary>
	/// Called when this component no longer has the minimum number of workers.
	/// </summary>
	private void OnLostMinCrew(object? sender, EventArgs e)
	{
		ToggleChanged?.Invoke(this, EventArgs.Empty);
	}
}
