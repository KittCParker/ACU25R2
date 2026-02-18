using AutoMapper;
using PX.Api;
using PX.Api.ContractBased.Models;
using PX.Commerce.Core;
using PX.Commerce.Core.API;
using PX.Commerce.Objects;
using PX.Commerce.Shopify.API.GraphQL;
using PX.Commerce.Shopify.Utilities;
using PX.Common;
using PX.Common.DictionaryExtensions;
using PX.Data;
using PX.Data.BQL;
using PX.Data.BQL.Fluent;
using PX.Objects.AR;
using PX.Objects.Common.Extensions;
using PX.Objects.IN;
using PX.Objects.PO;
using PX.Objects.SO;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using PX.Objects.CS;

namespace PX.Commerce.Shopify
{
	/// <summary>
	/// A container for objects necessary to synchronize Shopify shipment between local and external systems.
	/// </summary>
	public class SPShipmentEntityBucket : EntityBucketBase, IEntityBucket
	{
		/// <inheritdoc/>
		public IMappedEntity Primary => Shipment;

		/// <inheritdoc/>
		public IMappedEntity[] Entities => [Primary, .. Orders];

		/// <summary>
		/// The related <see cref="MappedShipment"/> for the current process.
		/// </summary>
		public MappedShipment Shipment {  get; set; }

		/// <summary>
		/// The related <see cref="MappedOrder"/> for the current process.
		/// </summary>
		public List<MappedOrder> Orders { get; set; } = [];
	}

	/// <summary>
	/// Represents a restrictor for Shopify shipment synchronization, determining whether a synchronized object is eligible for synchronization.
	/// </summary>
	public class SPShipmentsRestrictor : BCBaseRestrictor, IRestrictor
	{
		/// <inheritdoc/>
		public virtual FilterResult RestrictExport(IProcessor processor, IMappedEntity mapped, FilterMode mode)
		{
			#region Shipments
			return base.Restrict<MappedShipment>(mapped, delegate (MappedShipment obj)
			{
				if (obj.Local != null)
				{
					if (mode != FilterMode.Merge
						&& obj.Local.Confirmed?.Value == false)
					{
						return new FilterResult(FilterStatus.Invalid,
								PXMessages.Localize(BCMessages.LogShipmentSkippedNotConfirmed));
					}

					if (obj.Local.OrderNoteIds != null)
					{
						BCBindingExt binding = processor.GetBindingExt<BCBindingExt>();

						Boolean anyFound = false;
						foreach (var orderNoeId in obj.Local.OrderNoteIds)
						{
							if (processor.SelectStatus(BCEntitiesAttribute.Order, orderNoeId) == null) continue;

							anyFound = true;
						}
						if (!anyFound)
						{
							return new FilterResult(FilterStatus.Ignore,
								PXMessages.LocalizeFormatNoPrefixNLA(BCMessages.LogShipmentSkippedNoOrder, obj.Local.ShipmentNumber?.Value ?? obj.Local.SyncID.ToString()));
						}
					}
				}

				return null;
			});
			#endregion
		}

		/// <inheritdoc/>
		public virtual FilterResult RestrictImport(IProcessor processor, IMappedEntity mapped, FilterMode mode)
		{
			return null;
		}
	}

	/// <summary>
	/// Processes shipment in the Shopify connector.
	/// </summary>
	[BCProcessor(typeof(SPConnector), BCEntitiesAttribute.Shipment, BCCaptions.Shipment, 100,
		IsInternal = false,
		Direction = SyncDirection.Export,
		PrimaryDirection = SyncDirection.Export,
		PrimarySystem = PrimarySystem.Local,
		ExternTypes = [typeof(ShipmentDataGQL)],
		LocalTypes = [typeof(BCShipments)],
		GIScreenID = BCConstants.GenericInquiryShipmentDetails,
		GIResult = typeof(BCShipmentsResult),
		AcumaticaPrimaryType = typeof(PX.Objects.SO.SOShipment),
		AcumaticaPrimarySelect = typeof(PX.Objects.SO.SOShipment.shipmentNbr),
		URL = "orders/{0}",
		Requires = new string[] { BCEntitiesAttribute.Order }
	)]
	[BCProcessorDetail(EntityType = BCEntitiesAttribute.ShipmentLine, EntityName = BCCaptions.ShipmentLine, AcumaticaType = typeof(PX.Objects.SO.SOShipLine))]
	[BCProcessorDetail(EntityType = BCEntitiesAttribute.ShipmentBoxLine, EntityName = BCCaptions.ShipmentLineBox, AcumaticaType = typeof(PX.Objects.SO.SOPackageDetailEx))]
	[BCProcessorRealtime(PushSupported = true, HookSupported = false,
		PushSources = new String[] { "BC-PUSH-Shipments" }, PushDestination = BCConstants.PushNotificationDestination)]
	public class SPShipmentProcessor : ShipmentProcessorBase<SPShipmentProcessor, SPShipmentEntityBucket, MappedShipment>
	{
		/// <summary>
		/// Processor's order provider.
		/// </summary>
		protected IOrderGQLDataProvider OrderDataProvider;

		/// <summary>
		/// Processor's fulfillment provider.
		/// </summary>
		protected IFulfillmentGQLDataProvider FulfillmentDataProvider;

		/// <summary>
		/// Processor's fulfillment order data provider.
		/// </summary>
		protected IFulfillmentOrderGQLDataProvider FulfillmentOrderDataProvider;

		/// <summary>
		/// Extern inventory locations for the <see cref="CurrentBinding"/>.
		/// </summary>
		protected IEnumerable<LocationGQL> InventoryLocations;

		/// <summary>
		/// Current binding for processing.
		/// </summary>
		protected BCBinding CurrentBinding;

		/// <summary>
		/// Extension over the <see cref="CurrentBinding"/> that keeps additional information for the store.
		/// </summary>
		protected BCBindingExt CurrentBindingExt;

		/// <summary>
		/// Current Shopify binding for processing.
		/// </summary>
		protected BCBindingShopify CurrentShopifySettings;

		/// <summary>
		/// The default extern location from <see cref="InventoryLocations"/>.
		/// </summary>
		private string? DefaultLocationId;

		#region Factories
		/// <summary>
		/// Gets or sets a factory responsible for creating instances of <see cref="SPGraphQLAPIClient"/>.
		/// </summary>
		[InjectDependency]
		protected ISPGraphQLAPIClientFactory ShopifyGraphQLClientFactory { get; set; }

		/// <summary>
		/// Gets or sets a factory responsible for creating instances of <see cref="IOrderGQLDataProvider"/>.
		/// </summary>
		[InjectDependency]
		protected Func<IGraphQLAPIClient, IMapper, IOrderGQLDataProvider> OrderDataProviderFactory { get; set; }

		/// <summary>
		/// Gets or sets a factory responsible for creating instances of <see cref="IFulfillmentGQLDataProvider"/>.
		/// </summary>
		[InjectDependency]
		protected Func<IGraphQLAPIClient, IMapper, IFulfillmentGQLDataProvider> FulfillmentGQLProviderFactory { get; set; }

		/// <summary>
		/// Gets or sets a factory responsible for creating instances of <see cref="IFulfillmentOrderGQLDataProvider"/>.
		/// </summary>
		[InjectDependency]
		protected Func<IGraphQLAPIClient, IMapper, IFulfillmentOrderGQLDataProvider> FulfillmentOrderGQLProviderFactory { get; set; }
		#endregion

		#region Auto mapping
		/// <inheritdoc />
		protected override bool UseAutoMapper => true;

		/// <inheritdoc />
		protected override void AddAutoMapperMappings(IMapperConfigurationExpression config)
		{
			config.AddProfile<ShipmentProfile>();
		}
		#endregion

		#region Constructor
		/// <inheritdoc/>
		public override async Task Initialise(IConnector iconnector, ConnectorOperation operation, CancellationToken cancellationToken = default)
		{
			await base.Initialise(iconnector, operation);
			CurrentBinding = GetBinding();
			CurrentBindingExt = GetBindingExt<BCBindingExt>();
			CurrentShopifySettings = GetBindingExt<BCBindingShopify>();

			SPGraphQLAPIClient graphqlClient = ShopifyGraphQLClientFactory.GetClient(CurrentShopifySettings);
			OrderDataProvider = OrderDataProviderFactory(graphqlClient, Mapper);
			FulfillmentDataProvider = FulfillmentGQLProviderFactory(graphqlClient, Mapper);
			FulfillmentOrderDataProvider = FulfillmentOrderGQLProviderFactory(graphqlClient, Mapper);
			InventoryLocations = await FetchInventoryLocations(cancellationToken);

			DefaultLocationId = InventoryLocations.First().Id.ConvertGidToId();
		}

		/// <summary>
		/// Retrieves the sequence of inventory locations from external store.
		/// </summary>
		/// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
		/// <returns> An <see cref="IEnumerable{LocationGQL}"/> representing the inventory locations.</returns>
		/// <exception cref="PXException"> Thrown when the retrieved list is <c>null</c> or empty.</exception>
		protected virtual async Task<IEnumerable<LocationGQL>> FetchInventoryLocations(CancellationToken cancellationToken)
		{
			IEnumerable<LocationGQL> inventoryLocations = await ConnectorHelper
				.GetConnector(CurrentBinding.ConnectorType)?
				.GetExternalInfo<LocationGQL>(BCObjectsConstants.BCInventoryLocation, CurrentBinding.BindingID, cancellationToken);

			if (inventoryLocations.IsNullOrEmpty())
				throw new PXException(ShopifyMessages.InventoryLocationNotFound);

			return inventoryLocations;
		}
		#endregion

		/// <inheritdoc/>
		public override void NavigateLocal(IConnector connector, ISyncStatus status, ISyncDetail detail = null)
		{
			SOOrderShipment orderShipment = PXSelect<
				SOOrderShipment,
				Where<SOOrderShipment.shippingRefNoteID, Equal<Required<SOOrderShipment.shippingRefNoteID>>>>
				.Select(this, status?.LocalID);

			PXGraph extGraph;
			if (orderShipment.ShipmentType == SOShipmentType.DropShip)//dropshipment
			{
				extGraph = PXGraph.CreateInstance<POReceiptEntry>();
			}
			else if (orderShipment.ShipmentType.IsIn(SOShipmentType.Issue, SOShipmentType.Invoice) && orderShipment.ShipmentNoteID == null) //Invoice
			{
				extGraph = PXGraph.CreateInstance<ARInvoiceEntry>();
			}
			else//shipment
			{
				extGraph = PXGraph.CreateInstance<SOShipmentEntry>();
			}

			EntityHelper helper = new(extGraph);
			helper.NavigateToRow(extGraph.GetPrimaryCache().GetItemType().FullName, status.LocalID, PXRedirectHelper.WindowMode.NewWindow);

		}

		/// <inheritdoc/>
		public override bool ControlModification(IMappedEntity mapped, BCSyncStatus status, string operation, CancellationToken cancellationToken = default)
		{
			if (mapped is MappedShipment obj && !obj.IsNew && obj.Local?.ExternalShipmentUpdated?.Value == true)
			{
				return false;
			}
			return base.ControlModification(mapped, status, operation);
		}

		#region Pull
		/// <inheritdoc/>
		public override async Task<MappedShipment> PullEntity(Guid? localID, Dictionary<string, object> externalInfo, CancellationToken cancellationToken = default)
		{
			BCShipments giResult = (new BCShipments()
			{
				ShippingNoteID = localID.ValueField()
			});
			giResult.Results = cbapi.GetGIResult<BCShipmentsResult>(giResult, BCConstants.GenericInquiryShipmentDetails, cancellationToken: cancellationToken).ToList();

			if (giResult?.Results == null || giResult.Results.Count == 0) return null;
			MapFilterFields(giResult?.Results, giResult);
			GetOrderShipment(giResult);
			if (giResult.Shipment == null && giResult.POReceipt == null) return null;
			MappedShipment obj = new MappedShipment(giResult, giResult.ShippingNoteID.Value, giResult.LastModified?.Value);

			return await Task.FromResult(obj);
		}

		/// <inheritdoc/>
		public override async Task<MappedShipment> PullEntity(String externID, String externalInfo, CancellationToken cancellationToken = default)
		{
			FulfillmentGQL data = await FulfillmentDataProvider.GetFulfillmentByIDAsync(externID.KeySplit(1), cancellationToken);
			if (data == null) return null;

			MappedShipment obj = new(
				entity: new ShipmentDataGQL() { FulfillmentGQLDataList = [data] },
				id: GetFormattedSyncExternalIdField([(data.Order.Id, data.Id)]),
				description: null,
				timestamp: data.UpdatedAt.ToDate(false),
				hashcode: data.CalculateHash());

			return await Task.FromResult(obj);
		}
		#endregion

		#region Import
		/// <inheritdoc/>
		public override async Task FetchBucketsForImport(DateTime? minDateTime, DateTime? maxDateTime, PXFilterRow[] filters, CancellationToken cancellationToken = default)
		{
			throw new NotImplementedException();
		}

		/// <inheritdoc/>
		public override async Task<EntityStatus> GetBucketForImport(SPShipmentEntityBucket bucket, BCSyncStatus syncstatus, CancellationToken cancellationToken = default)
		{
			bucket.Shipment = bucket.Shipment.Set(new ShipmentDataGQL(), syncstatus.ExternID, String.Empty, syncstatus.ExternTS);

			return await Task.FromResult(EntityStatus.None);
		}

		/// <inheritdoc/>
		public override async Task MapBucketImport(SPShipmentEntityBucket bucket, IMappedEntity existing, CancellationToken cancellationToken = default)
		{
			throw new NotImplementedException();
		}

		/// <inheritdoc/>
		public override async Task SaveBucketImport(SPShipmentEntityBucket bucket, IMappedEntity existing, String operation, CancellationToken cancellationToken = default)
		{
			throw new NotImplementedException();
		}
		#endregion

		#region Export
		/// <inheritdoc/>
		public override async Task FetchBucketsForExport(DateTime? minDateTime, DateTime? maxDateTime, PXFilterRow[] filters, CancellationToken cancellationToken = default)
		{
			var giResult = cbapi.GetGIResult<BCShipmentsResult>(new BCShipments()
			{
				BindingID = CurrentBinding.BindingID.ValueField(),
				LastModified = minDateTime?.ValueField()
			}, BCConstants.GenericInquiryShipment, cancellationToken: cancellationToken);

			foreach (var result in giResult)
			{
				if (result.NoteID?.Value == null)
					continue;

				BCShipments bCShipments = new();
				MapFilterFields(new() { result }, bCShipments);

				MappedShipment obj = new MappedShipment(bCShipments, bCShipments.ShippingNoteID.Value, bCShipments.LastModified.Value);
				EntityStatus status = EnsureStatus(obj, SyncDirection.Export);
			}

			await Task.CompletedTask;
		}

		/// <inheritdoc/>
		public override async Task<EntityStatus> GetBucketForExport(SPShipmentEntityBucket bucket, BCSyncStatus syncstatus, CancellationToken cancellationToken = default)
		{
			SOOrderShipments impl = new SOOrderShipments();
			BCShipments giResult = new BCShipments()
			{
				ShippingNoteID = syncstatus.LocalID.ValueField()
			};
			giResult.Results = cbapi.GetGIResult<BCShipmentsResult>(giResult, BCConstants.GenericInquiryShipmentDetails, cancellationToken: cancellationToken).ToList();
			if (giResult?.Results?.Any() != true) return await Task.FromResult(EntityStatus.None);

			MapFilterFields(giResult?.Results, giResult);
			EntityStatus entityStatus = (giResult?.ShipmentType.Value) switch
			{
				INDocType.DropShip => GetDropShipment(bucket, giResult),
				INDocType.Invoice => GetInvoice(bucket, giResult),
				_ => GetShipment(bucket, giResult),
			};

			return await Task.FromResult(entityStatus);
		}

		/// <inheritdoc/>
		public override async Task MapBucketExport(SPShipmentEntityBucket bucket, IMappedEntity existing, CancellationToken cancellationToken = default)
		{
			MappedShipment obj = bucket.Shipment;

			if (obj.Local?.Confirmed?.Value == false)
				throw new PXException(BCMessages.ShipmentNotConfirmed);

			switch (obj.Local.ShipmentType.Value)
			{
				case INDocType.DropShip:
					await MapDropShipment(bucket, cancellationToken);
					break;
				case INDocType.Issue:
					await MapShipment(bucket, cancellationToken);
					break;
				default:
					await MapInvoice(bucket, cancellationToken);
					break;
			}

			await ValidateShipmentsForExport(bucket, obj, cancellationToken);
		}

		/// <summary>
		/// Retrieves specific warehouse mappings based on the current binding settings.
		/// </summary>
		/// <returns>A list of <see cref="BCLocations"/> representing the specific warehouse mappings.</returns>
		/// <remarks>
		/// This method fetches warehouse mappings from the database where the mapping direction is set to export.
		/// If the warehouse mode is not set to specific warehouse, an empty list is returned.
		/// </remarks>
		protected virtual List<BCLocations> GetSpecificWarehouseMappings()
		{
			if (CurrentBindingExt.WarehouseMode != BCWarehouseModeAttribute.SpecificWarehouse) return [];

			List<BCLocations> locationMappings = [];
			foreach (PXResult<BCLocations, INSite, INLocation> result in PXSelectJoin<BCLocations,
					InnerJoin<INSite, On<INSite.siteID, Equal<BCLocations.siteID>>,
					LeftJoin<INLocation, On<INLocation.siteID, Equal<BCLocations.siteID>, And<BCLocations.locationID, Equal<INLocation.locationID>>>>>,
					Where<BCLocations.bindingID, Equal<Required<BCLocations.bindingID>>, And<BCLocations.mappingDirection, Equal<BCMappingDirectionAttribute.export>>>,
					OrderBy<Desc<BCLocations.mappingDirection>>>.Select(this, CurrentBinding.BindingID))
			{
				BCLocations bcLocations = result;
				INSite site = result;
				INLocation inLocations = result;

				//If record in BCLocations, or associated warehouse, or associated location has been deleted, we should skip this mapping
				if (bcLocations == null || string.IsNullOrEmpty(site?.SiteCD) || (string.IsNullOrEmpty(inLocations?.LocationCD) && bcLocations?.LocationID != null)) continue;

				bcLocations.SiteCD = site.SiteCD.Trim();
				bcLocations.LocationCD = bcLocations.LocationID == null ? null : inLocations.LocationCD.Trim();
				locationMappings.Add(bcLocations);
			}
			return locationMappings;
		}

		/// <inheritdoc/>
		public override CustomField GetLocalCustomField(SPShipmentEntityBucket bucket, string viewName, string fieldName)
		{
			return GetLocalCustomField(bucket.Shipment?.Local, viewName, fieldName);
		}

		/// <inheritdoc/>
		public override CustomField GetLocalCustomField(ILocalEntity impl, string viewName, string fieldName)
		{
			if (impl is BCShipments bCShipments && bCShipments?.Results?.Count() > 0)
				return bCShipments.Results[0].Custom?.Where(x => x.ViewName == viewName && x.FieldName == fieldName).FirstOrDefault();
			else
				return null;
		}

		/// <summary>
		/// Validates the shipment from <paramref name="obj"/>
		/// </summary>
		///	<param name="bucket">Bucket for the object's synchronization process</param>
		/// <param name="obj">Existing mapped shipment.</param>
		/// <param name="cancellationToken">Cancellation token for the operation.</param>
		/// <exception cref="PXException">Thrown when shipment can't be validated.</exception>
		public virtual async Task ValidateShipmentsForExport(SPShipmentEntityBucket bucket, MappedShipment obj, CancellationToken cancellationToken)
		{
			ShipmentDataGQL shipmentToExport = obj.Extern;
			//Validate all Shipments:
			//1. generate the removal list for these shipping lines have been removed from Shipment and no more shipping lines from the same order
			//2. match the existing external Shipment with current FulfillmentData
			//3. Validate the Shipping Qty, ensure "Shipping Qty" + "Shipped Qty in SPC" should be less or equal to order quantity.
			if (shipmentToExport.FulfillmentGQLDataList.IsNullOrEmpty()) return;

			var existingDetailsForShipment = obj.Details.Where(d => d.EntityType == BCEntitiesAttribute.ShipmentLine || d.EntityType == BCEntitiesAttribute.ShipmentBoxLine);
			var existingDetailsForRemovedOrders = existingDetailsForShipment.Where(x => shipmentToExport.FulfillmentGQLDataList.Any(osd => osd.Order.LocalID == x.LocalID) == false);
			//if detail existed but no more order in the Shipment, should delete the Shipment and update order status.
			//That means the Shipment exported to BC before, and then Shipment in AC changed, it removed previous Shipping items, and no more Shipping items represent to the order.
			//Scenario:
			//1. Shipment has itemA from orderA and itemB from orderB, sync the Shipment to SPC and it created sync details for both itemA and itemB.
			//2. Changed the Shipment, removed itemA and kept itemB in the Shipment, sync the Shipment again. System should cancel the itemA Shipment record in Shopify
			foreach (var detail in existingDetailsForRemovedOrders)
			{
				if (detail.ExternID.HasParent() && !string.IsNullOrEmpty(detail.ExternID.KeySplit(1)))
				{
					shipmentToExport.ExternShipmentsToRemove[detail.ExternID.KeySplit(1)] = detail.ExternID.KeySplit(0);
				}
			}

			//Group the shipmentData by Order, and then generate the removal list for the same existing shipments,
			//validate the Shipping Qty, ensure "Shipping Qty" + "Shipped Qty in SPC" should be less or equal to order quantity.
			foreach (IGrouping<(string OrderExternId, Guid? OrderLocalID), FulfillmentGQL> shipmentDataByOrder in GroupByOrderIDAndLocationID(shipmentToExport.FulfillmentGQLDataList))
			{
				string orderExternID = shipmentDataByOrder.Key.OrderExternId;
				Guid? orderLocalID = shipmentDataByOrder.Key.OrderLocalID;

				//Get SyncDetails for current order
				MappedOrder mappedOrder = bucket.Orders.FirstOrDefault(x => x.LocalID == orderLocalID);
				IEnumerable<DetailInfo> existingDetailsForOrder = existingDetailsForShipment.Where(x => x.LocalID == orderLocalID);
				OrderDataGQL externOrder = await GetExternalOrderWithFulfillmentOrder(orderExternID, cancellationToken);
				mappedOrder.AddExtern(externOrder, externOrder.GetNumericId(), externOrder.Name, externOrder.DateCreatedAt);

				List<FulfillmentGQL> existingSuccessfulFulfillments = externOrder.FulfillmentOrdersList
					.SelectMany(fulfillmentOrder => fulfillmentOrder.FulfillmentsList)
					.Where(fulfillment => fulfillment.Status == FulfillmentStatusGQL.Success)
					.ToList();

				//qtyByItem for all items of order quantities and qtyUsedOnOrder is for the amount of objects processed by external shipments, refunds and used to prevent overshipping
				Dictionary<string, int> qtyByItem = externOrder.LineItemsList
					.Where(lineItem => lineItem.RequiresShipping)?
					.ToDictionary(orderLineItem => orderLineItem.Id, x => x.Quantity) ?? [];
				Dictionary<string, int> qtyUsedOnOrder = GetLineItemQuantityUsedOnOrder(externOrder, qtyByItem);

				//If the order status in external order has been Canceled or Refunded, we should not create Shipment and throw error
				if (externOrder?.CancelledAt != null || externOrder?.FinancialStatus == FulfillmentStatusGQL.Success)
				{
					string formattedStatus = externOrder?.CancelledAt != null ? FulfillmentStatusGQL.Cancelled : OrderFinancialStatusGQL.Refunded;
					formattedStatus = formattedStatus.CapitalizeFirstAndLowerRest(); //Because documentation wants this way.
					throw new PXException(BCMessages.InvalidOrderStatusforShipment, externOrder?.GetNumericId(), formattedStatus);
				}

				//Get all fulfillments that matching the externID in syncDetails
				List<FulfillmentGQL> fulfillmentsInSyncDetails = existingSuccessfulFulfillments
					.Where(fulfillment => existingDetailsForOrder
						.Any(d => string.Equals(d.ExternID, GetFormattedSyncExternalIdField([(fulfillment.Order.Id, fulfillment.Id)]))))
					.ToList();
				bool isSingleMatchWithDetails = fulfillmentsInSyncDetails?.Count == 1 && shipmentDataByOrder.Count() == 1;

				//Validate Shipments, ensure all matching shipments link to existing shipment id and update data only.
				foreach (FulfillmentGQL fulfillmentToExport in shipmentDataByOrder)
				{
					fulfillmentToExport.FulfillmentLineItemsList = RemoveTipItems(fulfillmentToExport, externOrder?.LineItemsList);					
					//it is possible that we have the same line item twice for the same order in the same fulfillment.
					//If that is the case we have to join them otherwise it would not match with the external fulfillment.
					AggregateSameLineItems(fulfillmentToExport);

					if (isSingleMatchWithDetails)
					{
						FulfillmentGQL fulfillmentFromDetails = fulfillmentsInSyncDetails.First();
						if (HasSameIdAndQuantity(fulfillmentFromDetails.FulfillmentLineItemsList, fulfillmentToExport.FulfillmentLineItemsList))
						{
							//Don't send duplicated message to customer
							fulfillmentToExport.NotifyCustomer = false;
							fulfillmentToExport.Id = fulfillmentFromDetails.Id;
						}
						else
						{
							//Must cancel fulfillment because changing number of lines/item quantities is not possible
							shipmentToExport.ExternShipmentsToRemove[fulfillmentFromDetails.GetNumericId()] = fulfillmentFromDetails.ParentFulfillmentOrderId.ConvertGidToId();

							//reduce the existing shipment qty and add current shipment qty to qtyUsedOnOrder dictionary in case to compare total qty later
							foreach (string lineItemID in qtyByItem.Keys)
							{
								int quantityToExport = fulfillmentToExport.FulfillmentLineItemsList
									.FirstOrDefault(fulfillItemToExport => fulfillItemToExport.LineItem.Id == lineItemID.ConvertGidToId())?.Quantity
									?? 0;
								int detailsQuantity = fulfillmentFromDetails.FulfillmentLineItemsList
									.FirstOrDefault(fulfillIDetailToExport => fulfillIDetailToExport.LineItem.Id == lineItemID.ConvertGidToId())?.Quantity
									?? 0;
								qtyUsedOnOrder[lineItemID] = qtyUsedOnOrder[lineItemID] - detailsQuantity + quantityToExport;
							}
						}

						existingSuccessfulFulfillments.Remove(fulfillmentFromDetails);
						continue;
					}

					FulfillmentGQL matchingFulfillmentByTrackingNumber = fulfillmentsInSyncDetails?.FirstOrDefault(existingFulfillment =>
						!string.IsNullOrEmpty(existingFulfillment.TrackingInfo?.FirstOrDefault()?.Number) &&
						HasSameTrackingInfo(existingFulfillment.TrackingInfo, fulfillmentToExport.TrackingInfo));

					if (matchingFulfillmentByTrackingNumber != null)
					{
						existingSuccessfulFulfillments.Remove(matchingFulfillmentByTrackingNumber);

						if (HasSameIdAndQuantity(matchingFulfillmentByTrackingNumber.FulfillmentLineItemsList, fulfillmentToExport.FulfillmentLineItemsList))
						{
							fulfillmentToExport.NotifyCustomer = false;
							fulfillmentToExport.Id = matchingFulfillmentByTrackingNumber.Id;
							continue;
						}
						//Must cancel fulfillment because changing number of lines/item quantities impossible
						shipmentToExport.ExternShipmentsToRemove[matchingFulfillmentByTrackingNumber.Id] = orderExternID;

						//reduce the existing shipment qty and add current shipment qty to qtyUsedOnOrder dictionary in case to compare total qty later
						foreach (string lineItemId in qtyByItem.Keys)
						{
							int quantityInExisting = matchingFulfillmentByTrackingNumber?.FulfillmentLineItemsList?
								.FirstOrDefault(i => i.LineItem.Id == lineItemId.ConvertGidToId())?.Quantity
								?? 0;
							int quantityToExport = fulfillmentToExport.FulfillmentLineItemsList
								.FirstOrDefault(fulfillItemToExport => fulfillItemToExport.LineItem.Id == lineItemId.ConvertGidToId())?.Quantity
								?? 0;
							qtyUsedOnOrder[lineItemId] = qtyUsedOnOrder[lineItemId] - quantityInExisting + quantityToExport;
						}

						continue;
					}

					//for items that cannot match by Tracking number, compare itemID and quantity to find the matching shipment
					List<FulfillmentGQL> matchingFulfillments = GetExternMatchingFulfillments(
						existingSuccessfulFulfillments, mappedOrder.Extern.FulfillmentOrdersList, fulfillmentToExport);

					if (matchingFulfillments?.Count > 1 && !existingDetailsForOrder.IsNullOrEmpty())
					{
						List<FulfillmentGQL> matches = [];
						//Find the relationship between sync detail record and external shipment
						foreach (var detail in existingDetailsForOrder)
						{
							matches.AddRange(matchingFulfillments.Where(matchingFulfillment =>
									string.Equals(detail.ExternID, GetFormattedSyncExternalIdField([(matchingFulfillment.Order.Id, matchingFulfillment.Id)]),
										StringComparison.OrdinalIgnoreCase))?
								.ToList()
								?? []);
						}
						matchingFulfillments = matches;
					}

					if (matchingFulfillments.Any())
					{
						//for matching shipment, link it to existing one and only update.
						FulfillmentGQL matchingFulfillmentGQL = matchingFulfillments.First();
						fulfillmentToExport.Id = matchingFulfillmentGQL.Id;
						fulfillmentToExport.NotifyCustomer = false;
						existingSuccessfulFulfillments.Remove(matchingFulfillmentGQL);

						//Needed to know if connector should recreate or update fulfillment.
						if (WasShipmentDeletedInERP(matchingFulfillmentGQL.Order.GetNumericId(), matchingFulfillmentGQL.GetNumericId()))
							shipmentToExport.ExternShipmentsToRemove[matchingFulfillmentGQL.GetNumericId()] = matchingFulfillmentGQL.ParentFulfillmentOrderId.ConvertGidToId();

						continue;
					}

					//If no matching shipment, add shipping qty to qtyUsedOnOrder dictionary in case to compare total qty later
					foreach (string lineItemID in qtyByItem.Keys)
					{
						int quantityToExport = fulfillmentToExport.FulfillmentLineItemsList
							.FirstOrDefault(fulfillItemToExport => fulfillItemToExport.LineItem.Id == lineItemID.ConvertGidToId())?.Quantity
							?? 0;
						qtyUsedOnOrder[lineItemID] = qtyUsedOnOrder[lineItemID] + quantityToExport;
					}
				}

				//If there is existing shipment sync details for current order, we should remove them in SPC and use the new data to create again.
				foreach (DetailInfo detail in existingDetailsForOrder)
				{
					string externShipmentID = detail.ExternID.HasParent() ? detail.ExternID.KeySplit(1) : null;
					FulfillmentGQL existingShipment = existingSuccessfulFulfillments?.FirstOrDefault(x => x != null && x.Id == externShipmentID);
					//if shipment has been created in SPC before, we should remove it later and then use new data to create again
					if (existingShipment is not null)
					{
						shipmentToExport.ExternShipmentsToRemove[existingShipment.Id] = orderExternID;
					}
				}

				//verify that after exporting we will not exceed item quantity on all fulfillments and also predict if order will be entirely fulfilled
				foreach ((string id, int quantity) in qtyUsedOnOrder)
				{
					if (quantity > qtyByItem[id])
						throw new PXException(BCMessages.ShipmentCannotBeExported, externOrder.LineItemsList.FirstOrDefault(lineItem => lineItem.Id == id)?.Sku);
				}
			}
		}

		/// <summary>
		/// Removes Shopify's "Tip" items from the fulfillment line items list.
		/// </summary>
		/// <param name="fulfillmentToExport">The fulfillment object whose line items will be filtered.</param>
		/// <param name="externOrderLineItems">The collection of external order line items to match against.</param>
		/// <returns>
		/// A filtered list of <see cref="FulfillmentLineItemGQL"/> excluding tip items.
		/// </returns>
		/// <remarks>
		/// Tip items are identified using <see cref="SPHelper.IsTipItem(OrderLineItemGQL)"/> and excluded from the returned list.
		/// </remarks>
		protected virtual List<FulfillmentLineItemGQL> RemoveTipItems(FulfillmentGQL fulfillmentToExport, IEnumerable<OrderLineItemGQL> externOrderLineItems)
		{
			if (externOrderLineItems.IsNullOrEmpty())
				return fulfillmentToExport?.FulfillmentLineItemsList;

			SPHelper sPHelper = GetHelper<SPHelper>();
			List<FulfillmentLineItemGQL> filteredLineItemsList = [];

			foreach (FulfillmentLineItemGQL lineItem in fulfillmentToExport?.FulfillmentLineItemsList.ToList() ?? [])
			{
				OrderLineItemGQL matchingItem = externOrderLineItems
					.FirstOrDefault(externLineItem => string.Equals(externLineItem.GetNumericId(), lineItem.LineItem.GetNumericId()));

				if (sPHelper.IsTipItem(matchingItem))
					continue;

				filteredLineItemsList.Add(lineItem);
			}

			return filteredLineItemsList;
		}

		/// <summary>
		/// Creates a list of fulfillments that match the specified fulfillment, considering line item quantities and fulfillment order statuses.
		/// </summary>
		/// <param name="availableFulfillments">The collection of fulfillments to search through.</param>
		/// <param name="existingFulfillmentOrders">The collection of existing fulfillment orders.</param>
		/// <param name="targetFulfillment">The fulfillment to be matched.</param>
		/// <returns>A new list containing the matching fulfillments.</returns>
		protected virtual List<FulfillmentGQL> GetExternMatchingFulfillments(
			IEnumerable<FulfillmentGQL> availableFulfillments,
			IEnumerable<FulfillmentOrderGQL> existingFulfillmentOrders,
			FulfillmentGQL targetFulfillment)
		{
			List<FulfillmentGQL> matchingFulfillmentsList = [];
			foreach (FulfillmentGQL currentFulfillment in availableFulfillments ?? [])
			{
				if (!HasSameIdAndQuantity(currentFulfillment.FulfillmentLineItemsList, targetFulfillment.FulfillmentLineItemsList))
					continue;

				IEnumerable<string> existingFulfillmentLineItemsIDs = currentFulfillment.FulfillmentLineItemsList.Select(x => x.LineItem.Id);
				IEnumerable<FulfillmentOrderLineItemGQL> fulfillmentOrderLineItems = existingFulfillmentOrders?
					.FirstOrDefault(fulfillmentOrderGQL => fulfillmentOrderGQL.Id == currentFulfillment.ParentFulfillmentOrderId)?
					.FulfillmentOrderLineItemsList?
					.Where(fulfillmentOrderLineItem =>
						//This is how connector ensure that the fulfillment was fully fulfilled. In Rest API, the fulfillment status was used, but the field was removed.
						//So, Shopify recommends to get this info from Fulfillment Order RemainingQuantity field.
						fulfillmentOrderLineItem.LineItem.Id.IsIn(existingFulfillmentLineItemsIDs) && fulfillmentOrderLineItem.RemainingQuantity == 0);

				if (fulfillmentOrderLineItems.IsNullOrEmpty())
					continue;

				matchingFulfillmentsList.Add(currentFulfillment);
			}

			return matchingFulfillmentsList;
		}

		/// <summary>
		/// Searches <see cref="BCSyncDetail"/> of <b>all</b> shipments that match the provided parameters,
		/// verifies their existence, and returns a boolean indicating whether the shipment was deleted.
		/// </summary>
		/// <param name="orderID">The order ID used for the search.</param>
		/// <param name="fulfillmentID">The fulfillment ID used for the search.</param>
		/// <returns> <c>true</c> if the shipment was deleted; otherwise, <c>false</c>. </returns>
		protected virtual bool WasShipmentDeletedInERP(string orderID, string fulfillmentID)
		{
			if (string.IsNullOrEmpty(orderID) || string.IsNullOrEmpty(fulfillmentID))
				return false;

			string shipmentExternalID = GetFormattedSyncExternalIdField([(orderID, fulfillmentID)]);
			var view = SelectFrom<BCSyncStatus>
				.InnerJoin<BCSyncDetail>.On<BCSyncDetail.syncID.IsEqual<BCSyncStatus.syncID>>
				.LeftJoin<SOShipment>.On<SOShipment.noteID.IsEqual<BCSyncStatus.localID>>
				.Where<BCSyncStatus.connectorType.IsEqual<SPConnector.spConnectorType>
					.And<BCSyncStatus.bindingID.IsEqual<@P.AsInt>>
					.And<BCSyncStatus.entityType.IsEqual<BCEntitiesAttribute.shipment>>
					.And<BCSyncStatus.externID.IsNotNull>
					.And<BCSyncStatus.localID.IsNotNull>
					.And<BCSyncStatus.deleted.IsNotEqual<True>>
					.And<BCSyncDetail.entityType.IsEqual<BCEntitiesAttribute.shipmentLine>>
					.And<BCSyncDetail.externID.IsEqual<@P.AsString>>>
				.View
				.Select(this, Operation.Binding, shipmentExternalID);

			foreach (var result in view)
			{
				if (result.GetItem<SOShipment>()?.NoteID is null)
					return true;
			}

			return false;
		}

		/// <summary>
		/// Retrieves the external order from Shopify with Fulfillment Order information.
		/// </summary>
		/// <param name="orderExternID">The order ID to be retrieved.</param>
		/// <param name="cancellationToken">The cancellation token for the operation.</param>
		/// <returns>The <see cref="OrderDataGQL"/> with Fulfillment Order Information.</returns>
		/// <exception cref="ArgumentNullException">Thrown when <paramref name="orderExternID"/> is <c>null</c> or empty.</exception>
		/// <exception cref="PXException">Thrown when the external order does not exist.</exception>
		protected virtual async Task<OrderDataGQL> GetExternalOrderWithFulfillmentOrder(string orderExternID, CancellationToken cancellationToken)
		{
			if (string.IsNullOrEmpty(orderExternID))
				throw new ArgumentNullException(nameof(orderExternID));

			OrderDataGQL externOrder = await OrderDataProvider.GetOrderWithDetailsAsync(
				orderId: orderExternID,
				queryOptions: CreateOrderQueryOptions(),
				cancellationToken: cancellationToken)
				?? throw new PXException(BCMessages.ShipmentToInexistentOrder, orderExternID);

			//This has to be done in two requests due to the graphQL cost of each might reach limit.
			if (externOrder.FulfillmentOrdersList.CheckedAny())
			{
				List<FulfillmentOrderGQL> fulfillmentOrderToAdd = [];
				foreach (string externFulfillmentOrderId in externOrder.FulfillmentOrdersList.Select(x => x.Id)) // need optimize, we don't need all fulfillments from closed orders. just the successful.
				{
					FulfillmentOrderGQL externFulfillmentOrder = await FulfillmentOrderDataProvider.GetFulfillmentOrderByIDAsync(externFulfillmentOrderId, cancellationToken);
					externFulfillmentOrder.FulfillmentsList?.ForEach(fulfillmentOrder => fulfillmentOrder.ParentFulfillmentOrderId = externFulfillmentOrder.Id);
					fulfillmentOrderToAdd.Add(externFulfillmentOrder);
				}
				externOrder.FulfillmentOrders.Nodes = fulfillmentOrderToAdd;
			}

			return externOrder;
		}

		/// <summary>
		/// Get the quantity of used line items by order.
		/// </summary>
		/// <param name="externOrder">External order</param>
		/// <param name="qtyByItem">Dictionary containing the line item Id and quantity for the given order.</param>
		/// <returns>A dictionary containing line Item ID and used quantity.</returns>
		protected virtual Dictionary<string, int> GetLineItemQuantityUsedOnOrder(OrderDataGQL externOrder, Dictionary<string, int> qtyByItem)
		{
			Dictionary<string, int> result = [];

			foreach ((string lineItemId, int lineItemQuantity) in qtyByItem)
			{
				int remainingFulfilledQuantity = GetHelper<SPHelper>().CalculateRemainingUnfufilledQuantity(externOrder.FulfillmentOrdersList, lineItemId);

				result[lineItemId] = lineItemQuantity - remainingFulfilledQuantity;
			}

			return result;
		}

		/// <summary>
		/// Groups <paramref name="fulfillments"/> according to their external and local IDs.
		/// </summary>
		/// <param name="fulfillments">Fulfillments to be grouped.</param>
		/// <returns>A tuple containing the grouped values.</returns>
		private IEnumerable<IGrouping<(string OrderExternId, Guid? OrderLocalID), FulfillmentGQL>> GroupByOrderIDAndLocationID(List<FulfillmentGQL> fulfillments)
		=> fulfillments?.GroupBy(x => (OrderId: x.Order.Id, OrderLocalID: x.Order.LocalID))
			?? Enumerable.Empty<IGrouping<(string OrderExternId, Guid? OrderLocalID), FulfillmentGQL>>();

		/// <summary>
		/// Replace line items that has the same ID and Order ID by a new one with the sum of quantities.
		/// </summary>
		/// <param name="shipmentToExport">The fulfillment data to be changed.</param>
		public virtual void AggregateSameLineItems(FulfillmentGQL shipmentToExport)
		{
			IEnumerable<FulfillmentLineItemGQL> listOfRepeatedLineItems = shipmentToExport.FulfillmentLineItemsList?
															.GroupBy(fulfillmentOrderLineItem => fulfillmentOrderLineItem.LineItem.Id)
															.Where(group => group.Count() > 1)
															.Select(group => new FulfillmentLineItemGQL()
															{
																LineItem = new()
																{
																	Id = group.Key
																},
																Quantity = group.Sum(x => x.Quantity),
															});

			foreach (FulfillmentLineItemGQL repeatedLineItem in listOfRepeatedLineItems ?? [])
			{
				shipmentToExport.FulfillmentLineItemsList.RemoveAll(x => x.LineItem.Id == repeatedLineItem.LineItem.Id);
				shipmentToExport.FulfillmentLineItemsList.Add(repeatedLineItem);
			}
		}

		/// <inheritdoc/>
		public override async Task SaveBucketExport(SPShipmentEntityBucket bucket, IMappedEntity existing, String operation, CancellationToken cancellationToken = default)
		{
			MappedShipment obj = bucket.Shipment;

			if (obj.Extern.FulfillmentGQLDataList.IsEmpty())
			{
				SetInvalidStatus(obj, PXMessages.LocalizeFormatNoPrefixNLA(BCMessages.OrderShippingLineSyncronized, string.Empty, obj.Local.OrderNbr?.Value, bucket.Orders.FirstOrDefault()?.ExternID));
				return;
			}

			SetOperationToPerformByFulfillment(obj.Extern.FulfillmentGQLDataList, bucket.Orders.Select(x => x.Extern).ToList(), obj.Extern.ExternShipmentsToRemove);
			obj.ClearDetails();

			//Based on the validation result, cancel some shipments from Shopify
			foreach ((string fulfillmentID, string orderID) in obj.Extern.ExternShipmentsToRemove)
			{
				await TryCancelFulfillment(bucket?.Primary?.SyncID, fulfillmentID, cancellationToken);
			}

			//Create all shipments for given order
			try
			{
				List<(string OrderID, string FulfillmentID)> externalOrderShipmentIds = [];
				List<string> orderNumbers = [];
				foreach (IGrouping<(string OrderId, Guid? OrderLocationlID), FulfillmentGQL> shipmentDataByOrder in GroupByOrderIDAndLocationID(obj.Extern.FulfillmentGQLDataList))
				{
					MappedOrder mappedOrder = bucket.Orders.FirstOrDefault(x => x.LocalID == shipmentDataByOrder.Key.OrderLocationlID);
					DateTime? lastModifiedOrderAt = System.Data.SqlTypes.SqlDateTime.MinValue.Value;
					orderNumbers.Add(mappedOrder.ExternDescription);

					/* Fulfillment Creation logic:
					 * To create fulfillments in Shopify, we need to provide at least the line items and a fulfillment order ID.
					 * Shopify automatically generates fulfillment orders whenever there are line items to fulfill, so we do not create them manually.
					 * We must also handle cases where a fulfillment is deleted and subsequently regenerated by Shopify.
					 * Therefore, before creating new fulfillments, we delete any existing fulfillments to ensure we retrieve the latest, open fulfillment orders.
					 */
					foreach (FulfillmentGQL shipmentData in shipmentDataByOrder)
					{
						if (shipmentData.Id != null && shipmentData.ExportOperationToPerform.HasFlag(ShipmentExportOperationToPerform.CancelFulfillment))
							await FulfillmentDataProvider.CancelFulfillmentByIDAsync(shipmentData.Id, GraphQLQueryBuilderConfig.Default, cancellationToken);
					}

					List<FulfillmentOrderGQL> externFulfillmentOrders =
						shipmentDataByOrder.Any(fulfillment => fulfillment.ExportOperationToPerform.HasFlag(ShipmentExportOperationToPerform.CreateFulfillment)) //optimization
						? await GetValidFulfillmentOrdersToExport(
							fulfillmentsByOrder: shipmentDataByOrder,
							existentFulfillmentOrders: mappedOrder.Extern.FulfillmentOrdersList,
							cancellationToken: cancellationToken)
						: [];

					foreach (FulfillmentGQL shipmentData in shipmentDataByOrder)
					{
						FulfillmentGQL data = null;
						switch (shipmentData.ExportOperationToPerform)
						{
							case ShipmentExportOperationToPerform.UpdateTrackingInfo:
								data = await FulfillmentDataProvider
									.UpdateFulfillmentTrackingInfoAsync(shipmentData.Id, shipmentData, shipmentData.NotifyCustomer, cancellationToken);
								break;
							case ShipmentExportOperationToPerform.CreateFulfillment:
								List<FulfillmentGQL> result = await CreateFulfillmentsPerFulfillmentOrder(shipmentData, externFulfillmentOrders, cancellationToken);
								data = result.LastOrDefault();
								break;
							default:
								data = shipmentData;
								break;
						}

						externalOrderShipmentIds.Add((data.Order.GetNumericId(), data.GetNumericId()));

						lastModifiedOrderAt = (lastModifiedOrderAt < data.UpdatedAt)
							? (DateTime)data.UpdatedAt
							: lastModifiedOrderAt;

						string syncId = GetFormattedSyncExternalIdField([(data.Order.Id, data.Id)]);

						obj.With(_ => { _.ExternID = null; return _; })
							.AddExtern(
								entity: obj.Extern,
								id: syncId,
								description: mappedOrder.ExternDescription,
								timestamp: data.UpdatedAt.ToDate());
						obj.AddDetail(shipmentData.EntityType, shipmentData.Order.LocalID, syncId);
					}

					//Update order lastModifiedDate info in sync record
					mappedOrder.AddExtern(null, mappedOrder.ExternID, mappedOrder.Extern?.Name ?? mappedOrder.ExternDescription, lastModifiedOrderAt.ToDate(false));
					//Should keep the previous error message and status
					UpdateStatus(mappedOrder, null, mappedOrder.OriginalStatus.LastErrorMessage);
				}

				obj.ExternDescription = GetFormattedSyncDescriptionField(orderNumbers);
				obj.ExternID = GetFormattedSyncExternalIdField(externalOrderShipmentIds);

				bool hasAnyShipmentExternally = externalOrderShipmentIds?.Any(x => x.FulfillmentID is not null) ?? false;
				bool hasAnyOperationPerformed = obj.Extern.FulfillmentGQLDataList.Any(x => x?.ExportOperationToPerform != ShipmentExportOperationToPerform.None);
				if (!hasAnyShipmentExternally && !hasAnyOperationPerformed)
				{
					string message = string.Format(ShopifyMessages.ShipmentNotFulfullable, obj.Local.ShipmentNumber.Value);
					UpdateSyncStatusInvalid(obj, operation, message);
				}
				else
				{
					UpdateStatus(obj, operation);
				}
			}
			catch (Exception ex)
			{
				UpdateStatus(obj, BCSyncOperationAttribute.ExternFailed, ex.InnerException?.Message ?? ex.Message);
			}

			#region Reset externalShipmentUpdated flag
			List<PXDataFieldParam> fieldParams = new List<PXDataFieldParam>();
			fieldParams.Add(new PXDataFieldAssign(typeof(BCSOShipmentExt.externalShipmentUpdated).Name, PXDbType.Bit, true));
			fieldParams.Add(new PXDataFieldRestrict(typeof(PX.Objects.SO.SOShipment.noteID).Name, PXDbType.UniqueIdentifier, obj.LocalID));
			PXDatabase.Update<PX.Objects.SO.SOShipment>(fieldParams.ToArray());
			#endregion
		}

		/// <summary>
		/// Creates fulfillments by allocating line items according to available Open Fulfillment Orders.
		/// </summary>
		/// <param name="fulfillmentToExport">Fulfillment to be exported.</param>
		/// <param name="externFulfillmentOrders">Extern existent fulfillment orders.</param>
		/// <param name="cancellationToken">The cancellation token for the operation.</param>
		/// <returns>The list of created Fulfillments.</returns>
		protected virtual async Task<List<FulfillmentGQL>> CreateFulfillmentsPerFulfillmentOrder(
			FulfillmentGQL fulfillmentToExport,
			List<FulfillmentOrderGQL> externFulfillmentOrders,
			CancellationToken cancellationToken)
		{
			List<FulfillmentGQL> result = [];
			Dictionary<string, List<FulfillmentLineItemGQL>> lineItemsByFulfillmentOrder = CreateLineItemsByOpenFulfillmentOrders(fulfillmentToExport, externFulfillmentOrders);
			foreach ((string fulfillmentOrderID, List<FulfillmentLineItemGQL> lineItems) in lineItemsByFulfillmentOrder)
			{
				fulfillmentToExport.ParentFulfillmentOrderId = fulfillmentOrderID;
				fulfillmentToExport.FulfillmentLineItems = new() { Nodes = lineItems };
				result.Add(await FulfillmentDataProvider.CreateFulfillmentAsync(fulfillmentToExport, cancellationToken));
			}

			return result;
		}

		/// <summary>
		/// Allocates <paramref name="fulfillmentToExport"/> line items into available <paramref name="externFulfillmentOrders"/> spots.
		/// </summary>
		/// <param name="fulfillmentToExport">Fulfillment to be allocated.</param>
		/// <param name="externFulfillmentOrders">Extern existent fulfillment orders.</param>
		/// <returns>The dictionary containing allocations of fulfillment orders and line items.</returns>
		/// <exception cref="PXException">Thrown when Line item could not be match with a open fulfillment order.</exception>
		protected virtual Dictionary<string, List<FulfillmentLineItemGQL>> CreateLineItemsByOpenFulfillmentOrders(
			FulfillmentGQL fulfillmentToExport, List<FulfillmentOrderGQL> externFulfillmentOrders)
		{
			Dictionary<string, List<FulfillmentLineItemGQL>> lineItemsByFulfillmentOrder = [];
			foreach (FulfillmentLineItemGQL fulfillmentLineItemGQL in fulfillmentToExport.FulfillmentLineItemsList)
			{
				bool matchFound = false;

				foreach (FulfillmentOrderGQL externFulfilmentOrder in externFulfillmentOrders)
				{
					//Fulfillment Orders are divided by location and by type,
					//Because of that it is possible to have a fulfillment order without the localLine item, then we need to check.
					string localLineGid = fulfillmentLineItemGQL.LineItem.Id.ConvertIdToGid(ShopifyGraphQLConstants.Objects.LineItem);
					FulfillmentOrderLineItemGQL matchLineItem = externFulfilmentOrder.FulfillmentOrderLineItemsList
						.FirstOrDefault(fulfillmentOrderLineItem => fulfillmentOrderLineItem.LineItem.Id == localLineGid);

					//Checks if the matchLineItem is fulfillable to the quantity shipped and validates the status of the FulfilmentOrder.
					if (matchLineItem is null || externFulfilmentOrder.Status == FulfillmentOrderStatusGQL.Closed || matchLineItem.RemainingQuantity == 0) continue;

					matchFound = true;

					//Since the quantities are validated then we can consider that there are fulfilmentOrders enough for each line item.
					//it is possible that we are trying to create one fulfillment for different fulfillment orders.
					int quantityToFulfill;
					bool isLocalLineItemFulfilled;
					if (matchLineItem.RemainingQuantity < fulfillmentLineItemGQL.Quantity)
					{
						//if the quantity we want to fulfill is not satisfied, then we need to keep looping.
						quantityToFulfill = matchLineItem.RemainingQuantity;
						fulfillmentLineItemGQL.Quantity -= matchLineItem.RemainingQuantity;
						matchLineItem.RemainingQuantity = 0;
						isLocalLineItemFulfilled = false;
					}
					else
					{
						matchLineItem.RemainingQuantity -= fulfillmentLineItemGQL.Quantity;
						quantityToFulfill = fulfillmentLineItemGQL.Quantity;
						isLocalLineItemFulfilled = true;
					}

					FulfillmentLineItemGQL orderLineToFulfill = new()
					{
						Id = matchLineItem.Id,
						Quantity = quantityToFulfill
					};

					//We have to check if there is already an ItemsByFulfillmentOrder created before,
					//Because one FulfilmentOrder could have more than one line item and we cannot overwrite if it is the case.
					List<FulfillmentLineItemGQL> foundLineItemsToExport = lineItemsByFulfillmentOrder.GetOrAddDefault(externFulfilmentOrder.Id);
					foundLineItemsToExport.Add(orderLineToFulfill);

					if (isLocalLineItemFulfilled) break;
				}
				//In case we do not find the order line in any valid fulfillment order, it is possible that this fulfillment order has been closed or canceled manually.
				if (!matchFound)
					throw new PXException(BCMessages.ShipmentWithoutFulfilmentOrder, fulfillmentLineItemGQL.LineItem.GetNumericId());
			}

			return lineItemsByFulfillmentOrder;
		}

		/// <summary>
		/// Get valid Fulfillment Orders to be fulfilled.
		/// </summary>
		/// <param name="fulfillmentsByOrder">The fulfillments grouped by local order ID and external order ID.</param>
		/// <param name="existentFulfillmentOrders">Existent external fulfillment Orders.</param>
		/// <param name="cancellationToken">The cancellation token for the operation.</param>
		/// <returns>Valid fulfillment orders or <paramref name="existentFulfillmentOrders"/> if there was no changes externally.</returns>
		protected virtual async Task<List<FulfillmentOrderGQL>> GetValidFulfillmentOrdersToExport(
			IGrouping<(string OrderId, Guid? OrderLocationlID), FulfillmentGQL> fulfillmentsByOrder,
			IEnumerable<FulfillmentOrderGQL> existentFulfillmentOrders,
			CancellationToken cancellationToken)
		{
			string orderID = fulfillmentsByOrder.Key.OrderId;
			bool shouldFetchFulfillment = existentFulfillmentOrders.IsNullOrEmpty() ||
				fulfillmentsByOrder.Any(fulfillment =>
					fulfillment.ExportOperationToPerform.IsIn(ShipmentExportOperationToPerform.CancelFulfillment, ShipmentExportOperationToPerform.CreateFulfillment));

			IEnumerable<FulfillmentOrderGQL> fulfillmentOrderGQLs = existentFulfillmentOrders;
			if (shouldFetchFulfillment)
			{
				OrderDataGQL externOrder = await GetExternalOrderWithFulfillmentOrder(orderID, cancellationToken);
				fulfillmentOrderGQLs = externOrder.FulfillmentOrdersList;
			}
			//For now we need to skip closed FulfillmentOrders because Shopify consider canceled FulfillmentOrders as closed,
			//So we don't know if its is closed because it is successfully completed or canceled.
			string orderGid = orderID.ConvertIdToGid(ShopifyGraphQLConstants.Objects.Order);
			return fulfillmentOrderGQLs?
				.Where(fulfillmentOrder => fulfillmentOrder.OrderId == orderGid &&
					fulfillmentOrder.Status.IsIn(FulfillmentOrderStatusGQL.Open, FulfillmentOrderStatusGQL.InProgress))?
				.ToList() ?? [];
		}

		/// <summary>
		/// Sets the operation to be performed to each <see cref="FulfillmentGQL.ExportOperationToPerform"/>.
		/// </summary>
		/// <example>
		/// <see cref="ShipmentExportOperationToPerform.CreateFulfillment"/>.
		/// </example>
		/// <param name="listOfFulfillmentData">List of fulfillments to be set.</param>
		/// <param name="externOrderData">Existent external orders to be compared to.</param>
		/// <param name="fulfillmentsToDelete">Dictionary of fulfillments set to be deleted externally. This might indicate that the fulfillment should be recreated.</param>
		protected virtual void SetOperationToPerformByFulfillment(
			List<FulfillmentGQL> listOfFulfillmentData, IEnumerable<OrderDataGQL> externOrderData, Dictionary<string, string> fulfillmentsToDelete)
		{
			listOfFulfillmentData.ForEach(AggregateSameLineItems);

			IEnumerable<FulfillmentGQL> externFulfillments = externOrderData.SelectMany(order =>
				order.FulfillmentOrdersList.SelectMany(fulfillmentOrder => fulfillmentOrder?.FulfillmentsList));

			foreach (FulfillmentGQL localFulfillmentData in listOfFulfillmentData)
			{
				FulfillmentGQL externFulfillment = externFulfillments?.FirstOrDefault(fulfillment => fulfillment.Id == localFulfillmentData.Id);
				bool existExternally = externFulfillment is not null;
				bool shouldBeRecreated = !string.IsNullOrEmpty(localFulfillmentData.GetNumericId()) && fulfillmentsToDelete.TryGetValue(localFulfillmentData.GetNumericId(), out _);
				bool hasSameLineItems = existExternally && HasSameIdAndQuantity(externFulfillment.FulfillmentLineItemsList, localFulfillmentData.FulfillmentLineItemsList);
				bool hasSameTrackingInfo = existExternally && HasSameTrackingInfo(externFulfillment.TrackingInfo, localFulfillmentData.TrackingInfo);

				if (localFulfillmentData.FulfillmentLineItemsList.IsNullOrEmpty())
				{
					localFulfillmentData.ExportOperationToPerform = ShipmentExportOperationToPerform.None;
				}
				else if (!existExternally || shouldBeRecreated)
				{
					localFulfillmentData.ExportOperationToPerform = ShipmentExportOperationToPerform.CreateFulfillment;
				}
				else if (hasSameLineItems && !hasSameTrackingInfo)
				{
					localFulfillmentData.ExportOperationToPerform = ShipmentExportOperationToPerform.UpdateTrackingInfo;
				}
				else if (!hasSameLineItems)
				{
					localFulfillmentData.ExportOperationToPerform = ShipmentExportOperationToPerform.CancelFulfillment | ShipmentExportOperationToPerform.CreateFulfillment;
				}
				else
					localFulfillmentData.ExportOperationToPerform = ShipmentExportOperationToPerform.None;
			}
		}

		/// <summary>
		/// Compares <see cref="FulfillmentLineItemGQL"/> to see if both has same ID and quantity.
		/// </summary>
		/// <param name="fulfillmentLineItemFrom"><see cref="FulfillmentLineItemGQL"/> to be compared from.</param>
		/// <param name="fulfillmentLineItemTo"><see cref="FulfillmentLineItemGQL"/> to be compared to.</param>
		/// <returns>True if both of them have same ID and quantity.</returns>
		public virtual bool HasSameIdAndQuantity(IEnumerable<FulfillmentLineItemGQL> fulfillmentLineItemFrom, IEnumerable<FulfillmentLineItemGQL> fulfillmentLineItemTo)
		{
			if (fulfillmentLineItemFrom is null && fulfillmentLineItemTo is null) return true;
			if (fulfillmentLineItemFrom is null || fulfillmentLineItemTo is null) return false;

			bool toContainsFrom = fulfillmentLineItemFrom.All(fromLineItem =>
				fulfillmentLineItemTo.Any(toLineItem => toLineItem.LineItem.GetNumericId() == fromLineItem.LineItem.GetNumericId()
					&& toLineItem.Quantity == fromLineItem.Quantity));
			bool fromContainsTo = fulfillmentLineItemTo.All(toLineItem =>
				fulfillmentLineItemFrom.Any(fromLineItem => fromLineItem.LineItem.GetNumericId() == toLineItem.LineItem.GetNumericId()
					&& fromLineItem.Quantity == toLineItem.Quantity));

			return toContainsFrom && fromContainsTo;
		}

		/// <summary>
		/// Compares if both objects has the same tracking information.
		/// </summary>
		/// <remarks>This does not compares all object fields.</remarks>
		/// <param name="trackingInfoFrom"><see cref="FulfillmentTrackingInfoGQL"/> to be compared from.</param>
		/// <param name="trackingInfoTo"><see cref="FulfillmentTrackingInfoGQL"/> to be compared to.</param>
		/// <returns>True if both objects shares same tracking information.</returns>
		public virtual bool HasSameTrackingInfo(IEnumerable<FulfillmentTrackingInfoGQL> trackingInfoFrom, IEnumerable<FulfillmentTrackingInfoGQL> trackingInfoTo)
		{
			if (trackingInfoFrom is null && trackingInfoTo is null) return true;
			if (trackingInfoFrom is null || trackingInfoTo is null) return false;

			bool toContainsFrom = trackingInfoFrom.All(fromTrackingInfo => trackingInfoTo.Any(toTrackingInfo =>
				string.Equals(toTrackingInfo.Company, fromTrackingInfo.Company, StringComparison.Ordinal) &&
				string.Equals(toTrackingInfo.Number, fromTrackingInfo.Number) &&
				string.Equals(toTrackingInfo.Url, fromTrackingInfo.Url)));
			bool fromContainsTo = trackingInfoTo.All(toTrackingInfo => trackingInfoFrom.Any(fromTrackingInfo =>
				string.Equals(fromTrackingInfo.Company, toTrackingInfo.Company, StringComparison.Ordinal) &&
				string.Equals(fromTrackingInfo.Number, toTrackingInfo.Number) &&
				string.Equals(fromTrackingInfo.Url, toTrackingInfo.Url)));

			if (!fromContainsTo || !fromContainsTo)
				return false;

			IEnumerable<string> fromTrackingNumbers = trackingInfoFrom.Where(x => x.Numbers.CheckedAny())?.SelectMany(x => x.Numbers);
			IEnumerable<string> toTrackingNumbers = trackingInfoTo.Where(x => x.Numbers.CheckedAny())?.SelectMany(x => x.Numbers);
			IEnumerable<string> fromTrackingURLs = trackingInfoFrom.Where(x => x.Urls.CheckedAny())?.SelectMany(x => x.Urls);
			IEnumerable<string> toTrackingURLs = trackingInfoTo.Where(x => x.Urls.CheckedAny())?.SelectMany(x => x.Urls);

			return fromTrackingNumbers.IsSequenceEqualTo(toTrackingNumbers) && fromTrackingURLs.IsSequenceEqualTo(toTrackingURLs);
		}

		/// <summary>
		/// Tries to Cancel a fulfillment.
		/// </summary>
		/// <param name="syncID">SyncID used to log exceptions.</param>
		/// <param name="fulfillmentID">The ID of the fulfillment to be canceled.</param>
		/// <param name="cancellationToken">The cancellation token for the operation.</param>
		protected virtual async Task TryCancelFulfillment(int? syncID, String fulfillmentID, CancellationToken cancellationToken)
		{
			if (string.IsNullOrEmpty(fulfillmentID)) return;
			try
			{
				await FulfillmentDataProvider.CancelFulfillmentByIDAsync(
					fulfillmentID: fulfillmentID,
					graphQLQueryConfig: GraphQLQueryBuilderConfig.IncludedSubConnections | GraphQLQueryBuilderConfig.WithSubFields,
					cancellationToken: cancellationToken);
			}
			catch (Exception ex)
			{
				Log(syncID, SyncDirection.Export, ex);
			}
		}

		#region ShipmentGetSection

		protected virtual void GetOrderShipment(BCShipments bCShipments)
		{
			if (bCShipments.ShipmentType?.Value == SOShipmentType.DropShip)
				GetDropShipmentByShipmentNbr(bCShipments);
			else if (bCShipments.ShipmentType.Value == SOShipmentType.Invoice)
				GetInvoiceByShipmentNbr(bCShipments);
			else
				bCShipments.Shipment = cbapi.GetByID<Shipment>(bCShipments.ShippingNoteID.Value,
					new Shipment()
					{
						ReturnBehavior = ReturnBehavior.OnlySpecified,
						Details = new List<ShipmentDetail>() { new ShipmentDetail() },
						Packages = new List<ShipmentPackage>() { new ShipmentPackage() },
						Orders = new List<ShipmentOrderDetail>() { new ShipmentOrderDetail() },
					});

		}

		protected virtual void GetInvoiceByShipmentNbr(BCShipments bCShipment)
		{
			bCShipment.Shipment = new Shipment();
			bCShipment.Shipment.Details = new List<ShipmentDetail>();

			foreach (PXResult<ARTran, SOOrder> item in PXSelectJoin<ARTran,
				InnerJoin<SOOrder, On<ARTran.sOOrderType, Equal<SOOrder.orderType>, And<ARTran.sOOrderNbr, Equal<SOOrder.orderNbr>>>>,
				Where<ARTran.refNbr, Equal<Required<ARTran.refNbr>>>>
			.Select(this, bCShipment.ShipmentNumber.Value))
			{
				ARTran line = item.GetItem<ARTran>();
				ShipmentDetail detail = new ShipmentDetail();
				detail.OrderNbr = line.SOOrderNbr.ValueField();
				detail.OrderLineNbr = line.SOOrderLineNbr.ValueField();
				detail.OrderType = line.SOOrderType.ValueField();
				detail.ShippedQty = line.Qty.ValueField();
				bCShipment.Shipment.Details.Add(detail);
			}
		}

		//
		// TODO: AC-287742 The SPShipmentProcessor::GetDropShipmentByShipmentNbr and BCShipmentProcessor:GetDropShipmentByShipmentNbr should be moved to the base class.
		//
		protected virtual void GetDropShipmentByShipmentNbr(BCShipments bCShipments)
		{
			bCShipments.POReceipt = new Core.API.POReceipt
			{
				ShipmentNbr = bCShipments.ShipmentNumber,
				VendorRef = bCShipments.VendorRef,
				ReceiptNbr = bCShipments.ReceiptNbr,
				ReceiptDate = bCShipments.ReceiptDate,
				Details = []
			};

			foreach (PXResult<SOLineSplit, POOrder, SOOrder> item in PXSelectJoin<SOLineSplit,
				LeftJoin<POOrder, On<POOrder.orderType, Equal<SOLineSplit.pOType>, And<POOrder.orderNbr, Equal<SOLineSplit.pONbr>>>,
				LeftJoin<SOOrder, On<SOOrder.orderType, Equal<SOLineSplit.orderType>, And<SOOrder.orderNbr, Equal<SOLineSplit.orderNbr>>>>>,
				Where<SOLineSplit.pOReceiptType, Equal<Required<SOLineSplit.pOReceiptType>>, And<SOLineSplit.pOReceiptNbr, Equal<Required<SOLineSplit.pOReceiptNbr>>>>>
			.Select(this, bCShipments.ReceiptType.Value, bCShipments.ShipmentNumber.Value))
			{
				SOLineSplit lineSplit = item.GetItem<SOLineSplit>();
				SOOrder line = item.GetItem<SOOrder>();
				POOrder poOrder = item.GetItem<POOrder>();
				POReceiptDetail detail = new()
				{
					SOOrderNbr = lineSplit.OrderNbr.ValueField(),
					SOLineNbr = lineSplit.LineNbr.ValueField(),
					SOOrderType = lineSplit.OrderType.ValueField(),
					ReceiptQty = lineSplit.ShippedQty.ValueField(),
					ShipVia = poOrder.ShipVia.ValueField(),
					SONoteID = line.NoteID.ValueField()
				};
				bCShipments.POReceipt.Details.Add(detail);
				bCShipments.POReceipt.VendorID = poOrder.VendorID.ValueField();
			}
		}

		protected virtual EntityStatus GetDropShipment(SPShipmentEntityBucket bucket, BCShipments bCShipments)
		{
			if (bCShipments.ShipmentNumber == null) return EntityStatus.None;
			GetDropShipmentByShipmentNbr(bCShipments);
			if (bCShipments.POReceipt == null || bCShipments.POReceipt?.Details?.Count == 0)
				return EntityStatus.None;

			MappedShipment obj = bucket.Shipment = bucket.Shipment.Set(bCShipments, bCShipments.ShippingNoteID.Value, bCShipments.LastModified.Value);
			EntityStatus status = EnsureStatus(obj, SyncDirection.Export);

			var orderDirection = BCSyncDirectionAttribute.Convert(GetEntity(BCEntitiesAttribute.Order).Direction);
			var bindingExt = GetBindingExt<Objects.BCBindingExt>();
			List<string> orderTypes = new List<string> { bindingExt.OrderType };

			if (bindingExt.OtherSalesOrderTypes != null && bindingExt.OtherSalesOrderTypes?.Count() > 0)
				orderTypes.AddRange(bindingExt.OtherSalesOrderTypes.Split(',').Where(i => i != bindingExt.OrderType).ToList());

			IEnumerable<POReceiptDetail> lines = bCShipments.POReceipt.Details
				.GroupBy(r => new { OrderType = r.SOOrderType.Value, OrderNbr = r.SOOrderNbr.Value })
				.Select(r => r.First());
			foreach (POReceiptDetail line in lines)
			{
				CreateOrderRecord(bucket.Orders, orderDirection, orderTypes, line.SOOrderType.Value, line.SOOrderNbr.Value, bCShipments.POReceipt.ShipmentNbr.Value);
			}
			return status;
		}

		protected virtual EntityStatus GetShipment(SPShipmentEntityBucket bucket, BCShipments bCShipment)
		{
			if (bCShipment.ShippingNoteID == null || bCShipment.ShippingNoteID.Value == Guid.Empty) return EntityStatus.None;
			bCShipment.Shipment = cbapi.GetByID<Shipment>(bCShipment.ShippingNoteID.Value,
					new Shipment()
					{
						ReturnBehavior = ReturnBehavior.OnlySpecified,
						Details = new List<ShipmentDetail>() { new ShipmentDetail() },
						Packages = new List<ShipmentPackage>() { new ShipmentPackage() },
						Orders = new List<ShipmentOrderDetail>() { new ShipmentOrderDetail() },
					});
			if (bCShipment.Shipment == null || bCShipment.Shipment?.Details?.Count == 0)
				return EntityStatus.None;

			MappedShipment obj = bucket.Shipment = bucket.Shipment.Set(bCShipment, bCShipment.ShippingNoteID.Value, bCShipment.LastModified.Value);
			EntityStatus status = EnsureStatus(obj, SyncDirection.Export);

			IEnumerable<ShipmentDetail> lines = bCShipment.Shipment.Details
				.GroupBy(r => new { OrderType = r.OrderType.Value, OrderNbr = r.OrderNbr.Value })
				.Select(r => r.First());

			var orderDirection = BCSyncDirectionAttribute.Convert(GetEntity(BCEntitiesAttribute.Order).Direction);
			var bindingExt = GetBindingExt<Objects.BCBindingExt>();
			List<string> orderTypes = new List<string> { bindingExt.OrderType };

			if (bindingExt.OtherSalesOrderTypes != null && bindingExt.OtherSalesOrderTypes?.Count() > 0)
				orderTypes.AddRange(bindingExt.OtherSalesOrderTypes.Split(',').Where(i => i != bindingExt.OrderType).ToList());

			foreach (ShipmentDetail line in lines)
			{
				CreateOrderRecord(bucket.Orders, orderDirection, orderTypes, line.OrderType.Value, line.OrderNbr.Value, bCShipment.Shipment.ShipmentNbr.Value);
			}
			return status;
		}

		protected virtual void CreateOrderRecord(List<MappedOrder> orders, SyncDirection orderDirection, List<string> orderTypes, string orderType, string orderNbr, string shipmentNbr)
		{
			SalesOrder orderImpl = cbapi.Get<SalesOrder>(new SalesOrder() { OrderType = orderType.SearchField(), OrderNbr = orderNbr.SearchField() });
			if (orderImpl == null) throw new PXException(BCMessages.OrderNotFound, shipmentNbr);

			MappedOrder orderObj = new MappedOrder(orderImpl, orderImpl.SyncID, orderImpl.SyncTime);
			var pxresult = SelectStatus(orderObj);

			//if status does not exist create record only if sync direction is bidirect or export and order type is present in export list
			if ((pxresult == null && (orderDirection == SyncDirection.Bidirect || orderDirection == SyncDirection.Export) && (orderTypes.Contains(orderType))) || pxresult != null)
			{
				EnsureStatus(orderObj);
				if (orderObj.ExternID == null) throw new PXException(BCMessages.OrderNotSyncronized, orderImpl.OrderNbr.Value);
				orders.Add(orderObj);
			}
		}

		protected virtual EntityStatus GetInvoice(SPShipmentEntityBucket bucket, BCShipments bCShipment)
		{
			if (bCShipment.ShipmentNumber == null) return EntityStatus.None;
			GetInvoiceByShipmentNbr(bCShipment);
			if (bCShipment.Shipment?.Details?.Count == 0) return EntityStatus.None;

			MappedShipment obj = bucket.Shipment = bucket.Shipment.Set(bCShipment, bCShipment.ShippingNoteID.Value, bCShipment.LastModified.Value);
			EntityStatus status = EnsureStatus(obj, SyncDirection.Export);

			var orderDirection = BCSyncDirectionAttribute.Convert(GetEntity(BCEntitiesAttribute.Order).Direction);
			var bindingExt = GetBindingExt<Objects.BCBindingExt>();
			List<string> orderTypes = new List<string> { bindingExt.OrderType };

			if (bindingExt.OtherSalesOrderTypes != null && bindingExt.OtherSalesOrderTypes?.Count() > 0)
				orderTypes.AddRange(bindingExt.OtherSalesOrderTypes.Split(',').Where(i => i != bindingExt.OrderType).ToList());

			IEnumerable<ShipmentDetail> lines = bCShipment.Shipment.Details
				.GroupBy(r => new { OrderType = r.OrderType.Value, OrderNbr = r.OrderNbr.Value })
				.Select(r => r.First());
			foreach (ShipmentDetail line in lines)
			{
				CreateOrderRecord(bucket.Orders, orderDirection, orderTypes, line.OrderType.Value, line.OrderNbr.Value, bCShipment.ShipmentNumber.Value);
			}
			return status;
		}

		#endregion

		#region ShipmentMappingSection

		/// <summary>
		/// Maps <see cref="INDocType.DropShip"/> to <paramref name="bucket.Shipment.Extern"/>.
		/// </summary>
		/// <param name="bucket">A container for shipments necessary to synchronize entities between local and external systems.</param>
		/// <param name="cancellationToken">Cancellation token for the operation.</param>
		protected virtual async Task MapDropShipment(SPShipmentEntityBucket bucket, CancellationToken cancellationToken = default)
		{
			MappedShipment obj = bucket.Shipment;
			ShipmentDataGQL shipment = obj.Extern = new ShipmentDataGQL();
			Core.API.POReceipt purchaseReceipt = obj.Local.POReceipt;

			foreach (MappedOrder order in bucket?.Orders ?? Enumerable.Empty<MappedOrder>())
			{
				FulfillmentGQL fulfillment = new
				(
					orderExternId: order.ExternID,
					orderLocalId: order.LocalID,
					locationExternId: DefaultLocationId,
					entityType: BCEntitiesAttribute.ShipmentLine,
					trackingNumber: purchaseReceipt.VendorRef?.Value,
					trackingCompany: GetCarrierName(purchaseReceipt.Details.FirstOrDefault(detail =>
							!string.IsNullOrEmpty(detail.ShipVia?.Value))?.ShipVia?.Value),
					notifyCustomer: ShouldNotifyCustomer(order.Local)
				);

				foreach (POReceiptDetail lineDetail in purchaseReceipt.Details ?? [])
				{
					SalesOrderDetail orderLine = order.Local.Details.FirstOrDefault(detail =>
						order.Local.OrderType.Value == lineDetail.SOOrderType.Value &&
						order.Local.OrderNbr.Value == lineDetail.SOOrderNbr.Value &&
						detail.LineNbr?.Value == lineDetail.SOLineNbr?.Value);
					if (orderLine is null) continue; //skip shipment that is not from this order

					DetailInfo lineInfo = await GetMatchingDetailInfo(order, orderLine, cancellationToken);
					if (lineInfo is null) continue;

					FulfillmentLineItemGQL lineItemToShip = new()
					{
						LineItem = new()
						{
							Id = lineInfo.ExternID
						},
						Quantity = (int)lineDetail.ReceiptQty?.Value,
					};

					fulfillment.FulfillmentLineItemsList.Add(lineItemToShip);
				}

				if (fulfillment.FulfillmentLineItemsList.Any())
					shipment.FulfillmentGQLDataList.Add(fulfillment);
			}
		}

		/// <summary>
		/// Maps <see cref="INDocType.Invoice"/> to <paramref name="bucket.Shipment.Extern"/>.
		/// </summary>
		/// <param name="bucket">A container for shipments necessary to synchronize entities between local and external systems.</param>
		/// <param name="cancellationToken">Cancellation token for the operation.</param>
		protected virtual async Task MapInvoice(SPShipmentEntityBucket bucket, CancellationToken cancellationToken = default)
		{
			MappedShipment obj = bucket.Shipment;
			ShipmentDataGQL shipment = obj.Extern = new ShipmentDataGQL();
			Shipment impl = obj.Local.Shipment;

			foreach (MappedOrder order in bucket?.Orders ?? [])
			{
				FulfillmentGQL fulfillment = new
				(
					orderExternId: order.ExternID,
					orderLocalId: order.LocalID,
					locationExternId: DefaultLocationId,
					entityType: BCEntitiesAttribute.ShipmentLine,
					notifyCustomer: ShouldNotifyCustomer(order.Local)
				);

				foreach (ShipmentDetail lineDetail in impl.Details ?? [])
				{
					SalesOrderDetail orderLine = order.Local.Details.FirstOrDefault(detail =>
						order.Local.OrderType.Value == lineDetail.OrderType.Value &&
						order.Local.OrderNbr.Value == lineDetail.OrderNbr.Value &&
						detail.LineNbr?.Value == lineDetail.OrderLineNbr?.Value);
					if (orderLine is null) continue; //skip shipment that is not from this order

					DetailInfo lineInfo = await GetMatchingDetailInfo(order, orderLine, cancellationToken);
					if (lineInfo is null) continue;

					FulfillmentLineItemGQL lineItemToShip = new()
					{
						LineItem = new()
						{
							Id = lineInfo.ExternID
						},
						Quantity = (int)lineDetail.ShippedQty?.Value,
					};

					fulfillment.FulfillmentLineItemsList.Add(lineItemToShip);
				}

				//Add to Shipment only if ShipmentItems have value
				if (fulfillment.FulfillmentLineItemsList.Any())
					shipment.FulfillmentGQLDataList.Add(fulfillment);
			}
		}

		/// <summary>
		/// Maps <see cref="INDocType.Issue"/> to <paramref name="bucket.Shipment.Extern"/>.
		/// </summary>
		/// <param name="bucket">A container for shipments necessary to synchronize entities between local and external systems.</param>
		/// <param name="cancellationToken">Cancellation token for the operation.</param>
		protected virtual async Task MapShipment(SPShipmentEntityBucket bucket, CancellationToken cancellationToken = default)
		{
			MappedShipment obj = bucket.Shipment;
			ShipmentDataGQL shipment = obj.Extern = new ShipmentDataGQL();
			Shipment impl = obj.Local.Shipment;
			List<BCLocations> locationMappings = GetSpecificWarehouseMappings();

			//Get Package Details, there is only InventoryID in SOShipLineSplitPackage, in case to compare InventoryCD field with Shipping line item, get InventoryCD from InventoryItem and save it in the Tuple.
			List<(SOShipLineSplitPackage SOShipLineSplitPackage, InventoryItem InventoryItem)> PackageDetails = GetPackageDetails(impl);
			List<ShipmentPackage> packages = GetShipmentPackages(impl, PackageDetails);

			foreach (MappedOrder order in bucket?.Orders ?? [])
			{
				//get all line items for the current order in this Shipment
				Dictionary<ShipmentDetail, DetailInfo> shippingLineDetails = [];
				foreach (ShipmentDetail line in impl.Details ?? Enumerable.Empty<ShipmentDetail>())
				{
					SalesOrderDetail orderLine = order.Local.Details.FirstOrDefault(d =>
						order.Local.OrderType.Value == line.OrderType.Value && order.Local.OrderNbr.Value == line.OrderNbr.Value && d.LineNbr?.Value == line.OrderLineNbr?.Value);
					if (orderLine is null) continue;

					DetailInfo lineInfo = await GetMatchingDetailInfo(order, orderLine, cancellationToken);
					if (lineInfo is null) continue;

					shippingLineDetails[line] = lineInfo;
				}

				if (shippingLineDetails.IsEmpty()) continue;

				//Lookup by packages first
				foreach (ShipmentPackage onePackage in packages)
				{
					IEnumerable<ShipmentDetail> shippingLinesInPackage = shippingLineDetails.Keys
						.Where(x => onePackage.ShipmentLineNbr.Any() && onePackage.ShipmentLineNbr.Select(y => y.Item1)
						.Contains(x.LineNbr?.Value));

					//if no lines in the package and package is not empty box, that means the package is not for this order, we should skip it.
					if (onePackage.ShipmentLineNbr.Any() && shippingLinesInPackage.IsEmpty()) continue;

					FulfillmentGQL fulfillmentByPackage = new
					(
						orderExternId: order.ExternID,
						orderLocalId: order.LocalID,
						locationExternId: DefaultLocationId,
						entityType: BCEntitiesAttribute.ShipmentLine,
						trackingNumber: onePackage.TrackingNbr?.Value,
						trackingCompany: GetCarrierName(impl.ShipVia?.Value),
						notifyCustomer: ShouldNotifyCustomer(order.Local)
					);

					foreach (ShipmentDetail line in shippingLinesInPackage)
					{
						fulfillmentByPackage.Location.Id = GetMappedExternalLocation(locationMappings, impl.WarehouseID?.Value, line?.LocationID?.Value);

						//Get the SyncDetail for current line
						DetailInfo lineInfo = shippingLineDetails[line];
						int shippedQuantity;

						//Non-stock kits
						if (PackageDetails.Any(detail => detail.SOShipLineSplitPackage.PackageLineNbr == onePackage.LineNbr.Value && detail.SOShipLineSplitPackage.ShipmentLineNbr == line.LineNbr.Value && detail.InventoryItem.InventoryCD.Trim() != line.InventoryID.Value.Trim()) == true)
						{
							//Skip shipping line if its ShippingQty is 0, because the non-stock kit has shipped in other package
							if (line.ShippedQty.Value == 0) continue;

							//Use ShippedQty of line item instead of packedQty of non-stock kits
							shippedQuantity = (int)(line.ShippedQty.Value ?? 0);
							//Reduce the ShippedQty if it has used.
							line.ShippedQty = 0m.ValueField();
						}
						else //normal items
						{
							//Qty should use the actual packedQty.
							decimal sumOfQuantities = onePackage?.ShipmentLineNbr.Where(x => x.Item1 == line.LineNbr?.Value)?.Sum(x => x.Item2) ?? 0;

							//if its decimal, we allocate all line items in one shipment.
							bool isDecimalValue = sumOfQuantities % 1 > 0;
							shippedQuantity = (isDecimalValue) ?
								(int)(line.ShippedQty.Value ?? 0) : //Allocate all items
								(int)(sumOfQuantities);
							if (shippedQuantity == 0) continue; //Skip shipping line if its ShippingQty is 0

							//Reduce the ShippedQty if it has used.
							line.ShippedQty = (isDecimalValue) ? 0m.ValueField() : (line.ShippedQty.Value - shippedQuantity).ValueField();
						}

						FulfillmentLineItemGQL lineItemToShip = new()
						{
							LineItem = new()
							{
								Id = lineInfo.ExternID,
							},
							Quantity = shippedQuantity,
						};

						fulfillmentByPackage.FulfillmentLineItemsList.Add(lineItemToShip);
					}

					//We should not ship fulfillment without LineItems or if their quantities are 0.
					if (fulfillmentByPackage.FulfillmentLineItemsList.Any()
						&& !fulfillmentByPackage.FulfillmentLineItemsList.Any(fulfillment => fulfillment.Quantity == 0))
						shipment.FulfillmentGQLDataList.Add(fulfillmentByPackage);
				}

				//if shipping lines still have ShippedQty, that means there is no package for them. Put them in empty box or virtual package without tracking number
				IEnumerable<ShipmentDetail> restShippingLines = shippingLineDetails.Keys?.Where(x => x.ShippedQty?.Value > 0) ?? Enumerable.Empty<ShipmentDetail>();
				if (restShippingLines.IsEmpty()) continue;

				var trackingNumber = impl.Packages?.FirstOrDefault(package =>
					package.ShipmentLineNbr.IsEmpty() && !string.IsNullOrEmpty(package.TrackingNbr?.Value))?
					.TrackingNbr.Value;//If no emptybox, tracking number should be empty

				FulfillmentGQL shipmentDataForRestLines = !string.IsNullOrEmpty(trackingNumber)
					? shipment.FulfillmentGQLDataList.FirstOrDefault(fulfillment =>
						fulfillment.TrackingInfo.Any(trackingInfo => trackingInfo.Number == trackingNumber) &&
						fulfillment.Order.LocalID == order.LocalID)
					: null;

				shipmentDataForRestLines ??= new
				(
					orderExternId: order.ExternID,
					orderLocalId: order.LocalID,
					locationExternId: DefaultLocationId,
					entityType: BCEntitiesAttribute.ShipmentLine,
					trackingNumber: trackingNumber,
					trackingCompany: GetCarrierName(impl.ShipVia?.Value),
					notifyCustomer: ShouldNotifyCustomer(order.Local)
				);

				foreach (ShipmentDetail line in restShippingLines)
				{
					if (line.ShippedQty.Value == null || line.ShippedQty.Value < 1) continue;

					DetailInfo lineInfo = shippingLineDetails[line];
					FulfillmentLineItemGQL lineItemToShip = new()
					{
						LineItem = new()
						{
							Id = lineInfo.ExternID
						},
						Quantity = (int)(line.ShippedQty.Value),
					};

					shipmentDataForRestLines.FulfillmentLineItemsList.Add(lineItemToShip);
				}

				shipment.FulfillmentGQLDataList.Add(shipmentDataForRestLines);
			}
		}

		private List<(SOShipLineSplitPackage SOShipLineSplitPackage, InventoryItem InventoryItem)> GetPackageDetails(Shipment impl)
		{
			List<(SOShipLineSplitPackage SOShipLineSplitPackage, InventoryItem InventoryItem)> PackageDetails = [];
			foreach (PXResult<SOShipLineSplitPackage, InventoryItem> item in PXSelectJoin<
				SOShipLineSplitPackage,
				InnerJoin<InventoryItem,
					On<SOShipLineSplitPackage.inventoryID, Equal<InventoryItem.inventoryID>>>,
				Where<SOShipLineSplitPackage.shipmentNbr, Equal<Required<SOShipLineSplitPackage.shipmentNbr>>>>
				.Select(this, impl.ShipmentNbr?.Value))
			{
				PackageDetails.Add((item.GetItem<SOShipLineSplitPackage>(), item.GetItem<InventoryItem>()));
			}

			return PackageDetails;
		}

		private List<ShipmentPackage> GetShipmentPackages(Shipment impl, List<(SOShipLineSplitPackage SOShipLineSplitPackage, InventoryItem InventoryItem)> PackageDetails)
		{
			List<ShipmentPackage> packages = new();

			foreach (ShipmentPackage package in impl.Packages?.Where(package => !string.IsNullOrEmpty(package.TrackingNbr?.Value)) ?? [])
			{
				//Check the Package whether has shipping items in it
				IEnumerable<(SOShipLineSplitPackage SOShipLineSplitPackage, InventoryItem InventoryItem)> details = PackageDetails
					.Where(x => x.SOShipLineSplitPackage.PackageLineNbr == package.LineNbr?.Value && x.SOShipLineSplitPackage.PackedQty != 0m) ?? [];

				//If there is not content in the package, that means it's a empty package, but we don't ship empty boxes
				//So later we will get all the rest items and add them to one shipment.
				//If it's not empty, add detail item info to ShipmentLineNbr, in case to compare with Shipping lines later
				foreach ((SOShipLineSplitPackage soShipLine, InventoryItem inventoryItem) in details)
				{
					decimal packedQty = (string.Equals(soShipLine.UOM, inventoryItem.SalesUnit)) ?
						soShipLine.PackedQty ?? 0m :
						POItemCostManager.ConvertUOM(this, inventoryItem, inventoryItem.SalesUnit, soShipLine.PackedQty.Value, soShipLine.UOM);

					package.ShipmentLineNbr.Add(new Tuple<int?, decimal?>(soShipLine.ShipmentLineNbr, packedQty));
				}

				packages.Add(package);
			}

			return packages;
		}

		/// <summary>
		/// Gets the matching <see cref="DetailInfo"/> by local ID or ExternID.
		/// </summary>
		/// <param name="mappedOrder">The local order to be searched.</param>
		/// <param name="salesOrderLine">The item to be searched.</param>
		/// <param name="cancellationToken">Cancellation token for the operation.</param>
		/// <returns>The matching OrderLine, if there is one.</returns>
		protected virtual async Task<DetailInfo> GetMatchingDetailInfo(MappedOrder mappedOrder, SalesOrderDetail salesOrderLine, CancellationToken cancellationToken)
			=> mappedOrder.Details.FirstOrDefault(detail => detail.EntityType == BCEntitiesAttribute.OrderLine && detail.LocalID == salesOrderLine.NoteID.Value)
				?? await MatchOrderLineFromExtern(mappedOrder?.ExternID, salesOrderLine.InventoryID.Value, cancellationToken);

		#endregion
		/// <summary>
		/// Searches for <paramref name="shipVia"/> in shipping carrier substitution list used in store settings.
		/// </summary>
		/// <param name="shipVia">Ship via to be used to search.</param>
		/// <returns>The found value or the provided <paramref name="shipVia"/> value.</returns>
		protected virtual string GetCarrierName(string shipVia)
		{
			if (string.IsNullOrEmpty(shipVia)) return shipVia;
			string substitutionList = GetBindingExt<BCBindingExt>().ShippingCarrierListID;

			return GetHelper<SPHelper>().GetSubstituteLocalByExtern(substitutionList, shipVia, defaultValue: shipVia);
		}

		/// <summary>
		/// Find the matching <see cref="DetailInfo"/> from <paramref name="externalOrderId"/> using <paramref name="identifyKey"/>.
		/// </summary>
		/// <param name="externalOrderId">Order ID to be used to search.</param>
		/// <param name="identifyKey">The externalID of the item.</param>
		/// <param name="cancellationToken">Cancellation token for the operation.</param>
		/// <returns>
		///		The <see cref="BCEntitiesAttribute.OrderLine"/> <see cref="DetailInfo"/> containing the ID if found.
		///		Otherwise, null.
		/// </returns>
		protected virtual async Task<DetailInfo> MatchOrderLineFromExtern(string externalOrderId, string identifyKey, CancellationToken cancellationToken)
		{
			if (string.IsNullOrEmpty(externalOrderId) || string.IsNullOrEmpty(identifyKey)) return null;

			OrderQueryOptions graphQLQueryOptions = CreateOrderQueryOptions();
			OrderDataGQL orderData = await OrderDataProvider.GetOrderWithDetailsAsync(externalOrderId, graphQLQueryOptions, cancellationToken);
			List<OrderLineItemGQL> orderLineDetails = orderData.LineItemsList.ToList();
			OrderLineItemGQL matchedLine = orderLineDetails?.FirstOrDefault(x => string.Equals(x.Sku, identifyKey, StringComparison.OrdinalIgnoreCase));

			return (string.IsNullOrEmpty(matchedLine?.Id))
				? null
				: await Task.FromResult(new DetailInfo(BCEntitiesAttribute.OrderLine, null, matchedLine.Id));
		}

		/// <summary>
		/// Creates a new instance of <see cref="OrderQueryOptions"/> to fetch Orders with only relevant fields.
		/// </summary>
		///<returns>The new instance of <see cref="OrderQueryOptions"/>.</returns>
		protected virtual OrderQueryOptions CreateOrderQueryOptions()
		{
			OrderQueryOptions orderQueryOptions = OrderQueryOptions.CreateOptions()
				.WithSubConnectionsConfig(OrderQuerySubConnections.WithLineItems
					| OrderQuerySubConnections.WithLocations
					| OrderQuerySubConnections.WithShippingLines)
				.WithQueryBuilderConfigSetting(GraphQLQueryBuilderConfig.WithSubFields)
				.WithoutFields<OrderDataGQL>(
					order => order.Customer, //Avoid company access scope error in Shopify for non Plus stores.
					order => order.StaffMember, //Not used field
					order => order.Transactions, //Not used field
					order => order.PurchasingEntity); //Not used field

			return orderQueryOptions;
		}

		/// <summary>
		/// Get the default location ID according to the store settings.
		/// </summary>
		/// <param name="locationMappings">The location mappings to be used to search.</param>
		/// <param name="siteCD">The site code.</param>
		/// <param name="locationCD">The location code.</param>
		/// <returns>The location ID to be used.</returns>
		protected virtual string GetMappedExternalLocation(List<BCLocations> locationMappings, string siteCD, string locationCD)
		{
			if (string.IsNullOrEmpty(siteCD)) return DefaultLocationId;

			foreach (BCLocations location in locationMappings ?? Enumerable.Empty<BCLocations>())
			{
				bool hasExternalID = !string.IsNullOrEmpty(location.ExternalLocationID);
				bool hasMatchingSiteCD = string.Equals(location.SiteCD, siteCD, StringComparison.OrdinalIgnoreCase);
				bool hasMatchingLocationID = location.LocationID == null
					|| string.Equals(location.LocationCD, locationCD, StringComparison.OrdinalIgnoreCase);

				if (hasExternalID && hasMatchingSiteCD && hasMatchingLocationID)
				{
					if (InventoryLocations.Any(mappedLocation => mappedLocation.Id?.ConvertGidToId() == location.ExternalLocationID))
						return location.ExternalLocationID;
					break;
				}
			}

			return DefaultLocationId;
		}

		/// <summary>
		/// Check if customer should be notified about the shipment considering Is Common Carrier flag for shipment
		/// method and Will Call flag for shipment settings of order.
		/// </summary>
		/// <param name="order">Order to check.</param>
		/// <returns>True if customer should be notified, false otherwise.</returns>
		protected virtual bool ShouldNotifyCustomer(SalesOrder order)
		{
			var isCommonCarrier = Carrier.PK.Find(this, order.ShipVia?.Value)?.IsCommonCarrier == true;
			var willCall = order.WillCall?.Value == true;

			return isCommonCarrier && !willCall;
		}
		#endregion
	}
}
