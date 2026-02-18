#nullable enable
using PX.Commerce.Core;
using System;
using System.Collections.Generic;
using System.Xml.Serialization;

namespace PX.Commerce.Amazon.API
{
	public class Item
	{
		public string AmazonOrderItemCode { get; set; }
		public int Quantity { get; set; }
	}
}
