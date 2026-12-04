using Cosmoteer.Ships.Parts;

namespace Cosmoteer.Ships.Networks;

internal readonly record struct PartSubnetworkFoundNode<TPart, TComponent>(ComponentNode<TPart, TComponent> Node, SubnetworkNodeAccessFlags AccessFlags) where TPart : CommonBasePart where TComponent : class, IPartComponent<TPart>;
