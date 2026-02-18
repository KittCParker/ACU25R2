#nullable enable
using Newtonsoft.Json;
using PX.Commerce.Core;
using System;
using System.Collections.Generic;

namespace PX.Commerce.Amazon.API.Rest
{
	[System.Diagnostics.CodeAnalysis.ExcludeFromCodeCoverage]
	public class SellerOrderReturnData : OrderReturnData
	{
		[JsonProperty("Order ID")]
		public override string OrderId { get; set; }

		[JsonProperty("Order date")]
		public DateTime? OrderDate { get; set; }

		[JsonProperty("Return request date")]
		public override DateTime? ReturnDate { get; set; }

		[JsonProperty("Return request status")]
		public override string Status { get; set; }

		[JsonProperty("Amazon RMA ID")]
		public string AmazonRmaId { get; set; }

		[JsonProperty("Merchant RMA ID")]
		public string MerchantRmaId { get; set; }

		[JsonProperty("Label type")]
		public string LabelType { get; set; }

		[JsonProperty("Label cost")]
		public decimal? LabelCost { get; set; }

		[JsonProperty("Currency code")]
		public string CurrencyCode { get; set; }

		[JsonProperty("Return carrier")]
		public string ReturnCarrier { get; set; }

		[JsonProperty("Tracking ID")]
		public string TrackingId { get; set; }

		[JsonProperty("ASIN")]
		public override string ASIN { get; set; }

		[JsonProperty("Merchant SKU")]
		public override string SKU { get; set; }

		[JsonProperty("Item Name")]
		public override string ItemName { get; set; }

		[JsonProperty("Return quantity")]
		public override int ReturnQuantity { get; set; }

		[JsonProperty("Return Reason")]
		public override string ReturnReason { get; set; }

		[JsonProperty("Return type")]
		public override string ReturnType { get; set; }

		[JsonProperty("Resolution")]
		public string Resolution { get; set; }

		[JsonProperty("Invoice number")]
		public string InvoiceNumber { get; set; }

		[JsonProperty("Return delivery date")]
		public DateTime? ReturnDeliveryDate { get; set; }

		[JsonProperty("Order Amount")]
		public decimal? OrderAmount { get; set; }

		[JsonProperty("Order quantity")]
		public int OrderQuantity { get; set; }

		[JsonProperty("Refunded Amount")]
		public decimal? RefundedAmount { get; set; }
	}
}
