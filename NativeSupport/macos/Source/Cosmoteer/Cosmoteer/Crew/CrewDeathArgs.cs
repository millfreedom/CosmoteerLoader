using System;

namespace Cosmoteer.Crew;

internal class CrewDeathArgs(CrewSoul crew, DeathCause cause) : EventArgs
{
	public CrewSoul Crew { get; } = crew;

	public DeathCause Cause { get; } = cause;
}
