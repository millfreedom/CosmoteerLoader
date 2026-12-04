using Cosmoteer.Game.Multiplayer;
using Cosmoteer.Ships.Parts;
using Halfling.Geometry;

namespace Cosmoteer.Ships.Resources;

internal interface IToggledResourceSupplier : IPartComponent<Part>, ITypedResourceComponent, ISpatialResourceStorageContainer
{
	bool IsToggleable { get; }

	Vector2? SupplyToggleButtonOffset { get; }

	MPValue<bool> IsAutomaticSupplyEnabled { get; set; }
}
