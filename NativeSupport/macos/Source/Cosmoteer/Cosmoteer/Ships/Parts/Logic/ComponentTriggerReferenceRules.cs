using Cosmoteer.Data;
using Cosmoteer.Ships.Blueprints;
using Halfling.ObjectText;
using Halfling.PortableHashing;
using Halfling.Serialization;
using Halfling.Serialization.ObjectText;

namespace Cosmoteer.Ships.Parts.Logic;

/// <summary>
/// Rules for retrieving a named <see cref="T:Cosmoteer.Ships.Parts.Logic.IComponentTriggerProvider" /> from a part component.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[ReflectivePortableHashing(Explicit = true)]
internal class ComponentTriggerReferenceRules
{
	/// <summary>
	/// The ID of the <see cref="T:Cosmoteer.Ships.Parts.Logic.IPartComponentTrigger" /> to access.
	/// </summary>
	[Serialize]
	[PortableHash]
	public ID<PartComponentRules> ID;

	/// <summary>
	/// The ID of the trigger within the component, or the component's default trigger if null.
	/// </summary>
	[Serialize(Optional = true)]
	[PortableHash]
	public ID<IComponentTriggerProvider>? TriggerID;

	public IComponentTriggerProvider Get(Part part)
	{
		IPartComponentTrigger partComponent = part.GetComponent<IPartComponentTrigger>(ID);
		return partComponent.GetTriggerProvider(TriggerID.GetValueOrDefault());
	}

	public IComponentTriggerProvider Get(BlueprintPart part)
	{
		IPartComponentTrigger partComponent = part.GetComponent<IPartComponentTrigger>(ID);
		return partComponent.GetTriggerProvider(TriggerID.GetValueOrDefault());
	}

	[ObjectTextConstructor]
	public ComponentTriggerReferenceRules(ObjectTextSerializer s, IOTNode node)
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
