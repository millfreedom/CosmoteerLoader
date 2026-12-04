using Cosmoteer.Data;
using Cosmoteer.Ships.Blueprints;
using Halfling.ObjectText;
using Halfling.PortableHashing;
using Halfling.Serialization;
using Halfling.Serialization.ObjectText;

namespace Cosmoteer.Ships.Parts.Logic;

/// <summary>
/// Rules for retrieving a named <see cref="T:Cosmoteer.Ships.Parts.Logic.IComponentValueProvider" /> from a part component.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[ReflectivePortableHashing(Explicit = true)]
internal class ComponentValueReferenceRules
{
	private static readonly ID<float> s_defaultID = new ID<float>("Default");

	/// <summary>
	/// The ID of the <see cref="T:Cosmoteer.Ships.Parts.Logic.IPartComponentValue" /> to access.
	/// </summary>
	[Serialize]
	[PortableHash]
	public ID<PartComponentRules> ID;

	/// <summary>
	/// The ID of the value within the component, or the component's default value if null.
	/// </summary>
	[Serialize(Optional = true)]
	[PortableHash]
	public ID<float>? ValueID;

	public IComponentValueProvider Get(Part part)
	{
		IPartComponentValue partComponent = part.GetComponent<IPartComponentValue>(ID);
		if (ValueID.HasValue && !(ValueID == s_defaultID))
		{
			return partComponent.GetValueProvider(ValueID.Value);
		}
		return partComponent;
	}

	public IComponentValueProvider Get(BlueprintPart part)
	{
		IPartComponentValue partComponent = part.GetComponent<IPartComponentValue>(ID);
		if (ValueID.HasValue && !(ValueID == s_defaultID))
		{
			return partComponent.GetValueProvider(ValueID.Value);
		}
		return partComponent;
	}

	[ObjectTextConstructor]
	public ComponentValueReferenceRules(ObjectTextSerializer s, IOTNode node)
	{
		if ((node is OTFieldNode || node is OTReferenceNode) ? true : false)
		{
			ID = s.Read<ID<PartComponentRules>>(node);
		}
		else
		{
			s.ReflectiveRead(node, this);
		}
	}
}
