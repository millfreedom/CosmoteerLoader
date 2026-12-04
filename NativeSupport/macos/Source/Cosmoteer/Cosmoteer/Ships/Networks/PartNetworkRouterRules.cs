using System.Collections.Generic;
using Cosmoteer.Data;
using Cosmoteer.Ships.Blueprints;
using Cosmoteer.Ships.Parts;
using Halfling;
using Halfling.PortableHashing;
using Halfling.Serialization;
using Halfling.Serialization.Generic;

namespace Cosmoteer.Ships.Networks;

/// <summary>
/// Rules for <see cref="T:Cosmoteer.Ships.Networks.PartNetworkRouter" /> components.
/// <para /> (<inheritdoc cref="T:Cosmoteer.Ships.Networks.PartNetworkRouter" />)
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[ReflectivePortableHashing(Explicit = true)]
[SerialDerivedType(TypeName = "NetworkRouter")]
internal class PartNetworkRouterRules : OperationalPartComponentRules
{
	[SerialBaseType(Explicit = true, TypeFieldName = "Type", ValueFieldName = "")]
	public interface IRouteGenerator
	{
		IEnumerable<PartNetworkRouteRules> Routes { get; }
	}

	[ReflectiveSerialization(Explicit = true)]
	[ReflectivePortableHashing(Explicit = true)]
	[SerialDerivedType(TypeName = "Simple")]
	public class SimpleRouteGenerator : IRouteGenerator
	{
		[Serialize]
		[PortableHash]
		public PartNetworkRouteRules[] Routes;

		IEnumerable<PartNetworkRouteRules> IRouteGenerator.Routes => Routes;
	}

	[ReflectiveSerialization(Explicit = true)]
	[ReflectivePortableHashing(Explicit = true)]
	[SerialDerivedType(TypeName = "Bidirectional")]
	public class BidirectionalRouteGenerator : IRouteGenerator
	{
		[Serialize]
		public (ID<PartComponentRules> A, ID<PartComponentRules> B, float Cost)[] Routes;

		[PortableHash]
		public readonly PartNetworkRouteRules[] BuiltRoutes;

		IEnumerable<PartNetworkRouteRules> IRouteGenerator.Routes => BuiltRoutes;

		[GenericConstructor]
		public BidirectionalRouteGenerator(GenericSerialReader reader)
		{
			reader.ReflectiveRead(this);
			BuiltRoutes = new PartNetworkRouteRules[Routes.Length * 2];
			for (int i = 0; i < Routes.Length; i++)
			{
				(ID<PartComponentRules>, ID<PartComponentRules>, float) route = Routes[i];
				int builtIndex = i * 2;
				BuiltRoutes[builtIndex] = new PartNetworkRouteRules(route.Item1, route.Item2, route.Item3);
				BuiltRoutes[builtIndex + 1] = new PartNetworkRouteRules(route.Item2, route.Item1, route.Item3);
			}
		}
	}

	[ReflectiveSerialization(Explicit = true)]
	[ReflectivePortableHashing(Explicit = true)]
	[SerialDerivedType(TypeName = "Omni")]
	public class OmniRouteGenerator : IRouteGenerator
	{
		[Serialize]
		public ID<PartComponentRules>[] ComponentIDs;

		[Serialize(Optional = true)]
		[PortableHash]
		public float Cost;

		[PortableHash]
		public readonly List<PartNetworkRouteRules> BuiltRoutes;

		IEnumerable<PartNetworkRouteRules> IRouteGenerator.Routes => BuiltRoutes;

		[GenericConstructor]
		public OmniRouteGenerator(GenericSerialReader reader)
		{
			reader.ReflectiveRead(this);
			BuiltRoutes = new List<PartNetworkRouteRules>((int)Mathx.Pow(ComponentIDs.Length, 2f));
			for (int i = 0; i < ComponentIDs.Length; i++)
			{
				ID<PartComponentRules> firstID = ComponentIDs[i];
				for (int j = i + 1; j < ComponentIDs.Length; j++)
				{
					ID<PartComponentRules> secondID = ComponentIDs[j];
					BuiltRoutes.Add(new PartNetworkRouteRules(firstID, secondID, Cost));
					BuiltRoutes.Add(new PartNetworkRouteRules(secondID, firstID, Cost));
				}
			}
		}
	}

	[Serialize]
	[PortableHash]
	public IRouteGenerator[] RouteGenerators;

	[Serialize(Optional = true)]
	[PortableHash]
	public bool IncludeInPhysical = true;

	[Serialize(Optional = true)]
	[PortableHash]
	public BlueprintInclusionMode IncludeInBlueprints;

	public override bool HasPhysicalComponent => IncludeInPhysical;

	public override bool HasBlueprintComponent => IncludeInBlueprints != BlueprintInclusionMode.None;

	public override bool IncludeInLightweightBlueprintUpdates => IncludeInBlueprints == BlueprintInclusionMode.All;

	public override PartComponent CreateComponent()
	{
		return new PartNetworkRouter(this);
	}

	public override BlueprintPartComponent CreateBlueprintComponent()
	{
		return new BlueprintPartNetworkRouter(this);
	}

	public IEnumerable<PartNetworkRouteRules> GetAllRoutes()
	{
		IRouteGenerator[] routeGenerators = RouteGenerators;
		foreach (IRouteGenerator generator in routeGenerators)
		{
			foreach (PartNetworkRouteRules route in generator.Routes)
			{
				yield return route;
			}
		}
	}
}
