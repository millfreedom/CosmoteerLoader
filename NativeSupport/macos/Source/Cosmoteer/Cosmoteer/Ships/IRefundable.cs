namespace Cosmoteer.Ships;

public interface IRefundable
{
	int Cost { get; }

	float FractionalNonPlayerRefund { get; }
}
