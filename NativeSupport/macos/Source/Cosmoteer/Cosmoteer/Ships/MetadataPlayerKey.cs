namespace Cosmoteer.Ships;

/// <summary>
/// Stores a key that can be used to identify a particular player in a multiplayer game for the purposes of associated ship metadata with them.
/// </summary>
internal record struct MetadataPlayerKey(int Index, int SubIndex);
