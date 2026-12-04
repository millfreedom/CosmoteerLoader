using System.Runtime.CompilerServices;

namespace Cosmoteer.Ships.Parts.Commands;

/// <summary>
/// A part component that uses "command points", preventing the ship from being controlled
/// </summary>
internal class CommandConsumer : OperationalPartComponent
{
	/// <summary>
	/// Contains methods of CommandManager that should only be called by CommandConsumer.
	/// </summary>
	public interface ICommandManagerMembers
	{
		/// <summary>
		/// Should be called ONLY BY a CommandConsumer when it becomes operational.
		/// </summary>
		void OnCommandConsumerOperational(int commandPoints);

		/// <summary>
		/// Should be called ONLY BY a CommandConsumer when it becomes non-operational.
		/// </summary>
		void OnCommandConsumerNonOperational(int commandPoints);
	}

	/// <summary>
	/// Gets the rules for this CommandConsumer.
	/// </summary>
	public new CommandConsumerRules Rules
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return Unsafe.As<CommandConsumerRules>(base.Rules);
		}
	}

	/// <summary>
	/// Creates a new CommandConsumer component.
	/// </summary>
	public CommandConsumer(CommandConsumerRules rules)
		: base(rules)
	{
	}

	/// <summary>
	/// Called when this component becomes operational.
	/// </summary>
	protected sealed override void OnOperational()
	{
		((ICommandManagerMembers)Ship.Commands).OnCommandConsumerOperational(Rules.CommandPoints);
	}

	/// <summary>
	/// Called when this component becomes non-operational.
	/// </summary>
	protected override void OnNonOperational()
	{
		((ICommandManagerMembers)Ship.Commands).OnCommandConsumerNonOperational(Rules.CommandPoints);
	}
}
