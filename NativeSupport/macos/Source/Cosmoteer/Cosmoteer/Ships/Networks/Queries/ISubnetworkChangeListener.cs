using System.Collections.Generic;
using Cosmoteer.Ships.Parts;

namespace Cosmoteer.Ships.Networks.Queries;

internal interface ISubnetworkChangeListener<TPart, TComponent> where TPart : CommonBasePart where TComponent : class, IPartComponent<TPart>
{
	bool PreferRebuild { get; }

	void Rebuild(PartSubnetwork<TPart, TComponent> subnet);

	void Update(IEnumerable<ComponentNode<TPart, TComponent>>? addedNodes, IEnumerable<ComponentNode<TPart, TComponent>>? removedNodes, IDictionary<PartSubnetwork<TPart, TComponent>, bool> subnetAccessChanges);

	void OnNodeRemoved(ComponentNode<TPart, TComponent> node);

	void OnSubnetAdded(PartSubnetwork<TPart, TComponent> subnet);

	void OnSubnetRemoved(PartSubnetwork<TPart, TComponent> subnet);

	void OnCacheResourceOperationStarted(SubnetworkQueryCache<TPart, TComponent> cache);

	void OnCacheResourceOperationEnded(SubnetworkQueryCache<TPart, TComponent> cache);
}
