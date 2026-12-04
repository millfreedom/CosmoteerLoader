using System;
using System.Collections.Generic;
using System.Diagnostics;
using Cosmoteer.Data;
using Cosmoteer.Ships.Parts;
using Cosmoteer.Ships.Parts.Logic;

namespace Cosmoteer.Ships.Networks.Queries;

internal class SubnetworkToggleQueryResult<TPart, TComponent> : BaseSubnetworkQueryResult<TPart, TComponent, IPartNetworkToggle, NetworkToggleData, IPartNetworkToggle>, ISubnetworkToggleQueryResult, IPartNetworkToggle, IPartComponentToggle, IComponentToggleProvider, IPartNetworkSearchable<IPartNetworkToggle>, IPartNetworkFilterable where TPart : CommonBasePart where TComponent : class, IPartComponent<TPart>
{
	private abstract class BaseToggleModeHandle(SubnetworkToggleQueryResult<TPart, TComponent> queryResult) : IPartNetworkToggle, IPartComponentToggle, IComponentToggleProvider, IPartNetworkSearchable<IPartNetworkToggle>, IPartNetworkFilterable
	{
		protected readonly SubnetworkToggleQueryResult<TPart, TComponent> _queryResult = queryResult;

		public bool IsToggleOn { get; private set; }

		public bool IsToggleOnAnticipated => IsToggleOn;

		IEnumerable<ID<PartNetworkCategory>> IPartNetworkFilterable.Categories
		{
			get
			{
				throw new NotSupportedException();
			}
		}

		public event EventHandler<EventArgs>? ToggleChanged;

		public abstract void NotifyTogglesChanged();

		protected void SetToggle(bool state)
		{
			if (IsToggleOn != state)
			{
				IsToggleOn = state;
				ToggleChanged?.Invoke(this, EventArgs.Empty);
			}
		}
	}

	private sealed class AllToggleModeHandle : BaseToggleModeHandle
	{
		public AllToggleModeHandle(SubnetworkToggleQueryResult<TPart, TComponent> queryResult)
			: base(queryResult)
		{
			NotifyTogglesChanged();
		}

		public override void NotifyTogglesChanged()
		{
			SetToggle(_queryResult.ToggledOnToggles == _queryResult.TotalToggles);
		}
	}

	private sealed class AnyToggleModeHandle : BaseToggleModeHandle
	{
		public AnyToggleModeHandle(SubnetworkToggleQueryResult<TPart, TComponent> queryResult)
			: base(queryResult)
		{
			NotifyTogglesChanged();
		}

		public override void NotifyTogglesChanged()
		{
			SetToggle(_queryResult.ToggledOnToggles >= 1);
		}
	}

	private sealed class OneToggleModeHandle : BaseToggleModeHandle
	{
		public OneToggleModeHandle(SubnetworkToggleQueryResult<TPart, TComponent> queryResult)
			: base(queryResult)
		{
			NotifyTogglesChanged();
		}

		public override void NotifyTogglesChanged()
		{
			SetToggle(_queryResult.ToggledOnToggles == 1);
		}
	}

	private sealed class NoneToggleModeHandle : BaseToggleModeHandle
	{
		public NoneToggleModeHandle(SubnetworkToggleQueryResult<TPart, TComponent> queryResult)
			: base(queryResult)
		{
			NotifyTogglesChanged();
		}

		public override void NotifyTogglesChanged()
		{
			SetToggle(_queryResult.ToggledOnToggles == 0);
		}
	}

	private readonly SubnetworkQueryCache<TPart, TComponent> _cache;

	private bool _invokeOnOperationEnd;

	private AllToggleModeHandle? _toggleHandleAll;

	private AnyToggleModeHandle? _toggleHandleAny;

	private OneToggleModeHandle? _toggleHandleOne;

	private NoneToggleModeHandle? _toggleHandleNone;

	public PartNetworkToggleQuery Query { get; }

	public int ToggledOnToggles { get; private set; }

	public int TotalToggles { get; private set; }

	public IEnumerable<ID<PartNetworkCategory>>? Categories => Query.Filter.Categories;

	bool IComponentToggleProvider.IsToggleOn
	{
		get
		{
			throw new NotSupportedException();
		}
	}

	bool IComponentToggleProvider.IsToggleOnAnticipated
	{
		get
		{
			throw new NotSupportedException();
		}
	}

	public event EventHandler<EventArgs>? ToggleCountsChanged;

	event EventHandler<EventArgs>? IComponentToggleProvider.ToggleChanged
	{
		add
		{
			throw new NotSupportedException();
		}
		remove
		{
			throw new NotSupportedException();
		}
	}

	public SubnetworkToggleQueryResult(SubnetworkQueryCache<TPart, TComponent> cache, PartNetworkToggleQuery query)
	{
		Query = query;
		_cache = cache;
	}

	public override void OnCacheResourceOperationEnded(SubnetworkQueryCache<TPart, TComponent> cache)
	{
		if (_invokeOnOperationEnd)
		{
			_invokeOnOperationEnd = false;
			NotifyHandlersOfChanges();
		}
	}

	public IPartNetworkToggle GetToggleModeHandle(MultiToggleMode mode)
	{
		return mode switch
		{
			MultiToggleMode.All => (IPartNetworkToggle)(_toggleHandleAll ?? (_toggleHandleAll = new AllToggleModeHandle(this))), 
			MultiToggleMode.Any => _toggleHandleAny ?? (_toggleHandleAny = new AnyToggleModeHandle(this)), 
			MultiToggleMode.One => _toggleHandleOne ?? (_toggleHandleOne = new OneToggleModeHandle(this)), 
			MultiToggleMode.None => _toggleHandleNone ?? (_toggleHandleNone = new NoneToggleModeHandle(this)), 
			_ => throw new ArgumentOutOfRangeException("mode", mode, null), 
		};
	}

	protected override void OnClearingForRebuild()
	{
		foreach (NetworkToggleData datum in _data)
		{
			datum.DataSource.ToggleCountsChanged -= OnToggleCountsChanged;
		}
		TotalToggles = 0;
		ToggledOnToggles = 0;
	}

	protected override void OnModificationsFinished()
	{
		NotifyHandlersOfChanges();
	}

	protected override IPartNetworkToggle GetDataSource(PartSubnetwork<TPart, TComponent> subnet)
	{
		return subnet.Queries.QueryToggles(Query);
	}

	protected override NetworkToggleData OnAddition(IPartNetworkToggle component)
	{
		component.ToggleCountsChanged += OnToggleCountsChanged;
		TotalToggles += component.TotalToggles;
		ToggledOnToggles += component.ToggledOnToggles;
		return new NetworkToggleData(component, component.TotalToggles, component.ToggledOnToggles);
	}

	protected override void OnRemoval(IPartNetworkToggle component, in NetworkToggleData data)
	{
		component.ToggleCountsChanged -= OnToggleCountsChanged;
		TotalToggles -= component.TotalToggles;
		ToggledOnToggles -= component.ToggledOnToggles;
	}

	protected override bool MatchesCriteria(IPartNetworkToggle component)
	{
		return Query.Filter.IsMatch(component);
	}

	private void OnToggleCountsChanged(object? sender, EventArgs _)
	{
		if (!(sender is IPartNetworkToggle toggle))
		{
			throw new UnreachableException();
		}
		UpdateDataFor(toggle);
		if (_cache.ResourceOperationOngoing)
		{
			_invokeOnOperationEnd = true;
		}
		else
		{
			NotifyHandlersOfChanges();
		}
	}

	private void UpdateDataFor(IPartNetworkToggle toggle)
	{
		int index = _dataIndices[toggle];
		NetworkToggleData oldData = _data[index];
		_data[index] = _data[index] with
		{
			TotalToggles = toggle.TotalToggles,
			ToggledOnToggles = toggle.ToggledOnToggles
		};
		int totalDelta = toggle.TotalToggles - oldData.TotalToggles;
		TotalToggles += totalDelta;
		int toggledOnDelta = toggle.ToggledOnToggles - oldData.ToggledOnToggles;
		ToggledOnToggles += toggledOnDelta;
	}

	private void NotifyHandlersOfChanges()
	{
		_toggleHandleAll?.NotifyTogglesChanged();
		_toggleHandleAny?.NotifyTogglesChanged();
		_toggleHandleOne?.NotifyTogglesChanged();
		_toggleHandleNone?.NotifyTogglesChanged();
		ToggleCountsChanged?.Invoke(this, EventArgs.Empty);
	}
}
