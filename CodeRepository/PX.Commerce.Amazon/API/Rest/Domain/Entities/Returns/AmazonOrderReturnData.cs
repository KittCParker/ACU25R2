#nullable enable
using Newtonsoft.Json;
using PX;
using PX.Commerce;
using PX.Commerce.Amazon;
using PX.Commerce.Amazon.API;
using PX.Commerce.Core;
using System;
using System.Collections.Generic;

namespace PX.Commerce.Amazon.API.Rest
{
	[System.Diagnostics.CodeAnalysis.ExcludeFromCodeCoverage]
	public class AmazonOrderReturnData : OrderReturnData
	{
		[JsonProperty("return-date")]
		public override DateTime? ReturnDate { get; set; }

		[JsonProperty("order-id")]
		public override string OrderId { get; set; }

		[JsonProperty("sku")]
		public override string SKU { get; set; }

		[JsonProperty("asin")]
		public override string ASIN { get; set; }

		[JsonProperty("fnsku")]
		public string FnSku { get; set; }

		[JsonProperty("product-name")]
		public override string ItemName { get; set; }

		[JsonProperty("quantity")]
		public override int ReturnQuantity { get; set; }

		[JsonProperty("fulfillment-center-id")]
		public string FulfillmentCenterId { get; set; }

		[JsonProperty("detailed-disposition")]
		public string DetailedDisposition { get; set; }

		[JsonProperty("reason")]
		public override string ReturnReason { get; set; }

		[JsonIgnore]
		public override string ReturnType { get => AmazonConstants.FBAReturn; }

		[JsonProperty("status")]
		public override string Status { get; set; }

		[JsonProperty("license-plate-number")]
		public string LicensePlateNumber { get; set; }

		[JsonProperty("customer-comments")]
		public string CustomerComments { get; set; }
}
}
