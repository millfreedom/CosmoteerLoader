using System;
using Cosmoteer.Data;
using Cosmoteer.Game.Multiplayer;
using Cosmoteer.Resources;
using Cosmoteer.Ships.Commands;
using Cosmoteer.Ships.Resources;
using Halfling.Serialization;
using Halfling.Serialization.Generic;

namespace Cosmoteer.Ships.Crew.Jobs;

/// <summary>
/// The derived type of <see cref="T:Cosmoteer.Ships.Crew.Jobs.ResourceTransferJob" /> that obsolete jobs should deserialize for save-game compatibility.
/// </summary>
[SerialDerivedType(TypeName = "FireExtinguishJob")]
internal class DeserializeAsNullJob : ResourceTransferJob
{
	public DeserializeAsNullJob(IResourceSource? source, IResourceSink sink, ID<ResourceRules> resourceType, MPValue<int> resourcesRequested, float dist, CommandID? manualID = null, bool isSticky = false, TradeType tradeType = TradeType.None, int pricePerResource = 0, bool autoCancel = false)
		: base(source, sink, resourceType, resourcesRequested, dist, manualID, isSticky, tradeType, pricePerResource, autoCancel)
	{
		throw new NotSupportedException("Manual construction of DeserializeAsNullJob is not supported.");
	}

	[GenericConstructor]
	protected static DeserializeAsNullJob Deserialize(GenericSerialReader reader)
	{
		throw new DeserializeAsNullException();
	}
}
