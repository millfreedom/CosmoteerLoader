using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using Cosmoteer.Data;
using Cosmoteer.Game;
using Cosmoteer.Ships;
using Cosmoteer.Ships.Blueprints;
using Cosmoteer.Ships.Networks;
using Cosmoteer.Ships.Parts;
using Cosmoteer.Ships.Parts.Logic;
using Halfling.Geometry;
using Halfling.Scene2D;

namespace Cosmoteer.Source.Ships.Blueprints;

internal abstract class BaseBlueprintPartNetworkPort : BlueprintPartComponent, IRoutedPartNetworkPort<BlueprintPart, BlueprintPartComponent>, IPartNetworkPort<BlueprintPart, BlueprintPartComponent, IRoutedPartNetworkPort<BlueprintPart, BlueprintPartComponent>>, IPartComponent<BlueprintPart>
{
	private IBlueprintComponentToggle? _rulesOperationalToggle;

	private IComponentToggleProvider? _componentOperationalToggle;

	public new BasePartNetworkPortRules Rules
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return Unsafe.As<BasePartNetworkPortRules>(base.Rules);
		}
	}

	IRoutedPartNetworkPortRules IRoutedPartNetworkPort<BlueprintPart, BlueprintPartComponent>.Rules => Rules;

	public bool IsActive { get; private set; }

	public IPartNetworkNodeProvider<BlueprintPart, BlueprintPartComponent>? RouteEndpoint { get; private set; }

	public IPartNetworkNodeProvider<BlueprintPart, BlueprintPartComponent>? RouteSource { get; private set; }

	protected BaseBlueprintPartNetworkPort(BasePartNetworkPortRules rules)
		: base(rules)
	{
	}

	public abstract BaseBlueprintPartNetworkPort? GetConnectedPort(IntVector2 receiverCell, IntVector2 otherCell);

	/// <inheritdoc cref="M:Cosmoteer.Ships.Networks.BasePartNetworkPort.GetPortRects" />
	public abstract IEnumerable<PortRectPair> GetPortRects();

	/// <inheritdoc cref="M:Cosmoteer.Ships.Networks.BasePartNetworkPort.CanSupportNewConnection(System.Boolean)" />
	public abstract bool CanSupportNewConnection(bool blueprintPartsOnly);

	/// <summary>
	/// Returns whether this port is connected to another <see cref="T:Cosmoteer.Source.Ships.Blueprints.BaseBlueprintPartNetworkPort" />.
	/// </summary>
	public abstract bool IsConnectedTo(BaseBlueprintPartNetworkPort other);

	/// <summary>
	/// Returns whether the port 'agrees' to a connection with another <see cref="T:Cosmoteer.Source.Ships.Blueprints.BaseBlueprintPartNetworkPort" />.
	/// </summary>
	public abstract bool ShouldConnect(IntRect receiverArea, IRoutedPartNetworkPort<BlueprintPart, BlueprintPartComponent> otherPort, IntRect otherReceiverArea);

	/// <inheritdoc cref="M:Cosmoteer.Ships.Networks.BasePartNetworkPort.Connect(Cosmoteer.Ships.Networks.IRoutedPartNetworkPort{Cosmoteer.Ships.Parts.Part,Cosmoteer.Ships.Parts.PartComponent},Halfling.Geometry.IntRect,Halfling.Geometry.IntRect)" />
	public abstract void Connect(IRoutedPartNetworkPort<BlueprintPart, BlueprintPartComponent> otherPort, IntRect receiverArea, IntRect otherReceiverArea);

	/// <inheritdoc cref="M:Cosmoteer.Ships.Networks.BasePartNetworkPort.OnDisconnect(Cosmoteer.Ships.Networks.IRoutedPartNetworkPort{Cosmoteer.Ships.Parts.Part,Cosmoteer.Ships.Parts.PartComponent})" />
	public abstract void OnDisconnect(IRoutedPartNetworkPort<BlueprintPart, BlueprintPartComponent> otherPort);

	public abstract void OnDeregistering(Ship ship);

	public bool IncludeInBlueprintOverlay(Func<ID<PartToggleGuiRules>, int?> getToggleMode)
	{
		if (_componentOperationalToggle != null)
		{
			return IsActive;
		}
		if (_rulesOperationalToggle == null)
		{
			return true;
		}
		return _rulesOperationalToggle.IsBlueprintToggleOn(Part.Rules, getToggleMode);
	}

	protected override void OnAddedToPart(BlueprintPart part)
	{
		_GetOperationalToggle();
		ID<PartComponentRules>? blueprintRouteEndpoint = Rules.BlueprintRouteEndpoint;
		if (blueprintRouteEndpoint.HasValue)
		{
			ID<PartComponentRules> endpointID = blueprintRouteEndpoint.GetValueOrDefault();
			RouteEndpoint = Part.GetComponent<IPartNetworkNodeProvider<BlueprintPart, BlueprintPartComponent>>(endpointID);
		}
		blueprintRouteEndpoint = Rules.BlueprintRouteSource;
		if (blueprintRouteEndpoint.HasValue)
		{
			ID<PartComponentRules> routeSourceID = blueprintRouteEndpoint.GetValueOrDefault();
			RouteSource = Part.GetComponent<IPartNetworkNodeProvider<BlueprintPart, BlueprintPartComponent>>(routeSourceID);
		}
		void _GetOperationalToggle()
		{
			ID<PartComponentRules>? blueprintOperationalToggle = Rules.BlueprintOperationalToggle;
			if (blueprintOperationalToggle.HasValue)
			{
				ID<PartComponentRules> toggleID = blueprintOperationalToggle.GetValueOrDefault();
				if (part.TryGetComponent<IComponentToggleProvider>(toggleID, out _componentOperationalToggle))
				{
					_componentOperationalToggle.ToggleChanged += OnOperationalToggleChanged;
					SetOperational(_componentOperationalToggle.IsToggleOn);
				}
				else
				{
					_rulesOperationalToggle = Rules.GetBlueprintOperationalToggle();
				}
			}
		}
	}

	protected override void OnRemovedFromPart(BlueprintPart part)
	{
		_rulesOperationalToggle = null;
		if (_componentOperationalToggle != null)
		{
			_componentOperationalToggle.ToggleChanged -= OnOperationalToggleChanged;
			_componentOperationalToggle = null;
		}
	}

	private void OnOperationalToggleChanged(object? sender, EventArgs e)
	{
		SetOperational(_componentOperationalToggle.IsToggleOn);
	}

	protected override void OnPartAttached()
	{
		if (_rulesOperationalToggle != null)
		{
			Ship.Parts.RegisterUpdateCallback(1, OnUpdate);
			UpdateOperational();
		}
		else if (_componentOperationalToggle != null)
		{
			SetOperational(_componentOperationalToggle.IsToggleOn);
		}
		else
		{
			SetOperational(isOperational: true);
		}
	}

	protected override void OnPartDetaching()
	{
		if (_rulesOperationalToggle != null)
		{
			Ship.Parts.UnregisterUpdateCallback(1, OnUpdate);
		}
		SetOperational(isOperational: false);
	}

	private void OnUpdate(SceneRoot root)
	{
		UpdateOperational();
	}

	private void UpdateOperational()
	{
		SetOperational(_rulesOperationalToggle.IsBlueprintToggleOn(Part.Rules, GetToggleMode));
	}

	private void SetOperational(bool isOperational)
	{
		if (isOperational != IsActive)
		{
			IsActive = isOperational;
			if (IsActive)
			{
				Ship.BlueprintPartNetworks.RequestPortRegistration(this);
				return;
			}
			Ship.BlueprintPartNetworks.BeginBatchOperation();
			Ship.BlueprintPartNetworks.RequestPortDeregistration(this);
			Ship.BlueprintPartNetworks.EndBatchOperation();
		}
	}

	private int? GetToggleMode(ID<PartToggleGuiRules> id)
	{
		(PartSaveData, ID<PartToggleGuiRules>) key = (new PartSaveData(Part), id);
		return Ship.BlueprintParts.GetToggleModeOverride?.Invoke(Ship, Part, id) ?? Ship.Metadata.PartUIToggleStates.Get(key, blueprintMode: true) ?? Part.Rules.UIToggleComponentsByID[id].Default;
	}
}
