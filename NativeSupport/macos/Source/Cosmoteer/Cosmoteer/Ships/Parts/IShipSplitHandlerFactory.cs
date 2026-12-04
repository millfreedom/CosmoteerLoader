namespace Cosmoteer.Ships.Parts;

/// <summary>
/// Creates instances of <see cref="T:Cosmoteer.Ships.Parts.IShipSplitHandler" />.
/// </summary>
internal interface IShipSplitHandlerFactory
{
	IShipSplitHandler CreateHandler(Ship sourceShip);
}
