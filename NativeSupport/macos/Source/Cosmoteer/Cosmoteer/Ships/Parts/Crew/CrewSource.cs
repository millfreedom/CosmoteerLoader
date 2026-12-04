using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Runtime.CompilerServices;
using Cosmoteer.Crew;
using Cosmoteer.Ships.Blueprints;
using Cosmoteer.Ships.Parts.Graphics;
using Cosmoteer.Ships.Roles;
using Halfling;
using Halfling.Collections;
using Halfling.Geometry;
using Halfling.Graphics;
using Halfling.Pooling;
using Halfling.Serialization;
using Halfling.Serialization.Generic;

namespace Cosmoteer.Ships.Parts.Crew;

/// <summary>
/// A part sub-component that provides a source of crew.
/// </summary>
internal class CrewSource : PartComponent, IPartComponentColor
{
	/// <summary>
	/// Contains members of crew that should only be called by CrewSource.
	/// </summary>
	public interface ICrewSoulMembers
	{
		/// <summary>
		/// Sets this crew's current CrewSource.
		/// </summary>
		CrewSource? CrewSource { set; }

		/// <summary>
		/// Sets this crew's current crew source location.
		/// </summary>
		IntVector2 CrewSourceLoc { set; }
	}

	private static readonly ConditionalWeakTable<Ship, List<CrewSource>> s_shipSources = new ConditionalWeakTable<Ship, List<CrewSource>>();

	private static readonly ConditionalWeakTable<Part, CrewSource> s_partSources = new ConditionalWeakTable<Part, CrewSource>();

	private static readonly ConditionalWeakTable<Part, List<CrewSource>> s_targetedParts = new ConditionalWeakTable<Part, List<CrewSource>>();

	private static readonly List<CrewSource> s_emptyList = new List<CrewSource>();

	private readonly List<CrewSoul> _assignedCrew = new List<CrewSoul>();

	private HashSet<Part>? _targetedParts;

	private EventHandler<EventArgs>? e_colorChanged;

	/// <summary>
	/// Gets the rules for this crew source component.
	/// </summary>
	public new CrewSourceRules Rules
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return Unsafe.As<CrewSourceRules>(base.Rules);
		}
	}

	/// <summary>
	/// Gets the crew that have been assigned to this CrewSource.
	/// </summary>
	public ReadOnlyCollection<CrewSoul> AssignedCrew { get; }

	/// <summary>
	/// Gets the unused crew assignment capacity.
	/// </summary>
	public int RemainingCapacity => Rules.Crew - _assignedCrew.Count;

	/// <summary>
	/// Gets the total crew capacity.
	/// </summary>
	public int TotalCapacity => Rules.Crew;

	/// <summary>
	/// Gets or sets the ID of the role that crew assigned to this CrewSource use.
	/// </summary>
	[Serialize(Optional = true)]
	public int RoleID
	{
		get;
		set
		{
			if (value == field)
			{
				return;
			}
			field = value;
			foreach (CrewSoul c in _assignedCrew)
			{
				c.RoleID = value;
			}
			e_colorChanged?.Invoke(this, EventArgs.Empty);
		}
	}

	/// <summary>
	/// Gets the role to which this source and its crew are currently assigned.
	/// </summary>
	public Role Role => Ship.Roles.GetRoleByID(RoleID) ?? Ship.Roles.DefaultRole;

	/// <summary>
	/// Gets whether this component has state that should be saved and loaded.
	/// </summary>
	public override bool HasSaveState => true;

	/// <summary>
	/// Gets the current color.
	/// </summary>
	Color IPartComponentColor.Color
	{
		get
		{
			Role.Color.Displayed.ToHSVA(out var h, out var s, out var v, out var a);
			s = Mathx.Lerp(Rules.ColorSRange, s);
			v = Mathx.Lerp(Rules.ColorVRange, v);
			return Color.FromHSVA(h, s, v, a);
		}
	}

	/// <summary>
	/// Gets a collection containing the parts that this CrewSource is currently targeting.
	/// This may be null if it is not targeting any parts.
	/// </summary>
	public IReadOnlyCollection<Part>? TargetedParts => _targetedParts;

	/// <summary>
	/// Invoked when the Color property changes.
	/// </summary>
	event EventHandler<EventArgs> IPartComponentColor.ColorChanged
	{
		add
		{
			e_colorChanged = (EventHandler<EventArgs>)Delegate.Combine(e_colorChanged, value);
		}
		remove
		{
			e_colorChanged = (EventHandler<EventArgs>)Delegate.Remove(e_colorChanged, value);
		}
	}

	/// <summary>
	/// Creates a new CrewSource component.
	/// </summary>
	public CrewSource(CrewSourceRules rules)
		: base(rules)
	{
		AssignedCrew = _assignedCrew.AsReadOnly();
	}

	/// <summary>
	/// Assigns the specified crew to this source.
	/// </summary>
	public void AssignCrew(CrewSoul c)
	{
		if (c == null)
		{
			throw new ArgumentNullException("c");
		}
		if (RemainingCapacity <= 0)
		{
			throw new InvalidOperationException("Got assigned a crew but had no remaining capacity.");
		}
		_assignedCrew.Add(c);
		((ICrewSoulMembers)c).CrewSourceLoc = Part.Location;
		((ICrewSoulMembers)c).CrewSource = this;
		c.RoleID = RoleID;
	}

	/// <summary>
	/// Unassigns the specified crew from this source.
	/// </summary>
	public void UnassignCrew(CrewSoul c)
	{
		if (c == null)
		{
			throw new ArgumentNullException("c");
		}
		if (!_assignedCrew.Remove(c))
		{
			throw new InvalidOperationException("The specified crew was not assigned to this CrewSource.");
		}
		((ICrewSoulMembers)c).CrewSource = null;
	}

	/// <summary>
	/// Returns the location at which a specified crew should idle.
	/// </summary>
	public Vector2 GetIdleLocation()
	{
		Rect rect = ((!Rules.IdleRect.HasValue) ? ((Rect)Part.PhysicalRect).Inflate(-0.25f, -0.25f) : Rules.PartRules.GetShipRelativeRect(Rules.IdleRect.Value, Part.Location, Part.Rotation, Part.FlipX));
		return Rand.PointInside(rect);
	}

	/// <summary>
	/// Adds the specified part as a target of this CrewSource.
	/// </summary>
	public void AddPartTarget(Part part)
	{
		if (part == null)
		{
			throw new ArgumentNullException("part");
		}
		if (_targetedParts == null)
		{
			_targetedParts = new HashSet<Part>();
		}
		if (!_targetedParts.Add(part))
		{
			throw new InvalidOperationException("The specified part was already targeted.");
		}
		List<CrewSource> targetedParts = s_targetedParts.GetValue(part, (Part _) => new List<CrewSource>());
		targetedParts.Add(this);
	}

	/// <summary>
	/// Removes the specified part as a target of this CrewSource.
	/// </summary>
	public void RemovePartTarget(Part part)
	{
		if (part == null)
		{
			throw new ArgumentNullException("part");
		}
		if (_targetedParts == null || !_targetedParts.Remove(part))
		{
			throw new InvalidOperationException("The specified part was not being targeted.");
		}
		if (_targetedParts.Count == 0)
		{
			_targetedParts = null;
		}
		if (!s_targetedParts.TryGetValue(part, out List<CrewSource> list))
		{
			throw new InvalidOperationException("Internal error.");
		}
		list.Remove(this);
		if (list.Count == 0)
		{
			s_targetedParts.Remove(part);
		}
	}

	/// <summary>
	/// Returns whether the specified part is being targeted by this CrewSource.
	/// </summary>
	public bool IsTargetingPart(Part part)
	{
		if (_targetedParts != null)
		{
			return _targetedParts.Contains(part);
		}
		return false;
	}

	/// <summary>
	/// Writes the state of this PartComponent to the specified GenericSerialWriter.
	/// </summary>
	public override void WriteTo(GenericSerialWriter writer)
	{
		base.WriteTo(writer);
		writer.WriteToPath("AssignedCrew", new List<CrewSoul>(_assignedCrew));
	}

	/// <summary>
	/// Reads the state of this PartComponent from the specified GenericSerialReader.
	/// </summary>
	public override void ReadFrom(GenericSerialReader reader)
	{
		base.ReadFrom(reader);
		List<CrewSoul> assignedCrew = reader.ReadFromPath<List<CrewSoul>>("AssignedCrew");
		foreach (CrewSoul c in assignedCrew)
		{
			AssignCrew(c);
		}
	}

	/// <summary>
	/// Returns all of the CrewSource components attached to the specified ship.
	/// </summary>
	public static IReadOnlyList<CrewSource> GetAllOnShip(Ship ship)
	{
		if (ship == null)
		{
			throw new ArgumentNullException("ship");
		}
		if (s_shipSources.TryGetValue(ship, out List<CrewSource> sources))
		{
			return sources;
		}
		return s_emptyList;
	}

	/// <summary>
	/// Returns the CrewSource component attached to the specified part, or null if it has no CrewSource component.
	/// </summary>
	public static CrewSource? GetOnPart(Part part)
	{
		if (part == null)
		{
			throw new ArgumentNullException("part");
		}
		if (s_partSources.TryGetValue(part, out CrewSource source))
		{
			return source;
		}
		return null;
	}

	/// <summary>
	/// Refreshes the colors of all CrewSource components on the specified ship with the specified role.
	/// </summary>
	public static void RefreshSourceColorsWithRole(Ship ship, Role role)
	{
		if (ship == null)
		{
			throw new ArgumentNullException("ship");
		}
		if (role == null)
		{
			throw new ArgumentNullException("role");
		}
		foreach (CrewSource source in GetAllOnShip(ship))
		{
			if (source.Role == role)
			{
				source.e_colorChanged?.Invoke(source, EventArgs.Empty);
			}
		}
	}

	/// <summary>
	/// Returns whether the specified part is being targeted by a CrewSource.
	/// </summary>
	public static bool IsPartTargeted(Part part)
	{
		if (part == null)
		{
			throw new ArgumentNullException("part");
		}
		if (s_targetedParts.TryGetValue(part, out List<CrewSource> list))
		{
			return list.Count > 0;
		}
		return false;
	}

	/// <summary>
	/// Returns all of the CrewSource components that are targeting the specified part.
	/// </summary>
	public static IEnumerable<CrewSource> GetPartTargeters(Part part)
	{
		if (part == null)
		{
			throw new ArgumentNullException("part");
		}
		if (s_targetedParts.TryGetValue(part, out List<CrewSource> list))
		{
			return list;
		}
		return Enumerable.Empty<CrewSource>();
	}

	/// <summary>
	/// Removes the specified part as a target from any CrewSource components that are targeting it.
	/// </summary>
	public static void RemoveTargetPartFromAllSources(Part part)
	{
		if (part == null)
		{
			throw new ArgumentNullException("part");
		}
		if (!s_targetedParts.TryGetValue(part, out List<CrewSource> list))
		{
			return;
		}
		using TempList<CrewSource> sources = TempList<CrewSource>.Alloc(list);
		foreach (CrewSource source in sources)
		{
			source.RemovePartTarget(part);
		}
	}

	/// <summary>
	/// Called when this component is added to a part.
	/// </summary>
	protected sealed override void OnAddedToPart(Part part)
	{
		s_partSources.Add(part, this);
	}

	/// <summary>
	/// Called when this component is removed from its part.
	/// </summary>
	protected sealed override void OnRemovedFromPart(Part part)
	{
		if (!s_partSources.Remove(part))
		{
			throw new InvalidOperationException("Was not associated with a part.");
		}
	}

	/// <summary>
	/// Called when this component's part has been added to a ship.
	/// </summary>
	protected sealed override void OnPartAttached()
	{
		PartSaveData psd = new PartSaveData(Part);
		if (Ship.Metadata.CrewSourceRoles.TryGetValue(psd, out var roleID) && Ship.Roles.GetRoleByID(roleID) != null)
		{
			RoleID = roleID;
		}
		else
		{
			if (Ship.Roles.GetRoleByID(RoleID) == null)
			{
				RoleID = Ship.Roles.DefaultRole.ID;
			}
			Ship.Metadata.CrewSourceRoles[psd] = RoleID;
		}
		if (Ship.Metadata.CrewSourceTargets.TryGetValues(psd, out IReadOnlyCollection<PartSaveData> targetPsds))
		{
			foreach (PartSaveData targetPsd in targetPsds)
			{
				Part targetPart = Ship.Parts.GetExactPart(targetPsd);
				if (targetPart != null && targetPart.Rules.CanBeCrewSourceTarget)
				{
					AddPartTarget(targetPart);
				}
			}
		}
		List<CrewSource> sources = s_shipSources.GetValue(Ship, (Ship _) => new List<CrewSource>());
		sources.Add(this);
	}

	/// <summary>
	/// Called when this component's part is about to be detached from its ship.
	/// </summary>
	protected sealed override void OnPartDetaching()
	{
		for (int i = 0; i < _assignedCrew.Count; i++)
		{
			((ICrewSoulMembers)_assignedCrew[i]).CrewSource = null;
		}
		_assignedCrew.Clear();
		while (true)
		{
			HashSet<Part> targetedParts = _targetedParts;
			if (targetedParts == null || targetedParts.Count <= 0)
			{
				break;
			}
			RemovePartTarget(_targetedParts.GetAnyItem());
		}
		if (!s_shipSources.TryGetValue(Ship, out List<CrewSource> sources) || !sources.Remove(this))
		{
			throw new InvalidOperationException("Wasn't associated with a ship.");
		}
	}
}
