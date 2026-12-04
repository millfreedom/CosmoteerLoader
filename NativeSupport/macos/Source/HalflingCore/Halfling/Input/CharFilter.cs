namespace Halfling.Input;

/// <summary>
/// Given the specified character, returns the character that it should be interpreted as.
/// Should return the null character if the specified character should be discarded.
/// </summary>
public delegate char CharFilter(char typedChar);
