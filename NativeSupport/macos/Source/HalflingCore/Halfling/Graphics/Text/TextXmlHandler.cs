using System.Xml;

namespace Halfling.Graphics.Text;

/// <summary>
/// Given an XmlReader whose position is at a custom-named XML node, returns the text to be rendered
/// for that node. The returned text may itself contain XML that will be further formatted.
/// </summary>
public delegate string TextXmlHandler(XmlReader reader);
