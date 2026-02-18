using Newtonsoft.Json;
using Newtonsoft.Json.Converters;
using System.Runtime.Serialization;

namespace PX.Commerce.Shopify.API.GraphQL
{
	/// <summary>
	/// The valid discount types that can be applied to a draft order.
	/// </summary>
	[JsonConverter(typeof(StringEnumConverter))]
	public enum DraftOrderAppliedDiscountType
	{
		/// <summary>
		/// A fixed amount in the store's currency.
		/// </summary>
		[EnumMember(Value = "FIXED_AMOUNT")]
		FixedAmount = 0,

		/// <summary>
		/// percentage: Applies a discount of amount as a percentage of the order total.
		/// </summary>
		[EnumMember(Value = "PERCENTAGE")]
		Percentage = 1,
	}
}
