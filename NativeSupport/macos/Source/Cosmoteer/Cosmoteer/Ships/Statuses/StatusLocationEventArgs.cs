using System;

namespace Cosmoteer.Ships.Statuses;

internal class StatusLocationEventArgs(IStatusLocationInfo locationInfo) : EventArgs
{
	public IStatusLocationInfo LocationInfo { get; } = locationInfo;
}
