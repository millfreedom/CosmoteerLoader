using Cosmoteer.Ships.Parts.Resources;

namespace Cosmoteer.Ships.Resources;

internal interface IResourceConsumerTarget : IResourceStorage, ISimpleResourceStorage, ITypedResourceComponent, IAnticipatedResourceSource, IResourceSink
{
	/// <summary>
	/// Gets or sets the ResourceConsumer that is consuming resources on behalf of this storage, if any.
	/// </summary>
	ResourceConsumer? Consumer { get; set; }
}
