namespace Cosmoteer.Ships.Statuses;

internal interface IStatusReceiver
{
	void OnStatusLocationInfoCreated(IStatusLocationInfo statusInfo);
}
