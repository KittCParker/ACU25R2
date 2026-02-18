#nullable enable
using PX.Commerce.Core;
using System;
using System.Collections.Generic;
using System.Xml.Serialization;

namespace PX.Commerce.Amazon.API
{
	public class FulfillmentData
	{
		public string CarrierName { get; set; }
		public string ShippingMethod { get; set; }
		public string ShipperTrackingNumber { get; set; }
	}
}
