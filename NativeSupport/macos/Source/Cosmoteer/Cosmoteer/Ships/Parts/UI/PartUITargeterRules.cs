using System.Collections.Generic;
using Cosmoteer.Data;
using Cosmoteer.Game;
using Halfling.PortableHashing;
using Halfling.Serialization;
using Halfling.Serialization.Generic;

namespace Cosmoteer.Ships.Parts.UI;

/// <summary>
/// Stores rules for a part UI targeter component.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[SerialDerivedType(TypeName = "UITargeter")]
[ReflectivePortableHashing(Explicit = true)]
internal class PartUITargeterRules : OperationalPartComponentRules
{
	[Serialize]
	[PortableHash]
	public ID<PartTargeterGuiRules> TargeterID;

	[PortableHash]
	public readonly List<ID<PartComponentRules>> Weapons = new List<ID<PartComponentRules>>();

	[Serialize(Optional = true)]
	[PortableHash]
	public bool RequiresCommand = true;

	[GenericConstructor]
	public PartUITargeterRules(GenericSerialReader reader)
	{
		reader.ReflectiveRead(this);
		if (reader.TryReadFromPath<ID<PartComponentRules>>("Weapon", out var weapon))
		{
			Weapons.Add(weapon);
		}
		if (reader.TryReadFromPath<ID<PartComponentRules>[]>("Weapons", out var weapons))
		{
			Weapons.AddRange(weapons);
		}
		if (Weapons.Count == 0)
		{
			throw new DeserializeException("UITargeter must specify at least one weapon.");
		}
	}

	/// <summary>
	/// Creates a new component using these rules.
	/// Can return null if no component should be created.
	/// </summary>
	public override PartComponent CreateComponent()
	{
		return new PartUITargeter(this);
	}
}
