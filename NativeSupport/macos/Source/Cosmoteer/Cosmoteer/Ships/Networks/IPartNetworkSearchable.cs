namespace Cosmoteer.Ships.Networks;

public interface IPartNetworkSearchable<T> where T : IPartNetworkSearchable<T>
{
	bool IsValidResult { get; }
}
