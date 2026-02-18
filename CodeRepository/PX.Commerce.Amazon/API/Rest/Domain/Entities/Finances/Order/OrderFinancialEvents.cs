using Newtonsoft.Json;
using PX.Commerce.Core;
using System.Collections.Generic;
using System.Linq;

namespace PX.Commerce.Amazon.API.Rest
{
	[System.Diagnostics.CodeAnalysis.ExcludeFromCodeCoverage]
	public class OrderFinancialEvents : BCAPIEntity
	{
		/// <summary>
		/// Gets or sets a list of shipment event information.
		/// </summary>
		/// <value>A list of shipment event information.</value>
		[JsonProperty("ShipmentEventList")]
		public List<ShipmentEvent> ShipmentEventList { get; set; }

		/// <summary>
		/// Gets or sets a list of refund events.
		/// </summary>
		/// <value>A list of refund events.</value>
		[JsonProperty("RefundEventList")]
		public List<ShipmentEvent> RefundEventList { get; set; }

		/// <summary>
		/// Defines if events of the instance are not empty.
		/// </summary>
		/// <returns>True if events of the instance are not empty; otherwise - false.</returns>
		public bool IsValid
		{
			get => this.ShipmentEventList?.Any() == true
				&& this.RefundEventList?.Any() == true;
		}
	}
}
