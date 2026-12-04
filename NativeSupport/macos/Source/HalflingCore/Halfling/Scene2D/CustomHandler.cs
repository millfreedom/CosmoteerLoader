namespace Halfling.Scene2D;

public delegate void CustomHandler<in T>(int bucket, T[] array, int startIndex, int count);
