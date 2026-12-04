using Cosmoteer.Data;
using Halfling.Geometry;

namespace Cosmoteer.Modes.Career.Encounter;

internal class EncounterTrigger
{
	public Circle TriggerCircle;

	public ID<EncounterRules>? EncounterID;

	public EncounterTrigger(Circle triggerArea)
	{
		TriggerCircle = triggerArea;
	}
}
