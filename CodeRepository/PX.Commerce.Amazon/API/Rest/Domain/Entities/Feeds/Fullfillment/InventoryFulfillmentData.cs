#nullable enable
using PX.Commerce.Core;
using System;
using System.Collections.Generic;
using System.Xml.Serialization;

namespace PX.Commerce.Amazon.API
{
	public class InventoryFulfillmentData : BCAPIEntity
	{
		public List<Inventory> Fulfillments = new List<Inventory>();
	}
}
