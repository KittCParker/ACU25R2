#nullable enable
using PX.Commerce.Core;
using System;
using System.Collections.Generic;
using System.Xml.Serialization;

namespace PX.Commerce.Amazon.API
{
	public class AmazonShipmentLineDetails
	{
		public string AmazonOrderID { get; set; }
		public string AmazonOrderItemCode { get; set; }
		public int Quantity { get; set; }
		public Guid? PackageId { get; set; }
		public bool IsNonStockKit { get; set; }
	}
}
