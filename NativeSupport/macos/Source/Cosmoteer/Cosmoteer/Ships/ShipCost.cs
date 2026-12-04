using System;
using System.Collections.Generic;
using System.Text;
using Cosmoteer.Data;
using Cosmoteer.Game;
using Cosmoteer.Game.Multiplayer;
using Cosmoteer.Localization;
using Cosmoteer.Modes;
using Cosmoteer.Resources;
using Cosmoteer.Ships.Resources;
using Cosmoteer.Simulation;
using Halfling;
using Halfling.Pooling;

namespace Cosmoteer.Ships;

/// <summary>
/// Stores the credits and resources costs for modifying a ship.
/// </summary>
internal class ShipCost : IDisposable, IComparable<ShipCost>, IEquatable<ShipCost>
{
	/// <summary>
	/// The cost in credits to make the modification or purchase.
	/// </summary>
	public int Credits;

	/// <summary>
	/// The cost in resources to make the modification or purchase.
	/// </summary>
	public readonly SortedDictionary<ID<ResourceRules>, int> Resources = new SortedDictionary<ID<ResourceRules>, int>(ResourceIDComparer.Instance);

	/// <summary>
	/// The amount of resources that need to be bought. (The cost of which is already included in Credits.)
	/// </summary>
	public readonly SortedDictionary<ID<ResourceRules>, int> BoughtResources = new SortedDictionary<ID<ResourceRules>, int>(ResourceIDComparer.Instance);

	/// <summary>
	/// Returns whether this ShipCost is empty of all costs.
	/// </summary>
	public bool IsEmpty
	{
		get
		{
			if (Credits == 0 && Resources.Count == 0)
			{
				return BoughtResources.Count == 0;
			}
			return false;
		}
	}

	/// <summary>
	/// Gets the total credit value of this ShipCost including both its credit and resource costs.
	/// </summary>
	public int TotalValue
	{
		get
		{
			int total = Credits;
			foreach (var (resourceType, amount) in Resources)
			{
				total += resourceType.GetResourceRules().BuyPrice * amount;
			}
			return total;
		}
	}

	/// <summary>
	/// Initializes the ObjectPool.
	/// </summary>
	static ShipCost()
	{
		ObjectPool<ShipCost>.Allocator = () => new ShipCost();
		ObjectPool<ShipCost>.Deinitializer = (ShipCost obj) =>
		{
			obj.Clear();
		};
	}

	/// <summary>
	/// Private constructor to enforce Alloc() call.
	/// </summary>
	private ShipCost()
	{
	}

	/// <summary>
	/// Returns a new ShipCost, allocating it if necessary.
	/// </summary>
	public static ShipCost Alloc(int credits = 0)
	{
		ShipCost ret = ObjectPool<ShipCost>.Alloc();
		ret.Credits = credits;
		return ret;
	}

	/// <summary>
	/// Returns a new ShipCost, allocating it if necessary and copying its costs
	/// from the specified existing ShipCost object.
	/// </summary>
	public static ShipCost Alloc(ShipCost copyFrom)
	{
		if (copyFrom == null)
		{
			throw new ArgumentNullException("copyFrom");
		}
		ShipCost ret = Alloc();
		ret.AddCosts(copyFrom);
		return ret;
	}

	/// <summary>
	/// Clears this ShipCost and then marks it for later reuse.
	/// </summary>
	public void Dispose()
	{
		ObjectPool<ShipCost>.Recycle(this);
	}

	/// <summary>
	/// Removes all credit and resource costs from this ShipCost.
	/// </summary>
	public void Clear()
	{
		Credits = 0;
		Resources.Clear();
		BoughtResources.Clear();
	}

	/// <summary>
	/// Adds all of the costs in the specified other ShipCost to this ShipCost.
	/// </summary>
	public void AddCosts(ShipCost other, int factor = 1)
	{
		if (other == null)
		{
			throw new ArgumentNullException("other");
		}
		Credits += other.Credits * factor;
		ID<ResourceRules> key;
		int value;
		foreach (KeyValuePair<ID<ResourceRules>, int> resource in other.Resources)
		{
			resource.Deconstruct(out key, out value);
			ID<ResourceRules> resourceType = key;
			int amount = value;
			Resources.AddCount(resourceType, amount * factor);
		}
		foreach (KeyValuePair<ID<ResourceRules>, int> boughtResource in other.BoughtResources)
		{
			boughtResource.Deconstruct(out key, out value);
			ID<ResourceRules> resourceType2 = key;
			int amount2 = value;
			BoughtResources.AddCount(resourceType2, amount2 * factor);
		}
	}

	/// <summary>
	/// Adds *only* the expenses (positive amounts) from the specified other ShipCost to this ShipCost.
	/// </summary>
	public void AddOnlyExpenses(ShipCost other)
	{
		if (other == null)
		{
			throw new ArgumentNullException("other");
		}
		if (other.Credits > 0)
		{
			Credits += other.Credits;
		}
		ID<ResourceRules> key;
		int value;
		foreach (KeyValuePair<ID<ResourceRules>, int> resource in other.Resources)
		{
			resource.Deconstruct(out key, out value);
			ID<ResourceRules> resourceType = key;
			int amount = value;
			if (amount > 0)
			{
				Resources.AddCount(resourceType, amount);
			}
		}
		foreach (KeyValuePair<ID<ResourceRules>, int> boughtResource in other.BoughtResources)
		{
			boughtResource.Deconstruct(out key, out value);
			ID<ResourceRules> resourceType2 = key;
			int amount2 = value;
			if (amount2 > 0)
			{
				BoughtResources.AddCount(resourceType2, amount2);
			}
		}
	}

	/// <summary>
	/// Adds *only* the refunds (negative amounts) from the specified other ShipCost to this ShipCost.
	/// </summary>
	public void AddOnlyRefunds(ShipCost other)
	{
		if (other == null)
		{
			throw new ArgumentNullException("other");
		}
		if (other.Credits < 0)
		{
			Credits += other.Credits;
		}
		ID<ResourceRules> key;
		int value;
		foreach (KeyValuePair<ID<ResourceRules>, int> resource in other.Resources)
		{
			resource.Deconstruct(out key, out value);
			ID<ResourceRules> resourceType = key;
			int amount = value;
			if (amount < 0)
			{
				Resources.AddCount(resourceType, amount);
			}
		}
		foreach (KeyValuePair<ID<ResourceRules>, int> boughtResource in other.BoughtResources)
		{
			boughtResource.Deconstruct(out key, out value);
			ID<ResourceRules> resourceType2 = key;
			int amount2 = value;
			if (amount2 < 0)
			{
				BoughtResources.AddCount(resourceType2, amount2);
			}
		}
	}

	/// <summary>
	/// Returns whether this ShipCost is equal to the specified other ShipCost object.
	/// </summary>
	public bool Equals(ShipCost? other)
	{
		if (other == null)
		{
			return false;
		}
		if (this == other)
		{
			return true;
		}
		if (Credits != other.Credits)
		{
			return false;
		}
		ID<ResourceRules> key;
		int value;
		foreach (KeyValuePair<ID<ResourceRules>, int> resource in Resources)
		{
			resource.Deconstruct(out key, out value);
			ID<ResourceRules> resourceType = key;
			int amount = value;
			if (other.Resources.GetCount(resourceType) != amount)
			{
				return false;
			}
		}
		foreach (KeyValuePair<ID<ResourceRules>, int> resource2 in other.Resources)
		{
			resource2.Deconstruct(out key, out value);
			ID<ResourceRules> resourceType2 = key;
			int amount2 = value;
			if (Resources.GetCount(resourceType2) != amount2)
			{
				return false;
			}
		}
		foreach (KeyValuePair<ID<ResourceRules>, int> boughtResource in BoughtResources)
		{
			boughtResource.Deconstruct(out key, out value);
			ID<ResourceRules> resourceType3 = key;
			int amount3 = value;
			if (other.BoughtResources.GetCount(resourceType3) != amount3)
			{
				return false;
			}
		}
		foreach (KeyValuePair<ID<ResourceRules>, int> boughtResource2 in other.BoughtResources)
		{
			boughtResource2.Deconstruct(out key, out value);
			ID<ResourceRules> resourceType4 = key;
			int amount4 = value;
			if (BoughtResources.GetCount(resourceType4) != amount4)
			{
				return false;
			}
		}
		return true;
	}

	/// <summary>
	/// Returns whether this ShipCost is equal to the specified object.
	/// </summary>
	public override bool Equals(object? obj)
	{
		if (obj is ShipCost sc)
		{
			return Equals(sc);
		}
		return false;
	}

	/// <summary>
	/// Returns the hash code for this ShipCost object.
	/// </summary>
	public override int GetHashCode()
	{
		HashCode ret = default;
		ret.Add(Credits);
		ID<ResourceRules> key;
		int value;
		foreach (KeyValuePair<ID<ResourceRules>, int> resource in Resources)
		{
			resource.Deconstruct(out key, out value);
			ID<ResourceRules> resourceType = key;
			int amount = value;
			if (amount != 0)
			{
				ret.Add(resourceType);
				ret.Add(amount);
			}
		}
		foreach (KeyValuePair<ID<ResourceRules>, int> boughtResource in BoughtResources)
		{
			boughtResource.Deconstruct(out key, out value);
			ID<ResourceRules> resourceType2 = key;
			int amount2 = value;
			if (amount2 != 0)
			{
				ret.Add(resourceType2);
				ret.Add(amount2);
			}
		}
		return ret.ToHashCode();
	}

	/// <summary>
	/// Compares this ShipCost to the specified other ShipCost.
	/// </summary>
	public int CompareTo(ShipCost? other)
	{
		if (other == null)
		{
			return 1;
		}
		return TotalValue.CompareTo(other.TotalValue);
	}

	/// <summary>
	/// Returns the debug-friendly string representation of this ShipCost.
	/// </summary>
	public override string ToString()
	{
		StringBuilder sb;
		using (TempStringBuilder.Alloc(out sb))
		{
			if (Credits != 0 || Resources.Count == 0)
			{
				StringBuilder stringBuilder = sb;
				StringBuilder stringBuilder2 = stringBuilder;
				StringBuilder.AppendInterpolatedStringHandler handler = new StringBuilder.AppendInterpolatedStringHandler(8, 1, stringBuilder);
				handler.AppendLiteral("Credits:");
				handler.AppendFormatted(Credits);
				stringBuilder2.Append(ref handler);
			}
			using TempList<ID<ResourceRules>> resources = TempList<ID<ResourceRules>>.Alloc();
			GetAllResourceTypes(resources);
			foreach (ID<ResourceRules> resourceType in resources)
			{
				if (sb.Length > 0)
				{
					sb.Append(", ");
				}
				int used = Resources.GetCount(resourceType);
				int bought = BoughtResources.GetCount(resourceType);
				if (bought != 0)
				{
					StringBuilder stringBuilder = sb;
					StringBuilder stringBuilder3 = stringBuilder;
					StringBuilder.AppendInterpolatedStringHandler handler = new StringBuilder.AppendInterpolatedStringHandler(2, 3, stringBuilder);
					handler.AppendFormatted(resourceType);
					handler.AppendLiteral(":");
					handler.AppendFormatted(used);
					handler.AppendLiteral("+");
					handler.AppendFormatted(bought);
					stringBuilder3.Append(ref handler);
				}
				else
				{
					StringBuilder stringBuilder = sb;
					StringBuilder stringBuilder4 = stringBuilder;
					StringBuilder.AppendInterpolatedStringHandler handler = new StringBuilder.AppendInterpolatedStringHandler(1, 2, stringBuilder);
					handler.AppendFormatted(resourceType);
					handler.AppendLiteral(":");
					handler.AppendFormatted(used);
					stringBuilder4.Append(ref handler);
				}
			}
			return sb.ToString();
		}
	}

	/// <summary>
	/// Returns XML-formatted text that shows the specified credit and resources costs.
	/// </summary>
	public string GetXmlCostText(Ship contextShip, bool showInsufficientCredits = true, bool showInsufficientResources = true, bool resourcesOnOwnLine = false, int factor = 1)
	{
		if (contextShip == null)
		{
			throw new ArgumentNullException("contextShip");
		}
		StringBuilder sb;
		using (TempStringBuilder.Alloc(out sb))
		{
			if (Credits != 0 || contextShip.Sim.Mode.GetConstructionMode(contextShip) == ConstructionMode.InstantCredits)
			{
				sb.Append(showInsufficientCredits ? (Credits * factor).ToXmlCostString(contextShip.Game) : (Credits * factor).ToXmlCostString());
				if (resourcesOnOwnLine)
				{
					sb.AppendLine();
				}
			}
			foreach (var (resourceType, amount) in Resources)
			{
				if (sb.Length > 0)
				{
					StringBuilder stringBuilder = sb;
					if (stringBuilder[stringBuilder.Length - 1] != '\n')
					{
						sb.Append(", ");
					}
				}
				ResourceRules rr = resourceType.GetResourceRules();
				sb.Append(showInsufficientResources ? rr.GetXmlResourceCostString(amount * factor, contextShip.Resources.GetUsableConstructionResourceTotal(resourceType, contextShip.Sim.Mode.GetConstructionMode(contextShip) == ConstructionMode.CrewResources, MPValueType.Displayed)) : rr.GetXmlResourceCostString(amount * factor));
			}
			return sb.ToString().Trim();
		}
	}

	/// <summary>
	/// Returns XML-formatted text that shows the specified credit and resources costs.
	/// </summary>
	public string GetXmlCostText(bool resourcesOnOwnLine = false, int factor = 1)
	{
		StringBuilder sb;
		using (TempStringBuilder.Alloc(out sb))
		{
			if (Credits != 0)
			{
				sb.Append((Credits * factor).ToXmlCostString());
				if (resourcesOnOwnLine)
				{
					sb.AppendLine();
				}
			}
			foreach (var (resourceType, amount) in Resources)
			{
				if (sb.Length > 0)
				{
					StringBuilder stringBuilder = sb;
					if (stringBuilder[stringBuilder.Length - 1] != '\n')
					{
						sb.Append(", ");
					}
				}
				ResourceRules rr = resourceType.GetResourceRules();
				sb.Append(rr.GetXmlResourceCostString(amount * factor));
			}
			return sb.ToString().Trim();
		}
	}

	/// <summary>
	/// Returns whether the specified player can afford this cost.
	/// </summary>
	public bool CanPlayerAfford(int playerIndex, Ship contextShip, out bool insufficientCredits, List<ID<ResourceRules>> insufficientResources, MPValueType valueType, int factor = 1, bool allowCreditDebt = false)
	{
		if (contextShip == null)
		{
			throw new ArgumentNullException("contextShip");
		}
		insufficientCredits = !allowCreditDebt && Credits * factor > 0 && Credits * factor > contextShip.Game.Mode.GetSpendableMoney(playerIndex);
		foreach (var (resourceType, amount) in Resources)
		{
			if (amount * factor > 0)
			{
				int available = contextShip.Resources.GetUsableConstructionResourceTotal(resourceType, contextShip.Sim.Mode.GetConstructionMode(contextShip) == ConstructionMode.CrewResources, valueType);
				if (amount * factor > available)
				{
					insufficientResources.Add(resourceType);
				}
			}
		}
		if (!insufficientCredits)
		{
			return insufficientResources.Count == 0;
		}
		return false;
	}

	/// <summary>
	/// Returns whether the specified player can afford this cost.
	/// </summary>
	public bool CanPlayerAfford(int playerIndex, Ship contextShip, MPValueType valueType, int factor = 1, bool allowCreditDebt = false)
	{
		using TempList<ID<ResourceRules>> insufficientResources = TempList<ID<ResourceRules>>.Alloc();
		bool insufficientCredits;
		return CanPlayerAfford(playerIndex, contextShip, out insufficientCredits, insufficientResources, valueType, factor, allowCreditDebt);
	}

	/// <summary>
	/// Returns whether the local player can afford this cost.
	/// </summary>
	public bool CanLocalPlayerAfford(Ship contextShip, out bool insufficientCredits, List<ID<ResourceRules>> insufficientResources, MPValueType valueType, int factor = 1, bool allowCreditDebt = false)
	{
		if (contextShip == null)
		{
			throw new ArgumentNullException("contextShip");
		}
		return CanPlayerAfford(contextShip.Game.LocalPlayerIndex, contextShip, out insufficientCredits, insufficientResources, valueType, factor, allowCreditDebt);
	}

	/// <summary>
	/// Returns whether the local player can afford this cost.
	/// </summary>
	public bool CanLocalPlayerAfford(Ship contextShip, MPValueType valueType, int factor = 1, bool allowCreditDebt = false)
	{
		if (contextShip == null)
		{
			throw new ArgumentNullException("contextShip");
		}
		return CanPlayerAfford(contextShip.Game.LocalPlayerIndex, contextShip, valueType, factor, allowCreditDebt);
	}

	/// <summary>
	/// Returns the text to display when the player does not have sufficient credits or resources.
	/// </summary>
	public static string GetInsufficientText(bool insufficientCredits, List<ID<ResourceRules>> insufficientResources)
	{
		if (insufficientResources == null)
		{
			throw new ArgumentNullException("insufficientResources");
		}
		if (insufficientCredits)
		{
			return Strings.GetText("BuildBox/InsufficientFunds");
		}
		if (insufficientResources.Count == 1)
		{
			return Strings.FormatText("BuildBox/InsufficientResourcesFmt", insufficientResources[0].GetResourceRules().GetPluralName().ToUpper());
		}
		return Strings.GetText("BuildBox/InsufficientResources");
	}

	/// <summary>
	/// Returns the final cost to make the specified purchase, after taking potentially buying needed resources into consideration.
	/// </summary>
	/// <param name="isBuild">If true, the calling method is building a part and going into debt is blocked.</param>
	/// <param name="addNeededResourceCosts">If true, the cost of any resources where there aren't sufficient available or buyable will be added to the credits total.</param>
	/// <param name="playerIndex">The index of the player who is paying, or null to use the local player. Must be specified by simulation code in order to be deterministic.</param>
	public static ShipCost GetItemFinalCost<T>(SimRoot sim, ShipCost baseCost, Dictionary<ID<ResourceRules>, int> availableResources, Dictionary<ID<ResourceRules>, T> buyableResources, Dictionary<ID<ResourceRules>, T> refundableResources, BillOfSale? billOfSale = null, bool isBuild = true, bool addNeededResourceCosts = false, int? playerIndex = null) where T : IReadOnlyCostedQuantities
	{
		if (sim == null)
		{
			throw new ArgumentNullException("sim");
		}
		if (availableResources == null)
		{
			throw new ArgumentNullException("availableResources");
		}
		if (buyableResources == null)
		{
			throw new ArgumentNullException("buyableResources");
		}
		ShipCost ret = Alloc();
		ret.Credits += baseCost.Credits;
		int? playerCreditBalance = ((!playerIndex.HasValue) ? sim.Game?.LocalPlayerMoney : sim.Game?.GetPlayerState(playerIndex.Value, deterministic: false).Money);
		foreach (KeyValuePair<ID<ResourceRules>, int> resource in baseCost.Resources)
		{
			resource.Deconstruct(out var key, out var value);
			ID<ResourceRules> resourceType = key;
			int amount = value;
			T buyableList;
			int needed;
			int bought;
			if (amount > 0)
			{
				buyableResources.TryGetValue(resourceType, out buyableList);
				int available = Mathx.Max(availableResources.GetCount(resourceType), 0);
				int buyable = buyableList?.GetTotalQuantity() ?? 0;
				needed = Mathx.Max(amount - available, 0);
				bought = Mathx.Min(needed, buyable);
				if (!isBuild)
				{
					GameRoot? game = sim.Game;
					if (game != null && game.Mode.AllowDebt)
					{
						goto IL_019c;
					}
				}
				if (playerCreditBalance.HasValue)
				{
					int price = resourceType.GetResourceRules().BuyPrice;
					bought = Mathx.Max(Mathx.Min(bought, playerCreditBalance.Value / price), 0);
					int? num = playerCreditBalance;
					value = bought * price;
					playerCreditBalance = num - value;
				}
				goto IL_019c;
			}
			if (amount < 0)
			{
				refundableResources.TryGetValue(resourceType, out T prePurchasedList);
				int refundable = prePurchasedList?.GetTotalQuantity() ?? 0;
				int toRefund = Mathx.Min(-amount, refundable);
				ret.Resources.AddCount(resourceType, amount + toRefund);
				ret.BoughtResources.AddCount(resourceType, -toRefund);
				ret.Credits -= GetTotalRefund(sim, refundableResources, resourceType, toRefund);
			}
			continue;
			IL_019c:
			ret.Resources.AddCount(resourceType, amount - bought);
			ret.BoughtResources.AddCount(resourceType, bought);
			int cost = GetTotalBuyCost(sim, buyableList, resourceType, addNeededResourceCosts ? needed : bought, billOfSale);
			ret.Credits += cost;
		}
		return ret;
	}

	/// <summary>
	/// Returns the total quantity of buyable resources of the specified type in the specified collection.
	/// </summary>
	public static int GetTotalBuyableCount<T>(IDictionary<ID<ResourceRules>, T> buyableResources, ID<ResourceRules> resourceType) where T : IReadOnlyCostedQuantities
	{
		buyableResources.TryGetValue(resourceType, out T list);
		return list?.GetTotalQuantity() ?? 0;
	}

	/// <summary>
	/// Returns the total cost to buy the specified amount of resources from the specified list.
	/// </summary>
	public static int GetTotalBuyCost(SimRoot sim, IReadOnlyCostedQuantities? list, ID<ResourceRules> resourceType, int amount, BillOfSale? billOfSale = null)
	{
		int totalCost = 0;
		if (list != null)
		{
			int i = 0;
			while (amount > 0 && i < list.Count)
			{
				var (available, price) = list[i];
				int toBuy = Mathx.Min(amount, available);
				totalCost += toBuy * price;
				amount -= toBuy;
				if (billOfSale != null)
				{
					using ShipCost buyCost = Alloc();
					buyCost.Credits = price;
					billOfSale.AddResourcePurchase(resourceType, buyCost, toBuy);
				}
				i++;
			}
		}
		if (amount > 0)
		{
			totalCost += amount * sim.Mode.GetResourceBuyCost(resourceType, null);
		}
		return totalCost;
	}

	/// <summary>
	/// Returns the total cost to buy the specified amount of resources from the specified collection.
	/// </summary>
	public static int GetTotalBuyCost<T>(SimRoot sim, Dictionary<ID<ResourceRules>, T> buyableResources, ID<ResourceRules> resourceType, int amount, BillOfSale? billOfSale = null) where T : IReadOnlyCostedQuantities
	{
		buyableResources.TryGetValue(resourceType, out T list);
		return GetTotalBuyCost(sim, list, resourceType, amount, billOfSale);
	}

	/// <summary>
	/// Returns the total quantity of refundable resources of the specified type in the specified collection.
	/// </summary>
	public static int GetTotalRefundableCount<T>(Dictionary<ID<ResourceRules>, T> refundableResources, ID<ResourceRules> resourceType) where T : IReadOnlyCostedQuantities
	{
		refundableResources.TryGetValue(resourceType, out T list);
		return list?.GetTotalQuantity() ?? 0;
	}

	/// <summary>
	/// Returns the total money to refund for the specified amount of resources from the specified list.
	/// </summary>
	public static int GetTotalRefund<T>(SimRoot sim, Dictionary<ID<ResourceRules>, T> refundableResources, ID<ResourceRules> resourceType, int amount) where T : IReadOnlyCostedQuantities
	{
		refundableResources.TryGetValue(resourceType, out T list);
		return list?.GetTotalRefund(amount) ?? 0;
	}

	/// <summary>
	/// Returns a cost equation string showing that the specified resources add up to the specified cost.
	/// </summary>
	public static string GetCostEquation((ID<ResourceRules> Type, int Quantity)[] resources, int cost)
	{
		StringBuilder sb;
		using (TempStringBuilder.Alloc(out sb))
		{
			StringBuilder stringBuilder;
			StringBuilder.AppendInterpolatedStringHandler handler;
			for (int i = 0; i < resources.Length; i++)
			{
				var (id, quantity) = resources[i];
				if (i > 0)
				{
					sb.Append(" + ");
				}
				stringBuilder = sb;
				StringBuilder stringBuilder2 = stringBuilder;
				handler = new StringBuilder.AppendInterpolatedStringHandler(13, 1, stringBuilder);
				handler.AppendLiteral("<good>");
				handler.AppendFormatted(id.GetResourceRules().GetXmlResourceString(quantity));
				handler.AppendLiteral("</good>");
				stringBuilder2.Append(ref handler);
			}
			stringBuilder = sb;
			StringBuilder stringBuilder3 = stringBuilder;
			handler = new StringBuilder.AppendInterpolatedStringHandler(3, 1, stringBuilder);
			handler.AppendLiteral(" = ");
			handler.AppendFormatted(cost.ToXmlCostString());
			stringBuilder3.Append(ref handler);
			return sb.ToString();
		}
	}

	/// <summary>
	/// Fills the specified list with all of the used and bought resource types and sorts it.
	/// </summary>
	private void GetAllResourceTypes(List<ID<ResourceRules>> resourceTypes)
	{
		ID<ResourceRules> key;
		int value;
		foreach (KeyValuePair<ID<ResourceRules>, int> resource in Resources)
		{
			resource.Deconstruct(out key, out value);
			ID<ResourceRules> resourceType = key;
			if (value != 0)
			{
				resourceTypes.Add(resourceType);
			}
		}
		foreach (KeyValuePair<ID<ResourceRules>, int> boughtResource in BoughtResources)
		{
			boughtResource.Deconstruct(out key, out value);
			ID<ResourceRules> resourceType2 = key;
			if (value != 0 && !resourceTypes.Contains(resourceType2))
			{
				resourceTypes.Add(resourceType2);
			}
		}
		resourceTypes.Sort(_Compare);
		static int _Compare(ID<ResourceRules> type1, ID<ResourceRules> type2)
		{
			int i1 = GameApp.Rules.Resources.IndexOf(type1.GetResourceRules(), null);
			int i2 = GameApp.Rules.Resources.IndexOf(type2.GetResourceRules(), null);
			return i1.CompareTo(i2);
		}
	}
}
