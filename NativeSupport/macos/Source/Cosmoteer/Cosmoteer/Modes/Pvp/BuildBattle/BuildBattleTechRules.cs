using System.Collections.Generic;
using Cosmoteer.Data;
using Cosmoteer.Game;
using Cosmoteer.Localization;
using Cosmoteer.Resources;
using Cosmoteer.Ships.Parts;
using Halfling.Graphics;
using Halfling.ObjectText;
using Halfling.PortableHashing;
using Halfling.Serialization;
using Halfling.Serialization.ObjectText;

namespace Cosmoteer.Modes.Pvp.BuildBattle;

/// <summary>
/// Stores rules for a single technology that can be purchased by the player.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[ReflectivePortableHashing(Explicit = true)]
internal class BuildBattleTechRules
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
	public ID<BuildBattleTechRules> ID;

	[Serialize]
	public KeyString NameKey;

	[Serialize]
	public KeyString? DescriptionKey;

	[Serialize(Optional = true)]
	public ISprite? Icon;

	[Serialize(Optional = true)]
	public ISprite? SecondaryIcon;

	[Serialize(Optional = true)]
	[PortableHash]
	public HashSet<ID<BuildBattleTechCategory>>? Category;

	[Serialize(Optional = true)]
	[PortableHash]
	public HashSet<ID<PartRules>>? PartsUnlocked;

	[Serialize(Optional = true)]
	[PortableHash]
	public HashSet<ID<ResourceRules>>? ResourcesUnlocked;

	[Serialize(Optional = true)]
	[PortableHash]
	public HashSet<ToggleChoice>? ToggleChoicesUnlocked;

	[Serialize]
	[PortableHash]
	public int Cost;

	[Serialize]
	[PortableHash]
	public int FundsThresholdBeforeOffered;

	[Serialize(Optional = true)]
	[PortableHash]
	public HashSet<ID<BuildBattleTechRules>>? Prerequisites;
}
