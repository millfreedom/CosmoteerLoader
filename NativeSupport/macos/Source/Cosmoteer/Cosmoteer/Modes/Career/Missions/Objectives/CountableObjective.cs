using System;
using System.Collections.Generic;
using Cosmoteer.Game;
using Cosmoteer.Game.Multiplayer;
using Cosmoteer.Localization;
using Halfling;
using Halfling.Gui.Components.Text;
using Halfling.Serialization;

namespace Cosmoteer.Modes.Career.Missions.Objectives;

/// <summary>
/// The base class for mission objectives that count up to a target number.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
internal abstract class CountableObjective : Objective
{
	/// <summary>
	/// Gets the current count of this objective as progress towards TargetCount.
	/// Setting this &gt;= TargetCount will instantly complete this objective.
	/// </summary>
	[field: Serialize(Alias = "Count", Optional = true)]
	public int Count
	{
		get;
		protected set
		{
			value = Mathx.Clamp(value, 0, TargetCount);
			if (value != field)
			{
				field = value;
				OnDisplayLinesChanged();
				if (value >= TargetCount)
				{
					Complete();
				}
			}
		}
	}

	/// <summary>
	/// Gets the target that, once Count reaches it, will cause this objective to be completed.
	/// </summary>
	[field: Serialize(Alias = "TargetCount")]
	public int TargetCount
	{
		get;
		protected set
		{
			if (value < 0)
			{
				throw new ArgumentOutOfRangeException("value");
			}
			if (value != field)
			{
				field = value;
				OnDisplayLinesChanged();
				if (Count >= value)
				{
					Complete();
				}
			}
		}
	} = 10;

	/// <summary>
	/// Generates the integrity hash for this objective.
	/// </summary>
	public override void GetIntegrityHash(IntegrityHash iHash)
	{
		base.GetIntegrityHash(iHash);
		Count.GetIntegrityHash(iHash);
		TargetCount.GetIntegrityHash(iHash);
	}

	/// <summary>
	/// Returns whether the countable display line can be clicked by the player to focus on its location.
	/// </summary>
	public override bool CanFocusDisplayLine(GameRoot game)
	{
		return false;
	}

	/// <summary>
	/// Called when the player clicks on the countable display line to focus on its location.
	/// </summary>
	public override void OnDisplayLineFocused(GameRoot game)
	{
		throw new NotSupportedException();
	}

	/// <summary>
	/// Puts any relevant named string arguments into the specified dictionary.
	/// </summary>
	public override void GetStringArgs(Dictionary<string, object?> args, GameRoot game)
	{
		base.GetStringArgs(args, game);
		args["target_count"] = TargetCount;
	}

	/// <summary>
	/// Returns whether the mission should be acceptable by the player even if its prerequisites aren't satisfied.
	/// </summary>
	public override bool OverridePrereqs(GameRoot game)
	{
		return Count >= TargetCount;
	}

	/// <summary>
	/// Fills the specified list with all of the completion lines that should be displayed.
	/// </summary>
	protected override void GetDisplayLinesImpl(List<DisplayLine> lines, GameRoot game, CompletionState parentState)
	{
		DisplayLine line = default;
		line.State = Completion;
		line.CanFocus = CanFocusDisplayLine;
		line.OnFocused = OnDisplayLineFocused;
		if (TargetCount > 1 && Completion != CompletionState.Failed)
		{
			line.Text = Strings.KeyStringFmt("Objectives/CountableFmt", GetDisplayText(game), Count, TargetCount);
		}
		else
		{
			line.Text = GetDisplayText(game);
		}
		lines.Add(line);
	}

	/// <summary>
	/// Returns the display text that describes this objective.
	/// (The actual count and target will be appended after it if the TargetCount is greater than 1.)
	/// </summary>
	protected abstract ITextProvider GetDisplayText(GameRoot game);
}
