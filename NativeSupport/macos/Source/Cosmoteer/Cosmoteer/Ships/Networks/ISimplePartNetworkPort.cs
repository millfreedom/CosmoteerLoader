using Halfling.Geometry;

namespace Cosmoteer.Ships.Networks;

public interface ISimplePartNetworkPort<in TPort> where TPort : ISimplePartNetworkPort<TPort>
{
	/// <inheritdoc cref="M:Cosmoteer.Ships.Networks.BasePartNetworkPort.GetPortRects" />
	void GetPortRects(out IntRect receiverArea, out IntRect searchArea);

	/// <summary>
	/// Returns whether the port 'agrees' to a connection with another <see cref="T:Cosmoteer.Ships.Networks.ISimplePartNetworkPort`1" />.
	/// </summary>
	bool ShouldConnect(IntRect receiverArea, TPort otherPort, IntRect otherReceiverArea);

	/// <inheritdoc cref="M:Cosmoteer.Ships.Networks.BasePartNetworkPort.Connect(Cosmoteer.Ships.Networks.IRoutedPartNetworkPort{Cosmoteer.Ships.Parts.Part,Cosmoteer.Ships.Parts.PartComponent},Halfling.Geometry.IntRect,Halfling.Geometry.IntRect)" />
	void Connect(TPort otherPort);
}
