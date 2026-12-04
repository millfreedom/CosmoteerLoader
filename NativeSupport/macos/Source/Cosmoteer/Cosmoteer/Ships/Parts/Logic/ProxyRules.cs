using Cosmoteer.Data;
using Halfling.Geometry;
using Halfling.PortableHashing;
using Halfling.Serialization;
using Halfling.Serialization.Generic;

namespace Cosmoteer.Ships.Parts.Logic;

/// <summary>
/// Rules describing how a ProxyHandler should search for the component to proxy.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[ReflectivePortableHashing(Explicit = true)]
internal class ProxyRules
{
	[ReflectiveSerialization(Explicit = true)]
	[ReflectivePortableHashing(Explicit = true)]
	public class ProxyableComponent
	{
		[Serialize(Optional = true)]
		[PortableHash]
		public RelativePartCriteria? PartCriteria;

		[Serialize]
		[PortableHash]
		public ID<PartComponentRules> ComponentID;
	}

	[Serialize(Optional = true)]
	[PortableHash]
	public IntVector2? PartLocation;

	[PortableHash]
	public ProxyableComponent[] ProxyableComponents;

	[Serialize(Optional = true)]
	[PortableHash]
	public ID<PartComponentRules>? ProxyToggle;

	[Serialize(Optional = true)]
	[PortableHash]
	public bool InvertProxyToggle;

	[GenericConstructor]
	protected ProxyRules(GenericSerialReader reader, ProgressTracker? pt)
	{
		reader.ReflectiveRead(this);
		if (!reader.TryReadFromPath<ProxyableComponent[]>("ProxyableComponents", out ProxyableComponents))
		{
			ProxyableComponents = new ProxyableComponent[1] { reader.Read<ProxyableComponent>() };
		}
	}
}
