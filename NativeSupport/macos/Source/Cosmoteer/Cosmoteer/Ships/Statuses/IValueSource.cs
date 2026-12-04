namespace Cosmoteer.Ships.Statuses;

public interface IValueSource<out T>
{
	T Value { get; }
}
