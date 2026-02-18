#nullable enable
using Newtonsoft.Json;
using PX.Commerce.Core;
using System;
using System.Collections.Generic;

namespace PX.Commerce.Amazon.API.Rest
{
	[System.Diagnostics.CodeAnalysis.ExcludeFromCodeCoverage]
	public class OrderReturnData : BCAPIEntity
	{
		public virtual string OrderId { get; set; }

		public virtual DateTime? ReturnDate { get; set; }

		public virtual string Status { get; set; }

		public virtual string ASIN { get; set; }

		public virtual string SKU { get; set; }

		public virtual string ItemName { get; set; }

		public virtual int ReturnQuantity { get; set; }

		public virtual string ReturnReason { get; set; }

		public virtual string ReturnType { get; set; }
	}
}
