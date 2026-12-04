using Cosmoteer.Data;
using Halfling.PortableHashing;
using Halfling.Serialization;

namespace Cosmoteer.Ships.Parts.Resources;

/// <summary>
/// Stores rules for an inline resource converter component.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[SerialDerivedType(TypeName = "InlineResourceConverter")]
[ReflectivePortableHashing(Explicit = true)]
internal class InlineResourceConverterRules : BaseResourceStorageRules
{
	[Serialize]
	[PortableHash]
	public ID<PartComponentRules> FromStorage;

	[Serialize(Optional = true)]
	[PortableHash]
	public int FromQuantity = 1;

	[Serialize(Optional = true)]
	[PortableHash]
	public int ToQuantity = 1;

	/// <summary>
	/// Creates a new component using these rules.
	/// Can return null if no component should be created.
	/// </summary>
	public override PartComponent CreateComponent()
	{
		return new InlineResourceConverter(this);
	}
}
