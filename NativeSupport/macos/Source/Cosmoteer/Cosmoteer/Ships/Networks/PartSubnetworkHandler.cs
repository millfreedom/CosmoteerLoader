using System.Collections.Generic;
using System.Diagnostics;
using Cosmoteer.Game.Multiplayer;
using Cosmoteer.Ships.Parts;
using Halfling.Pooling;

namespace Cosmoteer.Ships.Networks;

internal class PartSubnetworkHandler<TPart, TComponent> where TPart : CommonBasePart where TComponent : class, IPartComponent<TPart>
{
	private readonly List<PartSubnetwork<TPart, TComponent>> _subnetworks = new List<PartSubnetwork<TPart, TComponent>>();

	public IShipPartNetworkManager<TPart, TComponent> ShipNetwork { get; }

	public PartSubnetworkHandler(IShipPartNetworkManager<TPart, TComponent> shipNetwork)
	{
		ShipNetwork = shipNetwork;
		ShipNetwork.NetworkChanged += OnShipNetworkChanged;
	}

	public void GetIntegrityHash(IntegrityHash iHash)
	{
		_subnetworks.Count.GetIntegrityHash(iHash);
		foreach (PartSubnetwork<TPart, TComponent> subnetwork in _subnetworks)
		{
			subnetwork.MemberCount.GetIntegrityHash(iHash);
			subnetwork.AccessibleSubnetworks.Count.GetIntegrityHash(iHash);
		}
	}

	private void OnShipNetworkChanged(object? sender, NetworkChangedArgs<TPart, TComponent> e)
	{
		for (int i = 0; i < _subnetworks.Count; i++)
		{
			_subnetworks[i].OnNetworkChanged(e);
		}
		EnsureSubnetworksForAllNodes();
		RemoveEmptySubnetworks();
	}

	private void RemoveEmptySubnetworks()
	{
		for (int i = _subnetworks.Count - 1; i >= 0; i--)
		{
			PartSubnetwork<TPart, TComponent> subnetwork = _subnetworks[i];
			if (subnetwork.MemberCount == 0)
			{
				_subnetworks.RemoveAt(i);
			}
		}
	}

	private void EnsureSubnetworksForAllNodes()
	{
		foreach (ComponentNode<TPart, TComponent> node in ShipNetwork.ComponentNodes)
		{
			if (node.Subnetwork == null)
			{
				_CreateSubnetwork(node);
			}
		}
		void _CreateSubnetwork(ComponentNode<TPart, TComponent> origin)
		{
			PartSubnetwork<TPart, TComponent> subnet = new PartSubnetwork<TPart, TComponent>(this);
			subnet.PopulateFrom(origin);
			_subnetworks.Add(subnet);
		}
	}

	[Conditional("DEBUG")]
	private void CheckIntegrity()
	{
		using TempHashSet<PartSubnetwork<TPart, TComponent>> subnets = TempHashSet<PartSubnetwork<TPart, TComponent>>.Alloc();
		foreach (ComponentNode<TPart, TComponent> node in ShipNetwork.ComponentNodes)
		{
			subnets.Add(node.Subnetwork);
		}
		foreach (PartSubnetwork<TPart, TComponent> subnet in _subnetworks)
		{
			foreach (ComponentNode<TPart, TComponent> node2 in subnet)
			{
			}
		}
	}
}
