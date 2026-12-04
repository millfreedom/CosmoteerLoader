using System;
using System.Collections;
using System.Collections.Generic;
using Cosmoteer.Game.Multiplayer;
using Cosmoteer.Localization;
using Halfling.Random;
using Halfling.Serialization.Generic;

namespace Cosmoteer.Ships.Roles;

/// <summary>
/// Manages all of the roles on the ship.
/// </summary>
internal class RoleManager : SimpleShipComponent, IReadOnlyList<Role>, IEnumerable<Role>, IEnumerable, IReadOnlyCollection<Role>
{
	private readonly List<Role> _rolesInOrder = new List<Role>();

	private readonly Dictionary<int, Role> _rolesByID = new Dictionary<int, Role>();

	/// <summary>
	/// Gets the number of roles on the ship.
	/// </summary>
	public int Count => _rolesInOrder.Count;

	/// <summary>
	/// Gets the role at the specified index.
	/// </summary>
	public Role this[int index] => _rolesInOrder[index];

	/// <summary>
	/// Gets the default role to use when a role hasn't been explicitly assigned.
	/// </summary>
	public Role DefaultRole => _rolesInOrder[0];

	/// <summary>
	/// Creates the RoleManager.
	/// </summary>
	public RoleManager(Ship ship, bool createDefaultNewShipRole)
		: base(ship)
	{
		if (createDefaultNewShipRole)
		{
			Role role = new Role(int.MinValue, Strings.GetText("Roles/DefaultNewShipRoleName"), GameApp.Rules.Roles.DefaultRoleColor);
			AddRole(role);
		}
	}

	/// <summary>
	/// Generates the integrity hash for the ship's roles.
	/// </summary>
	public void GetIntegrityHash(IntegrityHash iHash)
	{
		_rolesInOrder.Count.GetIntegrityHash(iHash);
		for (int i = 0; i < _rolesInOrder.Count; i++)
		{
			_rolesInOrder[i].GetIntegrityHash(iHash);
		}
	}

	/// <summary>
	/// Adds the specified role to the end of the list of roles.
	/// </summary>
	public void AddRole(Role role)
	{
		InsertRole(_rolesInOrder.Count, role);
	}

	/// <summary>
	/// Adds the role that should be added by default for existing ships and ship designs that don't have any roles.
	/// </summary>
	public void AddDefaultExistingShipRole()
	{
		Role role = new Role(int.MinValue, Strings.GetText("Roles/DefaultExistingShipRoleName"), GameApp.Rules.Roles.DefaultRoleColor);
		AddRole(role);
	}

	/// <summary>
	/// Adds the specified role to the ship at the specified role index.
	/// </summary>
	public void InsertRole(int index, Role role)
	{
		if (role == null)
		{
			throw new ArgumentNullException("role");
		}
		if (_rolesByID.ContainsKey(role.ID))
		{
			throw new InvalidOperationException($"Already has role with id {role.ID}.");
		}
		_rolesInOrder.Insert(index, role);
		_rolesByID.Add(role.ID, role);
	}

	/// <summary>
	/// Removes the specified role from the ship.
	/// </summary>
	public void RemoveRole(Role role)
	{
		if (role == null)
		{
			throw new ArgumentNullException("role");
		}
		if (!_rolesByID.TryGetValue(role.ID, out Role existing) || existing != role)
		{
			throw new InvalidOperationException("Removed role that didn't exist.");
		}
		_rolesInOrder.Remove(role);
		_rolesByID.Remove(role.ID);
	}

	/// <summary>
	/// Removes the role with the specified ID.
	/// </summary>
	public void RemoveRole(int roleID)
	{
		Role role = GetRoleByID(roleID);
		if (role == null)
		{
			throw new InvalidOperationException($"A role with ID {roleID} doesn't exist.");
		}
		RemoveRole(role);
	}

	/// <summary>
	/// Moves the specified role to a new index.
	/// </summary>
	public void MoveRole(Role role, int newIndex)
	{
		if (role == null)
		{
			throw new ArgumentNullException("role");
		}
		if (!_rolesByID.TryGetValue(role.ID, out Role existing) || existing != role)
		{
			throw new InvalidOperationException("Moved role that didn't exist.");
		}
		_rolesInOrder.Remove(role);
		_rolesInOrder.Insert(newIndex, role);
	}

	/// <summary>
	/// Removes all current roles. This will cause a crash if there remains no roles.
	/// </summary>
	public void ClearRoles()
	{
		_rolesInOrder.Clear();
		_rolesByID.Clear();
	}

	/// <summary>
	/// Returns the role that matches the specified ID, or null if there is no such role.
	/// </summary>
	public Role? GetRoleByID(int id)
	{
		_rolesByID.TryGetValue(id, out Role role);
		return role;
	}

	/// <summary>
	/// Returns the first role that matches the specified name, or null if there is no such role.
	/// </summary>
	public Role? GetRoleByName(string name, int? preferredRoleID = null)
	{
		if (preferredRoleID.HasValue)
		{
			int preferredID = preferredRoleID.GetValueOrDefault();
			Role firstFound = null;
			{
				foreach (Role role in _rolesInOrder)
				{
					if (role.Name == name)
					{
						if (role.ID == preferredID)
						{
							return role;
						}
						if (firstFound == null)
						{
							firstFound = role;
						}
					}
				}
				return firstFound;
			}
		}
		foreach (Role role2 in _rolesInOrder)
		{
			if (role2.Name == name)
			{
				return role2;
			}
		}
		return null;
	}

	/// <summary>
	/// Returns the index of the specified role.
	/// </summary>
	public int IndexOf(Role role)
	{
		return _rolesInOrder.IndexOf(role);
	}

	/// <summary>
	/// Returns an enumerator that iterates through all of the roles on the ship.
	/// </summary>
	public IEnumerator<Role> GetEnumerator()
	{
		return _rolesInOrder.GetEnumerator();
	}

	/// <summary>
	/// Returns an enumerator that iterates through all of the roles on the ship.
	/// </summary>
	IEnumerator IEnumerable.GetEnumerator()
	{
		return _rolesInOrder.GetEnumerator();
	}

	/// <summary>
	/// Returns an available ID for a new role.
	/// </summary>
	public int GetNewRoleID(Rand rand)
	{
		int id;
		do
		{
			id = rand.Int32();
		}
		while (_rolesByID.ContainsKey(id) || id == 0);
		return id;
	}

	/// <summary>
	/// Writes the current state of the ship's roles to the specified GenericSerialWriter.
	/// </summary>
	public void WriteTo(GenericSerialWriter writer)
	{
		if (writer == null)
		{
			throw new ArgumentNullException("writer");
		}
		writer.Write(_rolesInOrder);
	}

	/// <summary>
	/// Reads the current state of the ship's roles from the specified GenericSerialReader.
	/// </summary>
	public void ReadFrom(GenericSerialReader reader)
	{
		if (reader == null)
		{
			throw new ArgumentNullException("reader");
		}
		List<Role> roles = reader.Read<List<Role>>();
		if (roles.Count <= 0)
		{
			return;
		}
		_rolesInOrder.Clear();
		_rolesByID.Clear();
		foreach (Role r in roles)
		{
			_rolesInOrder.Add(r);
			_rolesByID.Add(r.ID, r);
		}
	}

	/// <summary>
	/// Copies the roles from the specified other RoleManager, replacing the roles in this RoleManager.
	/// </summary>
	public void CopyRolesFrom(RoleManager other)
	{
		if (other == null)
		{
			throw new ArgumentNullException("other");
		}
		_rolesInOrder.Clear();
		_rolesByID.Clear();
		foreach (Role r in other._rolesInOrder)
		{
			Role newRole = r.Clone();
			_rolesInOrder.Add(newRole);
			_rolesByID.Add(newRole.ID, newRole);
		}
	}
}
