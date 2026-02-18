#nullable enable
using PX.Commerce.Core;
using System;
using System.Collections.Generic;

namespace PX.Commerce.Amazon.API.Rest
{
	public class OrderRetuns<TOrderReturnData> : BCAPIEntity, IReturnOriginalOrder
		where TOrderReturnData: OrderReturnData, new()
	{
		public string OrderId { get; set; }

		public DateTime? ReturnDate { get; set; }

		public List<TOrderReturnData> OrderReturnList { get; set; } = new();

		public List<OrderFinancialEvents> FinancialEventList { get; set; } = new();

		/// <inheritdoc/>
		public Order? OriginalOrder { get; set; }
	}
}
