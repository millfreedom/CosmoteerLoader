using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Linq;
using Cosmoteer.Game.Multiplayer;
using Cosmoteer.Ships.Blueprints;
using Cosmoteer.Ships.Parts;
using Cosmoteer.Ships.Parts.Crew;
using Halfling;
using Halfling.Collections;
using Halfling.Graphics;
using Halfling.Pooling;
using Halfling.Random;
using Halfling.Serialization;
using Halfling.Serialization.Generic;

namespace Cosmoteer.Ships.Roles;

/// <summary>
/// Contains information about changes made to a single ship's roles.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
internal class RoleUpdateInfo : ReferenceCounted, ICloneable<RoleUpdateInfo>, ICloneable
{
	[Serialize]
	public readonly List<RoleInfo> RolesToRemove = new List<RoleInfo>();

	[Serialize]
	public readonly List<RoleInfo> RolesToAdd = new List<RoleInfo>();

	[Serialize]
	public readonly List<RoleMove> RolesToMove = new List<RoleMove>();

	[Serialize]
	public readonly HashSet<SourceRoleChange> SourceRoleChanges = new HashSet<SourceRoleChange>();

	[Serialize]
	public readonly HashSet<SourceTargetChange> SourceTargetAdds = new HashSet<SourceTargetChange>();

	[Serialize]
	public readonly HashSet<SourceTargetChange> SourceTargetRemoves = new HashSet<SourceTargetChange>();

	[Serialize]
	public readonly HashSet<RoleNameChange> NameChanges = new HashSet<RoleNameChange>();

	[Serialize]
	public readonly HashSet<RoleColorChange> ColorChanges = new HashSet<RoleColorChange>();

	[Serialize]
	public readonly HashSet<RolePriorityChange> PriorityChanges = new HashSet<RolePriorityChange>();

	[Serialize]
	public readonly HashSet<RoleAssignmentPriorityChange> AssignmentPriorityChanges = new HashSet<RoleAssignmentPriorityChange>();

	[Serialize]
	public readonly HashSet<RoleToggleChange> AutoFillChanges = new HashSet<RoleToggleChange>();

	[Serialize(Alias = "Ship")]
	private Ship? p_ship;

	/// <summary>
	/// Gets the Ship associated with this RoleUpdateInfo, or throws an exception if it is not associated with a ship.
	/// </summary>
	public Ship Ship => p_ship ?? throw new InvalidOperationException("RoleUpdateInfo isn't associated with a ship.");

	/// <summary>
	/// Gets whether this RoleUpdateInfo is associated with a ship.
	/// </summary>
	[MemberNotNullWhen(true, "p_ship")]
	public bool HasShip
	{
		[MemberNotNullWhen(true, "p_ship")]
		get
		{
			return p_ship != null;
		}
	}

	/// <summary>
	/// Gets whether this RoleUpdateInfo will make any modifications.
	/// </summary>
	public bool HasModifications
	{
		get
		{
			if (RolesToAdd.Count <= 0 && RolesToRemove.Count <= 0 && RolesToMove.Count <= 0 && SourceRoleChanges.Count <= 0 && SourceTargetAdds.Count <= 0 && SourceTargetRemoves.Count <= 0 && NameChanges.Count <= 0 && ColorChanges.Count <= 0 && PriorityChanges.Count <= 0 && AssignmentPriorityChanges.Count <= 0)
			{
				return AutoFillChanges.Count > 0;
			}
			return true;
		}
	}

	/// <summary>
	/// Sets up the recycler to work with RoleUpdateInfo.
	/// </summary>
	static RoleUpdateInfo()
	{
		ObjectPool<RoleUpdateInfo>.Allocator = () => new RoleUpdateInfo();
		ObjectPool<RoleUpdateInfo>.Initializer = delegate(ref RoleUpdateInfo rui)
		{
			rui._refCount = 1;
		};
	}

	/// <summary>
	/// Private constructor to enforce Alloc/Release pattern.
	/// </summary>
	private RoleUpdateInfo()
	{
	}

	/// <summary>
	/// Returns whether the updates of this RoleUpdateInfo exactly match those in the specified other RoleUpdateInfo.
	/// </summary>
	public bool MatchesUpdates(RoleUpdateInfo other)
	{
		if (other == null)
		{
			throw new ArgumentNullException("other");
		}
		if (Ship == other.Ship && RolesToAdd.SequenceEqual(other.RolesToAdd) && RolesToRemove.SequenceEqual(other.RolesToRemove) && RolesToMove.SequenceEqual(other.RolesToMove) && SourceRoleChanges.SetEquals(other.SourceRoleChanges) && SourceTargetAdds.SetEquals(other.SourceTargetAdds) && SourceTargetRemoves.SetEquals(other.SourceTargetRemoves) && NameChanges.SetEquals(other.NameChanges) && ColorChanges.SetEquals(other.ColorChanges) && PriorityChanges.SetEquals(other.PriorityChanges) && AssignmentPriorityChanges.SetEquals(other.AssignmentPriorityChanges))
		{
			return AutoFillChanges.SetEquals(other.AutoFillChanges);
		}
		return false;
	}

	/// <summary>
	/// Creates a copy of this RoleUpdateInfo.
	/// </summary>
	object ICloneable.Clone()
	{
		return Clone();
	}

	/// <summary>
	/// Creates a copy of this RoleUpdateInfo.
	/// </summary>
	public RoleUpdateInfo Clone()
	{
		RoleUpdateInfo ret = Alloc(Ship);
		ret.RolesToAdd.AddRange(RolesToAdd);
		ret.RolesToRemove.AddRange(RolesToRemove);
		ret.RolesToMove.AddRange(RolesToMove);
		ret.SourceRoleChanges.AddRange(SourceRoleChanges);
		ret.SourceTargetAdds.AddRange(SourceTargetAdds);
		ret.SourceTargetRemoves.AddRange(SourceTargetRemoves);
		ret.NameChanges.AddRange(NameChanges);
		ret.ColorChanges.AddRange(ColorChanges);
		ret.PriorityChanges.AddRange(PriorityChanges);
		ret.AssignmentPriorityChanges.AddRange(AssignmentPriorityChanges);
		ret.AutoFillChanges.AddRange(AutoFillChanges);
		return ret;
	}

	/// <summary>
	/// Removes all of the data from this RoleUpdateInfo.
	/// </summary>
	public void Clear()
	{
		RolesToAdd.Clear();
		RolesToRemove.Clear();
		RolesToMove.Clear();
		SourceRoleChanges.Clear();
		SourceTargetAdds.Clear();
		SourceTargetRemoves.Clear();
		NameChanges.Clear();
		ColorChanges.Clear();
		PriorityChanges.Clear();
		AssignmentPriorityChanges.Clear();
		AutoFillChanges.Clear();
	}

	/// <summary>
	/// Returns a RoleUpdateInfo that will revert the changes made by this RoleUpdateInfo.
	/// The caller will be responsible to releasing the returned RoleUpdateInfo.
	/// </summary>
	public RoleUpdateInfo Reverse()
	{
		RoleUpdateInfo ret = Alloc(Ship);
		for (int i = RolesToRemove.Count - 1; i >= 0; i--)
		{
			ret.RolesToAdd.Add(RolesToRemove[i]);
		}
		for (int i2 = RolesToAdd.Count - 1; i2 >= 0; i2--)
		{
			ret.RolesToRemove.Add(RolesToAdd[i2]);
		}
		for (int i3 = RolesToMove.Count - 1; i3 >= 0; i3--)
		{
			ret.RolesToMove.Add(RolesToMove[i3].Reverse());
		}
		foreach (SourceRoleChange src in SourceRoleChanges)
		{
			ret.SourceRoleChanges.Add(src.Reverse());
		}
		foreach (SourceTargetChange stc in SourceTargetAdds)
		{
			ret.SourceTargetRemoves.Add(stc);
		}
		foreach (SourceTargetChange stc2 in SourceTargetRemoves)
		{
			ret.SourceTargetAdds.Add(stc2);
		}
		foreach (RoleNameChange rnc in NameChanges)
		{
			ret.NameChanges.Add(rnc.Reverse());
		}
		foreach (RoleColorChange rcc in ColorChanges)
		{
			ret.ColorChanges.Add(rcc.Reverse());
		}
		foreach (RolePriorityChange rpc in PriorityChanges)
		{
			ret.PriorityChanges.Add(rpc.Reverse());
		}
		foreach (RoleAssignmentPriorityChange rpc2 in AssignmentPriorityChanges)
		{
			ret.AssignmentPriorityChanges.Add(rpc2.Reverse());
		}
		foreach (RoleToggleChange rtc in AutoFillChanges)
		{
			ret.AutoFillChanges.Add(rtc.Reverse());
		}
		return ret;
	}

	/// <summary>
	/// Returns whether the updates in this RoleUpdateInfo can be applied without error.
	/// </summary>
	public bool CanApply()
	{
		using TempList<Role> roles = TempList<Role>.Alloc(Ship.Roles);
		using TempDictionary<int, Role> rolesByID = TempDictionary<int, Role>.Alloc();
		rolesByID.AddRange(Ship.Roles.Select((Role r) => new KeyValuePair<int, Role>(r.ID, r)));
		foreach (RoleMove rm in RolesToMove)
		{
			if (!rolesByID.TryGetValue(rm.RoleID, out var role))
			{
				return false;
			}
			if (rm.FromIndex < 0 || rm.FromIndex > roles.Count - 1 || roles[rm.FromIndex].ID != rm.RoleID)
			{
				return false;
			}
			if (rm.ToIndex < 0 || rm.ToIndex > roles.Count - 1)
			{
				return false;
			}
			roles.RemoveAt(rm.FromIndex);
			roles.Insert(rm.ToIndex, role);
		}
		foreach (RoleInfo ri in RolesToRemove)
		{
			if (roles.Count + RolesToAdd.Count <= 1)
			{
				return false;
			}
			if (ri.Index < 0 || ri.Index >= roles.Count)
			{
				return false;
			}
			Role existing = roles[ri.Index];
			if (!existing.RoleEquals(ri.Role))
			{
				return false;
			}
			roles.RemoveAt(ri.Index);
			rolesByID.Remove(ri.Role.ID);
		}
		foreach (RoleInfo ri2 in RolesToAdd)
		{
			if (roles.Count >= 50)
			{
				return false;
			}
			if (ri2.Index < 0 || ri2.Index > roles.Count || rolesByID.ContainsKey(ri2.Role.ID))
			{
				return false;
			}
			roles.Insert(ri2.Index, ri2.Role);
			rolesByID.Add(ri2.Role.ID, ri2.Role);
		}
		foreach (SourceRoleChange src in SourceRoleChanges)
		{
			if (!rolesByID.ContainsKey(src.ToRoleID))
			{
				return false;
			}
			if (!Ship.Metadata.CrewSourceRoles.TryGetValue(new PartSaveData(src.SourcePart), out var curRoleID))
			{
				curRoleID = Ship.Roles.DefaultRole.ID;
			}
			if (curRoleID != src.FromRoleID)
			{
				return false;
			}
		}
		foreach (SourceTargetChange stc in SourceTargetAdds)
		{
			if (Ship.Metadata.CrewSourceTargets.Contains(new PartSaveData(stc.SourcePart), new PartSaveData(stc.TargetPart)))
			{
				return false;
			}
		}
		foreach (SourceTargetChange stc2 in SourceTargetRemoves)
		{
			if (!Ship.Metadata.CrewSourceTargets.Contains(new PartSaveData(stc2.SourcePart), new PartSaveData(stc2.TargetPart)))
			{
				return false;
			}
		}
		foreach (RolePriorityChange rpc in PriorityChanges)
		{
			if (!rolesByID.TryGetValue(rpc.RoleID, out var role2))
			{
				return false;
			}
			if (!role2.Priorities.TryGetValue(rpc.PriorityKey, out var curPriority))
			{
				curPriority = Ship.Rules.DefaultPriorities[rpc.PriorityKey];
			}
			if (curPriority != rpc.FromPriority)
			{
				return false;
			}
		}
		foreach (RoleAssignmentPriorityChange rpc2 in AssignmentPriorityChanges)
		{
			if (!rolesByID.TryGetValue(rpc2.RoleID, out var role3))
			{
				return false;
			}
			if (role3.AssignmentPriority != rpc2.FromPriority)
			{
				return false;
			}
		}
		foreach (RoleToggleChange rtc in AutoFillChanges)
		{
			if (!rolesByID.TryGetValue(rtc.RoleID, out var role4))
			{
				return false;
			}
			if (role4.AutoFillFromLower != rtc.FromToggle)
			{
				return false;
			}
		}
		return CanApplyOptimistic();
	}

	/// <summary>
	/// Returns whether the optimistically apply-able updates in this RoleUpdateInfo can be applied without error.
	/// </summary>
	public bool CanApplyOptimistic()
	{
		foreach (RoleNameChange rnc in NameChanges)
		{
			Role role = Ship.Roles.GetRoleByID(rnc.RoleID);
			if (role == null || role.Name != rnc.FromName)
			{
				return false;
			}
		}
		foreach (RoleColorChange colorChange in ColorChanges)
		{
			RoleColorChange rcc = colorChange;
			Role role2 = Ship.Roles.GetRoleByID(rcc.RoleID);
			if (role2 != null)
			{
				MPValue<Color> color = role2.Color;
				if (!(color.Confirmed != rcc.FromColor))
				{
					continue;
				}
			}
			return false;
		}
		return true;
	}

	/// <summary>
	/// Applies the modifications of this update to the ship that it affects.
	/// </summary>
	public void Apply()
	{
		foreach (RoleMove rm in RolesToMove)
		{
			Role role = Ship.Roles.GetRoleByID(rm.RoleID);
			Ship.Roles.MoveRole(role, rm.ToIndex);
		}
		foreach (RoleInfo ri in RolesToRemove)
		{
			Ship.Roles.RemoveRole(ri.Role.ID);
		}
		foreach (RoleInfo ri2 in RolesToAdd)
		{
			Role role2 = ri2.Role.Clone();
			Ship.Roles.InsertRole(ri2.Index, role2);
			Ship.Crew.RefreshCrewGraphicsWithRole(role2);
			CrewSource.RefreshSourceColorsWithRole(Ship, role2);
		}
		foreach (SourceRoleChange src in SourceRoleChanges)
		{
			PartInfo pi = src.SourcePart;
			Part part = pi.GetPart(Ship);
			CrewSource source = ((part != null) ? CrewSource.GetOnPart(part) : null);
			if (source != null)
			{
				source.RoleID = src.ToRoleID;
			}
			Ship.Metadata.CrewSourceRoles[new PartSaveData(pi)] = src.ToRoleID;
		}
		foreach (SourceTargetChange stc in SourceTargetAdds)
		{
			PartInfo sourcePI = stc.SourcePart;
			Part sourcePart = sourcePI.GetPart(Ship);
			CrewSource source2 = ((sourcePart != null) ? CrewSource.GetOnPart(sourcePart) : null);
			PartInfo targetPI = stc.TargetPart;
			Part targetPart = targetPI.GetPart(Ship);
			if (source2 != null && targetPart != null && targetPart.Rules.CanBeCrewSourceTarget && !source2.IsTargetingPart(targetPart))
			{
				source2.AddPartTarget(targetPart);
			}
			Ship.Metadata.CrewSourceTargets.Add(new PartSaveData(sourcePI), new PartSaveData(targetPI));
		}
		foreach (SourceTargetChange stc2 in SourceTargetRemoves)
		{
			PartInfo sourcePI2 = stc2.SourcePart;
			Part sourcePart2 = sourcePI2.GetPart(Ship);
			CrewSource source3 = ((sourcePart2 != null) ? CrewSource.GetOnPart(sourcePart2) : null);
			PartInfo targetPI2 = stc2.TargetPart;
			Part targetPart2 = targetPI2.GetPart(Ship);
			if (source3 != null && targetPart2 != null && targetPart2.Rules.CanBeCrewSourceTarget && source3.IsTargetingPart(targetPart2))
			{
				source3.RemovePartTarget(targetPart2);
			}
			Ship.Metadata.CrewSourceTargets.Remove(new PartSaveData(sourcePI2), new PartSaveData(targetPI2));
		}
		foreach (RolePriorityChange rpc in PriorityChanges)
		{
			Role role3 = Ship.Roles.GetRoleByID(rpc.RoleID);
			int defaultPriority = Ship.Rules.DefaultPriorities[rpc.PriorityKey];
			if (rpc.ToPriority != defaultPriority)
			{
				role3.Priorities[rpc.PriorityKey] = rpc.ToPriority;
			}
			else
			{
				role3.Priorities.Remove(rpc.PriorityKey);
			}
		}
		foreach (RoleAssignmentPriorityChange rpc2 in AssignmentPriorityChanges)
		{
			Role role4 = Ship.Roles.GetRoleByID(rpc2.RoleID);
			role4.AssignmentPriority = rpc2.ToPriority;
		}
		foreach (RoleToggleChange rtc in AutoFillChanges)
		{
			Role role5 = Ship.Roles.GetRoleByID(rtc.RoleID);
			role5.AutoFillFromLower = rtc.ToToggle;
		}
		if (RolesToRemove.Count > 0)
		{
			Ship.Crew.FixCrewWithNoRoles();
		}
		ApplyOptimistic();
	}

	/// <summary>
	/// Applies the optimistic modifications of this update to the ship that it affects.
	/// </summary>
	public void ApplyOptimistic()
	{
		foreach (RoleNameChange rnc in NameChanges)
		{
			Role role = Ship.Roles.GetRoleByID(rnc.RoleID);
			role.Name = rnc.ToName;
		}
		foreach (RoleColorChange rcc in ColorChanges)
		{
			Role role2 = Ship.Roles.GetRoleByID(rcc.RoleID);
			role2.Color = new MPValue<Color>(rcc.ToColor);
			Ship.Crew.RefreshCrewGraphicsWithRole(role2);
			CrewSource.RefreshSourceColorsWithRole(Ship, role2);
		}
	}

	/// <summary>
	/// Adds the necessary info to add a new role with the specified name and color.
	/// </summary>
	public void AddRole(string name, Color color, Rand rand, int? index = null)
	{
		Role role = new Role(Ship.Roles.GetNewRoleID(rand), name, color);
		RolesToAdd.Add(new RoleInfo(role, index ?? (Ship.Roles.Count - RolesToRemove.Count + RolesToAdd.Count)));
	}

	/// <summary>
	/// Adds the necessary info to add a new role copied from the specified role.
	/// </summary>
	public void AddRole(Role copyFrom, Rand rand, int? index = null)
	{
		Role role = copyFrom.Clone(Ship.Roles.GetNewRoleID(rand));
		RolesToAdd.Add(new RoleInfo(role, index ?? (Ship.Roles.Count - RolesToRemove.Count + RolesToAdd.Count)));
	}

	/// <summary>
	/// Adds the necessary info to add the specified roles to the ship.
	/// </summary>
	/// <param name="replaceExisting">If true, the existing roles will be removed and replaced. Roles with the same name as existing ones will share the same IDs and thus automatically assign crew to those roles.</param>
	public void AddRoles(IEnumerable<Role> copyFrom, Rand rand, bool replaceExisting)
	{
		if (copyFrom == null)
		{
			throw new ArgumentNullException("copyFrom");
		}
		if (replaceExisting)
		{
			for (int i = Ship.Roles.Count - 1; i >= 0; i--)
			{
				RolesToRemove.Add(new RoleInfo(Ship.Roles[i], i));
			}
			{
				foreach (Role item in copyFrom)
				{
					Role role = item;
					Role newRole = role.Clone(_GetRoleID() ?? Ship.Roles.GetNewRoleID(rand));
					RolesToAdd.Add(new RoleInfo(newRole, RolesToAdd.Count));
					for (int j = 0; j < RolesToAdd.Count - 1; j++)
					{
						RoleInfo ri = RolesToAdd[j];
						for (int k = j + 1; k < RolesToAdd.Count; k++)
						{
							RoleInfo rj = RolesToAdd[k];
							if (ri.Role.ID == rj.Role.ID)
							{
								rj.Role = rj.Role.Clone(Ship.Roles.GetNewRoleID(rand));
								RolesToAdd[k] = rj;
								break;
							}
						}
					}
					int? _GetRoleID()
					{
						int nameCount = 0;
						foreach (Role r in copyFrom)
						{
							if (r.Name == role.Name)
							{
								nameCount++;
							}
							if (r == role)
							{
								break;
							}
						}
						foreach (Role r2 in Ship.Roles)
						{
							if (r2.Name == role.Name)
							{
								nameCount--;
								if (nameCount == 0)
								{
									return r2.ID;
								}
							}
						}
						if (replaceExisting)
						{
							return role.ID;
						}
						return null;
					}
				}
				return;
			}
		}
		foreach (Role role2 in copyFrom)
		{
			AddRole(role2, rand);
		}
	}

	/// <summary>
	/// Adds the necessary info to remove the specified role from the ship.
	/// </summary>
	public void RemoveRole(Role role)
	{
		if (role == null)
		{
			throw new ArgumentNullException("role");
		}
		RolesToRemove.Add(new RoleInfo(role.Clone(), Ship.Roles.IndexOf(role)));
		int defaultRoleID = Ship.Roles.First((Role r) => r != role).ID;
		foreach (CrewSource source in CrewSource.GetAllOnShip(Ship))
		{
			if (source.RoleID == role.ID)
			{
				SourceRoleChanges.Add(new SourceRoleChange(source.Part, role.ID, defaultRoleID));
			}
		}
	}

	/// <summary>
	/// Adds the necessary info to move the specified role to a new index.
	/// </summary>
	public void MoveRole(Role role, int newIndex)
	{
		if (role == null)
		{
			throw new ArgumentNullException("role");
		}
		int curIndex = Ship.Roles.IndexOf(role);
		if (curIndex != newIndex)
		{
			RolesToMove.Add(new RoleMove(role.ID, curIndex, newIndex));
		}
	}

	/// <summary>
	/// Adds the necessary info to set the name of the specified role.
	/// </summary>
	public void SetRoleName(Role role, string newName)
	{
		if (role == null)
		{
			throw new ArgumentNullException("role");
		}
		if (newName != role.Name)
		{
			NameChanges.Add(new RoleNameChange(role.ID, role.Name, newName));
		}
	}

	/// <summary>
	/// Adds the necessary info to set the color of the specified role.
	/// </summary>
	public void SetRoleColor(Role role, Color newColor)
	{
		if (role == null)
		{
			throw new ArgumentNullException("role");
		}
		MPValue<Color> color = role.Color;
		if (newColor != color.Confirmed)
		{
			ColorChanges.Add(new RoleColorChange(role.ID, role.Color.Confirmed, newColor));
		}
	}

	/// <summary>
	/// Adds the necessary info to set the specified CrewSource's role.
	/// </summary>
	public void SetCrewSourceRole(CrewSource source, Role role)
	{
		if (source == null)
		{
			throw new ArgumentNullException("source");
		}
		if (role == null)
		{
			throw new ArgumentNullException("role");
		}
		if (role.ID != source.RoleID)
		{
			SourceRoleChanges.Add(new SourceRoleChange(source.Part, source.RoleID, role.ID));
		}
	}

	/// <summary>
	/// Adds the necessary info to add the specified part as a target of the specified crew source.
	/// </summary>
	public void AddTarget(CrewSource source, Part target)
	{
		if (source == null)
		{
			throw new ArgumentNullException("source");
		}
		if (target == null)
		{
			throw new ArgumentNullException("target");
		}
		if (!Ship.Metadata.CrewSourceTargets.Contains(new PartSaveData(source.Part), new PartSaveData(target)))
		{
			SourceTargetAdds.Add(new SourceTargetChange(source.Part, target));
		}
	}

	/// <summary>
	/// Adds the necessary info to remove the specified part as a target of the specified targeter.
	/// This removes both crew source and supplier targets.
	/// </summary>
	public void RemoveTarget(CrewSource source, Part target)
	{
		if (source == null)
		{
			throw new ArgumentNullException("source");
		}
		if (target == null)
		{
			throw new ArgumentNullException("target");
		}
		if (Ship.Metadata.CrewSourceTargets.Contains(new PartSaveData(source.Part), new PartSaveData(target)))
		{
			SourceTargetRemoves.Add(new SourceTargetChange(source.Part, target));
		}
	}

	/// <summary>
	/// Removes all targets from the specified CrewSource.
	/// This clears both crew source and supplier targets.
	/// </summary>
	public void ClearTargets(CrewSource source)
	{
		if (source == null)
		{
			throw new ArgumentNullException("source");
		}
		if (!Ship.Metadata.CrewSourceTargets.TryGetValues(new PartSaveData(source.Part), out IReadOnlyCollection<PartSaveData> targets))
		{
			return;
		}
		foreach (PartSaveData targetPsd in targets)
		{
			SourceTargetRemoves.Add(new SourceTargetChange(new PartInfo(source.Part), new PartInfo(targetPsd, Ship.Rules)));
		}
	}

	/// <summary>
	/// Adds the necessary info to set the priority of a job in the specified role.
	/// </summary>
	public void SetPriority(Role role, PriorityKey priorityKey, int priority)
	{
		if (role == null)
		{
			throw new ArgumentNullException("role");
		}
		if (!role.Priorities.TryGetValue(priorityKey, out var curPriority))
		{
			curPriority = Ship.Rules.DefaultPriorities[priorityKey];
		}
		if (curPriority != priority)
		{
			PriorityChanges.Add(new RolePriorityChange(role.ID, priorityKey, curPriority, priority));
		}
	}

	/// <summary>
	/// Adds the necessary info to set the crew assignment priority for the specified role.
	/// </summary>
	public void SetAssignmentPriority(Role role, int priority)
	{
		if (role == null)
		{
			throw new ArgumentNullException("role");
		}
		if (role.AssignmentPriority != priority)
		{
			AssignmentPriorityChanges.Add(new RoleAssignmentPriorityChange(role.ID, role.AssignmentPriority, priority));
		}
	}

	/// <summary>
	/// Adds the necessary info to set whether the specified role will auto-fill its crew from lower-priority roles.
	/// </summary>
	public void SetAutoFillFromLower(Role role, bool autoFill)
	{
		if (role == null)
		{
			throw new ArgumentNullException("role");
		}
		if (role.AutoFillFromLower != autoFill)
		{
			AutoFillChanges.Add(new RoleToggleChange(role.ID, autoFill));
		}
	}

	/// <summary>
	/// Adds the necessary info to copy the basic role info from one role to another.
	/// </summary>
	public void CopyBasicInfo(Role fromRole, Role toRole)
	{
		if (fromRole == null)
		{
			throw new ArgumentNullException("fromRole");
		}
		if (toRole == null)
		{
			throw new ArgumentNullException("toRole");
		}
		SetRoleName(toRole, fromRole.Name);
		SetAssignmentPriority(toRole, fromRole.AssignmentPriority);
		SetAutoFillFromLower(toRole, fromRole.AutoFillFromLower);
		SetRoleColor(toRole, fromRole.Color.Displayed);
	}

	/// <summary>
	/// Adds the necessary info to copy the priorities from one role to another.
	/// </summary>
	public void CopyPriorities(Role fromRole, Role toRole)
	{
		if (fromRole == null)
		{
			throw new ArgumentNullException("fromRole");
		}
		if (toRole == null)
		{
			throw new ArgumentNullException("toRole");
		}
		foreach (var (key, defaultPriority) in Ship.Rules.DefaultPriorities)
		{
			if (!fromRole.Priorities.TryGetValue(key, out var priority))
			{
				priority = defaultPriority;
			}
			SetPriority(toRole, key, priority);
		}
	}

	/// <summary>
	/// Reverts the priorities of the specified role to their defaults.
	/// </summary>
	public void RevertPrioritiesToDefault(Role role)
	{
		if (role == null)
		{
			throw new ArgumentNullException("role");
		}
		foreach (var (key, defaultPriority) in Ship.Rules.DefaultPriorities)
		{
			SetPriority(role, key, defaultPriority);
		}
	}

	/// <summary>
	/// Returns an unused RoleUpdateInfo, taking one from the unused list or returning a brand new one if there are no unused.
	/// </summary>
	public static RoleUpdateInfo Alloc(Ship ship)
	{
		if (ship == null)
		{
			throw new ArgumentNullException("ship");
		}
		RoleUpdateInfo ret = ObjectPool<RoleUpdateInfo>.Alloc();
		ret.p_ship = ship;
		return ret;
	}

	/// <summary>
	/// Reads a RoleUpdateInfo from the specified GenericSerialReader.
	/// </summary>
	[GenericConstructor]
	public static RoleUpdateInfo ReadFrom(GenericSerialReader reader)
	{
		if (reader == null)
		{
			throw new ArgumentNullException("reader");
		}
		RoleUpdateInfo ret = ObjectPool<RoleUpdateInfo>.Alloc();
		reader.ReadContent(ret);
		return ret;
	}

	/// <summary>
	/// Will be called when this object's reference count becomes zero.
	/// </summary>
	protected override void Destroy()
	{
		Clear();
		p_ship = null;
		ObjectPool<RoleUpdateInfo>.Recycle(this);
	}
}
