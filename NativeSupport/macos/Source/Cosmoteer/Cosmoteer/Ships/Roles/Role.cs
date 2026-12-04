using System;
using System.Collections.Generic;
using Cosmoteer.Game.Multiplayer;
using Halfling;
using Halfling.Collections;
using Halfling.Graphics;
using Halfling.Serialization;

namespace Cosmoteer.Ships.Roles;

/// <summary>
/// Stores information about a specific crew role including its name, color, and priorities.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
internal class Role : ICloneable<Role>, ICloneable
{
	/// <summary>
	/// Gets the unique ID number that identifies this role.
	/// </summary>
	[Serialize]
	public int ID { get; private set; }

	/// <summary>
	/// Gets or sets the name of this role.
	/// </summary>
	[Serialize]
	public string Name { get; set; }

	/// <summary>
	/// Gets or sets the uniform color of this role.
	/// </summary>
	[Serialize]
	public MPValue<Color> Color { get; set; }

	/// <summary>
	/// Gets a modifiable collection of custom priorities that have been set by the player.
	/// </summary>
	[Serialize(Optional = true, ReadContentOnly = true)]
	public Dictionary<PriorityKey, int> Priorities { get; } = new Dictionary<PriorityKey, int>();

	/// <summary>
	/// Gets or sets the priority with which crew are assigned to this role.
	/// </summary>
	[Serialize(Optional = true)]
	public int AssignmentPriority { get; set; } = 5;

	/// <summary>
	/// Gets or sets whether this role's empty crew slots will be automatically filled from lower-priority roles.
	/// </summary>
	[Serialize(Optional = true)]
	public bool AutoFillFromLower { get; set; }

	/// <summary>
	/// Needed to instantiate Priorities dictionary during deserialization.
	/// </summary>
	private Role()
	{
	}

	/// <summary>
	/// Creates a new Role.
	/// </summary>
	public Role(int id, string name, Color color)
	{
		if (name == null)
		{
			throw new ArgumentNullException("name");
		}
		ID = id;
		Name = name;
		Color = new MPValue<Color>(color);
	}

	/// <summary>
	/// Generates the integrity hash for this roles.
	/// </summary>
	public void GetIntegrityHash(IntegrityHash iHash)
	{
		ID.GetIntegrityHash(iHash);
		Priorities.Count.GetIntegrityHash(iHash);
	}

	/// <summary>
	/// Returns a copy of this role.
	/// </summary>
	public Role Clone(int? newID = null)
	{
		Role ret = new Role(newID ?? ID, Name, Color.Confirmed);
		ret.Priorities.AddRange(Priorities);
		ret.AssignmentPriority = AssignmentPriority;
		ret.AutoFillFromLower = AutoFillFromLower;
		return ret;
	}

	/// <summary>
	/// Returns a copy of this role.
	/// </summary>
	Role ICloneable<Role>.Clone()
	{
		return Clone();
	}

	/// <summary>
	/// Returns a copy of this role.
	/// </summary>
	object ICloneable.Clone()
	{
		return Clone();
	}

	/// <summary>
	/// Returns whether the configuration of this role is identical to that of the specified other role.
	/// </summary>
	public bool RoleEquals(Role? other)
	{
		if (other == null)
		{
			return false;
		}
		if (this == other)
		{
			return true;
		}
		if (ID == other.ID && string.Equals(Name, other.Name))
		{
			MPValue<Color> color = Color;
			ref Color confirmed = ref color.Confirmed;
			MPValue<Color> color2 = other.Color;
			return confirmed.Equals(in color2.Confirmed);
		}
		return false;
	}
}
