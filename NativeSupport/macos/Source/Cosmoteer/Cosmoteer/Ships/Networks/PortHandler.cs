using System;
using System.Collections.Generic;
using Cosmoteer.Ships.Parts;
using Halfling.Geometry;
using Halfling.Geometry.Containers;
using Halfling.Geometry.Containers2D;
using Halfling.Pooling;

namespace Cosmoteer.Ships.Networks;

/// <summary>
/// Handles <see cref="T:Cosmoteer.Ships.Networks.BasePartNetworkPort" /> registration and connection for a ship's part-networks.
/// </summary>
internal class PortHandler<TPart, TComponent, TPort> where TPart : CommonBasePart where TComponent : class, IPartComponent<TPart> where TPort : IPartNetworkPort<TPart, TComponent, TPort>
{
	private class PortInfo(TPort port)
	{
		public readonly TPort Port = port;

		public readonly List<int> TreeKeys = new List<int>();
	}

	private readonly GeoTree<PortInfo, Rect> _tree = new GeoTree<PortInfo, Rect>();

	private readonly Dictionary<TPort, PortInfo> _ports = new Dictionary<TPort, PortInfo>();

	public ShipPartNetworkManager<TPart, TComponent, TPort> Network { get; }

	public PortHandler(ShipPartNetworkManager<TPart, TComponent, TPort> network)
	{
		Network = network;
		_tree.BoundsInflate = 0f;
		_tree.BoundsInflateFactor = 0f;
	}

	/// <summary>
	/// Registers a <paramref name="port" /> for connection callbacks with other registered ports.
	/// </summary>
	public void RegisterPort(TPort port)
	{
		IEnumerable<PortRectPair> rects = port.GetPortRects();
		PortInfo info = new PortInfo(port);
		_ports.Add(port, info);
		using TempList<Geo<PortInfo, Rect>> geos = TempList<Geo<PortInfo, Rect>>.Alloc();
		foreach (PortRectPair rectPair in rects)
		{
			if (!rectPair.IsDuplicateReceiver)
			{
				info.TreeKeys.Add(_tree.AddGetKey(info, rectPair.Receiver));
			}
			IntRect? search = rectPair.Search;
			if (!search.HasValue)
			{
				continue;
			}
			IntRect searchRect = search.GetValueOrDefault();
			geos.Clear();
			_tree.FindIntersectsWithApproximate((Rect)searchRect, (ICollection<Geo<PortInfo, Rect>>)geos, uint.MaxValue, (Predicate<Geo<PortInfo, Rect>>?)null);
			foreach (var (otherInfo, otherReceiverRect) in geos)
			{
				TryConnect(info, rectPair.Receiver, otherInfo, IntRect.FromRounded(otherReceiverRect));
			}
		}
	}

	/// <summary>
	/// Deregisters a previously registered <paramref name="port" />.
	/// </summary>
	public void DeregisterPort(TPort port)
	{
		port.OnDeregistering(Network.Ship);
		_ports.Remove(port, out PortInfo info);
		foreach (int key in info.TreeKeys)
		{
			_tree.Remove(key);
		}
	}

	public bool IsRegistered(TPort port)
	{
		return _ports.ContainsKey(port);
	}

	private void TryConnect(PortInfo a, IntRect aReceiverArea, PortInfo b, IntRect bReceiverArea)
	{
		if (a.Port.ShouldConnect(aReceiverArea, b.Port, bReceiverArea) && b.Port.ShouldConnect(bReceiverArea, a.Port, aReceiverArea))
		{
			Network.BeginBatchOperation();
			a.Port.Connect(b.Port, aReceiverArea, bReceiverArea);
			b.Port.Connect(a.Port, bReceiverArea, aReceiverArea);
			Network.EndBatchOperation();
		}
	}
}
