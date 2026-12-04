namespace Cosmoteer.Ships.Statuses;

internal struct StatusLocationValueSource : IConditionalValueSource<float>, IValueSource<float>
{
	public bool IsValueValid => true;

	public float Value { get; }

	public StatusLocationValueSource(IValueSource<float> statusLocationInfo)
	{
		Value = statusLocationInfo.Value;
	}
}
