using PX.Commerce.Amazon.API.Rest;
using PX.Commerce.Core;
using PX.Data;
using PX.Data.BQL;
using PX.Data.BQL.Fluent;
using PX.Objects.Common.Extensions;
using PX.Objects.SO;
using System.Collections.Generic;

namespace PX.Commerce.Amazon;

/// <summary>
/// Represents a restrictor for Amazon payments synchronization, determining whether a synchronized object is eligible for synchronization.
/// </summary>
public class AmazonPaymentGroupRestrictor : BCBaseRestrictor, IRestrictor
{
	/// <inheritdoc/>
	public FilterResult RestrictExport(IProcessor processor, IMappedEntity mapped, FilterMode mode)
	{
		return null;
	}

	/// <inheritdoc/>
	public FilterResult RestrictImport(IProcessor processor, IMappedEntity mapped, FilterMode mode)
	{
		#region Payments
		return base.Restrict(mapped, delegate (MappedAmazonPaymentGroup obj)
		{
			var processingContext = processor.Operation.PrepareMode == PrepareMode.None;

			if (processingContext)
			{
				if (HasDeferredPayment(obj.Extern, obj.Extern.ShipmentEvents))
					return new FilterResult(FilterStatus.Invalid, PXMessages.LocalizeNoPrefix(AmazonMessages.PaymentIsDeferredAndCannotBeImported));

				if (obj.Extern.ShipmentEvents.IsEmpty())
					return new FilterResult(FilterStatus.Invalid, PXMessages.LocalizeNoPrefix(AmazonMessages.PaymentNotReadyToBeProcessed));

				bool HasDeferredPayment(Order order, List<ShipmentEvent> shipmentEvent) =>
					shipmentEvent.IsEmpty() && order.PaymentMethodDetails?.Contains(PX.Commerce.Amazon.API.Rest.Constants.Payments.InvoicedOrderPaymentMethod) == true;
			}

			return null;
		});
		#endregion
	}
}
