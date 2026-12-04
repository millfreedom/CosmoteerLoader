using System.Diagnostics.CodeAnalysis;
using System.IO;

namespace Halfling.ObjectText;

/// <summary>
/// Exposes methods and properties common to all nodes in a data tree.
/// </summary>
public interface IOTNode
{
	/// <summary>
	/// Gets the parent of this node.
	/// </summary>
	OTParentNode? Parent { get; }

	/// <summary>
	/// Gets the OTFile in which this node resides.
	/// </summary>
	OTFile? FileRoot { get; }

	/// <summary>
	/// Gets the original OTFile that was deliberately loaded by the application and not automatically loaded to follow a reference.
	/// </summary>
	OTFile? OriginalRoot { get; }

	/// <summary>
	/// Gets the name or string-formatted index of this node.
	/// </summary>
	string Name { get; }

	/// <summary>
	/// Gets the index of this node within its parent.
	/// </summary>
	int Index { get; }

	/// <summary>
	/// Gets the depth in FileRoot of this node.
	/// </summary>
	int FileDepth { get; }

	/// <summary>
	/// Gets the full path of this node including its file.
	/// </summary>
	string PathWithFile { get; }

	/// <summary>
	/// Gets the path of this node in its file but excluding its file.
	/// </summary>
	string PathInFile { get; }

	/// <summary>
	/// Gets the line and character position of this node in its file.
	/// This is the position at which it was originally read; it will not be updated if the node graph changes in memory.
	/// </summary>
	LineCharPosition FilePos { get; }

	/// <summary>
	/// Gets the full path of this node including its file with the line and character position appended.
	/// This string will NOT be a valid node path.
	/// </summary>
	string PathAndPosWithFile { get; }

	/// <summary>
	/// Gets the text that defines this node.
	/// </summary>
	string GetDefiningText();

	/// <summary>
	/// Gets text that defines this node excluding superfluous whitespace and comments.
	/// </summary>
	string GetSignificantText();

	/// <summary>
	/// Writes the text that defines this node to the specified TextWriter.
	/// </summary>
	void WriteTo(TextWriter writer);

	/// <summary>
	/// Formats this node using the specified formatter.
	/// </summary>
	void Format(IOTFormatter formatter);

	/// <summary>
	/// Finds the node at the specified path relative to this OTNode.
	/// </summary>
	/// <param name="dereferenceFinalNode">If true and the node at the specified path is a reference, returns the node being referenced.</param>
	IOTNode FindAtPath(string path, bool dereferenceFinalNode = true);

	/// <summary>
	/// Finds the node at the specified path relative to this OTNode, along with its inheritance context.
	/// </summary>
	/// <param name="path">The path to navigate.</param>
	/// <param name="currentContext">The current inheritance context, which will be used and merged with any newly discovered inheritance during navigation.</param>
	/// <param name="foundNodeContext">The inheritance context for the found node, containing all relevant inheritance mappings.</param>
	/// <param name="dereferenceFinalNode">If true and the node at the specified path is a reference, returns the node being referenced.</param>
	/// <returns>The found node.</returns>
	IOTNode FindAtPath(string path, OTContext? currentContext, out OTContext? foundNodeContext, bool dereferenceFinalNode = true);

	/// <summary>
	/// Finds a node at the specified path or creates it if it doesn't exist.
	/// </summary>
	IOTNode MakeAtPath(string path);

	/// <summary>
	/// Finds a node at the specified path or creates it if it doesn't exist, along with its inheritance context.
	/// </summary>
	/// <param name="path">The path to navigate.</param>
	/// <param name="currentContext">The current inheritance context, which will be used and merged with any newly discovered inheritance during navigation.</param>
	/// <param name="foundNodeContext">The inheritance context for the found or created node, containing all relevant inheritance mappings.</param>
	/// <returns>The found or created node.</returns>
	IOTNode MakeAtPath(string path, OTContext? currentContext, out OTContext? foundNodeContext);

	/// <summary>
	/// Attemps to find the node at the specified path relative to this OTNode.
	/// </summary>
	/// <param name="node">The found node or null if it was not found.</param>
	/// <param name="dereferenceFinalNode">If true and the node at the specified path is a reference, outputs the node being referenced.</param>
	/// <returns>Whether the node was found.</returns>
	bool TryFindAtPath(string path, [NotNullWhen(true)] out IOTNode? node, bool dereferenceFinalNode = true);

	/// <summary>
	/// Attempts to find the OTNode at the specified path relative to this OTNode, along with its inheritance context.
	/// </summary>
	/// <param name="path">The path to navigate.</param>
	/// <param name="node">The found node or null if it was not found.</param>
	/// <param name="currentContext">The current inheritance context, which will be used and merged with any newly discovered inheritance during navigation.</param>
	/// <param name="foundNodeContext">The inheritance context for the found node, containing all relevant inheritance mappings.</param>
	/// <param name="dereferenceFinalNode">If true and the node at the specified path is a reference, outputs the node being referenced.</param>
	/// <returns>Whether the node was found.</returns>
	bool TryFindAtPath(string path, [NotNullWhen(true)] out IOTNode? node, OTContext? currentContext, out OTContext? foundNodeContext, bool dereferenceFinalNode = true);

	/// <summary>
	/// Returns whether there exists a node at the specified path relative to this OTNode.
	/// </summary>
	/// <param name="dereferenceFinalNode">If true and the node at the specified path is a reference, returns true only if the reference is valid.</param>
	bool ExistsAtPath(string path, bool dereferenceFinalNode = true);

	/// <summary>
	/// Returns whether there exists a node at the specified path relative to this OTNode, using the specified inheritance context.
	/// </summary>
	/// <param name="path">The path to navigate.</param>
	/// <param name="currentContext">The current inheritance context, which will be used during navigation.</param>
	/// <param name="dereferenceFinalNode">If true and the node at the specified path is a reference, returns true only if the reference is valid.</param>
	/// <returns>Whether a node exists at the specified path.</returns>
	bool ExistsAtPath(string path, OTContext? currentContext, bool dereferenceFinalNode = true);
}
