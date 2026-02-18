using PX.Api.ContractBased.Models;
using PX.Commerce.Amazon.API.Rest;
using PX.Commerce.Amazon.API.Rest.Constants;
using PX.Commerce.Core;
using PX.Commerce.Core.API;
using PX.Commerce.Objects;
using PX.Common;
using PX.Data;
using PX.Objects.IN;
using PX.Objects.SO;
using System;

namespace PX.Commerce.Amazon
{
	/// <summary>
	/// Represents a restrictor for Amazon FBA sales order synchronization, determining whether a synchronized object is eligible for synchronization.
	/// </summary>
	public class AmazonNewInvoiceProcessorRestrictor : BCBaseRestrictor, IRestrictor
	{
		/// <inheritdoc/>
		public virtual FilterResult RestrictExport(IProcessor processor, IMappedEntity mapped, FilterMode mode)
		{
			return null;
		}

		/// <inheritdoc/>
		public virtual FilterResult RestrictImport(IProcessor processor, IMappedEntity mapped, FilterMode mode)
		{
			return base.Restrict<MappedFBAOrder>(mapped, delegate (MappedFBAOrder obj)
			{
				bool orderExistsAsSOInvoice = processor.SelectStatus(BCEntitiesAttribute.SOInvoice, obj.ExternID, false) != null;

				if (orderExistsAsSOInvoice)
					return new FilterResult(FilterStatus.Ignore,
						PXMessages.LocalizeFormatNoPrefixNLA(AmazonMessages.FBAHasAlreadyBeenImportedAsSOInvoice, obj.Extern.AmazonOrderId));

				BCBindingExt bindingExt = processor.GetBindingExt<BCBindingExt>();

				if (obj.Extern != null
					&& (obj.Extern.OrderStatus == OrderStatus.Pending
						|| obj.Extern.OrderStatus == OrderStatus.PendingAvailability
						|| obj.Extern.OrderStatus == OrderStatus.Unfulfillable))
				{
					return new FilterResult(FilterStatus.Filtered,
						PXMessages.LocalizeFormatNoPrefixNLA(BCMessages.LogOrderSkippedExternStatusNotSupported, obj.Extern.AmazonOrderId,
							PXMessages.LocalizeFormatNoPrefixNLA(obj.Extern.OrderStatus.ToString())));
				}

				return null;
			});
		}
	}

	/// <summary>
	/// Processes FBA sales order in the Amazon connector.
	/// </summary>
	[BCProcessor(typeof(AmazonConnector), BCEntitiesAttribute.OrderOfTypeInvoice, AmazonCaptions.FBAEntity, 211,
		IsInternal = false,
		Direction = SyncDirection.Import,
		PrimaryDirection = SyncDirection.Import,
		PrimarySystem = PrimarySystem.Extern,
		PrimaryGraph = typeof(SOOrderEntry),
		ExternTypes = [typeof(Order)],
		LocalTypes = [typeof(SalesOrder)],
		AcumaticaPrimaryType = typeof(SOOrder),
		AcumaticaPrimarySelect = typeof(Search2<
			SOOrder.orderNbr,
			InnerJoin<BCBindingAmazon,
				On<BCBindingAmazon.amazonFulfilledOrderType, Equal<SOOrder.orderType>>,
			InnerJoin<BCBinding,
				On<BCBindingAmazon.bindingID, Equal<BCBinding.bindingID>>>>,
			Where<BCBinding.connectorType, Equal<Current<BCSyncStatusEdit.connectorType>>,
				And<BCBinding.bindingID, Equal<Current<BCSyncStatusEdit.bindingID>>>>>),
		URL = "orders-v3/order/{0}"
		)]
	[BCProcessorDetail(EntityType = BCEntitiesAttribute.OrderLine, EntityName = BCCaptions.OrderLine, AcumaticaType = typeof(SOLine))]
	[BCProcessorDetail(EntityType = BCEntitiesAttribute.OrderAddress, EntityName = BCCaptions.OrderAddress, AcumaticaType = typeof(SOOrder))]
	public class AmazonFBASalesOrderProcessor : AmazonOrderBaseProcessor<MappedFBAOrder>, IProcessor
	{
		/// <inheritdoc/>
		protected override FilterOrders CreateFilter(DateTime? minDateTime, DateTime? maxDateTime)
		{
			FilterOrders filter = base.CreateFilter(minDateTime, maxDateTime);

			filter.FulfillmentChannels = FulfillmentChannel.AFN;
			filter.OrderStatuses = new() { OrderStatus.Shipped, OrderStatus.Canceled };

			return filter;
		}

		/// <inheritdoc/>
		protected override void MapFreight(SalesOrder impl, decimal? freight, BCBindingAmazon bCBindingAmazon)
		{
			if (freight > decimal.Zero)
			{
				(string InventoryCD, string UOM) inventoryAndUOM = helper.GetInventoryCDForShippingItem(bCBindingAmazon.ShippingPriceItem);
				SalesOrderDetail shippingDetail = new()
				{
					Branch = impl.FinancialSettings.Branch,
					OrderQty = 1m.ValueField(),
					UnitPrice = freight.ValueField(),
					InventoryID = inventoryAndUOM.InventoryCD.ValueField(),
					UOM = inventoryAndUOM.UOM.ValueField(),
					ManualPrice = true.ValueField(),
					ExternalRef = AmazonCaptions.Shipment.ValueField()
				};

				impl.Details.Add(shippingDetail);
			}
		}

		/// <inheritdoc/>
		protected override DateTime? GetOrderDate(Order orderData)
		{
			var purchaseDate = orderData.PurchaseDate.ToDate(timeZone: PXTimeZoneInfo.FindSystemTimeZoneById(GetBindingExt<Objects.BCBindingExt>().OrderTimeZone));
			var latestShipDate = orderData.LatestShipDate.ToDate(timeZone: PXTimeZoneInfo.FindSystemTimeZoneById(GetBindingExt<Objects.BCBindingExt>().OrderTimeZone));
			// For FBA , assign LatestShipDate to Date in ERP if it is greater than purchase date else assign purchase date
			if (latestShipDate > purchaseDate)
				return latestShipDate;
			else
				return purchaseDate;

		}

		/// <inheritdoc/>
		protected override BCMappedOrderEntity CreateMappedOrder(Order externalOrder) =>
			new MappedFBAOrder(externalOrder, externalOrder.AmazonOrderId?.ToString(), externalOrder.AmazonOrderId?.ToString(), externalOrder.LastUpdateDate.ToDate(), externalOrder.PurchaseDate?.ToDate());

		/// <inheritdoc/>
		protected override BCMappedOrderEntity CreateMappedOrder(SalesOrder localOrder) =>
			new MappedFBAOrder(localOrder, localOrder.SyncID, localOrder.SyncTime);

		/// <inheritdoc/>
		protected override StringValue GetOrderType(BCBindingAmazon bCBindingAmazon) =>
			bCBindingAmazon.AmazonFulfilledOrderType.ValueField();

		/// <inheritdoc/>
		protected override (string WarehouseCD, string LocationCD) MarketplaceWarehouseLocation
		{
			get
			{
				BCBindingAmazon bCBindingAmazon = this.GetBindingExt<BCBindingAmazon>();

				string marketplaceWarehouse = string.Empty;
				string marketplaceLocation = string.Empty;

				if (bCBindingAmazon.Warehouse.HasValue)
					marketplaceWarehouse = INSite.PK.Find(this, bCBindingAmazon.Warehouse).SiteCD.Trim();

				if (bCBindingAmazon.LocationID.HasValue)
					marketplaceLocation = INLocation.PK.Find(this, bCBindingAmazon.LocationID).LocationCD.Trim();

				return (marketplaceWarehouse, marketplaceLocation);
			}
		}
	}
}
