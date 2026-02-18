using PX.Commerce.Amazon.Domain.Payments;
using PX.Commerce.Core;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Runtime.Serialization;
using System.Text;
using System.Threading.Tasks;

namespace PX.Commerce.Amazon.API.Rest
{
	[System.Diagnostics.CodeAnalysis.ExcludeFromCodeCoverage]
	public class ExternalPaymentData : BCAPIEntity
	{
		[IgnoreDataMember]
		public ExternPaymentID ExternalPaymentID { get; }
		[IgnoreDataMember]
		public List<ShipmentEvent> ShipmentEvents { get; }
		[IgnoreDataMember]
		public Order ExternalOrder { get; }
		[IgnoreDataMember]
		public BCSyncStatus ParentOrderSyncStatus { get; }
		[IgnoreDataMember]
		public bool DiscrepancyBetweenPaymentAndOrderTotalAmounts { get => ExternalPaymentID.IsSinglePayment && GetPaymentAmount() != GetOrderAmout(); }

		public ExternalPaymentData(ExternPaymentID externalPaymentID, Order order, List<ShipmentEvent> shipmentEvent, BCSyncStatus parentOrderSyncStatus) =>
			(ExternalPaymentID, ExternalOrder, ShipmentEvents, ParentOrderSyncStatus) = (externalPaymentID, order, shipmentEvent, parentOrderSyncStatus);

		public ExternalPaymentData(ExternPaymentID externalPaymentID, Order order) =>
			(ExternalPaymentID, ExternalOrder, ShipmentEvents) = (externalPaymentID, order, Enumerable.Empty<ShipmentEvent>().ToList());

		public decimal GetPaymentAmount()
		{
			decimal? calculatedPaymentAmount = decimal.Zero;
			foreach (var shipmentItem in ShipmentEvents.SelectMany(x => x.ShipmentItemList))
			{
				decimal? sumCharges =
					shipmentItem.ItemChargeList?.Sum(x => x.ChargeAmount?.CurrencyAmount ?? decimal.Zero) ?? decimal.Zero;
				decimal? sumPromotions =
					shipmentItem.PromotionList?.Sum(x => x.PromotionAmount?.CurrencyAmount ?? decimal.Zero) ?? decimal.Zero;
				// promotion amounts are negative, thus sum of charges and promotions here will yield payment amount of each item
				calculatedPaymentAmount += sumCharges + sumPromotions;
			}
			return calculatedPaymentAmount ?? decimal.Zero;
		}

		public decimal GetOrderAmout() =>
			ExternalOrder.OrderTotal?.Amount.ToDecimal(NumberStyles.Currency) ?? decimal.Zero;
	}
}
