namespace Halfling.Graphics.Text;

/// <summary>
/// Takes a character typed by the user and returns the character that should actually be rendered.
/// </summary>
public delegate char CharacterMask(char toMask);
