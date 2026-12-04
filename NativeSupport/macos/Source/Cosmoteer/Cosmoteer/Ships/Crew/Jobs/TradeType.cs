namespace Cosmoteer.Ships.Crew.Jobs;

/// <summary>
/// Identifies that type of trade (if any) that a ResourceTransferJob is doing.
/// </summary>
internal enum TradeType
{
	/// <summary>
	/// No resource trade is happening.
	/// </summary>
	None,
	/// <summary>
	/// The player is buying resources for money.
	/// </summary>
	Buy,
	/// <summary>
	/// The player is buying back sold resources.
	/// </summary>
	BuyBack,
	/// <summary>
	/// The player is selling resources for money.
	/// </summary>
	Sell,
	/// <summary>
	/// The player is selling back bought resources at full price.
	/// </summary>
	SellBack,
	/// <summary>
	/// A trade is happening between NPC ships. (No money should be checked or change hands.)
	/// </summary>
	NpcTrade,
	/// <summary>
	/// The player is picking up resources that were pre-purchased from the source.
	/// </summary>
	PrePurchased,
	/// <summary>
	/// The player is returning resources that were pre-purchased from the source.
	/// </summary>
	PrePurchasedReturn
}
