namespace Cosmoteer.Ships.Crew.Jobs;

/// <summary>
/// Specifies whether and how a job will search for non-contiguous crew.
/// </summary>
internal enum NonContiguousCrewSearchMode
{
	Disabled,
	EnabledRequireAirlock,
	EnabledWithoutAirlock
}
