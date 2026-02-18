using PX.Api.ContractBased.Models;
using PX.Commerce.BigCommerce.API.REST;
using PX.Commerce.Core;
using PX.Commerce.Core.API;
using PX.Commerce.Objects;
using PX.Common;
using PX.Data;
using PX.Data.BQL.Fluent;
using PX.Data.BQL;
using PX.Objects.AR;
using PX.Objects.IN;
using PX.Objects.PO;
using PX.Objects.SO;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Text;

namespace PX.Commerce.BigCommerce
{
	/// <summary>
	/// A container for objects necessary to synchronize Big Commerce shipment between local and external systems.
	/// </summary>
	public class BCShipmentEntityBucket : EntityBucketBase, IEntityBucket
	{
		/// <inheritdoc/>
		public IMappedEntity Primary => Shipment;

		/// <inheritdoc/>
		public IMappedEntity[] Entities => new IMappedEntity[] { Primary }.Concat(Orders).ToArray();

		public MappedShipment Shipment;
		public List<MappedOrder> Orders = new List<MappedOrder>();
	}

	/// <summary>
	/// Represents a restrictor for Big Commerce shipment synchronization, determining whether a synchronized object is eligible for synchronization.
	/// </summary>
	public class BCShipmentsRestrictor : BCBaseRestrictor, IRestrictor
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
						foreach (var orderNoteID in obj.Local.OrderNoteIds)
						{
							if (processor.SelectStatus(BCEntitiesAttribute.Order, orderNoteID) == null) continue;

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
	/// Processes shipment in the Big Commerce connector.
	/// </summary>
	[BCProcessor(typeof(BCConnector), BCEntitiesAttribute.Shipment, BCCaptions.Shipment, 140,
		IsInternal = false,
		Direction = SyncDirection.Export,
		PrimaryDirection = SyncDirection.Export,
		PrimarySystem = PrimarySystem.Local,
		ExternTypes = new Type[] { typeof(ShipmentData) },
		LocalTypes = new Type[] { typeof(BCShipments) },
		GIScreenID = BCConstants.GenericInquiryShipmentDetails,
		GIResult = typeof(BCShipmentsResult),
		AcumaticaPrimaryType = typeof(PX.Objects.SO.SOShipment),
		AcumaticaPrimarySelect = typeof(PX.Objects.SO.SOShipment.shipmentNbr),
		URL = "orders?keywords={0}&searchDeletedOrders=no",
		Requires = new string[] { BCEntitiesAttribute.Order }
	)]
	[BCProcessorDetail(EntityType = BCEntitiesAttribute.ShipmentLine, EntityName = BCCaptions.ShipmentLine, AcumaticaType = typeof(PX.Objects.SO.SOShipLine))]
	[BCProcessorDetail(EntityType = BCEntitiesAttribute.ShipmentBoxLine, EntityName = BCCaptions.ShipmentLineBox, AcumaticaType = typeof(PX.Objects.SO.SOPackageDetailEx))]
	[BCProcessorRealtime(PushSupported = true, HookSupported = false,
		PushSources = new String[] { "BC-PUSH-Shipments" }, PushDestination = BCConstants.PushNotificationDestination)]
	public class BCShipmentProcessor : ShipmentProcessorBase<BCShipmentProcessor, BCShipmentEntityBucket, MappedShipment>
	{
		protected IOrderRestDataProvider orderDataProvider;
		protected IChildRestDataProvider<OrdersShipmentData> orderShipmentRestDataProvider;
		protected IChildRestDataProvider<OrdersProductData> orderProductsRestDataProvider;
		protected IChildRestDataProvider<OrdersShippingAddressData> orderShippingAddressesRestDataProvider;

		protected List<BCShippingMappings> shippingMappings;

		#region Factories
		[InjectDependency]
		protected IBCRestClientFactory bcRestClientFactory { get; set; }
		[InjectDependency]
		protected IBCRestDataProviderFactory<IOrderRestDataProvider> orderDataProviderFactory { get; set; }
		[InjectDependency]
		protected IBCRestDataProviderFactory<IChildRestDataProvider<OrdersShipmentData>> orderShipmentRestDataProviderFactory { get; set; }
		[InjectDependency]
		protected IBCRestDataProviderFactory<IChildRestDataProvider<OrdersProductData>> orderProductsRestDataProviderFactory { get; set; }
		[InjectDependency]
		protected IBCRestDataProviderFactory<IChildRestDataProvider<OrdersShippingAddressData>> orderShippingAddressesRestDataProviderFactory { get; set; }
		#endregion

		#region Constructor
		/// <inheritdoc/>
		public override async Task Initialise(IConnector iconnector, ConnectorOperation operation, CancellationToken cancellationToken = default)
		{
			await base.Initialise(iconnector, operation, cancellationToken);

			var client = bcRestClientFactory.GetRestClient(GetBindingExt<BCBindingBigCommerce>());

			orderDataProvider = orderDataProviderFactory.CreateInstance(client);
			orderShipmentRestDataProvider = orderShipmentRestDataProviderFactory.CreateInstance(client);
			orderProductsRestDataProvider = orderProductsRestDataProviderFactory.CreateInstance(client);
			orderShippingAddressesRestDataProvider = orderShippingAddressesRestDataProviderFactory.CreateInstance(client);

			shippingMappings = PXSelectReadonly<BCShippingMappings,
				Where<BCShippingMappings.bindingID, Equal<Required<BCShippingMappings.bindingID>>>>
				.Select(this, Operation.Binding).Select(x => x.GetItem<BCShippingMappings>()).ToList();
		}
		#endregion

		/// <inheritdoc/>
		public override void NavigateLocal(IConnector connector, ISyncStatus status, ISyncDetail detail = null)
		{
			SOOrderShipment orderShipment = PXSelect<SOOrderShipment, Where<SOOrderShipment.shippingRefNoteID, Equal<Required<SOOrderShipment.shippingRefNoteID>>>>.Select(this, status?.LocalID);
			if (orderShipment.ShipmentType == SOShipmentType.DropShip)//dropshipment
			{
				POReceiptEntry extGraph = PXGraph.CreateInstance<POReceiptEntry>();
				EntityHelper helper = new EntityHelper(extGraph);
				helper.NavigateToRow(extGraph.GetPrimaryCache().GetItemType().FullName, status.LocalID, PXRedirectHelper.WindowMode.NewWindow);

			}
			if (orderShipment.ShipmentType.IsIn(SOShipmentType.Issue, SOShipmentType.Invoice) && orderShipment.ShipmentNoteID == null) //Invoice
			{
				ARInvoiceEntry extGraph = PXGraph.CreateInstance<ARInvoiceEntry>();
				EntityHelper helper = new EntityHelper(extGraph);
				helper.NavigateToRow(extGraph.GetPrimaryCache().GetItemType().FullName, status.LocalID, PXRedirectHelper.WindowMode.NewWindow);

			}
			else//shipment
			{
				SOShipmentEntry extGraph = PXGraph.CreateInstance<SOShipmentEntry>();
				EntityHelper helper = new EntityHelper(extGraph);
				helper.NavigateToRow(extGraph.GetPrimaryCache().GetItemType().FullName, status.LocalID, PXRedirectHelper.WindowMode.NewWindow);

			}

		}

		/// <inheritdoc/>
		public override bool ControlModification(IMappedEntity mapped, BCSyncStatus status, string operation, CancellationToken cancellationToken = default)
		{
			if (mapped is MappedShipment)
			{
				MappedShipment obj = mapped as MappedShipment;
				if (!obj.IsNew && obj.Local.ExternalShipmentUpdated?.Value == true) //mark as pending only if there is change in shipment
				{
					return false;
				}
			}
			return base.ControlModification(mapped, status, operation);
		}

		#region Pull
		/// <inheritdoc/>
		public override async Task<MappedShipment> PullEntity(Guid? localID, Dictionary<string, object> externalInfo, CancellationToken cancellationToken = default)
		{
			BCBindingExt binding = GetBindingExt<BCBindingExt>();
			BCShipments giResult = (new BCShipments()
			{
				ShippingNoteID = localID.ValueField()
			});
			giResult.Results = cbapi.GetGIResult<BCShipmentsResult>(giResult, BCConstants.GenericInquiryShipmentDetails, cancellationToken: cancellationToken).ToList();

			if (giResult?.Results == null) return null;
			MapFilterFields(giResult?.Results, giResult);
			GetOrderShipment(giResult);
			if (giResult.Shipment == null && giResult.POReceipt == null) return null;
			MappedShipment obj = new MappedShipment(giResult, giResult.ShippingNoteID.Value, giResult.LastModified.Value);
			return obj;


		}

		/// <inheritdoc/>
		public override async Task<MappedShipment> PullEntity(String externID, String externalInfo, CancellationToken cancellationToken = default)
		{
			OrdersShipmentData data = await orderShipmentRestDataProvider.GetByID(externID.KeySplit(1), externID.KeySplit(0));
			if (data == null) return null;

			MappedShipment obj = new MappedShipment(new ShipmentData() { OrdersShipmentDataList = new List<OrdersShipmentData>() { data } }, new Object[] { data.OrderId, data.Id }.KeyCombine(), data.OrderId.ToString(), data.DateCreatedUT.ToDate(), data.CalculateHash());

			return obj;
		}
		#endregion

		#region Import
		[System.Diagnostics.CodeAnalysis.ExcludeFromCodeCoverage]
		/// <inheritdoc/>
		public override async Task FetchBucketsForImport(DateTime? minDateTime, DateTime? maxDateTime, PXFilterRow[] filters, CancellationToken cancellationToken = default)
		{
		}

		/// <inheritdoc/>
		public override async Task<EntityStatus> GetBucketForImport(BCShipmentEntityBucket bucket, BCSyncStatus syncstatus, CancellationToken cancellationToken = default)
		{
			bucket.Shipment = bucket.Shipment.Set(new ShipmentData(), syncstatus.ExternID, syncstatus.ExternDescription, syncstatus.ExternTS);

			return EntityStatus.None;
		}

		/// <inheritdoc/>
		[System.Diagnostics.CodeAnalysis.ExcludeFromCodeCoverage]
		public override async Task MapBucketImport(BCShipmentEntityBucket bucket, IMappedEntity existing, CancellationToken cancellationToken = default)
		{
		}

		/// <inheritdoc/>
		[System.Diagnostics.CodeAnalysis.ExcludeFromCodeCoverage]
		public override async Task SaveBucketImport(BCShipmentEntityBucket bucket, IMappedEntity existing, String operation, CancellationToken cancellationToken = default)
		{
		}
		#endregion

		#region Export
		/// <inheritdoc/>
		public override async Task FetchBucketsForExport(DateTime? minDateTime, DateTime? maxDateTime, PXFilterRow[] filters, CancellationToken cancellationToken = default)
		{
			BCBindingExt binding = GetBindingExt<BCBindingExt>();
			var minDate = minDateTime == null || (minDateTime != null && binding.SyncOrdersFrom != null && minDateTime < binding.SyncOrdersFrom) ? binding.SyncOrdersFrom : minDateTime;
			IEnumerable<BCShipmentsResult> giResult = cbapi.GetGIResult<BCShipmentsResult>(new BCShipments()
			{
				BindingID = GetBinding().BindingID.ValueField(),
				LastModified = minDate?.ValueField()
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
		}

		/// <inheritdoc/>
		public override async Task<EntityStatus> GetBucketForExport(BCShipmentEntityBucket bucket, BCSyncStatus syncstatus, CancellationToken cancellationToken = default)
		{
			BCBindingExt binding = GetBindingExt<BCBindingExt>();
			SOOrderShipments impl = new SOOrderShipments();

			BCShipments giResult = (new BCShipments()
			{
				ShippingNoteID = syncstatus.LocalID.ValueField()
			});
			giResult.Results = cbapi.GetGIResult<BCShipmentsResult>(giResult, BCConstants.GenericInquiryShipmentDetails, cancellationToken: cancellationToken).ToList();

			if (giResult?.Results == null || giResult?.Results?.Any() != true) return EntityStatus.None;

			MapFilterFields(giResult?.Results, giResult);

			if (giResult.ShipmentType.Value == SOShipmentType.DropShip)
			{
				return await GetDropShipment(bucket, giResult);
			}
			else if (giResult.ShipmentType.Value == SOShipmentType.Invoice)
			{

				return await GetInvoice(bucket, giResult);
			}
			else
			{
				return await GetShipment(bucket, giResult);
			}
		}

		/// <inheritdoc/>
		public override async Task MapBucketExport(BCShipmentEntityBucket bucket, IMappedEntity existing, CancellationToken cancellationToken = default)
		{
			MappedShipment obj = bucket.Shipment;
			if (obj.Local?.Confirmed?.Value == false) throw new PXException(BCMessages.ShipmentNotConfirmed);
			if (obj.Local.ShipmentType.Value == SOShipmentType.DropShip)
			{
				Core.API.POReceipt impl = obj.Local.POReceipt;
				await MapDropShipment(bucket, obj, impl);
			}
			else if (obj.Local.ShipmentType.Value == SOShipmentType.Issue)
			{
				Shipment impl = obj.Local.Shipment;
				await MapShipment(bucket, obj, impl);
			}
			else
			{
				Shipment impl = obj.Local.Shipment;
				await MapInvoice(bucket, obj, impl);
			}

			await ValidateShipments(bucket, obj, cancellationToken);
		}

		/// <inheritdoc/>
		public override CustomField GetLocalCustomField(BCShipmentEntityBucket bucket, string viewName, string fieldName)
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

		public async Task ValidateShipments(BCShipmentEntityBucket bucket, MappedShipment obj, CancellationToken cancellationToken = default)
		{
			ShipmentData shipment = obj.Extern;

			var isPickUp = obj.Local.WillCall?.Value;

			//Validate all Shipments:
			//1. generate the removal list for the same existing shipments
			//2. generate the removal list for these shipping lines have been removed from Shipment and no more shipping lines from the same order, we should delete the external Shipment and rollback the order shipping status to "AwaitingFulfillment"
			//3. Validate the Shipping Qty, ensure "Shipping Qty" + "Shipped Qty in BC" should be less or equal to order quantity.
			if (shipment.OrdersShipmentDataList.Any())
			{
				var existingDetailsForShipment = obj.Details.Where(d => d.EntityType == BCEntitiesAttribute.ShipmentLine || d.EntityType == BCEntitiesAttribute.ShipmentBoxLine);
				var existingDetailsForRemovedOrders = existingDetailsForShipment.Where(x => shipment.OrdersShipmentDataList.Any(osd => osd.OrderLocalID == x.LocalID) == false);
				//if detail existed but no more order in the Shipment, should delete the Shipment and update order status.
				//That means the Shipment exported to BC before, and then Shipment in AC changed, it removed previous Shipping items, and no more Shipping items represent to the order.
				//Scenario:
				//1. Shipment has itemA from orderA and itemB from orderB, sync the Shipment to BC and it created sync details for both itemA and itemB.
				//2. Changed the Shipment, removed itemA and kept itemB in the Shipment, sync the Shipment again. System should delete the itemA Shipment record in BC and rollback orderA status to "AwaitingFulfillment"
				foreach (var detail in existingDetailsForRemovedOrders)
				{
					if (detail.ExternID.HasParent() && !string.IsNullOrEmpty(detail.ExternID.KeySplit(1)))
					{
						shipment.ExternOrdersToUpdate[detail.ExternID.KeySplit(1)] = detail.ExternID.KeySplit(0);
					}
				}

				//Group the shipmentData by Order, and then generate the removal list for the same existing shipments,
				//validate the Shipping Qty, ensure "Shipping Qty" + "Shipped Qty in BC" should be less or equal to order quantity.
				foreach (var shipmentDataByOrder in shipment.OrdersShipmentDataList.GroupBy(x => new { x.OrderId, x.OrderLocalID }))
				{
					MappedOrder mappedOrder = bucket.Orders.FirstOrDefault(x => x.LocalID == shipmentDataByOrder.Key.OrderLocalID);

					string orderID = shipmentDataByOrder.Key.OrderId.ToString();

					//Get SyncDetails for current order
					var existingDetailsForOrder = existingDetailsForShipment.Where(x => x.LocalID == shipmentDataByOrder.Key.OrderLocalID);

					//Get extern Order, OrderShipments and OrderProducts from BC
					OrderData externOrder = await orderDataProvider.GetByID(orderID);
					List<OrdersShipmentData> existingShipments = new List<OrdersShipmentData>();
					// to force the code to run asynchronously and keep UI responsive.;// to force the code to run asynchronously and keep UI responsive.
					//In some case it runs synchronously especially when using IAsyncEnumerable
					await Task.Yield();
					await foreach (var item in orderShipmentRestDataProvider.GetAll(orderID, cancellationToken))
						existingShipments.Add(item);
					List<OrdersProductData> orderProducts = new List<OrdersProductData>();
					await foreach (var item in orderProductsRestDataProvider.GetAll(orderID, cancellationToken))
						orderProducts.Add(item);

					//If the order status in external order has been Cancelled or Refunded, we should not create Shipment and throw error
					if (externOrder?.StatusId == (int)OrderStatuses.Cancelled || externOrder?.StatusId == (int)OrderStatuses.Refunded)
						throw new PXException(BCMessages.InvalidOrderStatusforShipment, orderID, externOrder?.Status);

					//Check order whether have a shipping address, if no shipping address, the shipment cannot be created
					DetailInfo addressInfo = mappedOrder.Details.FirstOrDefault(d => d.EntityType == BCEntitiesAttribute.OrderAddress && d.LocalID == mappedOrder.LocalID);
					int? orderAddressId = null;
					if (addressInfo != null)
						orderAddressId = addressInfo.ExternID.ToInt().Value;
					else
					{
						//If not found, try to get from BC
						List<OrdersShippingAddressData> addressesList = new List<OrdersShippingAddressData>();
						// to force the code to run asynchronously and keep UI responsive.
						//In some case it runs synchronously especially when using IAsyncEnumerable
						await Task.Yield();
						await foreach (var data in orderShippingAddressesRestDataProvider.GetAll(orderID, cancellationToken))
							addressesList.Add(data);
						if (addressesList?.Any() == true)
							orderAddressId = addressesList.FirstOrDefault().Id.Value;
					}

					//If there is existing shipment sync details for current order, we should remove them in BC and use the new data to create again.
					if (existingDetailsForOrder.Any())
					{
						foreach (var detail in existingDetailsForOrder)
						{
							var externShipmentID = detail.ExternID.HasParent() ? detail.ExternID.KeySplit(1) : null;
							var existingShipment = existingShipments?.FirstOrDefault(x => x != null && x.Id.ToString() == externShipmentID);
							//if shipment has been created in BC before, we should remove it later and then use new data to create again
							if (existingShipment != null)
							{
								shipment.ExternShipmentsToRemove[existingShipment.Id.ToString()] = orderID;
							}
						}
					}

					//removing all digital products, since we can't ship them.
					foreach (OrdersShipmentData oneShipment in shipmentDataByOrder)
					{
						for (int i = oneShipment.ShipmentItems.Count - 1; i >= 0; i--)
						{
							OrdersProductData matchingProduct = orderProducts.FirstOrDefault(p => p.Id == oneShipment.ShipmentItems[i].OrderProductId);
							if (matchingProduct != null && matchingProduct.ProductType != OrdersProductsType.Physical)
								oneShipment.ShipmentItems.RemoveAt(i);
						}

						//if all items in the order are digital, lets skip shipment creation at all, by settings TrackingNumber to null
						if (orderAddressId == null && oneShipment.ShipmentItems.Count <= 0
							&& orderProducts.All(_ => _.ProductType != OrdersProductsType.Physical)
							&& !string.IsNullOrWhiteSpace(oneShipment.TrackingNumber))
							oneShipment.TrackingNumber = String.Empty;
					}

					//Validate Shipments again, ensure all matching shipment but not in sync details should be removed correctly before pushing to BC.
					foreach (var oneShipment in shipmentDataByOrder)
					{
						//in case there are stipment to be created, we must ensure that Address ID is there.
						if (oneShipment.ShipmentItems.Count > 0 || !string.IsNullOrWhiteSpace(oneShipment.TrackingNumber))
						{
							//Assign the OrderAddress ID for the shipment.
							if (orderAddressId == null)
								throw new PXException(BCMessages.ShippingTypeNotValid, obj.Local?.ShipmentNumber?.Value);
							else oneShipment.OrderAddressId = orderAddressId.Value;
						}

						if (!string.IsNullOrWhiteSpace(oneShipment.TrackingNumber))
						{
							//Try to get the existing extern Shipment with matching TrackingNumber but not in the sync detail list
							var existingShipment = existingShipments?.FirstOrDefault(x => x != null && string.Equals(x.TrackingNumber, oneShipment.TrackingNumber, StringComparison.OrdinalIgnoreCase) &&
								shipment.ExternShipmentsToRemove.ContainsKey(x.Id.ToString()) == false);
							if (existingShipment != null)
							{
								//Add to remove list
								shipment.ExternShipmentsToRemove[existingShipment.Id.ToString()] = orderID;
							}
						}
					}

					//if the shipment was with a common carrier and has changed to not common carrier
					//we must delete the shipments in BC			
					if (isPickUp.HasValue && isPickUp.Value)
					{
						RemoveSyncedShipments(shipment, existingDetailsForShipment, existingShipments);
					}

					//Validate the Shipping Qty, ensure "Shipping Qty" + "Shipped Qty in BC" should be less or equal to order quantity.
					foreach (var orderProduct in orderProducts)
					{
						//we check twice. First time without tackling the orphan shipments on BC
						//If no error, we move forward. If the quantities do not macth, then we try to find other shipments on BC to remove
						//and check again the quantities. If still do not match, we raise the exception.
						var toShipQty = shipmentDataByOrder.SelectMany(x => x.ShipmentItems)
										.Where(s => s.OrderProductId == orderProduct.Id).Sum(p => p.Quantity);

						if (!AreValidQuantities(existingShipments, shipment, orderProduct, toShipQty))
						{
							RemoveSyncedOrphanShipments(shipment, existingDetailsForShipment, existingShipments);

							//Check again if even after removing orphan shipments from the quantities are still invalid.
							if (!AreValidQuantities(existingShipments, shipment, orderProduct, toShipQty))
							{
								throw new PXException(BCMessages.ShipmentCannotBeExported, orderProduct.Sku);
							}
						}

					}
				}
			}
		}

		private bool AreValidQuantities(List<OrdersShipmentData> existingShipments, ShipmentData shipment, OrdersProductData orderProduct, int toShipQty)
		{
			var remainShipmentQty = existingShipments?
								.Where(x => x != null &&
											shipment.ExternShipmentsToRemove
											.ContainsKey(x.Id.ToString()) == false)
											.SelectMany(x => x.ShipmentItems)?
											.Where(s => s.OrderProductId == orderProduct.Id)
											.Sum(q => q.Quantity) ?? 0;

			return (toShipQty + remainShipmentQty <= orderProduct.Quantity);
		}

		/// <summary>
		/// This method looks for shipments in BC that have been synced in the past (OrderLocalID is not null).
		/// Look for those shipments that are not in the list of shipments to be synced.
		/// in which case, it adds the ids to the list ExternShipmentsToBeRemoved.
		/// </summary>
		/// <param name="shipmentToSync"></param>
		/// <param name="existingDetailsForShipment"></param>
		/// <param name="existingExternalShipments"></param>
		protected virtual void RemoveSyncedOrphanShipments(ShipmentData shipmentToSync, IEnumerable<DetailInfo> existingDetailsForShipment, List<OrdersShipmentData> existingExternalShipments)
		{
			var orphanExternalShipments = existingExternalShipments
											.Where(extSh => !existingDetailsForShipment.Any(eds => !string.IsNullOrEmpty(eds.ExternID)
												&& eds.ExternID == new string[] { extSh.OrderId.ToString(), extSh.Id.ToString() }.KeyCombine())
												&& !shipmentToSync.ExternShipmentsToRemove.ContainsKey(extSh.Id.ToString()));

			foreach (var shipment in orphanExternalShipments)
			{
				var externalKey = new string[] { shipment.OrderId.ToString(), shipment.Id.ToString() }.KeyCombine();
				//check if it has been synced already
				if (MustBeDeleted(externalKey))
					shipmentToSync.ExternShipmentsToRemove[shipment.Id?.ToString()] = shipment.OrderId.ToString();
			}
		}

		protected virtual bool MustBeDeleted(string externalKey)
		{
			if (String.IsNullOrEmpty(externalKey))
				return false;

			var syncedShipments = SelectFrom<BCSyncStatus>.LeftJoin<SOShipment>.On<BCSyncStatus.localID.IsEqual<SOShipment.noteID>>
												.Where<BCSyncStatus.connectorType.IsEqual<BCEntity.connectorType.FromCurrent>
												.And<BCSyncStatus.bindingID.IsEqual<BCEntity.bindingID.FromCurrent>>
												.And<BCSyncStatus.entityType.IsEqual<BCEntity.entityType.FromCurrent>>
												.And<BCSyncStatus.externID.IsEqual<@P.AsString>>>
												.View.Select(this, externalKey);

			//Return true if we find that the shipment has been synced but does not exist in the SOShipment table anymore
			return syncedShipments.Any(x => x != null && x.GetItem<BCSyncStatus>() != null && x.GetItem<BCSyncStatus>().SyncID.HasValue
													  && (x.GetItem<SOShipment>() == null || String.IsNullOrEmpty(x.GetItem<SOShipment>().ShipmentNbr)));
		}

		protected virtual void RemoveSyncedShipments(ShipmentData shipment, IEnumerable<DetailInfo> existingDetailsForShipment, List<OrdersShipmentData> existingExternalShipments)
		{
			var externalShipmentsAlreadySynced = existingDetailsForShipment.Where(x => !String.IsNullOrEmpty(x.ExternID));

			foreach (var alreadySyncedShipment in externalShipmentsAlreadySynced)
			{
				if (alreadySyncedShipment.ExternID.HasParent() && !string.IsNullOrEmpty(alreadySyncedShipment.ExternID.KeySplit(1)))
				{
					var shipmentExternId = alreadySyncedShipment.ExternID.KeySplit(1);
					var orderExternId = alreadySyncedShipment.ExternID.KeySplit(0);

					//Check whether it still exists in BC to avoid unecessary calls to BC API.
					var existsInBC = existingExternalShipments.Any(osd => osd.Id?.ToString() == shipmentExternId && osd.OrderId?.ToString() == orderExternId);

					if (existsInBC && !shipment.ExternShipmentsToRemove.ContainsKey(shipmentExternId))
						shipment.ExternShipmentsToRemove[shipmentExternId] = orderExternId;
				}
			}
		}

		/// <inheritdoc/>
		public override async Task SaveBucketExport(BCShipmentEntityBucket bucket, IMappedEntity existing, String operation, CancellationToken cancellationToken = default)
		{
			MappedShipment obj = bucket.Shipment;

			StringBuilder key = new StringBuilder();

			if (obj.Extern.OrdersShipmentDataList.Any() == false)
			{
				SetInvalidStatus(obj, PXMessages.LocalizeFormatNoPrefixNLA(BCMessages.OrderShippingLineSyncronized, string.Empty, obj.Local.OrderNbr?.Value, bucket.Orders.FirstOrDefault()?.ExternID));
				return;
			}

			obj.ClearDetails();

			//Delete all shipments for given BCSyncDetails
			foreach (var shipmentItem in obj.Extern.ExternShipmentsToRemove)
			{
				await orderShipmentRestDataProvider.Delete(shipmentItem.Key, shipmentItem.Value);
			}

			//if order is removed from shipment then delete the shipment from BC and change status back to Awaiting Fulfillment
			foreach (var orderToUpdate in obj.Extern.ExternOrdersToUpdate)
			{
				string orderID = orderToUpdate.Value;
				string shipmentID = orderToUpdate.Key;
				await orderShipmentRestDataProvider.Delete(shipmentID, orderID);
				await UpdateOrderStatus(orderID, (int)OrderStatuses.AwaitingFulfillment);
			}

			//If drop shipment or receipt, sync the shipment to BC whatever the value of the WillCall flag.
			var isPickUpShipment = bucket.Shipment.Local?.WillCall?.Value == true &&
								   bucket.Shipment.Local?.ShipmentType?.Value != SOShipmentType.DropShip &&
								   bucket.Shipment.Local?.ShipmentType?.Value != SOShipmentType.Receipt;

			var shipViaIsEmpty = bucket.Shipment?.Local.Shipment == null ? true : bucket.Shipment.Local?.Shipment.ShipVia?.Value == null || bucket.Shipment.Local?.Shipment.ShipVia?.Value == string.Empty;
			var synced = false;
			var externalOrderShipmentIds = new List<(string, string)>();
			var orderNumbers = new List<string>();

			//Create all shipments for given order
			foreach (OrdersShipmentData shipmentData in obj.Extern.OrdersShipmentDataList)
			{
				MappedOrder mappedOrder = bucket.Orders.FirstOrDefault(x => x.LocalID == shipmentData.OrderLocalID);
				string description = mappedOrder.Extern?.Id?.ToString() ?? mappedOrder.ExternID;
				orderNumbers.Add(mappedOrder.ExternDescription);

				DateTime? timeStamp = null;
				var shouldSyncShipment = !isPickUpShipment || (shipViaIsEmpty && !String.IsNullOrEmpty(shipmentData.TrackingNumber));
				string extId = shipmentData.OrderId.ToString();
				if (shouldSyncShipment && (shipmentData.ShipmentItems.Count > 0 || !String.IsNullOrWhiteSpace(shipmentData.TrackingNumber)))
				{
					OrdersShipmentData data = null;
					try
					{
						data = await orderShipmentRestDataProvider.Create(shipmentData, shipmentData.OrderId.ToString());
					}
					catch (RestException)
					{
						await UpdateOrderStatus(shipmentData.OrderId.ToString(), (int)OrderStatuses.AwaitingFulfillment);
						throw;
					}
					description = data.OrderId.ToString();
					timeStamp = data.DateCreatedUT.ToDate();
					synced = true;
					extId = new object[] { data.OrderId, data.Id }.KeyCombine();
					externalOrderShipmentIds.Add((data.OrderId.ToString(), data.Id.ToString()));
				}
				else
					externalOrderShipmentIds.Add((shipmentData.OrderId.ToString(), null));

				obj.With(_ => { _.ExternID = null; return _; }).AddExtern(obj.Extern, extId, description, timeStamp);
				obj.AddDetail(shipmentData.ShipmentType, shipmentData.OrderLocalID, extId);
				await SetExternalOrderStatus(isPickUpShipment, shouldSyncShipment, obj, mappedOrder, description);
			}
			obj.ExternID = base.GetFormattedSyncExternalIdField(externalOrderShipmentIds);
			obj.ExternDescription = base.GetFormattedSyncDescriptionField(orderNumbers);

			var message = isPickUpShipment && !synced ? PXMessages.LocalizeFormat(BCMessages.OrderShipmentIsPickUpAndCannotBeSynced, obj.Local.ShipmentNumber?.Value) : String.Empty;
			UpdateSyncStatusSucceeded(obj, operation, message);

			#region Reset externalShipmentUpdated flag
			List<PXDataFieldParam> fieldParams = new List<PXDataFieldParam>();
			fieldParams.Add(new PXDataFieldAssign(typeof(BCSOShipmentExt.externalShipmentUpdated).Name, PXDbType.Bit, true));
			fieldParams.Add(new PXDataFieldRestrict(typeof(PX.Objects.SO.SOShipment.noteID).Name, PXDbType.UniqueIdentifier, obj.LocalID));
			PXDatabase.Update<PX.Objects.SO.SOShipment>(fieldParams.ToArray());
			#endregion
		}

		/// <summary>
		/// Sets the status of the order on BigCommerce.
		/// If it is a PickUp shipment and the order status is back order, then we do not change the status on BigCommerce.
		/// If the status is not back order, we change the status:
		/// - Completed in case of a pick up
		/// - (If not pick up):  if current shipment type is Invoice than the order status becomes completed otherwise, BC order status is the same as AC order status.
		/// - If pickup but it was synced anyway (means that the shipment has an empty Ship Via but had a tracking number.
		/// </summary>
		/// <param name="isPickUp"></param>
		/// <param name="obj"></param>
		/// <param name="mappedOrder"></param>
		/// <param name="description"></param>
		protected virtual async Task SetExternalOrderStatus(bool isPickUp, bool synced, MappedShipment obj, MappedOrder mappedOrder, string description)
		{
			var localOrderStatus = mappedOrder?.Local.Status?.Value;

			if (isPickUp && !synced && localOrderStatus == PX.Objects.SO.Messages.BackOrder)
				return;

			var newStatus = (int?)OrderStatuses.Completed;
			if (!isPickUp || synced)
				newStatus = (obj.Local.ShipmentType.Value == SOShipmentType.Invoice) ? (int)OrderStatuses.Completed : BCSalesOrderProcessor.ConvertStatus(localOrderStatus).GetHashCode();

			OrderStatus orderStatus = await UpdateOrderStatus(mappedOrder.ExternID?.ToString(), newStatus.Value);

			mappedOrder.AddExtern(null, orderStatus.Id?.ToString(), description, orderStatus.DateModifiedUT.ToDate());
			UpdateStatus(mappedOrder, null);
		}

		/// <summary>
		/// Uses provider to change the order status.
		/// </summary>
		/// <param name="orderID"></param>
		/// <param name="orderStatusToChange"> A int representing a <see cref="OrderStatuses"/>.</param>
		/// <returns>The resulted <see cref="OrderStatus"/>.</returns>
		public virtual async Task<OrderStatus> UpdateOrderStatus(string orderID, int orderStatusToChange)
		{
			OrderStatus orderStatus = new OrderStatus()
			{
				StatusId = orderStatusToChange
			};
			return await orderDataProvider.Update(orderStatus, orderID);
		}

		#region ShipmentGetSection
		protected virtual void GetOrderShipment(BCShipments bCShipments)
		{
			if (bCShipments.ShipmentType.Value == SOShipmentType.DropShip)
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
			bCShipments.POReceipt = new Core.API.POReceipt();
			bCShipments.POReceipt.ShipmentNbr = bCShipments.ShipmentNumber;
			bCShipments.POReceipt.VendorRef = bCShipments.VendorRef;
			bCShipments.POReceipt.ReceiptNbr = bCShipments.ReceiptNbr;
			bCShipments.POReceipt.ReceiptDate = bCShipments.ReceiptDate;
			bCShipments.POReceipt.Details = new List<POReceiptDetail>();

			foreach (PXResult<SOLineSplit, POOrder, SOOrder> item in PXSelectJoin<SOLineSplit,
				LeftJoin<POOrder, On<POOrder.orderType, Equal<SOLineSplit.pOType>, And<POOrder.orderNbr, Equal<SOLineSplit.pONbr>>>,
				LeftJoin<SOOrder, On<SOOrder.orderType, Equal<SOLineSplit.orderType>, And<SOOrder.orderNbr, Equal<SOLineSplit.orderNbr>>>>>,
				Where<SOLineSplit.pOReceiptType, Equal<Required<SOLineSplit.pOReceiptType>>, And<SOLineSplit.pOReceiptNbr, Equal<Required<SOLineSplit.pOReceiptNbr>>>>>
			.Select(this, bCShipments.ReceiptType.Value, bCShipments.ShipmentNumber.Value))
			{
				SOLineSplit lineSplit = item.GetItem<SOLineSplit>();
				SOOrder line = item.GetItem<SOOrder>();
				POOrder poOrder = item.GetItem<POOrder>();
				POReceiptDetail detail = new POReceiptDetail();
				detail.SOOrderNbr = lineSplit.OrderNbr.ValueField();
				detail.SOLineNbr = lineSplit.LineNbr.ValueField();
				detail.SOOrderType = lineSplit.OrderType.ValueField();
				detail.ReceiptQty = lineSplit.ShippedQty.ValueField();
				detail.ShipVia = poOrder.ShipVia.ValueField();
				detail.SONoteID = line.NoteID.ValueField();
				bCShipments.POReceipt.Details.Add(detail);
				bCShipments.POReceipt.VendorID = poOrder.VendorID.ValueField();
			}
		}
		protected virtual async Task<EntityStatus> GetDropShipment(BCShipmentEntityBucket bucket, BCShipments bCShipments)
		{
			if (bCShipments.ShipmentNumber == null) return EntityStatus.None;
			GetDropShipmentByShipmentNbr(bCShipments);
			if (bCShipments.POReceipt == null) return EntityStatus.None;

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
				CreateOrderRecord(bucket.Orders, orderDirection, orderTypes, line.SOOrderType.Value, line.SOOrderNbr.Value, bCShipments.ShipmentNumber.Value);
			}
			return status;
		}
		protected virtual async Task<EntityStatus> GetShipment(BCShipmentEntityBucket bucket, BCShipments bCShipment)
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
			if (bCShipment.Shipment == null) return EntityStatus.None;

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
				CreateOrderRecord(bucket.Orders, orderDirection, orderTypes, line.OrderType.Value, line.OrderNbr.Value, bCShipment.Shipment.ShipmentNbr.Value);
			}
			return status;
		}
		protected virtual async Task<EntityStatus> GetInvoice(BCShipmentEntityBucket bucket, BCShipments bCShipment)
		{
			if (bCShipment.ShipmentNumber == null) return EntityStatus.None;
			GetInvoiceByShipmentNbr(bCShipment);

			MappedShipment obj = bucket.Shipment = bucket.Shipment.Set(bCShipment, bCShipment.ShippingNoteID.Value, bCShipment.LastModified.Value);
			EntityStatus status = EnsureStatus(obj, SyncDirection.Export);

			var bindingExt = GetBindingExt<Objects.BCBindingExt>();
			List<string> orderTypes = new List<string> { bindingExt.OrderType };

			var orderDirection = BCSyncDirectionAttribute.Convert(GetEntity(BCEntitiesAttribute.Order).Direction);
			if (bindingExt.OtherSalesOrderTypes != null && bindingExt.OtherSalesOrderTypes?.Count() > 0)
				orderTypes.AddRange(bindingExt.OtherSalesOrderTypes.Split(',').Where(i => i != bindingExt.OrderType).ToList());

			IEnumerable<ShipmentDetail> lines = bCShipment.Shipment.Details
				.GroupBy(r => new { OrderType = r.OrderType.Value, OrderNbr = r.OrderNbr.Value })
				.Select(r =>
				{
					decimal sum = r.Where(detail => detail.OrderLineNbr != null).Sum(detail => detail.ShippedQty?.Value ?? 0m);

					ShipmentDetail d = r.First();
					d.ShippedQty = sum.ValueField();
					return d;
				});
			foreach (ShipmentDetail line in lines)
			{
				CreateOrderRecord(bucket.Orders, orderDirection, orderTypes, line.OrderType.Value, line.OrderNbr.Value, bCShipment.ShipmentNumber.Value);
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

		#endregion

		#region ShipmentMappingSection

		protected virtual async Task MapDropShipment(BCShipmentEntityBucket bucket, MappedShipment obj, Core.API.POReceipt impl, CancellationToken cancellationToken = default)
		{
			ShipmentData shipment = obj.Extern = new ShipmentData();

			foreach (MappedOrder order in bucket.Orders)
			{
				OrdersShipmentData shipmentData = new OrdersShipmentData();
				shipmentData.ShippingProvider = string.Empty;
				shipmentData.TrackingNumber = impl.VendorRef?.Value;
				shipmentData.ShipmentType = BCEntitiesAttribute.ShipmentLine;
				string shipVia = impl.Details.FirstOrDefault(x => !string.IsNullOrEmpty(x.ShipVia?.Value))?.ShipVia?.Value;
				string shipViaSubstituteValue = GetHelper<BCHelper>().GetSubstituteLocalByExtern(GetBindingExt<BCBindingExt>().ShippingCarrierListID, shipVia, defaultValue: null);
				shipmentData.ShippingMethod = shipViaSubstituteValue ?? shipVia;
				shipmentData.TrackingCarrier = shipViaSubstituteValue ?? string.Empty;
				shipmentData.OrderId = order.ExternID?.ToInt();
				shipmentData.OrderLocalID = order.LocalID;

				foreach (POReceiptDetail line in impl.Details ?? new List<POReceiptDetail>())
				{
					SalesOrderDetail orderLine = order.Local.Details.FirstOrDefault(d =>
						order.Local.OrderType.Value == line.SOOrderType.Value && order.Local.OrderNbr.Value == line.SOOrderNbr.Value && d.LineNbr?.Value == line.SOLineNbr?.Value);
					if (orderLine == null) continue; //skip shipment that is not from this order

					DetailInfo lineInfo = order.Details.FirstOrDefault(d => (d.EntityType == BCEntitiesAttribute.OrderLine || d.EntityType == BCEntitiesAttribute.GiftWrapOrderLine) && d.LocalID == orderLine.NoteID.Value);
					if (lineInfo?.EntityType == BCEntitiesAttribute.GiftWrapOrderLine) continue;// skip Gift wrap line
					if (lineInfo == null) lineInfo = await MatchOrderLineFromExtern(order?.ExternID, orderLine.InventoryID.Value, cancellationToken); //Try to fetch line data from external system in case item was extra added but not synced to ERP
					if (lineInfo == null) continue;// if order line not present in external system then just skip 


					OrdersShipmentItem shipItem = new OrdersShipmentItem();
					shipItem.OrderProductId = lineInfo.ExternID.ToInt();
					shipItem.Quantity = (int)line.ReceiptQty.Value;
					shipItem.OrderID = order.ExternID;

					shipmentData.ShipmentItems.Add(shipItem);
				}
				//Add to Shipment only if ShipmentItems have value
				if (shipmentData.ShipmentItems.Any())
					shipment.OrdersShipmentDataList.Add(shipmentData);
			}
		}

		protected virtual async Task MapInvoice(BCShipmentEntityBucket bucket, MappedShipment obj, Shipment impl, CancellationToken cancellationToken = default)
		{
			ShipmentData shipment = obj.Extern = new ShipmentData();

			foreach (MappedOrder order in bucket.Orders)
			{
				OrdersShipmentData shipmentData = new OrdersShipmentData();
				shipmentData.ShippingProvider = string.Empty;
				shipmentData.TrackingNumber = string.Empty; //if tracking nbr is not null, it will create a shipment
				shipmentData.ShipmentType = BCEntitiesAttribute.ShipmentLine;
				string shipViaSubstituteValue = GetHelper<BCHelper>().GetSubstituteLocalByExtern(GetBindingExt<BCBindingExt>().ShippingCarrierListID, impl.ShipVia?.Value, defaultValue: null);
				shipmentData.ShippingMethod = shipViaSubstituteValue ?? impl.ShipVia?.Value;
				shipmentData.TrackingCarrier = shipViaSubstituteValue ?? string.Empty;
				shipmentData.OrderId = order.ExternID?.ToInt();
				shipmentData.OrderLocalID = order.LocalID;

				foreach (ShipmentDetail line in impl.Details ?? new List<ShipmentDetail>())
				{
					SalesOrderDetail orderLine = order.Local.Details.FirstOrDefault(d =>
						order.Local.OrderType.Value == line.OrderType.Value && order.Local.OrderNbr.Value == line.OrderNbr.Value && d.LineNbr?.Value == line.OrderLineNbr?.Value);
					if (orderLine == null) continue; //skip shipment that is not from this order

					DetailInfo lineInfo = order.Details.FirstOrDefault(d => d.EntityType == BCEntitiesAttribute.OrderLine && d.LocalID == orderLine.NoteID.Value);
					if (lineInfo == null) lineInfo = await MatchOrderLineFromExtern(order?.ExternID, orderLine.InventoryID.Value, cancellationToken); //Try to fetch line data from external system in case item was extra added but not synced to ERP
					if (lineInfo == null) continue;

					OrdersShipmentItem shipItem = new OrdersShipmentItem();
					shipItem.OrderProductId = lineInfo.ExternID.ToInt();
					shipItem.Quantity = (int)(line.ShippedQty.Value > orderLine.OrderQty.Value? orderLine.OrderQty.Value : line.ShippedQty.Value);
					shipItem.OrderID = order.ExternID;

					shipmentData.ShipmentItems.Add(shipItem);
				}

				shipment.OrdersShipmentDataList.Add(shipmentData);
			}
		}

		protected virtual async Task MapShipment(BCShipmentEntityBucket bucket, MappedShipment obj, Shipment impl, CancellationToken cancellationToken = default)
		{
			var bindingExt = GetBindingExt<BCBindingBigCommerce>();
			ShipmentData shipment = obj.Extern = new ShipmentData();

			string shipViaSubstituteValue = GetHelper<BCHelper>().GetSubstituteLocalByExtern(GetBindingExt<BCBindingExt>().ShippingCarrierListID, impl.ShipVia?.Value, defaultValue: null);
			string shipvia = shipViaSubstituteValue ?? impl.ShipVia?.Value;
			string trackingCarrier = shipViaSubstituteValue ?? string.Empty;

			//Get Package Details, there is only InventoryID in SOShipLineSplitPackage, in case to compare InventoryCD field with Shipping line item, get InventoryCD from InventoryItem and save it in a Tuple.
			List<Tuple<SOShipLineSplitPackage, InventoryItem>> PackageDetails = new List<Tuple<SOShipLineSplitPackage, InventoryItem>>();
			foreach (PXResult<SOShipLineSplitPackage, InventoryItem> item in PXSelectJoin<SOShipLineSplitPackage,
				InnerJoin<InventoryItem, On<SOShipLineSplitPackage.inventoryID, Equal<InventoryItem.inventoryID>>>,
				Where<SOShipLineSplitPackage.shipmentNbr, Equal<Required<SOShipLineSplitPackage.shipmentNbr>>>>.
				Select(this, impl.ShipmentNbr?.Value))
			{
				PackageDetails.Add(Tuple.Create(item.GetItem<SOShipLineSplitPackage>(), item.GetItem<InventoryItem>()));
			}

			var packages = new List<ShipmentPackage>();

			foreach (ShipmentPackage package in impl.Packages ?? new List<ShipmentPackage>())
			{
				//Check the Package whether has shipping items in it
				var detail = PackageDetails.Where(x => x.Item1.PackageLineNbr == package.LineNbr?.Value && x.Item1.PackedQty != 0);

				if (string.IsNullOrEmpty(package.TrackingNbr?.Value))
					continue; // if tracking number is empty then ignore

				//If there is not content in the package, that means it's a empty package, we ship emptybox as well.
				//If it's not empty, add detail item info to ShipmentLineNbr, in case to compare with Shipping lines later
				foreach (var item in detail ?? Enumerable.Empty<Tuple<SOShipLineSplitPackage, InventoryItem>>())
				{
					SOShipLineSplitPackage soShipLine = item.Item1;
					InventoryItem inventoryItem = item.Item2;
					decimal packedQty = (string.Equals(soShipLine.UOM, inventoryItem.SalesUnit)) ?
						soShipLine.PackedQty ?? 0m :
						POItemCostManager.ConvertUOM(this, inventoryItem, inventoryItem.SalesUnit, soShipLine.PackedQty.Value, soShipLine.UOM);

					package.ShipmentLineNbr.Add(new Tuple<int?, decimal?>(soShipLine.ShipmentLineNbr, packedQty));
				}
				packages.Add(package);
			}

			foreach (MappedOrder order in bucket.Orders)
			{
				//get all line items for the current order in this Shipment
				Dictionary<ShipmentDetail, DetailInfo> ShippingLineDetails = new Dictionary<ShipmentDetail, DetailInfo>();
				foreach (ShipmentDetail line in impl.Details ?? new List<ShipmentDetail>())
				{
					SalesOrderDetail orderLine = order.Local.Details.FirstOrDefault(d =>
						order.Local.OrderType.Value == line.OrderType.Value && order.Local.OrderNbr.Value == line.OrderNbr.Value && d.LineNbr?.Value == line.OrderLineNbr?.Value);
					if (orderLine == null) continue; //skip shipment that is not from this order

					DetailInfo lineInfo = order.Details.FirstOrDefault(d => d.EntityType == BCEntitiesAttribute.OrderLine && d.LocalID == orderLine.NoteID.Value);
					//if no data found in sync detail, try to fetch line data from external system in case item was extra added but not synced to ERP
					if (lineInfo == null)
						lineInfo = await MatchOrderLineFromExtern(order?.ExternID, orderLine.InventoryID.Value, cancellationToken);
					if (lineInfo == null)
						continue;// if order line not present in external system then just skip

					ShippingLineDetails[line] = lineInfo;
				}

				if (!ShippingLineDetails.Any()) continue;

				//Lookup by packages first
				foreach (var onePackage in packages)
				{
					//Get the line items in the package
					var shippingLinesInPackage = ShippingLineDetails.Keys.Where(x => onePackage.ShipmentLineNbr.Any() && onePackage.ShipmentLineNbr.Select(y => y.Item1).Contains(x.LineNbr?.Value));
					//if no lines in the package and package is not emptybox, that means the package is not for this order, we should skip it.
					if (onePackage.ShipmentLineNbr.Any() && !shippingLinesInPackage.Any()) continue;

					OrdersShipmentData shipmentDataByPackage = new OrdersShipmentData();
					shipmentDataByPackage.ShippingProvider = string.Empty;
					shipmentDataByPackage.ShippingMethod = shipvia;
					shipmentDataByPackage.TrackingCarrier = trackingCarrier;
					shipmentDataByPackage.TrackingNumber = onePackage.TrackingNbr?.Value;
					shipmentDataByPackage.ShipmentType = BCEntitiesAttribute.ShipmentBoxLine;
					shipmentDataByPackage.OrderId = order.ExternID?.ToInt();
					shipmentDataByPackage.OrderLocalID = order.LocalID;

					foreach (ShipmentDetail line in shippingLinesInPackage)
					{
						//Get the SyncDetail for current line
						DetailInfo lineInfo = ShippingLineDetails[line];

						//Non-stock kits
						if (PackageDetails.Any(x => x.Item1.PackageLineNbr == onePackage.LineNbr.Value && x.Item1.ShipmentLineNbr == line.LineNbr.Value && x.Item2.InventoryCD.Trim() != line.InventoryID.Value.Trim()) == true)
						{
							//Skip shipping line if its ShippingQty is 0, because the non-stock kit has shipped in other package
							if (line.ShippedQty.Value == 0) continue;

							OrdersShipmentItem shipItem = new OrdersShipmentItem();
							shipItem.OrderProductId = lineInfo.ExternID.ToInt();
							shipItem.OrderID = order.ExternID;
							shipItem.Quantity = (int)(line.ShippedQty.Value ?? 0); //Use ShippedQty of line itme instead of packedQty of non-stock kits
							shipmentDataByPackage.ShipmentItems.Add(shipItem);

							line.ShippedQty = 0m.ValueField();//Reduce the ShippedQty if it has used.
						}
						else //normal items
						{
							//Qty should use the actual packedQty.
							decimal sumOfQuantities = onePackage?.ShipmentLineNbr.Where(x => x.Item1 == line.LineNbr?.Value)?.Sum(x => x.Item2) ?? 0;

							//if its decimal, we allocate all line items in one shipment.
							bool isDecimalValue = sumOfQuantities % 1 > 0;
							int shippingQty = (isDecimalValue) ?
								(int)(line.ShippedQty.Value ?? 0) : //Allocate all items
								(int)(sumOfQuantities);
							if (shippingQty == 0) continue; //Skip shipping line if its ShippingQty is 0

							OrdersShipmentItem shipItem = new OrdersShipmentItem();
							shipItem.OrderProductId = lineInfo.ExternID.ToInt();
							shipItem.OrderID = order.ExternID;
							shipItem.Quantity = shippingQty;
							shipmentDataByPackage.ShipmentItems.Add(shipItem);

							//Reduce the ShippedQty if it has used.
							line.ShippedQty = (isDecimalValue) ? 0m.ValueField() : (line.ShippedQty.Value - shippingQty).ValueField();
						}
					}

					shipment.OrdersShipmentDataList.Add(shipmentDataByPackage);
				}

				//if shipping lines still have ShippedQty, that means there is no package for them. Put them in emptybox or virtual package without tracking number
				var restShippingLines = ShippingLineDetails.Keys.Where(x => x.ShippedQty?.Value > 0);
				if (restShippingLines.Any())
				{
					var trackingNumber = impl.Packages?.FirstOrDefault(p => p.ShipmentLineNbr.Any() == false && !string.IsNullOrEmpty(p.TrackingNbr?.Value))?.TrackingNbr.Value;//If no emptybox, tracking number should be empty
					OrdersShipmentData shipmentDataForRestLines;
					//If the shipment for emptybox has been created, put all rest items to this shipment, otherwise create a new one
					if (!string.IsNullOrEmpty(trackingNumber) && shipment.OrdersShipmentDataList.Any(x => x.TrackingNumber == trackingNumber && x.OrderLocalID == order.LocalID))
					{
						shipmentDataForRestLines = shipment.OrdersShipmentDataList.First(x => x.TrackingNumber == trackingNumber && x.OrderLocalID == order.LocalID);
					}
					else
					{
						shipmentDataForRestLines = new OrdersShipmentData();
						shipmentDataForRestLines.ShippingProvider = string.Empty;
						shipmentDataForRestLines.TrackingNumber = trackingNumber;
						shipmentDataForRestLines.ShippingMethod = shipvia;
						shipmentDataForRestLines.TrackingCarrier = trackingCarrier;
						shipmentDataForRestLines.ShipmentType = BCEntitiesAttribute.ShipmentLine;
						shipmentDataForRestLines.OrderId = order.ExternID?.ToInt();
						shipmentDataForRestLines.OrderLocalID = order.LocalID;
						shipment.OrdersShipmentDataList.Add(shipmentDataForRestLines);
					}

					foreach (ShipmentDetail line in restShippingLines)
					{
						//Get the SyncDetail for current line
						DetailInfo lineInfo = ShippingLineDetails[line];

						OrdersShipmentItem shipItem = new OrdersShipmentItem();
						shipItem.OrderProductId = lineInfo.ExternID.ToInt();
						shipItem.OrderID = order.ExternID;
						shipItem.Quantity = (int)(line.ShippedQty.Value ?? 0); //Use rest ShippedQty of line item
						shipmentDataForRestLines.ShipmentItems.Add(shipItem);
					}
				}
			}
		}

		protected async Task<DetailInfo> MatchOrderLineFromExtern(string externalOrderId, string identifyKey, CancellationToken cancellationToken = default)
		{
			DetailInfo lineInfo = null;
			if (string.IsNullOrEmpty(externalOrderId) || string.IsNullOrEmpty(identifyKey))
				return lineInfo;
			var orderLineDetails = new List<OrdersProductData>();
			// to force the code to run asynchronously and keep UI responsive.
			//In some case it runs synchronously especially when using IAsyncEnumerable
			await Task.Yield();
			await foreach (var item in orderProductsRestDataProvider.GetAll(externalOrderId, cancellationToken))
				orderLineDetails.Add(item);
			var matchedLine = orderLineDetails?.FirstOrDefault(x => string.Equals(x?.Sku, identifyKey, StringComparison.OrdinalIgnoreCase));
			if (matchedLine != null && matchedLine?.Id.HasValue == true)
			{
				lineInfo = new DetailInfo(BCEntitiesAttribute.OrderLine, null, matchedLine.Id.ToString());
			}
			return lineInfo;
		}
		#endregion

		#endregion
	}
}
