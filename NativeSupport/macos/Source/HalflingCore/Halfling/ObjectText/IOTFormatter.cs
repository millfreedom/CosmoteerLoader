namespace Halfling.ObjectText;

/// <summary>
/// Exposes methods that format various types of ObjectText nodes.
/// </summary>
public interface IOTFormatter
{
	void Format(OTFile node, ref string insignificant1);

	void Format(OTListNodeEx node, ref bool colon, ref string insignificant1);

	void Format(OTListedReferenceNode node, ref string insignificant1, ref string insignificant2, ref string terminator);

	void Format(OTListedListNode node, ref string insignificant1, ref string terminator);

	void Format(OTListedGroupNode node, ref string insignificant1, ref string terminator);

	void Format(OTListedFieldNode node, ref string insignificant1, ref string terminator);

	void Format(OTListedVoidNode node, ref string insignificant1, ref string terminator);

	void Format(OTListNode node, string[] bodyInsignificants);

	void Format(OTInheritanceReferenceNode node, ref string insignificant1, ref string terminator);

	void Format(OTInheritanceListNode node, ref string insignificant1, string[] bodyInsignificants);

	void Format(OTGroupNodeEx node, ref bool colon, ref string insignificant1);

	void Format(OTGroupedReferenceNode node, ref string insignificant1, ref string insignificant2, ref string insignificant3, ref string insignificant4, ref string terminator);

	void Format(OTGroupedListNode node, ref string insignificant1, ref string equals, ref string insignificant2, ref string insignificant3, ref string terminator);

	void Format(OTGroupedGroupNode node, ref string insignificant1, ref string equals, ref string insignificant2, ref string insignificant3, ref string terminator);

	void Format(OTGroupedFieldNode node, ref string insignificant1, ref string insignificant2, ref string insignificant3, ref string terminator);

	void Format(OTGroupedVoidNode node, ref string insignificant1, ref string terminator);

	void Format(OTGroupNode node, string[] bodyInsignificants);
}
