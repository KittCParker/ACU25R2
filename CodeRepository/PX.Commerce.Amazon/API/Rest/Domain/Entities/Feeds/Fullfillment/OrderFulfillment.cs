#nullable enable
using PX.Commerce.Core;
using System;
using System.Collections.Generic;
using System.Xml.Serialization;

namespace PX.Commerce.Amazon.API
{
	public class OrderFulfillment
	{
		public string AmazonOrderID { get; set; }
		public string MerchantFulfillmentID { get; set; }
		public string FulfillmentDate { get; set; }
		public FulfillmentData FulfillmentData { get; set; }
		[XmlElement("Item")]
		public List<Item> Item { get; set; }
		[XmlIgnore]
		public Guid OriginalShipmentNoteId { get; set; }
	}
}
