using System;
using System.Collections.Generic;
using Cosmoteer.Data;
using Cosmoteer.Ships.Parts;
using Cosmoteer.Ships.Parts.Logic;

namespace Cosmoteer.Ships.Networks.Queries;

internal class SubnetworkTriggerQueryResult<TPart, TComponent> : BaseSubnetworkQueryResult<TPart, TComponent, IPartNetworkTrigger, NetworkTriggerData, IPartNetworkTrigger>, ISubnetworkTriggerQueryResult, IPartNetworkTrigger, IPartComponentTrigger, IComponentTriggerProvider, IPartNetworkSearchable<IPartNetworkTrigger>, IPartNetworkFilterable where TPart : CommonBasePart where TComponent : class, IPartComponent<TPart>
{
	public PartNetworkTriggerQuery Query { get; }

	public IEnumerable<ID<PartNetworkCategory>>? Categories => Query.Filter.Categories;

	public event EventHandler<TriggerEventArgs>? Triggered;

	public SubnetworkTriggerQueryResult(PartNetworkTriggerQuery query)
	{
		Query = query;
	}

	protected override void OnClearingForRebuild()
	{
		foreach (NetworkTriggerData datum in _data)
		{
			datum.DataSource.Triggered -= OnDataSourceTriggered;
		}
	}

	protected override void OnModificationsFinished()
	{
	}

	protected override IPartNetworkTrigger GetDataSource(PartSubnetwork<TPart, TComponent> subnet)
	{
		return subnet.Queries.QueryTriggers(Query);
	}

	protected override NetworkTriggerData OnAddition(IPartNetworkTrigger component)
	{
		component.Triggered += OnDataSourceTriggered;
		return new NetworkTriggerData(component);
	}

	protected override void OnRemoval(IPartNetworkTrigger dataSource, in NetworkTriggerData data)
	{
		dataSource.Triggered -= OnDataSourceTriggered;
	}

	protected override bool MatchesCriteria(IPartNetworkTrigger component)
	{
		return Query.Filter.IsMatch(component);
	}

	private void OnDataSourceTriggered(object? sender, TriggerEventArgs e)
	{
		Triggered?.Invoke(this, e);
	}
}
