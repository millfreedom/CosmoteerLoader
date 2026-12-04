namespace Halfling.Gui.Quick;

/// <summary>
/// Specifies which phase of operation a quick-mode callback is operating in.
/// </summary>
public enum QuickGuiPhase
{
	/// <summary>
	/// The callback is not currently occuring and neither DeclareWidget or RetrieveWidget should be called.
	/// </summary>
	None,
	/// <summary>
	/// The widgets are being declared and initialized using the input settings. Only DeclareWidget may be called.
	/// </summary>
	Declaration,
	/// <summary>
	/// The widgets have responded to player input and the output can be retrieved. Only RetrieveWidget may be called.
	/// </summary>
	Output
}
