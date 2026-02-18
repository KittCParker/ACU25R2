#nullable enable
using PX.Commerce.Core;
using System;
using System.Collections.Generic;
using System.Xml.Serialization;

namespace PX.Commerce.Amazon.API
{
	[XmlType("Inventory")]
	public class Inventory
	{
		public string SKU { get; set; }
		public string Quantity { get; set; }
		[XmlIgnore]
		public Guid OriginalInventotyNoteId { get; set; }

		public Inventory(string sku, string qty)
		{
			this.SKU = sku;
			this.Quantity = qty;
		}

		private Inventory() {}
	}
}
