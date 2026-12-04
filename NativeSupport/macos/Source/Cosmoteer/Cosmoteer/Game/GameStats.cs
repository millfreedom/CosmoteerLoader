using System;
using System.Collections.Generic;
using Halfling.Serialization;
using Halfling.Serialization.Generic;

namespace Cosmoteer.Game;

/// <summary>
/// Stores stats about the player that don't directly impact gameplay but may be used in other ways.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
public class GameStats
{
	private DateTime p_totalPlayTimeCalculateDate = DateTime.Now;

	/// <summary>
	/// Gets or sets the number of FTL jumps that have been made.
	/// </summary>
	[Serialize(Optional = true)]
	public int NumFtlJumps { get; internal set; }

	/// <summary>
	/// Gets the total amount of time that the player has spent playing the game.
	/// </summary>
	[Serialize(Optional = true)]
	public TimeSpan TotalPlayTime
	{
		get
		{
			return DateTime.Now - p_totalPlayTimeCalculateDate;
		}
		private set
		{
			p_totalPlayTimeCalculateDate = DateTime.Now - value;
		}
	}

	/// <summary>
	/// Writes the current player stats to the specified GenericSerialWriter.
	/// </summary>
	public void WriteTo(GenericSerialWriter writer)
	{
		if (writer == null)
		{
			throw new ArgumentNullException("writer");
		}
		writer.ReflectiveWrite(this);
	}

	/// <summary>
	/// Reads the current player stats from the specified GenericSerialReader.
	/// </summary>
	public void ReadFrom(GenericSerialReader reader)
	{
		if (reader == null)
		{
			throw new ArgumentNullException("reader");
		}
		reader.ReflectiveRead(this);
	}

	/// <summary>
	/// Will be called to add game stats properties to a metrics event.
	/// </summary>
	public void AddMetricsProperties(Dictionary<string, object> properties)
	{
		properties["num_ftl_jumps"] = NumFtlJumps;
		properties["total_play_minutes"] = TotalPlayTime.TotalMinutes;
	}
}
