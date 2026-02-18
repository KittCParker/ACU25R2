using Newtonsoft.Json;
using PX.Commerce.Core;
using System;
using System.Collections.Generic;

namespace PX.Commerce.Amazon.API.Rest
{
	/// <summary>
	/// Represents a dto for storing an event related to a trial shipment.
	/// </summary>
	public class TrialShipmentEvent : BCAPIEntity
	{
		/// <summary>
		/// Gets or sets an Amazon-defined identifier for an order.
		/// </summary>
		/// <value>An Amazon-defined identifier for an order.</value>
		[JsonProperty("AmazonOrderId")]
		public string AmazonOrderId { get; set; }

		/// <summary>
		/// Gets or sets a list of fees charged by Amazon for trial shipments.
		/// </summary>
		/// <value>A list of fees charged by Amazon for trial shipments.</value>
		[JsonProperty("FeeList")]
		public List<FeeComponent> FeeList { get; set; }

		/// <summary>
		/// Gets or sets the identifier of the financial event group.
		/// </summary>
		/// <value>The identifier of the financial event group.</value>
		[JsonProperty("FinancialEventGroupId")]
		public string FinancialEventGroupId { get; set; }

		/// <summary>
		/// Gets or sets the date and time when the financial event was posted.
		/// </summary>
		/// <value>The date and time when the financial event was posted.</value>
		[JsonProperty("PostedDate")]
		public DateTime? PostedDate { get; set; }

		/// <summary>
		/// Gets or sets the seller SKU of the item.
		/// </summary>
		/// <value>The seller SKU of the item.</value>
		/// <remarks>The seller SKU is qualified by the seller's seller ID, which is included with every call to the Selling Partner API.</remarks>
		[JsonProperty("SKU")]
		public string Sku { get; set; }

		/// <summary>
		/// Defines if the instance contains all nesessary information and could be considered as valid.
		/// </summary>
		/// <value>True if the instanse is valid; otherwise - false.</value>
		public bool IsValid => this.FeeList != null;
	}
}
