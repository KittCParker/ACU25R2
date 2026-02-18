using PX.Commerce.Core;
using PX.Commerce.Core.API;
using PX.Common;
using PX.Data;
using PX.Objects.AR;
using System;
using System.Collections.Generic;
using System.Linq;

namespace PX.Commerce.Objects
{
	/// <summary>
	/// Base class for sales order processor 
	/// </summary>
	/// <typeparam name="TGraph">The graph type used for processing.</typeparam>
	/// <typeparam name="TEntityBucket">The entity bucket type containing order synchronization data.</typeparam>
	/// <typeparam name="TPrimaryMapped">The primary mapped entity type representing the order.</typeparam>
	public abstract class OrderProcessorBase<TGraph, TEntityBucket, TPrimaryMapped> : BCProcessorSingleBase<TGraph, TEntityBucket, TPrimaryMapped>
		where TGraph : PXGraph
		where TEntityBucket : class, IEntityBucket, new()
		where TPrimaryMapped : class, IMappedEntity, new()
	{
		/// <summary>
		/// Service which retrieves the correct guest account for the order.
		/// </summary>
		[InjectDependency]
		public IGuestCustomerService GuestCustomerService { get; set; }

		public PXSelectJoin<BCSyncStatus,
				InnerJoin<PX.Objects.AR.Customer, On<PX.Objects.AR.Customer.noteID, Equal<BCSyncStatus.localID>>>,
				Where<BCSyncStatus.connectorType, Equal<Current<BCEntity.connectorType>>,
					And<BCSyncStatus.bindingID, Equal<Current<BCEntity.bindingID>>,
					And<BCSyncStatus.entityType, Equal<Required<BCEntity.entityType>>,
					And<PX.Objects.AR.Customer.acctCD, Equal<Required<PX.Objects.AR.Customer.acctCD>>>>>>> CustomerStatus;

		#region Common
		/// <summary>
		/// Validates orderShipLines to be used as invoice details in Refund Orders.
		/// </summary>
		/// <param name="originalSalesOrder">SOShipLine to be validated.</param>
		/// <param name="orderInvoices">List of Invoices to be validated.</param>
		/// <exception cref="PXException">Thrown when validation fails.</exception>
		protected virtual void ValidateRelatedInvoicesDetails(SalesOrder originalSalesOrder, List<ARTran> orderInvoices)
		{
			string[] unreleasedInvoices = orderInvoices
				.Where(invoice =>
					invoice.SOOrderNbr == originalSalesOrder.OrderNbr.Value
					&& invoice.SOOrderType == originalSalesOrder.OrderType.Value
					&& invoice.Released != true)?
				.Select(invoice => invoice.RefNbr)
				.ToArray() ?? [];

			if (unreleasedInvoices.Any())
				throw new PXException(BCMessages.RefundDetailSyncNeedsToBeReleased, string.Join(BCConstants.Comma, unreleasedInvoices));
		}

		/// <summary>
		/// Creates a new list converting <paramref name="detail"/> into a list of Invoice types as long as there are enough invoiced quantities.
		/// </summary>
		/// <param name="orderInvoices">Invoices entries related to the <paramref name="detail"/>.</param>
		/// <param name="detail">Current detail to be add.</param>
		/// <param name="inventoryID">InventoryID from the detail to be add.</param>
		/// <param name="originalSalesOrder">Order related to <paramref name="detail"/>.</param>
		/// <returns>A new list containing all details.</returns>
		protected virtual List<SalesOrderDetail> ConvertRefundDetailAsInvoiceType(IEnumerable<ARTran> orderInvoices, SalesOrderDetail detail, int? inventoryID, SalesOrder originalSalesOrder)
		{
			decimal detailQuantity = detail.OrderQty.Value ?? decimal.Zero;
			List<SalesOrderDetail> refundDetails = [];
			IEnumerable<ARTran> relatedInvoiceLines = orderInvoices?.Where(invoiceLine =>
				invoiceLine.SOOrderNbr == originalSalesOrder.OrderNbr.Value
				&& invoiceLine.SOOrderType == originalSalesOrder.OrderType.Value
				&& invoiceLine.InventoryID == inventoryID);

			foreach (ARTran invoiceLine in relatedInvoiceLines ?? Enumerable.Empty<ARTran>())
			{
				bool isOverInvoicing = detailQuantity - refundDetails.Sum(x => x.OrderQty.Value) < decimal.Zero;
				if (detailQuantity <= decimal.Zero || isOverInvoicing)
					break;
				decimal invoicedQuantity = detailQuantity <= invoiceLine.Qty.Value ? detailQuantity : invoiceLine.Qty.Value;
				SalesOrderDetail detailToAdd = SalesOrderDetail.CreateSalesOrderDetailInvoiceFrom(detail, invoiceLine.RefNbr, invoicedQuantity, invoiceLine.LineNbr, invoiceLine.SOOrderNbr, invoiceLine.SOOrderType);
				refundDetails.Add(detailToAdd);
				detailQuantity -= invoicedQuantity;
			}

			return refundDetails;
		}

		/// <summary>
		/// Creates a new list converting <paramref name="detail"/> into a list of Invoice types as long as there are enough invoiced quantities.
		/// </summary>
		/// <param name="orderInvoices">Invoices entries related to the <paramref name="detail"/>.</param>
		/// <param name="detail">Current detail to be add.</param>
		/// <param name="inventoryID">InventoryID from the detail to be add.</param>
		/// <param name="originalSalesOrder">Order related to <paramref name="detail"/>.</param>
		/// <returns>A new list containing all details.</returns>
		protected virtual List<SalesOrderDetail> ConvertReverseRefundDetailAsInvoiceType(IEnumerable<ARTran> orderInvoices, SalesOrderDetail detail, int? inventoryID, SalesOrder originalSalesOrder)
		{
			decimal detailQuantity = detail.OrderQty.Value ?? decimal.Zero;
			List<SalesOrderDetail> refundDetails = [];
			IEnumerable<ARTran> relatedInvoiceLines = orderInvoices?.Where(invoiceLine =>
				invoiceLine.SOOrderNbr == originalSalesOrder.OrderNbr.Value
				&& invoiceLine.SOOrderType == originalSalesOrder.OrderType.Value
				&& invoiceLine.InventoryID == inventoryID);

			foreach (ARTran invoiceLine in relatedInvoiceLines ?? Enumerable.Empty<ARTran>())
			{
				bool isOverInvoicing = detailQuantity + refundDetails.Sum(x => x.OrderQty.Value) > decimal.Zero;
				if (detailQuantity >= decimal.Zero || isOverInvoicing)
					break;
				decimal invoicedQuantity = detailQuantity > invoiceLine.Qty.Value ? -invoiceLine.Qty.Value : detailQuantity;
				SalesOrderDetail detailToAdd = SalesOrderDetail.CreateSalesOrderDetailInvoiceFrom(detail, invoiceLine.RefNbr, invoicedQuantity, invoiceLine.LineNbr, invoiceLine.SOOrderNbr, invoiceLine.SOOrderType);
				refundDetails.Add(detailToAdd);
				detailQuantity -= invoicedQuantity;
			}

			return refundDetails;
		}
		#endregion

		/// <summary>
		/// Creates a new <see cref="BCShipments"/> instance.
		/// </summary>
		/// <param name="orderShipmentImpl">The related <see cref="SalesOrderShipment"/>.</param>
		/// <param name="orderSyncStatusLocalID">The related <see cref="BCSyncStatus"/> localID.</param>
		/// <returns>A new instance of <see cref="BCShipments"/>.</returns>
		/// <exception cref="ArgumentNullException">Thrown when <paramref name="orderShipmentImpl"/> is null.</exception>
		protected virtual BCShipments CreateBCShipmentsForOrderExport(SalesOrderShipment orderShipmentImpl, Guid? orderSyncStatusLocalID)
		{
			if (orderShipmentImpl is null) throw new ArgumentNullException(nameof(orderShipmentImpl));

			return new()
			{
				ShippingNoteID = orderShipmentImpl.ShippingNoteID,
				OrderNoteIds = new List<Guid?>() { orderSyncStatusLocalID },
				ShipmentNumber = orderShipmentImpl.ShipmentNbr,
				ShipmentType = orderShipmentImpl.ShipmentType,
				Confirmed = (orderShipmentImpl.Status?.Value.IsIn(BCAPICaptions.Confirmed, BCAPICaptions.Completed, BCAPICaptions.Invoiced)).ValueField()
			};
		}
	}
}
