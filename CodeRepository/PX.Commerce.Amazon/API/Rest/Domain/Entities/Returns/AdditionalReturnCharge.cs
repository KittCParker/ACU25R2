#nullable enable
using PX.Data;

namespace PX.Commerce.Amazon.API.Rest;

public class AdditionalReturnCharge
{
	private readonly decimal _origAmount;
	public decimal Amount => _origAmount * -1;
	public decimal Qty => 1m;

	public string Key { get; }
	public string ChargeType { get; }
	
	public AdditionalReturnCharge(string key, string chargeType, decimal amount)
	{
		if (string.IsNullOrWhiteSpace(key))
			throw new PXArgumentException(nameof(key));

		if (string.IsNullOrWhiteSpace(chargeType))
			throw new PXArgumentException(nameof(chargeType));

		Key = key;
		ChargeType = chargeType;
		_origAmount = amount;
	}
}
