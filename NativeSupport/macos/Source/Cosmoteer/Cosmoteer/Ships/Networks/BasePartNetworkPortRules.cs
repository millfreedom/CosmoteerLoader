using System;
using System.Collections.Generic;
using Cosmoteer.Data;
using Cosmoteer.Game;
using Cosmoteer.Ships.Blueprints.Graphics;
using Cosmoteer.Ships.Parts;
using Cosmoteer.Ships.Parts.Logic;
using Halfling.Geometry;
using Halfling.PortableHashing;
using Halfling.Serialization;
using Halfling.Serialization.Generic;

namespace Cosmoteer.Ships.Networks;

/// <summary>
/// Base rules class for <see cref="T:Cosmoteer.Ships.Networks.BasePartNetworkPort" /> components.
/// <para /> (<inheritdoc cref="T:Cosmoteer.Ships.Networks.BasePartNetworkPort" />)
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[ReflectivePortableHashing(Explicit = true)]
internal abstract class BasePartNetworkPortRules : OperationalPartComponentRules, IRoutedPartNetworkPortRules, IPartNetworkPortRules
{
	/// <summary>
	/// The ID of the blueprint component to use for the blueprint port's operational checks, if any.
	/// </summary>
	[Serialize(Optional = true)]
	[PortableHash]
	public ID<PartComponentRules>? BlueprintOperationalToggle;

	/// <summary>
	/// The mode used to determine the validity of a connection between two blueprint ports.
	/// </summary>
	[Serialize(Optional = true)]
	[PortableHash]
	public BlueprintPortConnectionMode BlueprintConnectionMode;

	[Serialize(Optional = true, ReadContentOnly = true)]
	public PartNetworkPortOverlayOptions Overlay = new PartNetworkPortOverlayOptions();

	/// <summary>
	/// The <see cref="T:Cosmoteer.Ships.Networks.IPartNetworkRegistrable`2" /> component ID that inbound routes should connect to. If null, inbound routes will not be created.
	/// </summary>
	[Serialize(Optional = true)]
	[PortableHash]
	public ID<PartComponentRules>? RouteEndpoint { get; protected set; }

	/// <summary>
	/// The <see cref="T:Cosmoteer.Ships.Networks.IPartNetworkRegistrable`2" /> component ID that outbound routes should connect from. If null, outbound routes will not be created.
	/// </summary>
	[Serialize(Optional = true)]
	[PortableHash]
	public ID<PartComponentRules>? RouteSource { get; protected set; }

	/// <summary>
	/// The <see cref="T:Cosmoteer.Ships.Networks.IPartNetworkRegistrable`2" /> component ID that inbound blueprint routes should connect to.
	/// If null, inbound blueprint routes will not be created.
	/// </summary>
	[Serialize(Optional = true)]
	[PortableHash]
	public ID<PartComponentRules>? BlueprintRouteEndpoint { get; protected set; }

	/// <summary>
	/// The <see cref="T:Cosmoteer.Ships.Networks.IPartNetworkRegistrable`2" /> component ID that outbound blueprint routes should connect from.
	/// If null, outbound blueprint routes will not be created.
	/// </summary>
	[Serialize(Optional = true)]
	[PortableHash]
	public ID<PartComponentRules>? BlueprintRouteSource { get; protected set; }

	/// <summary>
	/// The port types that the port fulfills, and, if <see cref="P:Cosmoteer.Ships.Networks.BasePartNetworkPortRules.CompatibleTypes" /> is unset, the port types that the port accepts.
	/// </summary>
	[Serialize]
	[PortableHash]
	public ID<PortType>[] Types { get; set; }

	/// <summary>
	/// The port types that the port will accept connections with.
	/// </summary>
	[Serialize(Optional = true)]
	[PortableHash]
	public ID<PortType>[]? CompatibleTypes { get; set; }

	/// <summary>
	/// The port types that the port will refuse connections with, even if they are otherwise compatible.
	/// </summary>
	[Serialize(Optional = true)]
	[PortableHash]
	public ID<PortType>[]? IncompatibleTypes { get; set; }

	static BasePartNetworkPortRules()
	{
		BlueprintOverlayManager.RegisterOverlay(2000, () => new NetworkPortBlueprintOverlayRenderer());
	}

	[GenericConstructor]
	protected BasePartNetworkPortRules(GenericSerialReader reader)
	{
		reader.ReflectiveRead(this);
		if (!RouteEndpoint.HasValue && !RouteSource.HasValue)
		{
			throw new DeserializeException("At least one of RouteEndpoint and RouteSource must be set.");
		}
	}

	public bool IsCompatibleWith(IPartNetworkPortRules other)
	{
		return this.HasCompatibleTypes(other);
	}

	public abstract IEnumerable<(IntVector2 receiver, IntVector2 other)> GetPartCells();

	public bool IncludeInBlueprintOverlay(Func<ID<PartToggleGuiRules>, int?> getToggleMode)
	{
		return GetBlueprintOperationalToggle()?.IsBlueprintToggleOn(PartRules, getToggleMode) ?? true;
	}

	public IBlueprintComponentToggle? GetBlueprintOperationalToggle()
	{
		ID<PartComponentRules>? blueprintOperationalToggle = BlueprintOperationalToggle;
		if (!blueprintOperationalToggle.HasValue)
		{
			return null;
		}
		PartComponentRules toggleRules = PartRules.ComponentsByID[BlueprintOperationalToggle.Value];
		if (!(toggleRules is IBlueprintComponentToggle blueprintToggle))
		{
			throw new InvalidOperationException($"Component {BlueprintOperationalToggle.Value} does not support blueprint mode.");
		}
		return blueprintToggle;
	}
}
