using System;

namespace Halfling.Scene2D.Networking;

/// <summary>
/// Specifies which components of a SceneNode's transform are persisted over the network.
/// </summary>
[Flags]
public enum TransformPersistFlags
{
	Location = 1,
	Rotation = 2,
	Scale = 4,
	All = Location | Rotation | Scale,
	/// <summary>
	/// Location and rotation, but not scale.
	/// </summary>
	Default = 3
}
