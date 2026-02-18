using Newtonsoft.Json;
using PX.Commerce.Core;
using PX.Commerce.Objects;

namespace PX.Commerce.Shopify.API.GraphQL;

/// <summary>
/// Transaction fee related to an order transaction.
/// </summary>
[GraphQLObject(TypeNameInNodeInterface = "TransactionFee")]
public class OrderTransactionFeeGQL: BCAPIEntity, INode, ICharge
{
	/// <summary>
	/// A globally-unique identifier.
	/// </summary>
	[JsonProperty("id")]
	[GraphQLField("id", GraphQLConstants.DataType.Scalar, GraphQLConstants.ScalarType.ID)]
	public string Id { get; set; }

	/// <summary>
	/// Name of the credit card flat fee.
	/// </summary>
	[JsonProperty("flatFeeName", NullValueHandling = NullValueHandling.Ignore)]
	[GraphQLField("flatFeeName", GraphQLConstants.DataType.Scalar, GraphQLConstants.ScalarType.String)]
	public string FlatFeeName { get; set; }

	/// <summary>
	/// Name of the credit card rate.
	/// </summary>
	[JsonProperty("rateName", NullValueHandling = NullValueHandling.Ignore)]
	[GraphQLField("rateName", GraphQLConstants.DataType.Scalar, GraphQLConstants.ScalarType.String)]
	public string RateName { get; set; }

	/// <summary>
	/// Amount of the fee.
	/// </summary>
	[JsonProperty("amount")]
	[GraphQLField("amount", GraphQLConstants.DataType.Object, typeof(Money))]
	public Money Amount { get; set; }

	/// <summary>
	/// Flat rate charge for a transaction.
	/// </summary>
	[JsonProperty("flatFee")]
	[GraphQLField("flatFee", GraphQLConstants.DataType.Object, typeof(Money))]
	public Money FlatFee { get; set; }

	/// <summary>
	/// Percentage charge.
	/// </summary>
	[JsonProperty("rate")]
	[GraphQLField("rate", GraphQLConstants.DataType.Scalar, GraphQLConstants.ScalarType.Decimal)]
	public decimal Rate { get; set; }

	/// <summary>
	/// Tax amount charged on the fee.
	/// </summary>
	[JsonProperty("taxAmount")]
	[GraphQLField("taxAmount", GraphQLConstants.DataType.Object, typeof(Money))]
	public Money TaxAmount { get; set; }

	/// <summary>
	/// Name of the type of fee.
	/// </summary>
	[JsonProperty("type")]
	[GraphQLField("type", GraphQLConstants.DataType.Scalar, GraphQLConstants.ScalarType.String)]
	public string Type { get; set; }

	/// <summary>
	/// Gets or sets the rate conversion between shop and presentment currencies.
	/// </summary>
	[JsonIgnore]
	public decimal? RateToApply { get; set; } = decimal.One;

	/// <inheritdoc/>
	[JsonIgnore]
	public decimal ChargedAmount
	{
		get
		{
			if (Amount?.Amount is decimal amount && RateToApply is decimal rate)
				return amount * rate;

			return decimal.Zero;
		}
	}

	/// <inheritdoc/>
	[JsonIgnore]
	public string ChargeDescription => Type;
}
