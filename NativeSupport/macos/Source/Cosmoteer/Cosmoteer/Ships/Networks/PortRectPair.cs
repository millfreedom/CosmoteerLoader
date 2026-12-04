using Halfling.Geometry;

namespace Cosmoteer.Ships.Networks;

public readonly record struct PortRectPair(IntRect Receiver, IntRect? Search, bool IsDuplicateReceiver);
