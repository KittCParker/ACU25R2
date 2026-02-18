#nullable enable
using PX.Commerce.Amazon.API.Rest;
using PX.Commerce.Core;
using PX.Commerce.Core.API;
using PX.Data;
using PX.Objects.AR;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace PX.Commerce.Amazon;

public class PaymentGroup
{
	/// <summary>
	/// Gets the date and time when the payment group was posted.
	/// </summary>
	public DateTime PostedDate { get; }

	/// <summary>
	/// Gets the list of shipment events included in this payment group.
	/// </summary>
	public List<ShipmentEvent> ShipmentEvents { get; }

	/// <summary>
	/// Gets or sets the payment associated with this payment group.
	/// </summary>
	public Payment Payment { get; set; }

	/// <summary>
	/// Gets the existing payment associated with this payment group, if any.
	/// The existing payment is determined by matching the payment reference in the sales order's payments
	/// to the generated external reference for this payment group.
	/// Returns <c>null</c> if no matching payment is found.
	/// </summary>
	public SalesOrderPayment ExistingPayment { get; }

	/// <summary>
	/// Gets the external reference string for this payment group.
	/// The external reference is generated based on the first shipment event's Amazon order ID and the posted date,
	/// formatted as "{AmazonOrderId}; {yyyyMMdd HHmmss}".
	/// </summary>
	public string ExternalRef { get; }

	/// <summary>
	/// Gets a value indicating whether the payment group has already been imported.
	/// Returns <c>true</c> if the <see cref="ExistingPayment"/> has both a non-null <c>DocType</c> and <c>ReferenceNbr</c>; otherwise, <c>false</c>.
	/// </summary>
	public bool AlreadyImported =>
	ExistingPayment?.DocType is not null && ExistingPayment?.ReferenceNbr is not null;

	/// <summary>
	/// Initializes a new instance of the <see cref="PaymentGroup"/> class.
	/// Groups the provided shipment events by the specified posted date and associates them with an existing sales order.
	/// Sets the <see cref="PostedDate"/>, <see cref="ShipmentEvents"/>, and <see cref="ExternalRef"/> properties.
	/// Attempts to find an existing payment in the sales order that matches the generated external reference.
	/// </summary>
	/// <param name="postedDate">The date the payment group is posted.</param>
	/// <param name="shipmentEvents">The list of shipment events to include in the group. Must not be null or empty.</param>
	/// <param name="existingsalesOrder">The existing sales order to associate with the payment group.</param>
	/// <exception cref="ArgumentException">Thrown if <paramref name="shipmentEvents"/> is null or empty.</exception>
	public PaymentGroup(DateTime postedDate, List<ShipmentEvent> shipmentEvents, SalesOrder existingsalesOrder)
	{
		if (shipmentEvents == null || shipmentEvents.Count == 0)
			throw new ArgumentException(ErrorMessages.FieldIsEmpty, nameof(shipmentEvents));
		
		this.PostedDate = postedDate;
		this.ShipmentEvents = shipmentEvents;
		this.ExternalRef = $"{shipmentEvents.First().AmazonOrderId}; {postedDate.ToString(AmazonConstants.BankTransactionDateTimeFormat)}";

		ExistingPayment = GetExistingPaymentForGroup(existingsalesOrder);
	}

	private SalesOrderPayment GetExistingPaymentForGroup(SalesOrder existingsalesOrder)
	{
		var result = existingsalesOrder.Payments?.FirstOrDefault(p => p.PaymentRef.Value == ExternalRef);

		if (result == null)
		{
			ARPayment arPayment = existingsalesOrder.ARPayments?.FirstOrDefault(p => p.ExtRefNbr == ExternalRef);

			if (arPayment != null)
			{
				result = new SalesOrderPayment
				{
					Id = arPayment.NoteID,
					PaymentNoteID = arPayment.NoteID.ValueField(),
					Status = arPayment.Status.ValueField(),
					ExternalRef = arPayment.ExternalRef.ValueField(),
					ReferenceNbr = arPayment.RefNbr.ValueField(),
					DocType = arPayment.DocType.ValueField()
				};
			}
		}

		return result;
	}

	private SalesOrderPayment ConvertToSalesOrderPayment(ARPayment payment)
	{
		return new SalesOrderPayment
		{
			Id = payment.NoteID,
			PaymentNoteID = payment.NoteID.ValueField(),
			Status = payment.Status.ValueField(),
			ExternalRef = payment.ExternalRef.ValueField(),
			ReferenceNbr = payment.RefNbr.ValueField()
		};
	}


	/// <summary>
	/// Calculates the total payment amount for all shipment items in the group.
	/// For each shipment item, sums the charge amounts and promotion amounts (which are negative),
	/// and accumulates the result. The final value represents the total payment amount for the group.
	/// </summary>
	/// <returns>
	/// The total payment amount as a <see cref="decimal"/>. Returns zero if there are no shipment items.
	/// </returns>
	public decimal GetPaymentAmount()
	{
		decimal? calculatedPaymentAmount = decimal.Zero;
		foreach (var shipmentItem in ShipmentEvents.SelectMany(x => x.ShipmentItemList))
		{
			decimal? sumCharges =
				shipmentItem.ItemChargeList?
					.Where(charge => charge.ChargeAmount.IsValid)
					.Sum(charge => charge.ChargeAmount.CurrencyAmount) ?? decimal.Zero;
			decimal? sumPromotions =
				shipmentItem.PromotionList?
					.Where(promotion => promotion.PromotionAmount.IsValid)
					.Sum(promotion => promotion.PromotionAmount.CurrencyAmount) ?? decimal.Zero;

			// promotion amounts are negative, thus sum of charges and promotions here will yield payment amount of each item
			calculatedPaymentAmount += sumCharges + sumPromotions;
		}
		return calculatedPaymentAmount ?? decimal.Zero;
	}

	/// <summary>
	/// Creates a list of <see cref="PaymentGroup"/> objects from the provided shipment events,
	/// grouping them by their <c>PostedDate</c> property. Each group represents a set of shipment events
	/// that share the same posted date. The method associates each group with the specified existing sales order.
	/// </summary>
	/// <param name="shipmentEvents">The list of <see cref="ShipmentEvent"/> objects to group.</param>
	/// <param name="existingSalesOrder">The <see cref="SalesOrder"/> to associate with each payment group.</param>
	/// <returns>
	/// A list of <see cref="PaymentGroup"/> objects, each containing shipment events with the same posted date.
	/// </returns>
	public static List<PaymentGroup> CreatePaymentGroupsFrom(List<ShipmentEvent> shipmentEvents, SalesOrder existingSalesOrder) =>
		shipmentEvents
			.GroupBy(e => e.PostedDate)
			.Where(g => g.Key.HasValue)
			.Select(g => new PaymentGroup(g.Key.Value, g.ToList(), existingSalesOrder))
			.ToList();
}
