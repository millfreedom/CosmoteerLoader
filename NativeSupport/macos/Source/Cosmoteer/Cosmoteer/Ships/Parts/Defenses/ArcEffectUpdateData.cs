using Halfling.Geometry;

namespace Cosmoteer.Ships.Parts.Defenses;

internal readonly record struct ArcEffectUpdateData(Vector2 LocationOffset, Direction Rotation, float ArcFactor);
