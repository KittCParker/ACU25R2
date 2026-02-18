#nullable enable

using Newtonsoft.Json;
using PX.Commerce.Core;

namespace PX.Commerce.Shopify.API.GraphQL;

/// <summary>
/// Payment details related to a transaction.
/// </summary>
public class PaymentDetails
{
	#region CardPaymentDetails
	/// <summary>
	/// Gets or sets the response code from the address verification system (AVS). The code is always a single letter.
	/// </summary>
	[JsonProperty("avsResultCode")]
	[GraphQLField("avsResultCode", GraphQLConstants.DataType.Scalar, GraphQLConstants.ScalarType.String, PaymentDetailsUnionNames.CardPaymentDetails)]
	[CommerceDescription(ShopifyCaptions.AvsResultCode, FieldFilterStatus.Skipped, FieldMappingStatus.Import)]
	public string? AvsResultCode { get; set; }

	/// <summary>
	/// Gets or sets the issuer identification number (IIN), formerly known as bank identification number (BIN) of the customer's credit card.
	/// This is made up of the first few digits of the credit card number.
	/// </summary>
	[JsonProperty("bin")]
	[GraphQLField("bin", GraphQLConstants.DataType.Scalar, GraphQLConstants.ScalarType.String, PaymentDetailsUnionNames.CardPaymentDetails)]
	[CommerceDescription(ShopifyCaptions.CreditCardBin, FieldFilterStatus.Skipped, FieldMappingStatus.Import)]
	public string? Bin { get; set; }

	/// <summary>
	/// Gets or sets the name of the company that issued the customer's credit card.
	/// </summary>
	[JsonProperty("company")]
	[GraphQLField("company", GraphQLConstants.DataType.Scalar, GraphQLConstants.ScalarType.String, PaymentDetailsUnionNames.CardPaymentDetails)]
	[CommerceDescription(ShopifyCaptions.Company, FieldFilterStatus.Skipped, FieldMappingStatus.Import)]
	public string? Company { get; set; }

	/// <summary>
	/// Gets or sets the response code from the credit card company indicating whether the customer entered the card security code, or card verification value, correctly.
	/// The code is a single letter or empty string.
	/// </summary>
	[JsonProperty("cvvResultCode")]
	[GraphQLField("cvvResultCode", GraphQLConstants.DataType.Scalar, GraphQLConstants.ScalarType.String, PaymentDetailsUnionNames.CardPaymentDetails)]
	[CommerceDescription(ShopifyCaptions.CvvResultCode, FieldFilterStatus.Skipped, FieldMappingStatus.Import)]
	public string? CvvResultCode { get; set; }

	/// <summary>
	/// Gets or sets the month in which the used credit card expires.
	/// </summary>
	[JsonProperty("expirationMonth")]
	[GraphQLField("expirationMonth", GraphQLConstants.DataType.Scalar, GraphQLConstants.ScalarType.String, PaymentDetailsUnionNames.CardPaymentDetails)]
	[CommerceDescription(ShopifyCaptions.CreditCardExpMonth, FieldFilterStatus.Skipped, FieldMappingStatus.Import)]
	public int? ExpirationMonth { get; set; }

	/// <summary>
	/// Gets or sets the year in which the used credit card expires.
	/// </summary>
	[JsonProperty("expirationYear")]
	[GraphQLField("expirationYear", GraphQLConstants.DataType.Scalar, GraphQLConstants.ScalarType.Int, PaymentDetailsUnionNames.CardPaymentDetails)]
	[CommerceDescription(ShopifyCaptions.CreditCardExpYear, FieldFilterStatus.Skipped, FieldMappingStatus.Import)]
	public int? ExpirationYear { get; set; }

	/// <summary>
	/// Gets or sets the holder of the credit card.
	/// </summary>
	[JsonProperty("name")]
	[GraphQLField("name", GraphQLConstants.DataType.Scalar, GraphQLConstants.ScalarType.String, PaymentDetailsUnionNames.CardPaymentDetails)]
	[CommerceDescription(ShopifyCaptions.CreditCardName, FieldFilterStatus.Skipped, FieldMappingStatus.Import)]
	public string? Name { get; set; }

	/// <summary>
	/// Gets or sets the customer's credit card number, with most of the leading digits redacted.
	/// </summary>
	[JsonProperty("number")]
	[GraphQLField("number", GraphQLConstants.DataType.Scalar, GraphQLConstants.ScalarType.String, PaymentDetailsUnionNames.CardPaymentDetails)]
	[CommerceDescription(ShopifyCaptions.CreditCardNumber, FieldFilterStatus.Skipped, FieldMappingStatus.Import)]
	public string? Number { get; set; }

	/// <summary>
	/// Gets or sets the name of payment method used by the buyer.
	/// </summary>
	[JsonProperty("paymentMethodName")]
	[GraphQLField("paymentMethodName", GraphQLConstants.DataType.Scalar, GraphQLConstants.ScalarType.String, PaymentDetailsUnionNames.CardPaymentDetails)]
	public string? PaymentMethodName { get; set; }

	/// <summary>
	/// Gets or sets the digital wallet used for the payment.
	/// </summary>
	/// <example><see cref="DigitalWallet.ANDROID_PAY"/></example>
	[JsonProperty("wallet")]
	[GraphQLField("wallet", GraphQLConstants.DataType.Scalar, GraphQLConstants.ScalarType.String, PaymentDetailsUnionNames.CardPaymentDetails)]
	[CommerceDescription(ShopifyCaptions.CreditCardWallet, FieldFilterStatus.Skipped, FieldMappingStatus.Import)]
	public string? Wallet { get; set; }
	#endregion
}
