namespace Cosmoteer.Ships.Parts.Resources;

/// <summary>
/// An object that is anticipated to deliver resources to a resource storage.
/// </summary>
internal interface IAnticipatedResourceSource
{
	/// <summary>
	/// Returns the amount of resources that are anticipated to be delivered by this source to the specified storage.
	/// </summary>
	int GetAnticipatedResourcesFor(IResourceStorage storage);
}
