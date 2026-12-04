namespace Cosmoteer.Ships.Statuses;

public struct StatusValueModificationResult
{
	public float ConsumedDelta;

	public float ConsumedDeltaPool;

	public float ValueChange;

	public float TotalConsumed => ConsumedDelta + ConsumedDeltaPool;
}
