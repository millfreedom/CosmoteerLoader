using System;
using Halfling.ObjectText;

namespace Halfling.Serialization.ObjectText;

/// <summary>
/// Implements the IObjectSaver interface to save objects to ObjectText nodes.
/// </summary>
public class ObjectTextObjectSaver : IObjectSaver
{
	private readonly ObjectTextSerializer _serializer;

	/// <summary>
	/// Gets the ObjectText node to which the object should be saved.
	/// </summary>
	public IOTNode Node { get; }

	/// <summary>
	/// Creates a new ObjectTextObjectSaver that saves objects to the specified node using the specified Serializer.
	/// </summary>
	public ObjectTextObjectSaver(IOTNode node, ObjectTextSerializer serializer)
	{
		Node = node;
		_serializer = serializer;
	}

	/// <summary>
	/// Writes the specified object of the specified type, but does not actually save out the file.
	/// </summary>
	public void Write(object obj, Type type, IOTFormatter? formatter = null)
	{
		_serializer.Write(Node, obj, type);
		if (formatter != null)
		{
			Node.Format(formatter);
		}
	}

	/// <summary>
	/// Saves the files written to by this object saver.
	/// </summary>
	public void SaveFiles()
	{
		Node.FileRoot.Save();
	}
}
