using System;
using Cosmoteer.Ships.Parts;

namespace Cosmoteer.Ships.Networks;

internal class SubnetworkChangedArgs<TPart, TComponent>(PartSubnetwork<TPart, TComponent>? oldSubnetwork) : EventArgs where TPart : CommonBasePart where TComponent : class, IPartComponent<TPart>
{
	public PartSubnetwork<TPart, TComponent>? OldSubnetwork { get; } = oldSubnetwork;
}
