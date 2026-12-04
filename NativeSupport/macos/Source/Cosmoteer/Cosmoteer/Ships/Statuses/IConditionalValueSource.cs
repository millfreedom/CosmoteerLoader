namespace Cosmoteer.Ships.Statuses;

public interface IConditionalValueSource<out T> : IValueSource<T>
{
	bool IsValueValid { get; }
}
