using System.Runtime.CompilerServices;
using Cosmoteer.Ships.Networks;
using Halfling.Geometry;

namespace Cosmoteer.Ships.Repairs;

internal abstract class BaseDestroyedPartNetworkPort : DestroyedPartComponent, ISimplePartNetworkPort<BaseDestroyedPartNetworkPort>
{
	public new BasePartNetworkPortRules Rules
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return Unsafe.As<BasePartNetworkPortRules>(base.Rules);
		}
	}

	protected BaseDestroyedPartNetworkPort(BasePartNetworkPortRules rules)
		: base(rules)
	{
	}

	public abstract void GetPortRects(out IntRect receiverArea, out IntRect searchArea);

	/// <inheritdoc cref="M:Cosmoteer.Ships.Networks.BasePartNetworkPort.CanSupportNewConnection(System.Boolean)" />
	public abstract bool CanSupportNewConnection(bool blueprintPartsOnly);

	public abstract bool ShouldConnect(IntRect receiverArea, BaseDestroyedPartNetworkPort otherPort, IntRect otherReceiverArea);

	public abstract void Connect(BaseDestroyedPartNetworkPort otherPort);

	/// <inheritdoc cref="M:Cosmoteer.Ships.Networks.BasePartNetworkPort.OnDisconnect(Cosmoteer.Ships.Networks.IRoutedPartNetworkPort{Cosmoteer.Ships.Parts.Part,Cosmoteer.Ships.Parts.PartComponent})" />
	public abstract void OnDisconnect(BaseDestroyedPartNetworkPort otherPort);

	protected override void OnPartAttached()
	{
		Ship.DestroyedPorts.RegisterPort(this);
	}

	protected override void OnPartDetaching()
	{
		Ship.DestroyedPorts.DeregisterPort(this);
	}
}
