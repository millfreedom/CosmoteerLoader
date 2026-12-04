namespace Cosmoteer.Ships.Statuses;

[method: System.Diagnostics.CodeAnalysis.SetsRequiredMembers]
public struct StatusValueModificationInput(float targetValue, float valueDelta, float valueDeltaPool, StatusPickingMode pickingMode)
{
	public required float TargetValue = targetValue;

	public required float ValueDelta = valueDelta;

	public required float ValueDeltaPool = valueDeltaPool;

	public required StatusPickingMode PickingMode = pickingMode;

	public bool AllowNegativeChange = true;

	public bool AllowPositiveChange = true;

	public bool SingleStatusOnly = false;

	public float MaxConsumed = float.PositiveInfinity;
}
