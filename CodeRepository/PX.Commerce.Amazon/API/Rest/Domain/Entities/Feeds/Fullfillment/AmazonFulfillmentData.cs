#nullable enable
using PX.Commerce.Core;
using System;
using System.Collections.Generic;
using System.Xml.Serialization;

namespace PX.Commerce.Amazon.API
{
	public class AmazonFulfillmentData : BCAPIEntity
	{
		public List<OrderFulfillment> Fulfillments;
	}
}
