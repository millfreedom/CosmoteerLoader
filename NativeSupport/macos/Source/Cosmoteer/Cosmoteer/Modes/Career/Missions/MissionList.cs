using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using Cosmoteer.Game;
using Cosmoteer.Game.Multiplayer;
using Halfling.Random;
using Halfling.Serialization;
using Halfling.Serialization.Generic;

namespace Cosmoteer.Modes.Career.Missions;

/// <summary>
/// Stores a list of missions.
/// </summary>
internal class MissionList : IReadOnlyCollection<Mission>, IEnumerable<Mission>, IEnumerable, IGenericSerializable, IGenericContentDeserializable
{
	/// <summary>
	/// Contains members of Mission that should only be called by MissionList.
	/// </summary>
	public interface IMissionMembers
	{
		/// <summary>
		/// Sets the unique ID of this mission within its list.
		/// </summary>
		void SetID(ObjectID id);
	}

	private readonly FastRand _rand = new FastRand(0uL);

	private readonly List<Mission> _missions = new List<Mission>();

	private readonly Dictionary<ObjectID, Mission> _missionsByID = new Dictionary<ObjectID, Mission>();

	/// <summary>
	/// Returns the mission that corresponds with the specified ID, or null if there is no such mission.
	/// </summary>
	public Mission? this[ObjectID id]
	{
		get
		{
			_missionsByID.TryGetValue(id, out Mission m);
			return m;
		}
	}

	/// <summary>
	/// Gets the number of missions in this list.
	/// </summary>
	public int Count => _missions.Count;

	/// <summary>
	/// Invoked when a mission is added to this list.
	/// </summary>
	public event EventHandler<Mission>? MissionAdded;

	/// <summary>
	/// Invoked when a mission is removed from this list.
	/// </summary>
	public event EventHandler<Mission>? MissionRemoved;

	/// <summary>
	/// Generates the integrity hash for this list of missions.
	/// </summary>
	public virtual void GetIntegrityHash(IntegrityHash iHash)
	{
		_missions.Count.GetIntegrityHash(iHash);
	}

	/// <summary>
	/// Adds the specified mission to this list.
	/// </summary>
	public virtual void AddMission(Mission m)
	{
		if (m == null)
		{
			throw new ArgumentNullException("m");
		}
		ObjectID id = m.MissionID;
		while (id == default(ObjectID) || _missionsByID.ContainsKey(id))
		{
			id = ObjectID.NewRandom(_rand);
		}
		_missions.Add(m);
		_missionsByID.Add(id, m);
		((IMissionMembers)m).SetID(id);
		MissionAdded?.Invoke(this, m);
	}

	/// <summary>
	/// Removes the specified mission from this list.
	/// </summary>
	public virtual void RemoveMission(Mission m)
	{
		if (m == null)
		{
			throw new ArgumentNullException("m");
		}
		bool removed = _missions.Remove(m);
		_missionsByID.Remove(m.MissionID);
		MissionRemoved?.Invoke(this, m);
	}

	/// <summary>
	/// Returns whether this list contains the specified mission.
	/// </summary>
	public bool ContainsMission(Mission m)
	{
		return _missions.Contains(m);
	}

	/// <summary>
	/// Returns the index of the specified mission.
	/// </summary>
	public int IndexOf(Mission m)
	{
		return _missions.IndexOf(m);
	}

	/// <summary>
	/// Gets an enumerator that iterates through all of the players currently-active missions.
	/// </summary>
	IEnumerator IEnumerable.GetEnumerator()
	{
		return GetEnumerator();
	}

	/// <summary>
	/// Gets an enumerator that iterates through all of the players currently-active missions.
	/// </summary>
	public IEnumerator<Mission> GetEnumerator()
	{
		return _missions.GetEnumerator();
	}

	/// <summary>
	/// Reads this list of missions from the specified reader.
	/// </summary>
	public virtual void ReadFrom(GenericSerialReader reader)
	{
		if (reader == null)
		{
			throw new ArgumentNullException("reader");
		}
		Mission[] missions = reader.ReadFromPath<Mission[]>("Missions");
		Mission[] array = missions;
		foreach (Mission m in array)
		{
			AddMission(m);
		}
	}

	/// <summary>
	/// Writes this list of missions to the specified writer.
	/// </summary>
	public virtual void WriteTo(GenericSerialWriter writer)
	{
		if (writer == null)
		{
			throw new ArgumentNullException("writer");
		}
		writer.WriteToPath("Missions", _missions);
	}

	/// <summary>
	/// Reads this object's content from the specified ObjectText node.
	/// </summary>
	void IGenericContentDeserializable.ReadContentFrom(GenericSerialReader reader, ProgressTracker? progressTracker, MemberInfo? member)
	{
		ReadFrom(reader);
	}

	/// <summary>
	/// Writes this object to the specified GenericSerialWriter.
	/// </summary>
	void IGenericSerializable.WriteTo(GenericSerialWriter writer, ProgressTracker? progressTracker, MemberInfo? member)
	{
		WriteTo(writer);
	}
}
