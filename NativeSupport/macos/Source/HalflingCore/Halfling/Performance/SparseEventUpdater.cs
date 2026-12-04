using System;

namespace Halfling.Performance;

public delegate THandler? SparseEventUpdater<THandler>(THandler? cur, THandler handler) where THandler : Delegate;
