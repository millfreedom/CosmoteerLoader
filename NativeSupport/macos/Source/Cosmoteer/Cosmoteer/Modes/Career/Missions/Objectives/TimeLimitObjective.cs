using System;
using System.Collections.Generic;
using Cosmoteer.Game;
using Cosmoteer.Game.Multiplayer;
using Cosmoteer.Generators.Simulation;
using Cosmoteer.Localization;
using Cosmoteer.Simulation;
using Halfling;
using Halfling.Geometry;
using Halfling.PortableHashing;
using Halfling.Random;
using Halfling.Serialization;
using Halfling.Serialization.Generic;
using Halfling.Timing;

namespace Cosmoteer.Modes.Career.Missions.Objectives;

/// <summary>
/// An objective that automatically fails once a specific game time has been passed.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[SerialDerivedType(TypeName = "TimeLimit")]
internal class TimeLimitObjective : AnyOrderObjective
{
	/// <summary>
	/// Spawns time limit mission objectives.
	/// </summary>
	[ReflectiveSerialization(Explicit = true)]
	[SerialDerivedType(TypeName = "TimeLimit")]
	[TrackMultipleReferences]
	[ReflectivePortableHashing(Explicit = true)]
	public new class Spawner : AnyOrderObjective.Spawner
	{
		[Serialize]
		[PortableHash]
		public Time TimeLimit;

		[Serialize(Optional = true)]
		[PortableHash]
		public bool StartOnCreation;

		/// <summary>
		/// Creates and returns an objective defined by this spawner.
		/// </summary>
		protected override Objective? CreateObjectiveImpl(SimRoot sim, Mission mission, Rand rand, SpawnedObjectCollection objects, Vector2 loc, out bool invalid)
		{
			Time? startTime = (StartOnCreation ? new Time?(sim.LogicalTime) : ((Time?)null));
			TimeLimitObjective ret = new TimeLimitObjective(CreateSubObjectives(sim, mission, rand, objects, loc, out invalid), startTime, TimeLimit);
			ret.TierCombineMode = TierCombineMode;
			ret.TierOffset = TierOffset;
			return ret;
		}
	}

	private int _displayedMinutes;

	private int _displayedSeconds;

	/// <summary>
	/// Gets the time at which the timer started counting down, or null if it has not started yet.
	/// </summary>
	[Serialize]
	public Time? StartTime { get; private set; }

	/// <summary>
	/// Gets the total duration of the timer.
	/// </summary>
	[Serialize]
	public Time Duration { get; private set; }

	/// <summary>
	/// Gets the type name of this objective when used in scripts.
	/// </summary>
	public override string ScriptTypeName => "TimeLimit";

	/// <summary>
	/// Creates a new TimeLimitObjective.
	/// </summary>
	public TimeLimitObjective(IEnumerable<Objective?> subObjectives, Time? startTime, Time duration)
		: base(subObjectives)
	{
		StartTime = startTime;
		Duration = duration;
	}

	/// <summary>
	/// Reads an TimeLimitObjective from the specified reader.
	/// </summary>
	[GenericConstructor]
	protected TimeLimitObjective(GenericSerialReader reader)
		: base(reader)
	{
	}

	/// <summary>
	/// Generates the integrity hash for this objective.
	/// </summary>
	public override void GetIntegrityHash(IntegrityHash iHash)
	{
		base.GetIntegrityHash(iHash);
		(StartTime ?? Time.MinValue).GetIntegrityHash(iHash);
		Duration.GetIntegrityHash(iHash);
	}

	/// <summary>
	/// Should be called while display lines for this objective are being displayed to refresh their appearance.
	/// </summary>
	public override void RefreshDisplayLines(GameRoot game)
	{
		base.RefreshDisplayLines(game);
		if (!IsActive)
		{
			return;
		}
		int minutes = 0;
		int seconds = 0;
		Time? startTime = StartTime;
		Time time;
		if (startTime.HasValue)
		{
			Time startTime2 = startTime.GetValueOrDefault();
			time = startTime2 + Duration - game.Sim.LogicalTime;
		}
		else
		{
			time = Duration;
		}
		Time remaining = time;
		if (remaining > Time.Zero)
		{
			TimeSpan ts = TimeSpan.FromSeconds(remaining);
			if (ts.Milliseconds > 0)
			{
				ts += TimeSpan.FromSeconds(1L);
			}
			minutes = ts.Minutes;
			seconds = ts.Seconds;
		}
		if (minutes != _displayedMinutes || seconds != _displayedSeconds)
		{
			_displayedMinutes = minutes;
			_displayedSeconds = seconds;
			OnDisplayLinesChanged();
		}
	}

	/// <summary>
	/// Returns the amount of time remaining to complete this objective.
	/// </summary>
	public override Time? GetTimeRemaining(GameRoot game)
	{
		Time? startTime = StartTime;
		Time time;
		if (startTime.HasValue)
		{
			Time startTime2 = startTime.GetValueOrDefault();
			time = startTime2 + Duration - game.Sim.LogicalTime;
		}
		else
		{
			time = Duration;
		}
		Time remaining = time;
		startTime = base.GetTimeRemaining(game);
		if (startTime.HasValue)
		{
			Time t = startTime.GetValueOrDefault();
			return Mathx.Min(remaining, t);
		}
		return remaining;
	}

	/// <summary>
	/// Called while inactive to check to see if the objective and thus the mission has expired and should be removed from any list of available missions it is in.
	/// </summary>
	public override bool CheckExpired(GameRoot game)
	{
		if (base.CheckExpired(game))
		{
			return true;
		}
		if (SubObjectives.Count == 0 || Completion == CompletionState.InProgress)
		{
			Time? startTime = StartTime;
			if (startTime.HasValue)
			{
				Time startTime2 = startTime.GetValueOrDefault();
				if (game.Sim.LogicalTime > startTime2 + Duration)
				{
					return true;
				}
			}
		}
		return false;
	}

	/// <summary>
	/// Puts any relevant named string arguments into the specified dictionary.
	/// </summary>
	public override void GetStringArgs(Dictionary<string, object?> args, GameRoot game)
	{
		base.GetStringArgs(args, game);
		args["time_limit_minutes"] = Duration / 60f;
		args["time_limit_seconds"] = Duration;
	}

	/// <summary>
	/// Will be called when this objective should register any event handlers it needs with the specified game.
	/// </summary>
	protected override void RegisterEvents(GameRoot game, bool isLoading)
	{
		base.RegisterEvents(game, isLoading);
		Time? startTime = StartTime;
		Time valueOrDefault = startTime.GetValueOrDefault();
		if (!startTime.HasValue)
		{
			valueOrDefault = game.Sim.LogicalTime;
			Time? startTime2 = valueOrDefault;
			StartTime = startTime2;
		}
		game.EventHub.Tick += OnCheckExpired;
	}

	/// <summary>
	/// Will be called when this objective should unregister any event handlers it has with the specified game.
	/// </summary>
	protected override void UnregisterEvents(GameRoot game)
	{
		base.UnregisterEvents(game);
		game.EventHub.Tick -= OnCheckExpired;
	}

	/// <summary>
	/// Called continuously to check to see if the time limit has been reached.
	/// </summary>
	private void OnCheckExpired(object? sender, SimRoot sim)
	{
		if (CheckExpired(sim.Game))
		{
			Fail();
		}
	}

	/// <summary>
	/// Fills the specified list with all of the completion lines that should be displayed.
	/// </summary>
	protected override void GetDisplayLinesImpl(List<DisplayLine> lines, GameRoot game, CompletionState parentState)
	{
		base.GetDisplayLinesImpl(lines, game, parentState);
		if (SubObjectives.Count == 0 || Completion != CompletionState.Completed)
		{
			DisplayLine line = default;
			line.Text = Strings.KeyStringFmt("Objectives/TimeLimitFmt", _displayedMinutes, _displayedSeconds);
			line.State = ((Completion == CompletionState.Failed) ? CompletionState.Failed : CompletionState.InProgress);
			line.CanFocus = null;
			line.OnFocused = null;
			lines.Add(line);
		}
	}

	/// <summary>
	/// Returns an integrity hash that represents the type of this objective.
	/// </summary>
	protected override int GetTypeIntegrityHash()
	{
		return 256876325;
	}
}
