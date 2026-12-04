using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using Cosmoteer.Ships.Parts;
using Cosmoteer.Ships.Parts.Logic;
using Halfling.Events;
using Halfling.Geometry;
using Halfling.Graphics;

namespace Cosmoteer.Ships.Networks;

/// <summary>
/// A part component that provides a single inter-part route for part-networks.
/// </summary>
internal class PartNetworkPort : BasePartNetworkPort, IPartNetworkDebugDrawable, IPartComponentToggle, IComponentToggleProvider
{
	private IRoutedPartNetworkPort<Part, PartComponent>? _connectedPort;

	private NetworkRoute<Part, PartComponent>? _connectedEdge;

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

	public PartNetworkPort(PartNetworkPortRules rules)
		: base(rules)
	{
	}

	public override bool CanSupportNewConnection(bool blueprintPartsOnly)
	{
		if (_connectedPort != null)
		{
			return (_connectedPort.Part.MatchingBlueprintPart == null) & blueprintPartsOnly;
		}
		return true;
	}

	public override bool ShouldConnect(IntRect receiverArea, IRoutedPartNetworkPort<Part, PartComponent> otherPort, IntRect otherReceiverArea)
	{
		if (_connectedPort != null || !Rules.HasCompatibleTypes(otherPort.Rules) || (!CanRouteToEndpoint(otherPort) && !CanRouteFromSource(otherPort)))
		{
			return false;
		}
		receiverArea.Location += GetShipRelativePortDirection().ToVector();
		return receiverArea.IntersectsWith(in otherReceiverArea);
	}

	public override void Connect(IRoutedPartNetworkPort<Part, PartComponent> otherPort, IntRect receiverArea, IntRect otherReceiverArea)
	{
		_connectedPort = otherPort;
		if (CanRouteToEndpoint(otherPort))
		{
			RouteSource.NetworkNodeChanged += OnRouteNodesChanged;
			otherPort.RouteEndpoint.NetworkNodeChanged += OnRouteNodesChanged;
			if (RouteSource.NetworkNode != null && otherPort.RouteEndpoint.NetworkNode != null)
			{
				_connectedEdge = new NetworkRoute<Part, PartComponent>(RouteSource.NetworkNode, otherPort.RouteEndpoint.NetworkNode, null);
				Ship.PartNetworks.RegisterDirectRoute(_connectedEdge);
			}
		}
		IsToggleOn = true;
	}

	private void OnRouteNodesChanged(object? sender, ValueChangedEventArgs<ComponentNode<Part, PartComponent>?> e)
	{
		if (_connectedEdge != null)
		{
			Ship?.PartNetworks.DeregisterDirectRoute(_connectedEdge);
			_connectedEdge = null;
		}
		if (RouteSource.NetworkNode != null && _connectedPort.RouteEndpoint.NetworkNode != null)
		{
			_connectedEdge = new NetworkRoute<Part, PartComponent>(RouteSource.NetworkNode, _connectedPort.RouteEndpoint.NetworkNode, null);
			Ship.PartNetworks.RegisterDirectRoute(_connectedEdge);
		}
	}

	public override void OnDisconnect(IRoutedPartNetworkPort<Part, PartComponent> otherPort)
	{
		HandleDisconnect();
	}

	public override IEnumerable<PortRectPair> GetPortRects()
	{
		GetPortCells(out var receiverCell, out var searchCell);
		yield return new PortRectPair(new IntRect(in receiverCell, in IntVector2.One), new IntRect(in searchCell, in IntVector2.One), IsDuplicateReceiver: false);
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
			Ship?.PartNetworks.DeregisterDirectRoute(_connectedEdge);
		}
		_connectedPort = null;
		_connectedEdge = null;
		IsToggleOn = false;
	}

	private bool CanRouteToEndpoint(IRoutedPartNetworkPort<Part, PartComponent> otherPort)
	{
		if (RouteSource != null)
		{
			return otherPort.RouteEndpoint != null;
		}
		return false;
	}

	private bool CanRouteFromSource(IRoutedPartNetworkPort<Part, PartComponent> otherPort)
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
