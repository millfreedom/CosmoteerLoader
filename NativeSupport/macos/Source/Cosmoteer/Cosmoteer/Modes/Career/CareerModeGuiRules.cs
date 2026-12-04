using Cosmoteer.Modes.Career.Comms;
using Cosmoteer.Modes.Career.Missions;
using Halfling.Serialization;

namespace Cosmoteer.Modes.Career;

/// <summary>
/// Stores rules for GUI elements specific to career mode.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
internal class CareerModeGuiRules
{
	[Serialize]
	public CommsGuiRules Comms;

	[Serialize]
	public MissionsGuiRules Missions;

	[Serialize]
	public DangerLevelColorRules[] DangerLevelColors;

	[Serialize]
	public int[] TierValueMaximums;

	[Serialize]
	public int TierValueCombineOverhead;
}
