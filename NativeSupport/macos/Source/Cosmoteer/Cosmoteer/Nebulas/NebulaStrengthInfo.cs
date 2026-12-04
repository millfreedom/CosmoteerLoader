using Cosmoteer.Data;

namespace Cosmoteer.Nebulas;

/// <summary>
/// Contains information about a nebula's strength.
/// </summary>
internal record struct NebulaStrengthInfo(ID<NebulaTypeRules> Type, float Strength, TriCoord NearestTri)
{
	public NebulaTypeRules TypeRules => GameApp.Rules.GetNebulaTypeRules(Type);
}
