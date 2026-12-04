namespace Halfling.Application;

/// <summary>
/// Specifies the order in which the various parts of the game loop are executed.
/// </summary>
public enum GameLoopOrder
{
	/// <summary>
	/// The game loop will be executed in this order:
	/// 1. Input
	/// 2. Update
	/// 3. Draw
	/// 4. Present
	/// </summary>
	InputUpdateDrawPresent,
	/// <summary>
	/// The game loop will be executed in this order:
	/// 1. Update
	/// 2. Input
	/// 3. Draw
	/// 4. Present
	/// </summary>
	UpdateInputDrawPresent,
	/// <summary>
	/// The game loop will be executed in this order:
	/// 1. Input
	/// 2. Draw
	/// 3. Update
	/// 4. Present
	/// </summary>
	InputDrawUpdatePresent,
	/// <summary>
	/// The game loop will be executed in this order:
	/// 1. Update
	/// 2. Draw
	/// 3. Input
	/// 4. Present
	/// </summary>
	UpdateDrawInputPresent,
	/// <summary>
	/// The game loop will be executed in this order:
	/// 1. Draw
	/// 2. Input
	/// 3. Update
	/// 4. Present
	/// </summary>
	DrawInputUpdatePresent,
	/// <summary>
	/// The game loop will be executed in this order:
	/// 1. Draw
	/// 2. Update
	/// 3. Input
	/// 4. Present
	/// </summary>
	DrawUpdateInputPresent
}
