using System;

namespace Cosmoteer.Ships.Statuses;

internal class StatusValueModifiedArgs<TLocation>(Status<TLocation> status, float oldValue) : EventArgs
{
	public Status<TLocation> Status = status;

	public float OldValue = oldValue;
}
