using Cosmoteer.Ships.Parts.Ftl;
using Halfling.Geometry;

namespace Cosmoteer.Game.Gui.Build;

/// <summary>
/// Stores information about an FTL drive that might be added to a ship.
/// </summary>
internal record struct PendingFtlDrive(FtlDriveRules Rules, Vector2 Location, IntRect PartRect);
