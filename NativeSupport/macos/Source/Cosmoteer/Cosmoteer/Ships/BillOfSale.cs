using System;
using System.Collections.Generic;
using System.Text;
using Cosmoteer.Data;
using Cosmoteer.Localization;
using Cosmoteer.Resources;
using Halfling;
using Halfling.Pooling;

namespace Cosmoteer.Ships;

/// <summary>
/// Stores a breakdown of all costs and refunds required to apply a ShipUpdateInfo.
/// </summary>
internal class BillOfSale : ReferenceCounted
{
	/// <summary>
	/// Refers to a single item/price in a BillOfSale.
	/// </summary>
	public struct Item
	{
		public int Count;

		public ShipCost TotalCost;
	}

	public readonly ShipCost TotalRepairsCost = ShipCost.Alloc();

	public int CrewHired;

	public readonly SortedDictionary<string, Item> ConstructionCosts = new SortedDictionary<string, Item>();

	public readonly SortedDictionary<string, Item> DeconstructionRefunds = new SortedDictionary<string, Item>();

	public readonly SortedDictionary<ID<ResourceRules>, Item> ResourcePurchases = new SortedDictionary<ID<ResourceRules>, Item>();

	/// <summary>
	/// Sets up the recycler to work with BillOfSale.
	/// </summary>
	static BillOfSale()
	{
		ObjectPool<BillOfSale>.Allocator = () => new BillOfSale();
		ObjectPool<BillOfSale>.Initializer = delegate(ref BillOfSale bos)
		{
			bos._refCount = 1;
		};
	}

	/// <summary>
	/// Private constructor to enforce Alloc/Free pattern.
	/// </summary>
	private BillOfSale()
	{
	}

	/// <summary>
	/// Removes all of the data from this BillOfSale.
	/// </summary>
	public void Clear()
	{
		TotalRepairsCost.Clear();
		CrewHired = 0;
		foreach (Item value in ConstructionCosts.Values)
		{
			value.TotalCost.Dispose();
		}
		ConstructionCosts.Clear();
		foreach (Item value2 in DeconstructionRefunds.Values)
		{
			value2.TotalCost.Dispose();
		}
		DeconstructionRefunds.Clear();
		foreach (Item value3 in ResourcePurchases.Values)
		{
			value3.TotalCost.Dispose();
		}
		ResourcePurchases.Clear();
	}

	/// <summary>
	/// Adds a construction cost to this BillOfSale.
	/// </summary>
	public void AddConstructionCost(string itemName, ShipCost costPerItem, int count = 1)
	{
		if (costPerItem == null)
		{
			throw new ArgumentNullException("costPerItem");
		}
		if (!ConstructionCosts.TryGetValue(itemName, out var item))
		{
			item = new Item
			{
				Count = 0,
				TotalCost = ShipCost.Alloc()
			};
		}
		item.Count += count;
		item.TotalCost.AddCosts(costPerItem, count);
		ConstructionCosts[itemName] = item;
	}

	/// <summary>
	/// Adds a deconstruction refund to this BillOfSale.
	/// </summary>
	public void AddDeconstructionRefund(string itemName, ShipCost refundPerItem, int count = 1)
	{
		if (refundPerItem == null)
		{
			throw new ArgumentNullException("refundPerItem");
		}
		if (!DeconstructionRefunds.TryGetValue(itemName, out var item))
		{
			item = new Item
			{
				Count = 0,
				TotalCost = ShipCost.Alloc()
			};
		}
		item.Count += count;
		item.TotalCost.AddCosts(refundPerItem, count);
		DeconstructionRefunds[itemName] = item;
	}

	/// <summary>
	/// Adds a cost to purchase a required resource.
	/// </summary>
	public void AddResourcePurchase(ID<ResourceRules> resourceType, ShipCost costPerResource, int count = 1)
	{
		if (costPerResource == null)
		{
			throw new ArgumentNullException("costPerResource");
		}
		if (!ResourcePurchases.TryGetValue(resourceType, out var item))
		{
			item = new Item
			{
				Count = 0,
				TotalCost = ShipCost.Alloc()
			};
		}
		item.Count += count;
		item.TotalCost.AddCosts(costPerResource, count);
		ResourcePurchases[resourceType] = item;
	}

	/// <summary>
	/// Returns the net total of all construction expenses combined.
	/// </summary>
	public ShipCost GetCostsSubtotal(bool removeResourcePurchases)
	{
		ShipCost total = ShipCost.Alloc();
		foreach (Item value in ConstructionCosts.Values)
		{
			total.AddCosts(value.TotalCost);
		}
		total.AddCosts(TotalRepairsCost);
		total.Credits += CrewHired * GameApp.Rules.Crew.CostPerCrew;
		if (removeResourcePurchases)
		{
			foreach (var (resourcetype, item2) in ResourcePurchases)
			{
				if (total.Resources.TryGetValue(resourcetype, out var amount))
				{
					total.Resources[resourcetype] = amount - item2.Count;
				}
			}
		}
		return total;
	}

	/// <summary>
	/// Returns the net total of all construction refunds combined.
	/// </summary>
	public ShipCost GetRefundsSubtotal()
	{
		ShipCost total = ShipCost.Alloc();
		foreach (Item value in DeconstructionRefunds.Values)
		{
			total.AddCosts(value.TotalCost);
		}
		return total;
	}

	/// <summary>
	/// Returns the net total cost or refund of all expenses and refunds combined.
	/// </summary>
	public ShipCost GetTotalCostOrRefund()
	{
		ShipCost ret = ShipCost.Alloc();
		using ShipCost expenses = GetCostsSubtotal(removeResourcePurchases: true);
		ret.AddCosts(expenses);
		using ShipCost refunds = GetRefundsSubtotal();
		ret.AddCosts(refunds);
		foreach (Item value in ResourcePurchases.Values)
		{
			ret.AddCosts(value.TotalCost);
		}
		return ret;
	}

	/// <summary>
	/// Returns the XML-formatted string representation of this BillOfSale.
	/// </summary>
	public override string ToString()
	{
		using TempStringBuilder tsb = TempStringBuilder.Alloc();
		StringBuilder sb = tsb;
		if (!TotalRepairsCost.IsEmpty)
		{
			sb.Append(Strings.FormatText("BillOfSale/RepairsFmt", TotalRepairsCost.GetXmlCostText()) + "\n\n");
		}
		string key;
		Item value;
		if (ConstructionCosts.Count > 0)
		{
			sb.AppendLine(Strings.GetText("BillOfSale/ConstructionExpenses"));
			foreach (KeyValuePair<string, Item> constructionCost in ConstructionCosts)
			{
				constructionCost.Deconstruct(out key, out value);
				string name = key;
				Item item = value;
				sb.AppendLine(Strings.FormatText("BillOfSale/ItemCostFmt", item.Count, StringTools.EscapeForXml(name), item.TotalCost.GetXmlCostText()));
			}
			sb.AppendLine();
		}
		if (DeconstructionRefunds.Count > 0)
		{
			sb.AppendLine(Strings.GetText("BillOfSale/DeconstructionRefunds"));
			foreach (KeyValuePair<string, Item> deconstructionRefund in DeconstructionRefunds)
			{
				deconstructionRefund.Deconstruct(out key, out value);
				string name2 = key;
				Item item2 = value;
				sb.AppendLine(Strings.FormatText("BillOfSale/ItemRefundFmt", item2.Count, StringTools.EscapeForXml(name2), item2.TotalCost.GetXmlCostText()));
			}
			sb.AppendLine();
		}
		if (CrewHired > 0)
		{
			int totalMoney = CrewHired * GameApp.Rules.Crew.CostPerCrew;
			sb.AppendLine(Strings.FormatText("BillOfSale/HireCrewFmt", CrewHired, totalMoney.ToXmlCostString()));
			sb.AppendLine();
		}
		else if (CrewHired < 0)
		{
			int totalMoney2 = CrewHired * GameApp.Rules.Crew.CostPerCrew;
			sb.AppendLine(Strings.FormatText("BillOfSale/FireCrewFmt", -CrewHired, totalMoney2.ToXmlCostString()));
			sb.AppendLine();
		}
		using ShipCost totalExpenses = GetCostsSubtotal(removeResourcePurchases: false);
		using ShipCost totalRefunds = GetRefundsSubtotal();
		if (!totalExpenses.IsEmpty && !totalRefunds.IsEmpty)
		{
			sb.AppendLine(Strings.FormatText("BillOfSale/ExpensesSubtotalFmt", totalExpenses.GetXmlCostText()));
			sb.AppendLine(Strings.FormatText("BillOfSale/RefundsSubtotalFmt", totalRefunds.GetXmlCostText()));
			sb.AppendLine();
		}
		if (ResourcePurchases.Count > 0)
		{
			sb.AppendLine(Strings.GetText("BillOfSale/ResourcePurchases"));
			foreach (KeyValuePair<ID<ResourceRules>, Item> resourcePurchase in ResourcePurchases)
			{
				resourcePurchase.Deconstruct(out var key2, out value);
				ID<ResourceRules> resourceType = key2;
				Item item3 = value;
				ResourceRules rr = resourceType.GetResourceRules();
				sb.AppendLine(Strings.FormatText("BillOfSale/ItemCostFmt", item3.Count, $"{rr.TextIconXml}{rr.NameKey}", item3.TotalCost.GetXmlCostText()));
			}
			sb.AppendLine();
		}
		using ShipCost netTotal = GetTotalCostOrRefund();
		using ShipCost netExpenses = ShipCost.Alloc();
		netExpenses.AddOnlyExpenses(netTotal);
		if (!netExpenses.IsEmpty)
		{
			sb.AppendLine(Strings.FormatText("BillOfSale/TotalCostFmt", netExpenses.GetXmlCostText()));
		}
		using ShipCost netRefunds = ShipCost.Alloc();
		netRefunds.AddOnlyRefunds(netTotal);
		if (!netRefunds.IsEmpty)
		{
			sb.AppendLine(Strings.FormatText("BillOfSale/TotalRefundFmt", netRefunds.GetXmlCostText()));
		}
		return sb.ToString().Trim();
	}

	/// <summary>
	/// Returns an unused BillOfSale, taking one from the unused list or returning a brand new one if there are no unused.
	/// </summary>
	public static BillOfSale Alloc()
	{
		return ObjectPool<BillOfSale>.Alloc();
	}

	/// <summary>
	/// Will be called when this object's reference count becomes zero.
	/// </summary>
	protected override void Destroy()
	{
		Clear();
		ObjectPool<BillOfSale>.Recycle(this);
	}
}
