namespace Cosmoteer.Ships.Parts.Construction;

public readonly struct WorkResult(float consumedWork, bool completed)
{
	public float ConsumedWork { get; } = consumedWork;

	public bool Completed { get; } = completed;
}
