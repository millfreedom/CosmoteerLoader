namespace Cosmoteer.Ships.Networks.Queries;

internal interface ISubnetworkQueryDataEntry<out TDataSource>
{
	TDataSource DataSource { get; }
}
