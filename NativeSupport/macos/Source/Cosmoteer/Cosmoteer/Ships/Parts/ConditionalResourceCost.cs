using System;
using Cosmoteer.Data;
using Cosmoteer.Game;

namespace Cosmoteer.Ships.Parts;

internal delegate void ConditionalResourceCost(PartRules partRules, Func<ID<PartToggleGuiRules>, int?> getToggleMode, ref int cost);
