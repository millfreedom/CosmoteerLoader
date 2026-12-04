using Cosmoteer.Ships.Parts.Logic;

namespace Cosmoteer.Ships.Parts.Weapons;

internal interface IBeamEmitter : IEmitter, IPartComponentTrigger, IComponentTriggerProvider, IPartComponentValue, IComponentValueProvider
{
	float Length { get; }

	float InitialHitLength { get; }

	bool IsHitting { get; }
}
