namespace Cosmoteer.Ships.Parts.Construction;

internal interface ISoftRepair
{
	SoftRepairRules Rules { get; }

	int? RequestedCrewOverride => null;

	WorkResult DoWork(float workBudget);

	void CompleteWork();
}
