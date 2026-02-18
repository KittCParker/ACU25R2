#nullable enable

using Newtonsoft.Json;
using PX.Commerce.Core;

namespace PX.Commerce.Shopify.API.GraphQL;

/// <summary>
/// Represents the currency formats configured for the merchant. These formats are available to use within Liquid.
/// </summary>
public class CurrencyFormatsGQL : BCAPIEntity
{
	/// <summary>
	/// Gets or sets the Money without currency in HTML.
	/// </summary>
	[JsonProperty("moneyFormat")]
	[GraphQLField("moneyFormat", GraphQLConstants.DataType.Scalar, GraphQLConstants.ScalarType.String)]
	public string? MoneyFormat { get; set; }

	/// <summary>
	/// Gets or sets the Money without currency in emails.
	/// </summary>
	[JsonProperty("moneyInEmailsFormat")]
	[GraphQLField("moneyInEmailsFormat", GraphQLConstants.DataType.Scalar, GraphQLConstants.ScalarType.String)]
	public string? MoneyInEmailsFormat { get; set; }

	/// <summary>
	/// Gets or sets the Money with currency in HTML.
	/// </summary>
	[JsonProperty("moneyWithCurrencyFormat")]
	[GraphQLField("moneyWithCurrencyFormat", GraphQLConstants.DataType.Scalar, GraphQLConstants.ScalarType.String)]
	public string? MoneyWithCurrencyFormat { get; set; }

	/// <summary>
	/// Gets or sets the Money with currency in emails.
	/// </summary>
	[JsonProperty("moneyWithCurrencyInEmailsFormat")]
	[GraphQLField("moneyWithCurrencyInEmailsFormat", GraphQLConstants.DataType.Scalar, GraphQLConstants.ScalarType.String)]
	public string? MoneyWithCurrencyInEmailsFormat { get; set; }
}
