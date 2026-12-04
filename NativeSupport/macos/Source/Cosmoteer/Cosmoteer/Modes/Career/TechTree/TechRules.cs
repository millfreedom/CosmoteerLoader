using System.Collections.Generic;
using Cosmoteer.Data;
using Cosmoteer.Game;
using Cosmoteer.Game.Gui.Build;
using Cosmoteer.Localization;
using Cosmoteer.Ships.Doors;
using Cosmoteer.Ships.Parts;
using Halfling.Graphics;
using Halfling.ObjectText;
using Halfling.PortableHashing;
using Halfling.Serialization;
using Halfling.Serialization.Generic;
using Halfling.Serialization.ObjectText;

namespace Cosmoteer.Modes.Career.TechTree;

/// <summary>
/// Stores rules for a single technology that can be purchased by the player.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[ReflectivePortableHashing(Explicit = true)]
internal class TechRules
{
	/// <summary>
	/// Stores data for a specific unlockable toggle choice.
	/// </summary>
	public record ToggleChoice
	{
		[Serialize]
		public ID<PartToggleGuiRules> ToggleID;

		[Serialize]
		public int Mode;

		[Serialize(Optional = true)]
		public ID<PartRules>? PartID;

		public ToggleChoice(ID<PartToggleGuiRules> toggle, int mode, ID<PartRules>? partID = null)
		{
			ToggleID = toggle;
			Mode = mode;
			PartID = partID;
		}

		[ObjectTextConstructor]
		public ToggleChoice(ObjectTextSerializer s, IOTNode node)
		{
			if (node is OTListNode { Count: 2 } l)
			{
				ToggleID = s.ReadFromPath<ID<PartToggleGuiRules>>(l, "0");
				Mode = s.ReadFromPath<int>(l, "1");
			}
			else
			{
				s.ReflectiveRead(node, this);
			}
		}
	}

	[Serialize]
	[PortableHash]
	public ID<TechRules> ID;

	[Serialize(Optional = true)]
	[PortableHash]
	public ID<TechRules>[]? OtherIDs;

	[Serialize(Optional = true)]
	public ID<TechCategory>[]? Categories;

	[Serialize]
	public KeyString NameKey;

	[Serialize]
	public KeyString? DescriptionKey;

	[Serialize(Optional = true)]
	public ISprite? Icon;

	[Serialize(Optional = true)]
	public ISprite? SecondaryIcon;

	public List<ID<EditorGroupRules>> EditorGroups;

	[Serialize(Optional = true)]
	[PortableHash]
	public HashSet<ID<PartRules>>? PartsUnlocked;

	[Serialize(Optional = true)]
	[PortableHash]
	public HashSet<ID<DoorRules>>? DoorsUnlocked;

	[Serialize(Optional = true)]
	[PortableHash]
	public HashSet<ToggleChoice>? ToggleChoicesUnlocked;

	[Serialize(Optional = true)]
	[PortableHash]
	public HashSet<ID<TechRules>>? UpgradedFrom;

	[Serialize]
	[PortableHash]
	public int Cost;

	[Serialize(Optional = true)]
	[PortableHash]
	public HashSet<ID<TechRules>>? Prerequisites;

	public bool NotInDemo => false;

	[GenericConstructor]
	public TechRules(GenericSerialReader reader, ProgressTracker? pt)
	{
		reader.ReflectiveRead(this, forceNoOption: false, pt);
		EditorGroups = new List<ID<EditorGroupRules>>();
		if (reader.TryReadFromPath<ID<EditorGroupRules>>("EditorGroup", out var editorGroup))
		{
			EditorGroups.Add(editorGroup);
		}
		else
		{
			EditorGroups.AddRange(reader.ReadFromPath<ID<EditorGroupRules>[]>("EditorGroups"));
		}
	}

	/// <summary>
	/// Returns all of the IDs by which this part can be referenced.
	/// </summary>
	public IEnumerable<ID<TechRules>> GetAllIDs()
	{
		yield return ID;
		if (OtherIDs != null)
		{
			ID<TechRules>[] otherIDs = OtherIDs;
			for (int i = 0; i < otherIDs.Length; i++)
			{
				yield return otherIDs[i];
			}
		}
	}

	/// <summary>
	/// Returns whether the specified ID can be used for this part.
	/// </summary>
	public bool MatchesID(ID<TechRules> id)
	{
		if (ID == id)
		{
			return true;
		}
		if (OtherIDs != null)
		{
			ID<TechRules>[] otherIDs = OtherIDs;
			foreach (ID<TechRules> other in otherIDs)
			{
				if (other == id)
				{
					return true;
				}
			}
		}
		return false;
	}
}
