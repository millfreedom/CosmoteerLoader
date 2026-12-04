using Cosmoteer.Simulation;

namespace Cosmoteer.Modes;

/// <summary>
/// Creates a new SimModeManager for the specified SimRoot.
/// </summary>
internal delegate SimModeManager SimModeFactory(SimRoot game);
