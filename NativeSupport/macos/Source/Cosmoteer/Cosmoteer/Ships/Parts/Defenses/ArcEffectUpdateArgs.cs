using System;
using System.Collections.Generic;
using Halfling.Timing;

namespace Cosmoteer.Ships.Parts.Defenses;

internal class ArcEffectUpdateArgs(IReadOnlyList<ArcEffectUpdateData> arcs, bool wasImmediate, Time mediaPlayingSince) : EventArgs
{
	public bool WasImmediate = wasImmediate;

	public Time MediaPlayingSince = mediaPlayingSince;

	public IReadOnlyList<ArcEffectUpdateData> Arcs { get; } = arcs;
}
