using System.Collections.Generic;
using Cosmoteer.Ships.Buffs;
using Halfling;
using Halfling.Timing;

namespace Cosmoteer.Ships.Statuses;

[method: System.Diagnostics.CodeAnalysis.SetsRequiredMembers]
internal struct ValueModulationData(float value, float valueResistance, Range<float> valueRange, Time deltaTime, IReadOnlyDictionary<BuffType, float>? buffs, IReadOnlyDictionary<StatusType, IStatusLocationInfo>? statuses)
{
	public required float Value = value;

	public required float ValueResistance = valueResistance;

	public required Range<float> ValueRange = valueRange;

	public required Time DeltaTime = deltaTime;

	public required IReadOnlyDictionary<BuffType, float>? Buffs = buffs;

	public required IReadOnlyDictionary<StatusType, IStatusLocationInfo>? Statuses = statuses;
}
