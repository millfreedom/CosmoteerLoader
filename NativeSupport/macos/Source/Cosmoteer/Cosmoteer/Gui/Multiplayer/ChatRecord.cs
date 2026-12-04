using Halfling.Timing;

namespace Cosmoteer.Gui.Multiplayer;

/// <summary>
/// Stores the record of a single chat message.
/// </summary>
internal readonly record struct ChatRecord(string Text, Time Time, string? UniquePlayerKey);
