using Cosmoteer.Data;
using Cosmoteer.Ships.Blueprints;
using Halfling.ObjectText;
using Halfling.PortableHashing;
using Halfling.Serialization;
using Halfling.Serialization.ObjectText;

namespace Cosmoteer.Ships.Parts.Logic;

/// <summary>
/// Rules for retrieving a named <see cref="T:Cosmoteer.Ships.Parts.Logic.IComponentToggleProvider" /> from a part component.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[ReflectivePortableHashing(Explicit = true)]
internal class ComponentToggleReferenceRules
{
	public static readonly ID<IComponentToggleProvider> DefaultID = new ID<IComponentToggleProvider>("Default");

	/// <summary>
	/// The ID of the <see cref="T:Cosmoteer.Ships.Parts.Logic.IPartComponentToggle" /> to access.
	/// </summary>
	[Serialize]
	[PortableHash]
	public ID<PartComponentRules> ID;

	/// <summary>
	/// The ID of the toggle within the component, or the component's default toggle if null.
	/// </summary>
	[Serialize(Optional = true)]
	[PortableHash]
	public ID<IComponentToggleProvider>? ToggleID;

	public IComponentToggleProvider Get(Part part)
	{
		IPartComponentToggle partComponent = part.GetComponent<IPartComponentToggle>(ID);
		if (ToggleID.HasValue && !(ToggleID == DefaultID))
		{
			return partComponent.GetToggleProvider(ToggleID.Value);
		}
		return partComponent;
	}

	public IComponentToggleProvider Get(BlueprintPart part)
	{
		IPartComponentToggle partComponent = part.GetComponent<IPartComponentToggle>(ID);
		if (ToggleID.HasValue && !(ToggleID == DefaultID))
		{
			return partComponent.GetToggleProvider(ToggleID.Value);
		}
		return partComponent;
	}

	[ObjectTextConstructor]
	public ComponentToggleReferenceRules(ObjectTextSerializer s, IOTNode node)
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
