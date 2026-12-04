using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using Halfling.Events;
using Halfling.Gui.Components.Children;

namespace Halfling.Gui.Components.DataBinding;

/// <summary>
/// Binds a WidgetChildren component to an IDataSource collection, adding, updating, and removing the children as necessary.
/// </summary>
public class DataBinder<TChild, TData> : IDisposable where TChild : class, IChildWidget
{
	/// <summary>
	/// Creates and returns a new widget for the specified data.
	/// </summary>
	public delegate TChild WidgetCreator(TData data);

	/// <summary>
	/// Updates the specified widget according to the specified data.
	/// </summary>
	public delegate void WidgetUpdater(TChild widget, TData data);

	private readonly WidgetCreator _creator;

	private readonly WidgetUpdater? _updater;

	private IDataSource<TData>? p_dataSource;

	/// <summary>
	/// Gets the WidgetChildren component containing the children that will be managed by this DataBinder.
	/// </summary>
	public WidgetChildren<TChild> Children { get; }

	/// <summary>
	/// Gets or sets the source of the data that will be used to create the child widgets.
	/// </summary>
	public IDataSource<TData>? DataSource
	{
		get
		{
			return p_dataSource;
		}
		set
		{
			if (value != p_dataSource)
			{
				if (p_dataSource != null)
				{
					WeakEventHandler.Unsubscribe<IDataSource<TData>, DataRangeEventArgs>(p_dataSource, "DataRangeAdded", OnDataRangeAdded);
					WeakEventHandler.Unsubscribe<IDataSource<TData>, DataRangeEventArgs>(p_dataSource, "DataRangeUpdated", OnDataRangeUpdated);
					WeakEventHandler.Unsubscribe<IDataSource<TData>, DataRangeEventArgs>(p_dataSource, "DataRangeRemoved", OnDataRangeRemoved);
					Children.Clear();
				}
				p_dataSource = value;
				if (p_dataSource != null)
				{
					WeakEventHandler.Subscribe<IDataSource<TData>, DataRangeEventArgs>(p_dataSource, "DataRangeAdded", OnDataRangeAdded);
					WeakEventHandler.Subscribe<IDataSource<TData>, DataRangeEventArgs>(p_dataSource, "DataRangeUpdated", OnDataRangeUpdated);
					WeakEventHandler.Subscribe<IDataSource<TData>, DataRangeEventArgs>(p_dataSource, "DataRangeRemoved", OnDataRangeRemoved);
					OnDataRangeAdded(p_dataSource, new DataRangeEventArgs(0, p_dataSource.Count));
				}
			}
		}
	}

	/// <summary>
	/// Creates a new DataBinder that binds the specified WidgetChildren component to the specified IDataSource.
	/// </summary>
	/// <param name="children">The WidgetChildren component to which children will be added and removed according to the data source. Must not contain *any* children not created by this DataBinder.</param>
	/// <param name="dataSource">The source of data used to populate the children.</param>
	/// <param name="widgetCreator">The callback to invoke when a new widget needs to be created for a particular data.</param>
	/// <param name="widgetUpdater">If not null, the callback to invoke when a widget needs to be updated with new data. If null, the widget will be destroyed and re-created using the widgetCreator callback.</param>
	public DataBinder(WidgetChildren<TChild> children, IDataSource<TData> dataSource, WidgetCreator widgetCreator, WidgetUpdater? widgetUpdater = null)
	{
		if (children == null)
		{
			throw new ArgumentNullException("children");
		}
		if (widgetCreator == null)
		{
			throw new ArgumentNullException("widgetCreator");
		}
		if (children.Count > 0)
		{
			throw new ArgumentException("The specified WidgetChildren component already has children.");
		}
		_creator = widgetCreator;
		_updater = widgetUpdater;
		Children = children;
		DataSource = dataSource;
	}

	/// <summary>
	/// Creates a new DataBinder that binds the specified WidgetChildren component to the specified unchanging list.
	/// </summary>
	/// <param name="children">The WidgetChildren component to which children will be added and removed according to the data source. Must not contain *any* children not created by this DataBinder.</param>
	/// <param name="staticList">A list that will be used to create the children. The contents of this list is assumed to never change.</param>
	/// <param name="widgetCreator">The callback to invoke when a new widget needs to be created for a particular data.</param>
	/// <param name="widgetUpdater">If not null, the callback to invoke when a widget needs to be updated with new data. If null, the widget will be destroyed and re-created using the widgetCreator callback.</param>
	public DataBinder(WidgetChildren<TChild> children, IList<TData> staticList, WidgetCreator widgetCreator, WidgetUpdater? widgetUpdater = null)
		: this(children, (IDataSource<TData>)new DataSourceWrapper<TData>(staticList), widgetCreator, widgetUpdater)
	{
	}

	/// <summary>
	/// Turns off the data binding.
	/// </summary>
	void IDisposable.Dispose()
	{
		DataSource = null;
	}

	/// <summary>
	/// Returns the data that corresponds with the specified widget.
	/// </summary>
	public TData GetDataForWidget(TChild widget)
	{
		if (TryGetDataForWidget(widget, out var ret))
		{
			return ret;
		}
		throw new InvalidOperationException("Could not find the specified widget in the bound children.");
	}

	/// <summary>
	/// Attempts to retrieve the data that corresponds with the specified widget.
	/// </summary>
	/// <param name="data">The data if found, or default(TData) if not.</param>
	/// <returns>Whether or not data was found that corresponds with the specified widget.</returns>
	public bool TryGetDataForWidget(TChild widget, [MaybeNullWhen(false)] out TData data)
	{
		if (widget == null)
		{
			throw new ArgumentNullException("widget");
		}
		if (DataSource == null)
		{
			throw new InvalidOperationException("No data source is currently being bound.");
		}
		int index = Children.IndexOf(widget);
		if (index >= 0)
		{
			data = DataSource[index];
			return true;
		}
		data = default;
		return false;
	}

	/// <summary>
	/// Returns whether there exists data that corresponds with the specified widget.
	/// </summary>
	public bool HasDataForWidget(TChild widget)
	{
		if (widget == null)
		{
			throw new ArgumentNullException("widget");
		}
		if (DataSource == null)
		{
			throw new InvalidOperationException("No data source is currently being bound.");
		}
		return Children.Contains(widget);
	}

	/// <summary>
	/// Returns the widget that corresponds with the first occurrence of the specified data.
	/// </summary>
	public TChild GetWidgetForData(TData data)
	{
		if (TryGetWidgetForData(data, out var ret))
		{
			return ret;
		}
		throw new InvalidOperationException("Could not find the specified data in the data source.");
	}

	/// <summary>
	/// Attempts to retrieve the widget that corresponds with the first occurrence of the specified data.
	/// </summary>
	/// <param name="widget">The widget if found, or null if not.</param>
	/// <returns>Whether or not a widget was found that corresponds with the specified data.</returns>
	public bool TryGetWidgetForData(TData? data, [MaybeNullWhen(false)] out TChild widget)
	{
		if (DataSource == null)
		{
			throw new InvalidOperationException("No data source is currently being bound.");
		}
		for (int i = 0; i < DataSource.Count; i++)
		{
			if (object.Equals(DataSource[i], data))
			{
				widget = Children[i];
				return true;
			}
		}
		widget = null;
		return false;
	}

	/// <summary>
	/// Returns whether there exists a widget that corresponds with the specified data.
	/// </summary>
	public bool HasWidgetForData(TData? data)
	{
		if (DataSource == null)
		{
			throw new InvalidOperationException("No data source is currently being bound.");
		}
		for (int i = 0; i < DataSource.Count; i++)
		{
			if (object.Equals(DataSource[i], data))
			{
				return true;
			}
		}
		return false;
	}

	/// <summary>
	/// Called when a range of data elements have been added.
	/// </summary>
	private void OnDataRangeAdded(object? sender, DataRangeEventArgs e)
	{
		for (int i = e.StartIndex; i < e.StartIndex + e.Count; i++)
		{
			TData data = DataSource[i];
			TChild newWidget = _creator(data);
			Children.Insert(i, newWidget);
		}
	}

	/// <summary>
	/// Called when a range of data elements have been updated.
	/// </summary>
	private void OnDataRangeUpdated(object? sender, DataRangeEventArgs e)
	{
		if (_updater != null)
		{
			for (int i = e.StartIndex; i < e.StartIndex + e.Count; i++)
			{
				TData data = DataSource[i];
				TChild widget = Children[i];
				_updater(widget, data);
			}
		}
		else
		{
			for (int j = e.StartIndex; j < e.StartIndex + e.Count; j++)
			{
				TData data2 = DataSource[j];
				TChild newWidget = _creator(data2);
				Children[j] = newWidget;
			}
		}
	}

	/// <summary>
	/// Called when a range of data elements have been removed.
	/// </summary>
	private void OnDataRangeRemoved(object? sender, DataRangeEventArgs e)
	{
		for (int i = 0; i < e.Count; i++)
		{
			Children.RemoveAt(e.StartIndex);
		}
	}
}
