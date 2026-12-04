using Cosmoteer.Data;
using Halfling;
using Halfling.ObjectText;
using Halfling.PortableHashing;
using Halfling.Serialization;
using Halfling.Serialization.ObjectText;

namespace Cosmoteer.Ships.Parts.Graphics;

/// <summary>
/// Stores rules for a part's resource sprites.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[SerialDerivedType(TypeName = "ResourceSprites")]
[ReflectivePortableHashing(Explicit = true)]
internal class PartResourceSpritesRules : BasePartValueSpritesRules
{
	[Serialize]
	public ID<PartComponentRules> ResourceStorage;

	[ObjectTextConstructor]
	private PartResourceSpritesRules(ObjectTextSerializer s, IOTNode node)
	{
		s.ReflectiveRead(node, this);
		if (!s.HasPath(node, "Range"))
		{
			int min = s.ReadOptionalFromPath(node, "RangeLow", 0);
			int max = s.ReadOptionalFromPath(node, "RangeHigh", 0);
			Range = new Range<float>(min, max);
		}
	}

	/// <summary>
	/// Creates a new component using these rules.
	/// Can return null if no component should be created.
	/// </summary>
	public override PartComponent CreateComponent()
	{
		return new PartResourceSprites(this);
	}
}
