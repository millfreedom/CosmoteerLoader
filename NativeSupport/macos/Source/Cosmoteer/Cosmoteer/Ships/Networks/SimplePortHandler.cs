using System;
using System.Collections.Generic;
using Halfling.Geometry;
using Halfling.Geometry.Containers;
using Halfling.Geometry.Containers2D;
using Halfling.Pooling;

namespace Cosmoteer.Ships.Networks;

internal class SimplePortHandler<TPort> where TPort : ISimplePartNetworkPort<TPort>
{
	private class PortInfo(TPort port)
	{
		public readonly TPort Port = port;

		public int TreeKey;
	}

	private readonly GeoTree<PortInfo, Rect> _tree = new GeoTree<PortInfo, Rect>();

	private readonly Dictionary<TPort, PortInfo> _ports = new Dictionary<TPort, PortInfo>();

	public SimplePortHandler()
	{
		_tree.BoundsInflate = 0f;
		_tree.BoundsInflateFactor = 0f;
	}

	public void RegisterPort(TPort port)
	{
		port.GetPortRects(out var receiverArea, out var searchArea);
		PortInfo info = new PortInfo(port);
		_ports.Add(port, info);
		info.TreeKey = _tree.AddGetKey(info, receiverArea);
		using TempList<Geo<PortInfo, Rect>> geos = TempList<Geo<PortInfo, Rect>>.Alloc();
		_tree.FindIntersectsWithApproximate((Rect)searchArea, (ICollection<Geo<PortInfo, Rect>>)geos, uint.MaxValue, (Predicate<Geo<PortInfo, Rect>>?)null);
		foreach (var (otherInfo, otherReceiverArea) in geos)
		{
			TryConnect(info, receiverArea, otherInfo, IntRect.FromRounded(otherReceiverArea));
		}
	}

	public void DeregisterPort(TPort port)
	{
		_ports.Remove(port, out PortInfo info);
		_tree.Remove(info.TreeKey);
	}

	private static void TryConnect(PortInfo a, IntRect aReceiverArea, PortInfo b, IntRect bReceiverArea)
	{
		if (a.Port.ShouldConnect(aReceiverArea, b.Port, bReceiverArea) && b.Port.ShouldConnect(bReceiverArea, a.Port, aReceiverArea))
		{
			a.Port.Connect(b.Port);
			b.Port.Connect(a.Port);
		}
	}
}
