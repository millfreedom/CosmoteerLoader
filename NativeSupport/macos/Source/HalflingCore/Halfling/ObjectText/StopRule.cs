namespace Halfling.ObjectText;

/// <summary>
/// Returns whether the specified token should cause reading of tokens to stop.
/// </summary>
public delegate bool StopRule(OTToken token);
