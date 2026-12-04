using Cosmoteer.Data;
using Cosmoteer.Game;
using Halfling.Graphics;
using Halfling.PortableHashing;
using Halfling.Serialization;

namespace Cosmoteer.Ships.Parts.UI;

/// <summary>
/// Stores rules for a part UI color picker component.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[SerialDerivedType(TypeName = "UIColor")]
[ReflectivePortableHashing(Explicit = true)]
internal class PartUIColorRules : OperationalPartComponentRules
{
	[Serialize]
	public ID<PartColorGuiRules> ColorID;

	[Serialize(Optional = true)]
	public Color Default = Color.White;

	[Serialize(Optional = true)]
	[PortableHash]
	public bool RememberValue = true;

	[Serialize(Optional = true)]
	[PortableHash]
	public bool RequiresCommand = true;

	[Serialize(Optional = true)]
	[PortableHash]
	public bool AlwaysAllowInBuildMode = true;

	/// <summary>
	/// Creates a new component using these rules.
	/// Can return null if no component should be created.
	/// </summary>
	public override PartComponent CreateComponent()
	{
		return new PartUIColor(this);
	}
}
