using System.Diagnostics.CodeAnalysis;
using Cosmoteer.Ships.Resources;
using Halfling.Geometry;
using Halfling.Serialization;

namespace Cosmoteer.Ships.Statuses;

/// <summary>
/// An <see cref="T:Cosmoteer.Ships.Resources.IResourceSink" /> implementation for a status instance, using <see cref="T:Cosmoteer.Ships.Statuses.StatusType.StatusResourceSinkRules" />.
/// </summary>
[TrackMultipleReferences]
[SerialBaseType]
internal interface IStatusResourceSink : IResourceSink
{
	StatusType.StatusResourceSinkRules SinkRules { get; }

	bool DestinationIncludesCell(IntVector2 cell);

	bool TryGetOtherSinkAtCell(IntVector2 cell, [NotNullWhen(true)] out IStatusResourceSink? sink);
}
