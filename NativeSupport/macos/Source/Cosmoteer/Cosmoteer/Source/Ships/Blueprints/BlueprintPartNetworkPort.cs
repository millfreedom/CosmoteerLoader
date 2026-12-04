using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using Cosmoteer.Ships;
using Cosmoteer.Ships.Blueprints;
using Cosmoteer.Ships.Networks;
using Cosmoteer.Ships.Parts.Logic;
using Halfling.Events;
using Halfling.Geometry;
using Halfling.Graphics;

namespace Cosmoteer.Source.Ships.Blueprints;

internal class BlueprintPartNetworkPort : BaseBlueprintPartNetworkPort, IPartComponentToggle, IComponentToggleProvider, IPartNetworkDebugDrawable
{
	private IRoutedPartNetworkPort<BlueprintPart, BlueprintPartComponent>? _connectedPort;

	private NetworkRoute<BlueprintPart, BlueprintPartComponent>? _connectedEdge;

	public new PartNetworkPortRules Rules
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return Unsafe.As<PartNetworkPortRules>(base.Rules);
		}
	}

	public bool IsToggleOn
	{
		get;
		private set
		{
			if (value != field)
			{
				field = value;
				ToggleChanged?.Invoke(this, EventArgs.Empty);
			}
		}
	}

	bool IComponentToggleProvider.IsToggleOnAnticipated => IsToggleOn;

	public event EventHandler<EventArgs>? ToggleChanged;

	public BlueprintPartNetworkPort(PartNetworkPortRules rules)
		: base(rules)
	{
	}

	public override bool CanSupportNewConnection(bool blueprintPartsOnly)
	{
		return _connectedPort == null;
	}

	public override bool IsConnectedTo(BaseBlueprintPartNetworkPort other)
	{
		return _connectedPort == other;
	}

	public override bool ShouldConnect(IntRect receiverArea, IRoutedPartNetworkPort<BlueprintPart, BlueprintPartComponent> otherPort, IntRect otherReceiverArea)
	{
		if (!IsActive || _connectedPort != null || !Rules.HasCompatibleTypes(otherPort.Rules) || !_IsConnectionPermittedByRoutes())
		{
			return false;
		}
		receiverArea.Location += GetShipRelativePortDirection().ToVector();
		return receiverArea.IntersectsWith(in otherReceiverArea);
		bool _IsConnectionPermittedByRoutes()
		{
			return Rules.BlueprintConnectionMode switch
			{
				BlueprintPortConnectionMode.Hypothetical => (Rules.RouteSource.HasValue && otherPort.Rules.RouteEndpoint.HasValue) || (otherPort.Rules.RouteSource.HasValue && Rules.RouteEndpoint.HasValue) || (Rules.BlueprintRouteSource.HasValue && otherPort.Rules.BlueprintRouteEndpoint.HasValue) || (otherPort.Rules.BlueprintRouteSource.HasValue && Rules.BlueprintRouteEndpoint.HasValue), 
				BlueprintPortConnectionMode.RequireRoutes => CanRouteToEndpoint(otherPort) || CanRouteFromSource(otherPort), 
				BlueprintPortConnectionMode.Always => true, 
				_ => throw new InvalidEnumArgumentException(), 
			};
		}
	}

	public override void Connect(IRoutedPartNetworkPort<BlueprintPart, BlueprintPartComponent> otherPort, IntRect receiverArea, IntRect otherReceiverArea)
	{
		_connectedPort = otherPort;
		if (CanRouteToEndpoint(otherPort))
		{
			RouteSource.NetworkNodeChanged += OnRouteNodesChanged;
			otherPort.RouteEndpoint.NetworkNodeChanged += OnRouteNodesChanged;
			if (RouteSource.NetworkNode != null && otherPort.RouteEndpoint.NetworkNode != null)
			{
				_connectedEdge = new NetworkRoute<BlueprintPart, BlueprintPartComponent>(RouteSource.NetworkNode, otherPort.RouteEndpoint.NetworkNode, null);
				Ship.BlueprintPartNetworks.RegisterDirectRoute(_connectedEdge);
			}
		}
		IsToggleOn = true;
	}

	public override void OnDisconnect(IRoutedPartNetworkPort<BlueprintPart, BlueprintPartComponent> otherPort)
	{
		HandleDisconnect();
	}

	public override IEnumerable<PortRectPair> GetPortRects()
	{
		GetPortCells(out var receiverCell, out var searchCell);
		yield return new PortRectPair(new IntRect(in receiverCell, in IntVector2.One), new IntRect(in searchCell, in IntVector2.One), IsDuplicateReceiver: false);
	}

	public override BaseBlueprintPartNetworkPort? GetConnectedPort(IntVector2 receiverCell, IntVector2 otherCell)
	{
		return _connectedPort as BaseBlueprintPartNetworkPort;
	}

	public override void OnDeregistering(Ship ship)
	{
		if (_connectedPort != null)
		{
			_connectedPort.OnDisconnect(this);
			HandleDisconnect();
		}
	}

	private void HandleDisconnect()
	{
		if (CanRouteToEndpoint(_connectedPort))
		{
			RouteSource.NetworkNodeChanged -= OnRouteNodesChanged;
			_connectedPort.RouteEndpoint.NetworkNodeChanged -= OnRouteNodesChanged;
		}
		if (_connectedEdge != null)
		{
			Ship?.BlueprintPartNetworks.DeregisterDirectRoute(_connectedEdge);
		}
		_connectedPort = null;
		_connectedEdge = null;
		IsToggleOn = false;
	}

	private void OnRouteNodesChanged(object? sender, ValueChangedEventArgs<ComponentNode<BlueprintPart, BlueprintPartComponent>?> e)
	{
		_connectedEdge = null;
		if (RouteSource.NetworkNode != null && _connectedPort.RouteEndpoint.NetworkNode != null)
		{
			_connectedEdge = new NetworkRoute<BlueprintPart, BlueprintPartComponent>(RouteSource.NetworkNode, _connectedPort.RouteEndpoint.NetworkNode, null);
			Ship.BlueprintPartNetworks.RegisterDirectRoute(_connectedEdge);
		}
	}

	private bool CanRouteToEndpoint(IRoutedPartNetworkPort<BlueprintPart, BlueprintPartComponent> otherPort)
	{
		if (RouteSource != null)
		{
			return otherPort.RouteEndpoint != null;
		}
		return false;
	}

	private bool CanRouteFromSource(IRoutedPartNetworkPort<BlueprintPart, BlueprintPartComponent> otherPort)
	{
		if (RouteEndpoint != null)
		{
			return otherPort.RouteSource != null;
		}
		return false;
	}

	private OrthogonalRotation GetShipRelativePortDirection()
	{
		return Rules.Direction.GetShipRelative(Part.Rotation, Part.FlipX);
	}

	private void GetPortCells(out IntVector2 receiverCell, out IntVector2 searchCell)
	{
		receiverCell = Part.Rules.GetShipRelativeCell(Rules.Location, Part.Location, Part.Rotation, Part.FlipX);
		searchCell = receiverCell + GetShipRelativePortDirection().ToVector();
	}

	ComponentDrawData IPartNetworkDebugDrawable.GetDebugDrawData()
	{
		Vector2 cell = Part.Rules.GetShipRelativeCell(Rules.Location, Part.Location, Part.Rotation, Part.FlipX);
		Vector2 direction = GetShipRelativePortDirection().ToVector();
		Vector2 edgeCenter = cell + new Vector2(0.5f) + direction * 0.5f;
		Vector2 rectInnerEdge = edgeCenter - direction * 0.1f;
		RotRect rect = Ship.TransformShapeToWorld(RotRect.FromSegment(new Segment(in edgeCenter, in rectInnerEdge), 0f, 0.25f));
		return new ComponentDrawData(new (RotRect, Color)[1] { (rect, (_connectedPort != null) ? Color.Cyan : Color.Blue) })
		{
			ConnectionsRect = rect
		};
	}
}
