using System;
using System.Runtime.CompilerServices;
using Cosmoteer.Ships.Networks;
using Cosmoteer.Ships.Parts.Logic;
using Halfling.Geometry;

namespace Cosmoteer.Ships.Repairs;

internal class DestroyedPartNetworkPort : BaseDestroyedPartNetworkPort, IPartComponentToggle, IComponentToggleProvider
{
	private BaseDestroyedPartNetworkPort? _connectedPort;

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

	public DestroyedPartNetworkPort(PartNetworkPortRules rules)
		: base(rules)
	{
	}

	public override bool CanSupportNewConnection(bool blueprintPartsOnly)
	{
		return _connectedPort == null;
	}

	public override bool ShouldConnect(IntRect receiverArea, BaseDestroyedPartNetworkPort otherPort, IntRect otherReceiverArea)
	{
		if (_connectedPort != null || !Rules.HasCompatibleTypes(otherPort.Rules))
		{
			return false;
		}
		receiverArea.Location += GetShipRelativePortDirection().ToVector();
		return receiverArea.IntersectsWith(in otherReceiverArea);
	}

	public override void Connect(BaseDestroyedPartNetworkPort otherPort)
	{
		_connectedPort = otherPort;
		IsToggleOn = true;
	}

	public override void OnDisconnect(BaseDestroyedPartNetworkPort otherPort)
	{
		_connectedPort = null;
		IsToggleOn = false;
	}

	public override void GetPortRects(out IntRect receiverArea, out IntRect searchArea)
	{
		GetPortCells(out var receiverCell, out var searchCell);
		receiverArea = new IntRect(in receiverCell, in IntVector2.One);
		searchArea = new IntRect(in searchCell, in IntVector2.One);
	}

	protected override void OnPartDetaching()
	{
		_connectedPort?.OnDisconnect(this);
		_connectedPort = null;
		IsToggleOn = false;
		base.OnPartDetaching();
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
}
