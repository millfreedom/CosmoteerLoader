using System;

namespace Cosmoteer.Ships.Parts;

/// <summary>
/// Information about a part being removed.
/// </summary>
internal class PartRemovalArgs<TPart>(TPart part, PartReplacementInfo? replacingWith = null) : EventArgs where TPart : CommonBasePart
{
	public TPart Part { get; } = part;

	public PartReplacementInfo? ReplacingWith { get; } = replacingWith;
}
