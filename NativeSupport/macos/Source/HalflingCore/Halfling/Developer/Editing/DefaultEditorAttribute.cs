using System;
using System.Collections.Generic;

namespace Halfling.Developer.Editing;

/// <summary>
/// Marks the specified class or struct as a custom editor that should be automatically registered.
/// The class or struct should implement the IEditor interface.
/// </summary>
[AttributeUsage(AttributeTargets.Class | AttributeTargets.Struct)]
public class DefaultEditorAttribute : Attribute
{
	private static readonly Dictionary<Type, IEditor> _editorInstances = new Dictionary<Type, IEditor>();

	/// <summary>
	/// Returns all of the default editors in the currently-loaded assemblies that implement the IEditor interface.
	/// </summary>
	public static IEnumerable<IEditor> GetDefaultEditors()
	{
		foreach (var item in Util.GetTypesWithAttribute<DefaultEditorAttribute>(typeof(IEditor)))
		{
			Type t = item.Type;
			IEditor instance;
			lock (_editorInstances)
			{
				if (!_editorInstances.TryGetValue(t, out instance))
				{
					instance = (IEditor)Activator.CreateInstance(t);
					_editorInstances.Add(t, instance);
				}
			}
			yield return instance;
		}
	}
}
