using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using PX.Api.ContractBased.Models;
using PX.Commerce.Core;
using PX.Commerce.Core.API;
using PX.Commerce.Core.Logging;
using PX.Commerce.Objects;
using PX.Commerce.Shopify.API;
using PX.Commerce.Shopify.API.GraphQL;
using PX.Commerce.Shopify.API.REST;
using PX.Common;
using PX.Data;
using PX.Objects.CS;
using PX.Objects.GL;
using PX.Objects.SO;
using PX.Objects.Common.Extensions;
using PX.Commerce.Shopify.Utilities;
using AutoMapper;

namespace PX.Commerce.Shopify
{
	/// <summary>
	/// Represents a sales order bucket that contains various mapped entities related to a sales order.
	/// This class is used for data synchronization and processing.
	/// </summary>
	public class SPSalesOrderBucket : EntityBucketBase, IEntityBucket
	{
		/// <summary>
		/// Gets the primary entity in this bucket, which is the sales order.
		/// </summary>
		public IMappedEntity Primary { get => Order; }

		/// <summary>
		/// Gets an array of entities included in this bucket.
		/// </summary>
		public IMappedEntity[] Entities => [Order];

		/// <summary>
		/// Gets the entities that should be processed before the primary entity.
		/// </summary>
		public override IMappedEntity[] PreProcessors { get => [.. (new IMappedEntity[] { Customer, Company })]; }

		/// <summary>
		/// Gets the entities that should be processed after the primary entity.
		/// </summary>
		public override IMappedEntity[] PostProcessors { get => Enumerable.Empty<IMappedEntity>().Concat(Payments).Concat(Shipments).ToArray(); }

		/// <summary>
		/// Represents the mapped sales order entity.
		/// </summary>
		public MappedOrder Order { get; set; }

		/// <summary>
		/// Represents the mapped customer entity associated with the order.
		/// </summary>
		public MappedCustomer Customer { get; set; }

		/// <summary>
		/// Represents the mapped company entity associated with the order.
		/// </summary>
		public MappedCompany Company { get; set; }

		/// <summary>
		/// Represents the mapped location entity associated with the order.
		/// </summary>
		public MappedLocation Location { get; set; }

		/// <summary>
		/// Represents a list of mapped payment entities associated with the order.
		/// </summary>
		public List<MappedPayment> Payments { get; set; } = [];

		/// <summary>
		/// Represents a list of mapped shipment entities associated with the order.
		/// </summary>
		public List<MappedShipment> Shipments { get; set; } = [];
	}

	/// <summary>
	/// Represents a restrictor for Shopify sales order synchronization, determining whether a synchronized object is eligible for synchronization.
	/// </summary>
	public class SPSalesOrderRestrictor : BCBaseRestrictor, IRestrictor
	{
		/// <inheritdoc/>
		public virtual FilterResult RestrictExport(IProcessor processor, IMappedEntity mapped, FilterMode mode)
		{
			#region Orders
			return base.Restrict<MappedOrder>(mapped, delegate (MappedOrder obj)
			{
				BCBindingExt bindingExt = processor.GetBindingExt<BCBindingExt>();

				// skip order that was created before SyncOrdersFrom
				if (mode != FilterMode.Merge
					&& obj.Local != null && bindingExt.SyncOrdersFrom != null && obj.Local.CreatedDate?.Value < bindingExt.SyncOrdersFrom)
				{
					return new FilterResult(FilterStatus.Ignore,
						PXMessages.LocalizeFormatNoPrefixNLA(BCMessages.LogOrderSkippedCreatedBeforeSyncOrdersFrom, obj.Local.OrderNbr?.Value ?? obj.Local.SyncID.ToString(), bindingExt.SyncOrdersFrom.Value.Date.ToString("d")));
				}

				//skip order that has only gift certificate in order line
				var guestID = bindingExt.GuestCustomerID != null ? PX.Objects.AR.Customer.PK.Find((PXGraph)processor, bindingExt.GuestCustomerID)?.AcctCD : null;
				if (mode != FilterMode.Merge
					&& guestID != null && !string.IsNullOrEmpty(obj.Local?.CustomerID?.Value?.Trim()) && guestID.Trim().Equals(obj.Local.CustomerID.Value.Trim()))
				{
					return new FilterResult(FilterStatus.Invalid,
						PXMessages.LocalizeFormatNoPrefixNLA(BCMessages.LogOrderSkippedGuestOrder, obj.Local.OrderNbr?.Value ?? obj.Local.SyncID.ToString()));
				}

				var orderTypesArray = bindingExt.OtherSalesOrderTypes?.Split(',').Where(i => i != bindingExt.OrderType).ToArray();
				BCBindingShopify bindingShopify = processor.GetBindingExt<BCBindingShopify>();
				if (obj.Local?.OrderType != null && obj.Local.OrderType?.Value != bindingShopify.POSDirectOrderType && obj.Local.OrderType?.Value != bindingShopify.POSShippingOrderType &&
					obj.Local.OrderType?.Value != bindingExt.OrderType && orderTypesArray?.Contains(obj.Local.OrderType?.Value) == false)
				{
					return new FilterResult(FilterStatus.Invalid,
						PXMessages.LocalizeFormatNoPrefixNLA(BCMessages.LogOrderSkippedTypeNotSupported, obj.Local.OrderNbr?.Value ?? obj.Local.SyncID.ToString(), obj.Local?.OrderType?.Value));
				}

				//skip order with following status: On-Hold, Credit Hold, Pending Approval, Canceled, Expired, and Risk Hold.
				if (mode != FilterMode.Merge
					&& obj.IsNew && obj.Local is { Status: not null })
				{
					if (obj.Local.Status.Value is PX.Objects.SO.Messages.Hold
						or PX.Objects.SO.Messages.CreditHold
						or PX.Objects.SO.Messages.Cancelled
						or PX.Objects.SO.Messages.Expired
						or PX.Objects.SO.Messages.AwaitingPayment
						or BCObjectsMessages.RiskHold
						or PX.Objects.EP.Messages.Balanced
						or PX.Objects.EP.Messages.Rejected)
					{
						return new FilterResult(FilterStatus.Filtered,
							PXMessages.LocalizeFormatNoPrefixNLA(BCMessages.LogOrderSkippedLocalStatusNotSupported,
								obj.Local.OrderNbr?.Value ?? obj.Local.SyncID.ToString(),
								obj.Local.Status.Value));
					}
				}

				if (mode != FilterMode.Merge
					&& obj.IsNew && !String.IsNullOrEmpty(obj.Local?.ExternalRef?.Value?.Trim()))
				{
					return new FilterResult(FilterStatus.Filtered,
						PXMessages.LocalizeFormatNoPrefixNLA(BCMessages.LogOrderSkippedWithExternalRef, obj.Local.OrderNbr?.Value ?? obj.Local.SyncID.ToString()));
				}

				return null;
			});
			#endregion
		}

		/// <inheritdoc/>
		public virtual FilterResult RestrictImport(IProcessor processor, IMappedEntity mapped, FilterMode mode)
		{
			#region Orders
			return base.Restrict<MappedOrder>(mapped, delegate (MappedOrder obj)
			{
				BCBindingShopify bindingShopify = processor.GetBindingExt<BCBindingShopify>();
				BCBindingExt bindingExt = processor.GetBindingExt<BCBindingExt>();

				// skip order that was created before SyncOrdersFrom
				if (mode != FilterMode.Merge
					&& obj.Extern != null && bindingExt.SyncOrdersFrom != null && obj.Extern.DateCreatedAt < bindingExt.SyncOrdersFrom)
				{
					return new FilterResult(FilterStatus.Ignore,
						PXMessages.LocalizeFormatNoPrefixNLA(BCMessages.LogOrderSkippedCreatedBeforeSyncOrdersFrom, obj.Extern.GetNumericId(), bindingExt.SyncOrdersFrom.Value.Date.ToString("d")));
				}

				if (mode != FilterMode.Merge && obj.Extern != null && obj.IsNew
					&& string.Equals(obj.Extern.SourceName, ShopifyConstants.POSSource, StringComparison.OrdinalIgnoreCase)
					&& (PXAccess.FeatureInstalled<FeaturesSet.shopifyPOS>() != true || bindingShopify.ShopifyPOS != true))
				{
					return new FilterResult(FilterStatus.Invalid,
						PXMessages.LocalizeFormatNoPrefixNLA(ShopifyMessages.POSOrderNotSupported, $"{obj.Extern.Name}({obj.Extern.GetNumericId()})"));
				}

				if (mode != FilterMode.Merge
					&& obj.Extern != null && obj.IsNew
					&& obj.Extern.ClosedAt != null
					&& !string.Equals(obj.Extern.SourceName, ShopifyConstants.POSSource, StringComparison.OrdinalIgnoreCase))
				{
					return new FilterResult(FilterStatus.Filtered,
						PXMessages.LocalizeFormatNoPrefixNLA(BCMessages.LogOrderSkippedExternStatusNotSupported, $"{obj.Extern.Name}({obj.Extern.GetNumericId()})",
							PXMessages.LocalizeNoPrefix(BCAPICaptions.Archived)));
				}

				return null;
			});
			#endregion
		}
	}

	/// <summary>
	/// Processes sales order in the Shopify connector.
	/// </summary>
	[BCProcessor(typeof(SPConnector), BCEntitiesAttribute.Order, BCCaptions.Order, 80,
		IsInternal = false,
		Direction = SyncDirection.Bidirect,
		PrimaryDirection = SyncDirection.Import,
		PrimarySystem = PrimarySystem.Extern,
		PrimaryGraph = typeof(PX.Objects.SO.SOOrderEntry),
		ExternTypes = [typeof(OrderDataGQL)],
		LocalTypes = [typeof(SalesOrder)],
		DetailTypes = [BCEntitiesAttribute.OrderLine, BCCaptions.OrderLine, BCEntitiesAttribute.OrderAddress, BCCaptions.OrderAddress],
		AcumaticaPrimaryType = typeof(PX.Objects.SO.SOOrder),
		AcumaticaPrimarySelect = typeof(Search<PX.Objects.SO.SOOrder.orderNbr>),
		URL = "orders/{0}",
		RequiresOneOf = [BCEntitiesAttribute.Customer + "." + BCEntitiesAttribute.Company]
	)]
	[BCProcessorDetail(EntityType = BCEntitiesAttribute.OrderLine, EntityName = BCCaptions.OrderLine, AcumaticaType = typeof(PX.Objects.SO.SOLine))]
	[BCProcessorDetail(EntityType = BCEntitiesAttribute.OrderAddress, EntityName = BCCaptions.OrderAddress, AcumaticaType = typeof(PX.Objects.SO.SOOrder))]
	[BCProcessorRealtime(PushSupported = true, HookSupported = true,
		PushSources = ["BC-PUSH-Orders"], PushDestination = BCConstants.PushNotificationDestination,
		WebHookType = typeof(WebHookMessage),
		WebHooks =
		[
			WebhooksTopics.OrdersCreate,
			WebhooksTopics.OrdersCancelled,
			WebhooksTopics.OrdersPaid,
			WebhooksTopics.OrdersUpdated,
		])]
	[BCProcessorExternCustomField(BCConstants.ShopifyMetaFields, ShopifyCaptions.Metafields, nameof(OrderDataGQL.MetafieldList), typeof(OrderDataGQL), [typeof(SalesOrderDetail)])]
	[BCProcessorExternCustomField(BCConstants.ShopifyMetaFields, ShopifyCaptions.Metafields, nameof(CustomerDataGQL.Metafields), typeof(CustomerDataGQL))]
	[BCProcessorExternCustomField(BCConstants.OrderItemProperties, ShopifyCaptions.Properties, nameof(OrderLineItemGQL.CustomAttributes), typeof(OrderLineItemGQL), [typeof(SalesOrderDetail)], readAsCollection: true)]
	public class SPSalesOrderProcessor : SPOrderBaseProcessor<SPSalesOrderProcessor, SPSalesOrderBucket, MappedOrder>
	{
		/// <summary>
		/// The Payment processor
		/// </summary>
		protected SPPaymentProcessor PaymentProcessor = PXGraph.CreateInstance<SPPaymentProcessor>();

		/// <summary>
		/// The restful API data provider for fetching store data
		/// </summary>
		protected IStoreRestDataProvider StoreDataProvider;

		/// <summary>
		/// The list of shipping zones in the store.
		/// </summary>
		protected List<ShippingZoneData> StoreShippingZones;

		/// <summary>
		/// The graphQL API data provider for the metafield
		/// </summary>
		protected IMetafieldsGQLDataProvider MetafieldDataGQLProvider;

		/// <summary>
		/// The service for handling the metafield data
		/// </summary>
		protected ISPMetafieldsMappingService MetafieldsMappingService;

		#region Factories

		/// <summary>
		/// Gets or sets a factory responsible for creating instances of <see cref="StoreRestDataProvider"/>.
		/// </summary>
		[InjectDependency]
		protected ISPRestDataProviderFactory<IStoreRestDataProvider> StoreDataProviderFactory { get; set; }

		/// <summary>
		/// Gets or sets a factory responsible for creating instances of <see cref="MetaFieldsGQLDataProvider"/>.
		/// </summary>
		[InjectDependency]
		protected ISPGraphQLDataProviderFactory<MetaFieldsGQLDataProvider> MetafieldGrahQLDataProviderFactory { get; set; }

		/// <summary>
		/// Gets or sets a factory responsible for creating instances of <see cref="SPRestClient"/>.
		/// </summary>
		[InjectDependency]
		public IShopifyRestClientFactory ShopifyRestClientFactory { get; set; }

		/// <summary>
		/// Gets or sets a factory responsible for creating instances of <see cref="SPMetafieldsMappingService"/>.
		/// </summary>
		[InjectDependency]
		public ISPMetafieldsMappingServiceFactory SpMetafieldsMappingServiceFactory { get; set; }
		#endregion

		#region Initialization
		/// <inheritdoc/>
		public override async Task Initialise(IConnector iconnector, ConnectorOperation operation, CancellationToken cancellationToken = default)
		{
			await base.Initialise(iconnector, operation, cancellationToken);

			var client = ShopifyRestClientFactory.GetRestClient(GetBindingExt<BCBindingShopify>());

			StoreDataProvider = StoreDataProviderFactory.CreateInstance(client);

			// to force the code to run asynchronously and keep UI responsive.
			//In some case it runs synchronously especially when using IAsyncEnumerable
			await Task.Yield();
			StoreShippingZones = await StoreDataProvider.GetShippingZones(cancellationToken);

			if (GetEntity(BCEntitiesAttribute.Payment)?.IsActive == true)
			{
				await PaymentProcessor.Initialise(iconnector, operation.Clone()?.Apply(_ => _.EntityType = BCEntitiesAttribute.Payment));
			}

			var graphQLClient = ShopifyGraphQLClientFactory.GetClient(GetBindingExt<BCBindingShopify>());
			MetafieldDataGQLProvider = MetafieldGrahQLDataProviderFactory.GetProvider(graphQLClient, this.Mapper);
			MetafieldsMappingService = SpMetafieldsMappingServiceFactory.GetInstance(MetafieldDataGQLProvider);
		}
		#endregion

		#region Common

		/// <inheritdoc/>
		public override List<(string fieldName, string fieldValue)> GetExternCustomFieldList(BCEntity entity, ExternCustomFieldInfo customFieldInfo)
		{
			if (customFieldInfo.Identifier == BCConstants.ShopifyMetaFields)
			{
				return [(BCConstants.MetafieldFormat, BCConstants.MetafieldFormat)];
			}
			if (customFieldInfo.Identifier == BCConstants.OrderItemProperties)
			{
				return [(nameof(API.GraphQL.Attribute.Name), nameof(API.GraphQL.Attribute.Name)), (nameof(API.GraphQL.Attribute.Value), nameof(API.GraphQL.Attribute.Value))];
			}
			return [];
		}

		/// <inheritdoc/>
		public override object GetSourceObjectImport(object currentTargetObject, IExternEntity data, BCEntityImportMapping mapping)
		{
			OrderDataGQL salesOrder = data as OrderDataGQL;
			if (mapping.SourceObject.Contains(BCConstants.LineItems) && mapping.TargetObject.Contains(BCConstants.Details))
			{
				var soline = (SalesOrderDetail)currentTargetObject;
				if (soline?.ExternalRef != null)
					return salesOrder?.LineItemsList?.FirstOrDefault(x => x.GetNumericId() == soline.ExternalRef.Value);
			}
			return base.GetSourceObjectImport(currentTargetObject, data, mapping);
		}

		/// <inheritdoc/>
		public override void ValidateExternCustomField(BCEntity entity, ExternCustomFieldInfo customFieldInfo, string sourceObject, string sourceField, string targetObject, string targetField, EntityOperationType direction)
		{
			//For item properties, skip validation
			if (customFieldInfo.Identifier == BCConstants.OrderItemProperties)
				return;
			//Skip formula expression
			if (direction == EntityOperationType.ImportMapping && sourceField.StartsWith("="))
				return;
			//Validate the field format
			var fieldStrGroup = direction == EntityOperationType.ImportMapping ? sourceField?.Split('.') : targetField?.Split('.');
			if (fieldStrGroup.Length == 2)
			{
				var keyFieldName = fieldStrGroup[0].Replace("[", "").Replace("]", "").Replace(" ", "");
				if (!string.IsNullOrWhiteSpace(keyFieldName) && string.Equals(keyFieldName, BCConstants.MetafieldFormat, StringComparison.OrdinalIgnoreCase) == false)
					return;
			}
			throw new PXException(BCMessages.InvalidFilter, direction == EntityOperationType.ImportMapping ? "Source" : "Target", BCConstants.MetafieldFormat);
		}

		/// <inheritdoc/>
		public override object GetExternCustomFieldValue(SPSalesOrderBucket entity, ExternCustomFieldInfo customFieldInfo, object sourceData, string sourceObject, string sourceField, out string displayName)
		{
			displayName = null;
			var formattedSourceObject = sourceObject.Replace(" -> ", ".");
			if (customFieldInfo.Identifier == BCConstants.ShopifyMetaFields)
			{
				var sourceinfo = sourceField.Split('.');
				var metafields = GetPropertyValue(sourceData, formattedSourceObject, out displayName);
				if (metafields != null && (metafields.GetType().IsGenericType && (metafields.GetType().GetGenericTypeDefinition() == typeof(List<>) || metafields.GetType().GetGenericTypeDefinition() == typeof(IList<>))))
				{
					var metafieldsList = (System.Collections.IList)metafields;
					if (sourceinfo.Length == 2)
					{
						var nameSpaceField = sourceinfo[0].Replace("[", "").Replace("]", "")?.Trim();
						var keyField = sourceinfo[1].Replace("[", "").Replace("]", "")?.Trim();
						foreach (object metaItem in metafieldsList)
						{
							if (metaItem is MetafieldGQL metaField)
							{
								if (metaField != null && string.Equals(metaField.Namespace, nameSpaceField, StringComparison.OrdinalIgnoreCase) && string.Equals(metaField.Key, keyField, StringComparison.OrdinalIgnoreCase))
								{
									return metaField.Value;
								}
							}
						}

					}
				}
			}
			if (customFieldInfo.Identifier == BCConstants.OrderItemProperties)
			{
				if (string.IsNullOrWhiteSpace(sourceField))
				{
					return GetPropertyValue(sourceData, formattedSourceObject[..formattedSourceObject.LastIndexOf($".{customFieldInfo.ObjectName}")], out displayName);
				}
				if (sourceData is OrderLineItemGQL lineItem)
				{
					var propertiesList = lineItem.CustomAttributes;
					if (propertiesList.CheckedAny())
					{
						if (string.Equals(sourceField, nameof(API.GraphQL.Attribute.Name), StringComparison.OrdinalIgnoreCase))
							return propertiesList.FirstOrDefault()?.Name;
						else if (string.Equals(sourceField, nameof(API.GraphQL.Attribute.Value), StringComparison.OrdinalIgnoreCase))
							return propertiesList.FirstOrDefault()?.Value;
						else
							return propertiesList.FirstOrDefault(x => string.Equals(x.Name, sourceField, StringComparison.OrdinalIgnoreCase))?.Value;
					}
				}
			}
			return null;
		}

		/// <inheritdoc/>
		public override void SetExternCustomFieldValue(SPSalesOrderBucket entity, ExternCustomFieldInfo customFieldInfo, object targetData, string targetObject, string targetField, string sourceObject, object value, IMappedEntity existing = null)
		{
			if (value != PXCache.NotSetValue && value != null)
			{
				if (customFieldInfo.Identifier == BCConstants.ShopifyMetaFields)
				{
					var targetinfo = targetField?.Split('.');
					if (targetinfo.Length == 2)
					{
						var nameSpaceField = targetinfo[0].Replace("[", "").Replace("]", "")?.Trim();
						var keyField = targetinfo[1].Replace("[", "").Replace("]", "")?.Trim();
						OrderDataGQL data = (OrderDataGQL)entity.Primary.Extern;
						OrderDataGQL existingOrder = existing?.Extern as OrderDataGQL;

						var entityType = ShopifyGraphQLConstants.OWNERTYPE_ORDER;
						var metafieldValue = MetafieldsMappingService.GetFormattedMetafieldValue(entityType, nameSpaceField, keyField, Convert.ToString(value));

						var newMetaField = new MetafieldGQL()
						{
							Namespace = nameSpaceField,
							Key = keyField,
							Value = metafieldValue.Value,
							Type = metafieldValue.GetShopifyType()
						};
						if (customFieldInfo.ExternEntityType == typeof(OrderDataGQL))
						{
							var metaFieldList = data.MetafieldList ??= [];
							if (existingOrder != null && existingOrder.MetafieldList?.Count > 0)
							{
								var existedMetaField = existingOrder.MetafieldList.FirstOrDefault(
									x => string.Equals(x.Namespace, nameSpaceField, StringComparison.OrdinalIgnoreCase)
										&& string.Equals(x.Key, keyField, StringComparison.OrdinalIgnoreCase));
								newMetaField.Id = existedMetaField?.Id;
							}
							var matchedData = metaFieldList.FirstOrDefault(x => string.Equals(x.Namespace, nameSpaceField, StringComparison.OrdinalIgnoreCase) && string.Equals(x.Key, keyField, StringComparison.OrdinalIgnoreCase));
							if (matchedData != null)
							{
								matchedData = newMetaField;
							}
							else
								metaFieldList.Add(newMetaField);

							data.MetafieldList = metaFieldList;
						}
					}
				}
			}
		}

		/// <inheritdoc/>
		public override async Task<MappedOrder> PullEntity(Guid? localID, Dictionary<String, Object> fields, CancellationToken cancellationToken = default)
		{
			SalesOrder impl = cbapi.GetByID<SalesOrder>(localID);
			if (impl == null) return null;

			MappedOrder obj = new(impl, impl.SyncID, impl.SyncTime);

			return obj;
		}

		/// <inheritdoc/>
		public override async Task<MappedOrder> PullEntity(string externID, string jsonObject, CancellationToken cancellationToken = default)
		{
			OrderDataGQL data = await OrderDataGQLProvider.GetOrderByIDAsync(externID, null, cancellationToken);
			if (data == null) return null;

			if (data.ClosedAt != null && data.FulfillmentStatus == OrderDisplayFulfillmentStatusGQL.Fulfilled
				&& !IsPOSOrder(data) && data.FinancialStatus.IsNotIn(OrderFinancialStatusGQL.PartiallyRefunded, OrderFinancialStatusGQL.Refunded))
				return null;

			MappedOrder obj = new(data, data.GetNumericId(), data.Name, data.DateModifiedAt.ToDate(false));

			return obj;
		}

		/// <inheritdoc/>
		public override async Task<PullSimilarResult<MappedOrder>> PullSimilar(IExternEntity entity, CancellationToken cancellationToken = default)
		{
			string uniqueFieldValue = ((OrderDataGQL)entity)?.GetNumericId();
			if (string.IsNullOrEmpty(uniqueFieldValue))
				return null;

			uniqueFieldValue = APIHelper.ReferenceMake(uniqueFieldValue, GetBinding().BindingName);
			List<MappedOrder> result = [];
			List<string> orderTypes = [GetBindingExt<BCBindingExt>()?.OrderType];

			if (IsPOSOrder((OrderDataGQL)entity))
			{
				BCBindingShopify bindingShopify = GetBindingExt<BCBindingShopify>();
				//Support POS order type searching
				if (!string.IsNullOrEmpty(bindingShopify.POSDirectOrderType) && !orderTypes.Contains(bindingShopify.POSDirectOrderType))
					orderTypes.Add(bindingShopify.POSDirectOrderType);

				if (!string.IsNullOrEmpty(bindingShopify.POSShippingOrderType) && !orderTypes.Contains(bindingShopify.POSShippingOrderType))
					orderTypes.Add(bindingShopify.POSShippingOrderType);
			}
			Helper.TryGetCustomOrderTypeMappings(ref orderTypes);

			foreach (SOOrder item in Helper.OrderByTypesAndCustomerRefNbr.Select(orderTypes.ToArray(), uniqueFieldValue))
			{
				SalesOrder data = new() { SyncID = item.NoteID, SyncTime = item.LastModifiedDateTime, ExternalRef = item.CustomerRefNbr?.ValueField() };
				result.Add(new MappedOrder(data, data.SyncID, data.SyncTime));
			}
			return new PullSimilarResult<MappedOrder>() { UniqueField = uniqueFieldValue, Entities = result };
		}

		/// <inheritdoc/>
		public override async Task<PullSimilarResult<MappedOrder>> PullSimilar(ILocalEntity entity, CancellationToken cancellationToken = default)
		{
			string uniqueFieldValue = ((SalesOrder)entity)?.ExternalRef?.Value;
			uniqueFieldValue = APIHelper.ReferenceParse(uniqueFieldValue, GetBinding().BindingName);
			if (string.IsNullOrEmpty(uniqueFieldValue))
				return null;

			var orderData = await OrderDataGQLProvider.GetOrderByIDAsync(uniqueFieldValue, null, cancellationToken);
			if (orderData is null)
				return null;

			MappedOrder mappedOrder = new MappedOrder(orderData, orderData.GetNumericId(), orderData.Name, orderData.DateModifiedAt.ToDate(false));
			List<MappedOrder> result = [mappedOrder];

			return new PullSimilarResult<MappedOrder>() { UniqueField = uniqueFieldValue, Entities = result };
		}

		/// <inheritdoc/>
		public override bool ControlModification(IMappedEntity mapped, BCSyncStatus status, string operation, CancellationToken cancellationToken = default)
		{
			if (mapped is MappedOrder)
			{
				MappedOrder order = mapped as MappedOrder;
				if (operation == BCSyncOperationAttribute.ExternChanged && !order.IsNew && order?.Extern != null && status?.PendingSync == false)
				{
					//We should prevent order from sync if it is updated by shipment
					if (order.Extern.FulfillmentStatus.IsIn(OrderDisplayFulfillmentStatusGQL.Fulfilled, OrderDisplayFulfillmentStatusGQL.PartiallyFulfilled))
					{
						DateTime? orderdate = order.Extern.DateModifiedAt.ToDate(false);
						DateTime? shipmentDate = order.Extern.FulfillmentOrdersList?.Max(x => x.UpdatedAt)?.ToDate(false);

						if (orderdate != null && shipmentDate != null && Math.Abs((orderdate - shipmentDate).Value.TotalSeconds) < 5) //Modification withing 5 sec
							return false;
					}
				}
			}

			return base.ControlModification(mapped, status, operation);
		}

		/// <inheritdoc/>
		public override bool ShouldFilter(SyncDirection direction, BCSyncStatus status)
		{
			bool filter = base.ShouldFilter(direction, status);

			if (filter && status?.EntityType == BCEntitiesAttribute.Order)
			{
				return (status.ExternID == null || status.LocalID == null);
			}

			return filter;
		}

		/// <inheritdoc/>
		public override void ControlDirection(SPSalesOrderBucket bucket, BCSyncStatus status, ref bool shouldImport, ref bool shouldExport, ref bool skipSync, ref bool skipForce)
		{
			MappedOrder order = bucket.Order;
			
			if (order != null
				&& (shouldImport || Operation.SyncMethod == SyncMode.Force)
				&& order.IsNew == false && order.ExternID != null && order.LocalID != null
				&& Helper.IsOrderUpdateDisabledByStatus(order.Local?.Status?.Value))
			{
				var newHash = order.Extern.CalculateHash();
				//If externHash is null and Acumatica order existing, that means BCSyncStatus record was deleted and re-created
				if (string.IsNullOrEmpty(status.ExternHash)
					|| (newHash == status.ExternHash && string.Equals(order.Local.Note, order.Extern.Note)))
				{
					skipForce = true;
					skipSync = true;
					status.LastOperation = BCSyncOperationAttribute.ExternChangedWithoutUpdateLocal;
					status.LastErrorMessage = null;
					UpdateStatus(order, status.LastOperation, status.LastErrorMessage);
					shouldImport = false;
				}
			}
		}
		#endregion

		#region Import
		/// <inheritdoc/>
		public override async Task FetchBucketsForImport(DateTime? minDateTime, DateTime? maxDateTime, PXFilterRow[] filters, CancellationToken cancellationToken = default)
		{
			BCBindingExt currentBindingExt = GetBindingExt<BCBindingExt>();

			var delaySecs = -GetBindingExt<BCBindingShopify>().ApiDelaySeconds ?? 0;
			var queryFilter = Helper.PrepareDateFilter(minDateTime, maxDateTime, currentBindingExt.SyncOrdersFrom, delaySecs);
			OrderQueryOptions options = CreateOptimizedOrderQueryOptions();

			int countNum = 0;
			List<IMappedEntity> mappedList = [];
			try
			{
				// to force the code to run asynchronously and keep UI responsive.
				//In some case it runs synchronously especially when using IAsyncEnumerable
				await Task.Yield();
				await foreach (OrderDataGQL data in OrderDataGQLProvider.GetOrdersAsync(queryFilter, options, cancellationToken: cancellationToken))
				{
					if (data is
						{
							ClosedAt: not null,
							FulfillmentStatus: OrderDisplayFulfillmentStatusGQL.Fulfilled,
							FinancialStatus: not (OrderFinancialStatusGQL.PartiallyRefunded or OrderFinancialStatusGQL.Refunded)
						} && !IsPOSOrder(data))
						continue;

					IMappedEntity obj = new MappedOrder(data, data.GetNumericId(), data.Name, data.DateModifiedAt.ToDate(false));

					mappedList.Add(obj);
					countNum++;
					if (countNum % BatchFetchCount == 0)
					{
						ProcessMappedListForImport(mappedList, true);

					}
				}
			}
			finally
			{
				if (mappedList.Any())
				{
					ProcessMappedListForImport(mappedList, true);
				}
			}
		}

		/// <inheritdoc/>
		public override async Task<EntityStatus> GetBucketForImport(SPSalesOrderBucket bucket, BCSyncStatus syncstatus, CancellationToken cancellationToken = default)
		{
			bool? isPaymentActive = GetEntity(BCEntitiesAttribute.Payment)?.IsActive;
			bool shouldSkipCustomerImport =
				GetEntity(BCEntitiesAttribute.Customer)?.IsActive != true
				&& GetEntity(BCEntitiesAttribute.Company)?.IsActive != true;
			bool hasImportLocationMapping = BCLocationSlot.GetBCLocations(Operation.Binding)?.Any(x => x.MappingDirection == BCMappingDirectionAttribute.Import) == true;
			bool shouldWithShippingLines = bucket.Order?.Local == null || bucket.Order?.Local?.Status?.Value?.IsNotIn(PX.Objects.SO.Messages.Completed, PX.Objects.SO.Messages.Cancelled) == true;

			OrderQueryOptions options = GetOrderQueryOptionsForOrderDetails(shouldWithShippingLines, hasImportLocationMapping, true);

			OrderDataGQL data = await OrderDataGQLProvider.GetOrderWithDetailsAsync(syncstatus.ExternID, options, cancellationToken);
			if (data is null)
				return EntityStatus.None;

			MappedOrder obj = bucket.Order = bucket.Order.Set(data, data.GetNumericId(), data.Name, data.DateModifiedAt.ToDate(false));
			EntityStatus status = EnsureStatus(obj, SyncDirection.Import);

			if (status != EntityStatus.Pending && status != EntityStatus.Synchronized && Operation.SyncMethod != SyncMode.Force)
				return status;

			await GetPOSExchangeInfo(data, cancellationToken);

			if (shouldSkipCustomerImport)
			{
				bucket.Customer = null;
				await FillAddressesAsync(bucket, syncstatus, cancellationToken, data, syncstatus.SyncID);
			}
			else if (data.PurchasingEntity is not null)
			{
				if (data.PurchasingEntity.Id is not null && (!string.IsNullOrEmpty(data.PurchasingEntity.Email) || !string.IsNullOrEmpty(data.PurchasingEntity.Phone)))
				{
					if (string.IsNullOrEmpty(data.PurchasingEntity.FirstName) && string.IsNullOrEmpty(data.PurchasingEntity.LastName))
					{
						Logger.LogCommerceWarning(BCLogScopeFactory.ForMappedEntity(Operation, obj), BCMessages.CustomerNameIsEmpty, data.PurchasingEntity.Id.ConvertGidToId());
					}
					else
					{
						bucket.Customer = bucket.Customer.Set(data.Customer, data.Customer.GetNumericId(), data.Customer.Email ?? data.Customer.Phone, data.Customer.DateModifiedAt.ToDate(false));
						EntityStatus customerStatus = EnsureStatus(bucket.Customer);

						await FillAddressesAsync(bucket, syncstatus, cancellationToken, data, bucket.Customer.SyncID);
						BCExtensions.SetSharedSlot(GetType(), data.Customer.GetNumericId(), data.Customer);
					}
				}
				else if (data.PurchasingEntity.Company is { Id: not null })
				{
					bucket.Company = bucket.Company.Set(data.PurchasingEntity.Company, data.PurchasingEntity.Company.GetNumericId(), null, data.DateCreatedAt.ToDate(false));
					EntityStatus companyStatus = EnsureStatus(bucket.Company, SyncDirection.Import);
				}
			}

			if (isPaymentActive == true && data.Transactions.CheckedAny())
			{
				foreach (OrderTransactionGQL tranData in data.Transactions)
				{
					var hasBeenRefunded = data.Transactions.Any(x => x.ParentId == tranData.Id && x.Status == OrderTransactionStatusGQL.Success && x.Kind == OrderTransactionTypeGQL.Refund
																		&& x.AmountPresentment == tranData.AmountPresentment && x.ProcessedAt.HasValue && x.ProcessedAt.Value.Subtract(tranData.ProcessedAt.Value).TotalSeconds < 10);

					var hasSaleTransaction = data.Transactions.Any(x => x.Id == tranData.ParentId && x.Status == OrderTransactionStatusGQL.Success && x.Kind == OrderTransactionTypeGQL.Sale
																		&& x.AmountPresentment == tranData.AmountPresentment && tranData.ProcessedAt.HasValue && tranData.ProcessedAt.Value.Subtract(x.ProcessedAt.Value).TotalSeconds < 10);

					if ((tranData.Status == OrderTransactionStatusGQL.Success && tranData.Kind == OrderTransactionTypeGQL.Sale && hasBeenRefunded) ||
						(tranData.Status == OrderTransactionStatusGQL.Success && tranData.Kind == OrderTransactionTypeGQL.Refund && tranData.ParentId != null && hasSaleTransaction))
					{
						//Skip successful payment and its refund payment to avoid payment amount greater than order total amount issue if another payment is unsuccessful and system rolls back all payments
						continue;
					}

					//Skip exchange payment, it should be added after the MO order, and link to the MO order not original order
					if (IsPOSExchangePayment(data, tranData.GetNumericId())) { continue; }

					var lastKind = Helper.PopulateAction(data.Transactions, tranData);

					MappedPayment paymentObj = new MappedPayment(tranData, new object[] { data.GetNumericId(), tranData.GetNumericId() }.KeyCombine(), data.Name, tranData.DateModifiedAt.ToDate(false), tranData.CalculateHash())
						?.Apply(_ => _.ParentID = obj.SyncID);
					PXResult<BCSyncStatus> pxresult = GetBCSyncStatusResult(paymentObj.EntityType, paymentObj.SyncID, paymentObj.LocalID, paymentObj.ExternID);
					var currentPaymentStatus = pxresult?.GetItem<BCSyncStatus>();

					var hasBeenVoidedTransaction = data.Transactions.Any(x => x.ParentId == tranData.Id && x.Status == OrderTransactionStatusGQL.Success && x.Kind == OrderTransactionTypeGQL.Void
														  && x.AmountPresentment == tranData.AmountPresentment);

					//If Payment has been voided and never synced before, then we  skip it.
					if (tranData.Status == OrderTransactionStatusGQL.Success && (tranData.Kind == OrderTransactionTypeGQL.Void || hasBeenVoidedTransaction) && currentPaymentStatus == null)
					{
						continue;
					}

					EntityStatus paymentStatus = EnsureStatus(paymentObj, SyncDirection.Import);

					tranData.LastKind = lastKind;

					if (paymentStatus == EntityStatus.Pending)
					{
						bucket.Payments.Add(paymentObj);
					}
				}
			}

			BCExtensions.SetSharedSlot(GetType(), data.GetNumericId(), data);
			return status;
		}

		/// <summary>
		/// Fill address info to bucket using provided data
		/// </summary>
		/// <param name="bucket">Target bucket</param>
		/// <param name="syncstatus">Syc status object for current operation</param>
		/// <param name="cancellationToken">Cancellation token</param>
		/// <param name="data">Shopify order container</param>
		/// <param name="syncId">Customer's SyncId</param>
		protected virtual async Task FillAddressesAsync(SPSalesOrderBucket bucket, BCSyncStatus syncstatus,
			CancellationToken cancellationToken, OrderDataGQL data, int? syncId)
		{
			if (data.ShippingAddress != null &&
				GetEntity(BCEntitiesAttribute.Address)?.Direction != BCSyncDirectionAttribute.Export)
			{
				MailingAddress address = GetMatchingLocation(data);

				if (address == null)
				{
					GraphQLQueryOptions queryOptions = GraphQLQueryOptions.CreateOptions()
						.WithQueryBuilderConfigSetting(GraphQLQueryBuilderConfig.WithSubFields)
						.WithFields<CustomerDataGQL>(cust => cust.Addresses)
						.WithoutFields<CustomerDataGQL>(customer => customer.CompanyContacts); ;

					var customer = await OrderDataGQLProvider.GetSingleNodeByIdAsync<CustomerDataGQL>(data.Customer.Id, queryOptions, cancellationToken);
					data.Customer.Addresses = customer.Addresses;

					address = GetMatchingLocation(data);
				}

				if (address != null)
					bucket.Location = bucket.Location.Set(
							address,
							new Object[] { data.Customer.GetNumericId(), address.GetNumericId() }.KeyCombine(),
							data.Customer.Email ?? address.Name,
							address.CalculateHash())
						?.Apply(_ => _.ParentID = syncId);
				else
					Logger.LogCommerceWarning(BCLogScopeFactory.ForSyncRecord(syncstatus), LogMessages.LogOrderLocationUnidentified, $"{data.Name}|{data.GetNumericId()}");
			}
		}

		/// <summary>
		/// Asynchronously retrieves the exchange information for a POS order.
		/// </summary>
		/// <param name="data">The GraphQL order data</param>
		/// <param name="cancellationToken">An optional token used to cancel the operation if needed (default is no cancellation).</param>
		protected virtual async Task GetPOSExchangeInfo(OrderDataGQL data, CancellationToken cancellationToken = default)
		{
			//Get the exchange data if it's POS order
			if (ShouldGetPOSExchangeData(data))
			{
				var exchangeOrders = await OrderDataGQLProvider.GetOrderExchangesAsync(data.Id, cancellationToken);
				data.ExchangeV2s = new() { Nodes = (List<OrderExchangeGQL>)exchangeOrders };
			}
		}

		/// <summary>
		/// Get the matching Location from the Customer addresses list
		/// </summary>
		/// <param name="data">The GraphQL order data</param>
		/// <returns>The matching location data from the customer's addresses list, or null if no match is found.</returns>
		protected virtual MailingAddress GetMatchingLocation(OrderDataGQL data)
		{
			//Find proper location by all fields.
			return data.Customer.Addresses?.FirstOrDefault(x => x.IsEquivalentTo(data.ShippingAddress));
		}

		/// <inheritdoc/>
		public override async Task MapBucketImport(SPSalesOrderBucket bucket, IMappedEntity existing, CancellationToken cancellationToken = default)
		{
			BCBinding binding = GetBinding();
			BCBindingExt bindingExt = GetBindingExt<BCBindingExt>();
			BCBindingShopify bindingShopify = GetBindingExt<BCBindingShopify>();
			var branchCurrency = PX.Objects.GL.Branch.PK.Find(this, binding.BranchID).BaseCuryID;

			MappedOrder obj = bucket.Order;
			OrderDataGQL data = obj.Extern;
			SalesOrder presented = existing?.Local as SalesOrder;
			// we can update only the order status with open/On hold/Back order
			if (Helper.IsOrderUpdateDisabledByStatus(presented?.Status?.Value) && string.Equals(presented?.Note, data.Note))
			{
				throw new PXException(BCMessages.OrderStatusDoesNotAllowModification, presented.OrderNbr?.Value);
			}

			string operationCurrency = Helper.GetCurrencyCodeToBeUsed(data, presented, bindingExt.UseExternalCurrencyForOrderImport ?? false);
			Helper.SetMoneyToUsePropertiesByCurrency(data, operationCurrency);

			var branch = Branch.PK.Find(this, binding.BranchID);
			bool cancelledOrder = data?.CancelledAt != null;
			SalesOrder impl = obj.Local = new()
			{
				Description = CreateLocalOrderDescription(data.Name, data.FinancialStatus).ValueField(),
				Custom = GetCustomFieldsForImport(),
			};

			#region SalesOrder
			impl.OrderType = GetOrderType(data).ValueField();
			impl.ExternalOrderOrigin = binding.BindingName.ValueField();
			impl.ExternalOrderSource = data.SourceName.ValueField();
			var date = data.DateCreatedAt.ToDate(false, PXTimeZoneInfo.FindSystemTimeZoneById(bindingExt?.OrderTimeZone));
			if (date.HasValue)
				impl.Date = (new DateTime(date.Value.Date.Ticks)).ValueField();
			impl.RequestedOn = impl.Date;
			impl.CurrencyID = operationCurrency.ValueField();

			if (GetSalesOrderReciprocalRate(branchCurrency, data, presented) is decimal rate && rate != decimal.One)
			{
				decimal truncatedRate = Decimal.Round(rate, ShopifyConstants.ShopifyCurrencyRateDecimals);
				Logger.LogCommerceInfo(BCLogScopeFactory.ForMappedEntity(Operation, obj), LogMessages.LogExchangeRateOverride,
					data.PresentmentCurrencyCode, branchCurrency, truncatedRate, binding.BindingName, bucket.Order.ExternID);
				impl.ReciprocalRate = rate.ValueField();
			}

			impl.CustomerOrder = GetCustomerOrderForImport(data, impl);

			impl.ExternalRef = APIHelper.ReferenceMake(data.GetNumericId(), binding.BindingName).ValueField();
			impl.Note = data.Note;
			if (data.CustomAttributes is not null)
			{
				var giftMessage = data.CustomAttributes.FirstOrDefault(x => string.Equals(x.Name, ShopifyConstants.GiftNote, StringComparison.OrdinalIgnoreCase))?.Value;
				if (!string.IsNullOrEmpty(giftMessage))
					impl.Note = impl.Note + Environment.NewLine + PXMessages.LocalizeFormat(ShopifyMessages.GiftNote, giftMessage);
			}

			impl.ExternalOrderOriginal = true.ValueField();

			PX.Objects.CR.Address address = null;
			PX.Objects.CR.Contact contact = null;
			PX.Objects.CR.Location location = null;
			PX.Objects.AR.Customer customer = null;
			PXResult<PX.Objects.CR.Address, PX.Objects.CR.Contact> billingResult = null;
			PXResult<PX.Objects.CR.Location, PX.Objects.CR.Address, PX.Objects.CR.Contact> shippingResult = null;

			//If order is from individual customer, or is from guest customer without Customer and Company
			if (bucket.Customer != null || (bucket.Customer == null && bucket.Company == null))
			{
				//Customer ID
				if (bucket.Customer != null && data.Customer.Id.HasValue() && (!string.IsNullOrEmpty(data.Customer.Email) || !string.IsNullOrEmpty(data.Customer.Phone)) &&
					(!string.IsNullOrEmpty(data.Customer.FirstName) || !string.IsNullOrEmpty(data.Customer.LastName)))
				{
					var result = PXSelectJoin<PX.Objects.AR.Customer,
						LeftJoin<PX.Objects.CR.Address, On<PX.Objects.AR.Customer.defBillAddressID, Equal<PX.Objects.CR.Address.addressID>>,
						LeftJoin<PX.Objects.CR.Contact, On<PX.Objects.AR.Customer.defBillContactID, Equal<PX.Objects.CR.Contact.contactID>>,
						LeftJoin<BCSyncStatus, On<PX.Objects.AR.Customer.noteID, Equal<BCSyncStatus.localID>>>>>,
						Where<BCSyncStatus.connectorType, Equal<Current<BCEntity.connectorType>>,
							And<BCSyncStatus.bindingID, Equal<Current<BCEntity.bindingID>>,
							And<BCSyncStatus.entityType, Equal<Required<BCEntity.entityType>>,
							And<BCSyncStatus.externID, Equal<Required<BCSyncStatus.externID>>>>>>>.
							Select(this, BCEntitiesAttribute.Customer, bucket.Customer.ExternID).AsEnumerable().
							Cast<PXResult<PX.Objects.AR.Customer, PX.Objects.CR.Address, PX.Objects.CR.Contact, BCSyncStatus>>().FirstOrDefault();
					customer = result?.GetItem<PX.Objects.AR.Customer>();
					address = result?.GetItem<PX.Objects.CR.Address>();
					if (customer == null) throw new PXException(BCMessages.CustomerNotSyncronized, bucket.Customer.ExternID);
					if (customer.Status != PX.Objects.AR.CustomerStatus.Active) throw new PXException(BCMessages.CustomerNotActive, bucket.Customer.ExternID);
					if (customer.CuryID == null)
					{
						string branchCuryID = branch?.BaseCuryID;
						if (branchCuryID != impl.CurrencyID.Value) throw new PXException(BCMessages.OrderCurrencyNotMatchBaseCurrency, impl.CurrencyID.Value, branchCuryID, customer.AcctCD);
					}
					else if (customer.CuryID != impl.CurrencyID.Value && !customer.AllowOverrideCury.Value) throw new PXException(BCMessages.OrderCurrencyNotMathced, impl.CurrencyID.Value, customer.CuryID);
					impl.CustomerID = customer.AcctCD?.Trim().ValueField();
					billingResult = new PXResult<PX.Objects.CR.Address, PX.Objects.CR.Contact>(result?.GetItem<PX.Objects.CR.Address>(), result?.GetItem<PX.Objects.CR.Contact>());
				}
				else
				{
					PXResult<PX.Objects.AR.Customer, PX.Objects.CR.Contact, PX.Objects.CR.Address> result = null;

					// If no customer check existing for customer
					if (!string.IsNullOrEmpty(presented?.CustomerID?.Value))
					{
						result = PXSelectJoin<PX.Objects.AR.Customer,
									LeftJoin<PX.Objects.CR.Contact, On<PX.Objects.AR.Customer.defBillContactID, Equal<PX.Objects.CR.Contact.contactID>>,
										LeftJoin<PX.Objects.CR.Address, On<PX.Objects.AR.Customer.defBillAddressID, Equal<PX.Objects.CR.Address.addressID>>>>,
								Where<PX.Objects.AR.Customer.acctCD, Equal<Required<PX.Objects.AR.Customer.acctCD>>>>.
							Select(this, presented?.CustomerID?.Value).
							Cast<PXResult<PX.Objects.AR.Customer, PX.Objects.CR.Contact, PX.Objects.CR.Address>>().FirstOrDefault();
						customer = result?.GetItem<PX.Objects.AR.Customer>();
						address = result?.GetItem<PX.Objects.CR.Address>();
					}

					// If no customer yet use email to find one.
					if (customer == null && !string.IsNullOrEmpty(data.Email))
					{
						result = PXSelectJoin<PX.Objects.AR.Customer,
						   LeftJoin<PX.Objects.CR.Contact, On<PX.Objects.AR.Customer.defBillContactID, Equal<PX.Objects.CR.Contact.contactID>>,
						   LeftJoin<PX.Objects.CR.Address, On<PX.Objects.AR.Customer.defBillAddressID, Equal<PX.Objects.CR.Address.addressID>>>>,
						   Where<PX.Objects.CR.Contact.eMail, Equal<Required<PX.Objects.CR.Contact.eMail>>>>.
						   Select(this, data.Email).
						   Cast<PXResult<PX.Objects.AR.Customer, PX.Objects.CR.Contact, PX.Objects.CR.Address>>().FirstOrDefault();
						customer = result?.GetItem<PX.Objects.AR.Customer>();
						address = result?.GetItem<PX.Objects.CR.Address>();
					}

					// If no customer yet use phone to find one.
					if (customer == null && !string.IsNullOrEmpty(data.Phone))
					{
						result = PXSelectJoin<PX.Objects.AR.Customer,
						   LeftJoin<PX.Objects.CR.Contact, On<PX.Objects.AR.Customer.defBillContactID, Equal<PX.Objects.CR.Contact.contactID>>,
						   LeftJoin<PX.Objects.CR.Address, On<PX.Objects.AR.Customer.defBillAddressID, Equal<PX.Objects.CR.Address.addressID>>>>,
						   Where<PX.Objects.CR.Contact.phone1, Equal<Required<PX.Objects.CR.Contact.phone1>>, Or<PX.Objects.CR.Contact.phone2, Equal<Required<PX.Objects.CR.Contact.phone2>>>>>.
						   Select(this, data.Phone, data.Phone).
						   Cast<PXResult<PX.Objects.AR.Customer, PX.Objects.CR.Contact, PX.Objects.CR.Address>>().FirstOrDefault();
						customer = result?.GetItem<PX.Objects.AR.Customer>();
						address = result?.GetItem<PX.Objects.CR.Address>();
					}

					// If no customer yet use the guest customer
					if (customer == null)
					{
						customer = GuestCustomerService?.GetGuestCustomer(this, cbapi, bindingExt);
						if (customer == null) throw new PXException(ShopifyMessages.NoGuestCustomer);
					}
					else
					{
						if (customer.CuryID == null)
						{
							string branchCuryID = branch?.BaseCuryID;
							if (branchCuryID != impl.CurrencyID.Value) throw new PXException(BCMessages.OrderCurrencyNotMatchBaseCurrency, impl.CurrencyID.Value, branchCuryID, customer.AcctCD);
						}
						else if (customer.CuryID != impl.CurrencyID.Value && !customer.AllowOverrideCury.Value) throw new PXException(BCMessages.OrderCurrencyNotMathced, impl.CurrencyID.Value, customer.CuryID);
						billingResult = new PXResult<PX.Objects.CR.Address, PX.Objects.CR.Contact>(result?.GetItem<PX.Objects.CR.Address>(), result?.GetItem<PX.Objects.CR.Contact>());

					}
					if (customer.Status != PX.Objects.AR.CustomerStatus.Active) throw new PXException(BCMessages.CustomerNotActive, data.Customer.GetNumericId());
					impl.CustomerID = customer.AcctCD?.Trim().ValueField();
				}

				//Location ID
				if (customer != null && bucket.Location != null)
				{
					PXResult<PX.Objects.CR.Location> syncedLocation = PXSelectJoin<PX.Objects.CR.Location,
							InnerJoin<BCSyncStatus,
								On<BCSyncStatus.connectorType, Equal<Current<BCEntity.connectorType>>,
									And<BCSyncStatus.bindingID, Equal<Current<BCEntity.bindingID>>,
									And<BCSyncStatus.entityType, Equal<Required<BCEntity.entityType>>,
									And<BCSyncStatus.localID, Equal<PX.Objects.CR.Location.noteID>,
									And<BCSyncStatus.externID, Equal<Required<BCSyncStatus.externID>>>>>>>,
							LeftJoin<PX.Objects.CR.Address,
								On<PX.Objects.CR.Location.defAddressID, Equal<PX.Objects.CR.Address.addressID>>,
							LeftJoin<PX.Objects.CR.Contact,
								On<PX.Objects.CR.Location.defContactID, Equal<PX.Objects.CR.Contact.contactID>>
							>>>,
							Where<PX.Objects.CR.Location.bAccountID, Equal<Required<PX.Objects.CR.Location.bAccountID>>, And<BCSyncStatus.syncID, IsNotNull>>>
						.Select(this, BCEntitiesAttribute.Address, bucket?.Location?.ExternID, customer.BAccountID);
					if (syncedLocation != null)
					{
						location = syncedLocation?.GetItem<PX.Objects.CR.Location>();
						impl.LocationID = location.LocationCD?.Trim().ValueField();

						shippingResult = new PXResult<PX.Objects.CR.Location, PX.Objects.CR.Address, PX.Objects.CR.Contact>(
							syncedLocation?.GetItem<PX.Objects.CR.Location>(),
							syncedLocation?.GetItem<PX.Objects.CR.Address>(),
							syncedLocation?.GetItem<PX.Objects.CR.Contact>());
					}
					else
					{
						PXResult<PX.Objects.CR.Location> defaultLocaltion = PXSelectJoin<PX.Objects.CR.Location,
							InnerJoin<PX.Objects.CR.BAccount,
								On<PX.Objects.CR.Location.bAccountID, Equal<PX.Objects.CR.BAccount.bAccountID>,
									And<PX.Objects.CR.Location.locationID, Equal<PX.Objects.CR.BAccount.defLocationID>>>,
							LeftJoin<PX.Objects.CR.Address,
								On<PX.Objects.CR.Location.defAddressID, Equal<PX.Objects.CR.Address.addressID>>,
							LeftJoin<PX.Objects.CR.Contact,
								On<PX.Objects.CR.Location.defContactID, Equal<PX.Objects.CR.Contact.contactID>>
							>>>,
							Where<PX.Objects.CR.Location.bAccountID, Equal<Required<PX.Objects.CR.Location.bAccountID>>>>
							.Select(this, customer.BAccountID);
						if (defaultLocaltion != null)
						{
							location = defaultLocaltion?.GetItem<PX.Objects.CR.Location>();
							impl.LocationID = location.LocationCD?.Trim().ValueField();

							shippingResult = new PXResult<PX.Objects.CR.Location, PX.Objects.CR.Address, PX.Objects.CR.Contact>(
								defaultLocaltion?.GetItem<PX.Objects.CR.Location>(),
								defaultLocaltion?.GetItem<PX.Objects.CR.Address>(),
								defaultLocaltion?.GetItem<PX.Objects.CR.Contact>());
						}
					}
				}
			}
			else if (bucket.Company != null) //For Company customer order
			{
				Guid? companyLocalID = bucket.Company.LocalID;
				Guid? contactLocalID = bucket.Company.Details?.FirstOrDefault(x => x.EntityType == BCEntitiesAttribute.CompanyContact && string.Equals(x.ExternID.KeySplit(0), data.Customer?.GetNumericId()))?.LocalID;
				Guid? locationLocalID = bucket.Company.Details?.FirstOrDefault(x => x.EntityType == BCEntitiesAttribute.CompanyLocation && string.Equals(x.ExternID, data.PurchasingEntity.CompanyLocation.GetNumericId()))?.LocalID;

				//If any companyLocalID,contactLocalID,locationLocalID is null, that means the company doesn't import correctly, should throw error to user.
				if (companyLocalID == null || locationLocalID == null)
				{
					throw new PXException(PXMessages.LocalizeFormatNoPrefixNLA(BCMessages.CompanyNotSyncronized, bucket.Company.ExternID));
				}

				if (contactLocalID == null)
				{
					var contactNameWithID = $"{data.Customer.FirstName} {data.Customer.LastName} ({data.Customer?.GetNumericId()})";
					throw new PXException(PXMessages.LocalizeFormatNoPrefixNLA(BCMessages.CompanyContactNotSyncronized, contactNameWithID, data.PurchasingEntity.CompanyLocation.GetNumericId()));
				}

				var result = PXSelectJoin<PX.Objects.AR.Customer,
						LeftJoin<PX.Objects.CR.Address, On<PX.Objects.AR.Customer.defBillAddressID, Equal<PX.Objects.CR.Address.addressID>>,
						LeftJoin<PX.Objects.CR.Contact, On<PX.Objects.AR.Customer.bAccountID, Equal<PX.Objects.CR.Contact.bAccountID>>>>,
						Where<PX.Objects.AR.Customer.noteID, Equal<Required<PX.Objects.AR.Customer.noteID>>,
							And<PX.Objects.CR.Contact.noteID, Equal<Required<PX.Objects.CR.Contact.noteID>>,
							And<PX.Objects.AR.Customer.customerCategory, Equal<Required<PX.Objects.AR.Customer.customerCategory>>>>>>.
							Select(this, companyLocalID, contactLocalID, BCCustomerCategoryAttribute.OrganizationValue).AsEnumerable().
							Cast<PXResult<PX.Objects.AR.Customer, PX.Objects.CR.Address, PX.Objects.CR.Contact>>().FirstOrDefault();
				customer = result?.GetItem<PX.Objects.AR.Customer>();
				address = result?.GetItem<PX.Objects.CR.Address>();
				if (customer == null) throw new PXException(PXMessages.LocalizeFormatNoPrefixNLA(BCMessages.CompanyNotSyncronized, bucket.Company.ExternID));
				if (customer.Status != PX.Objects.AR.CustomerStatus.Active) throw new PXException(BCMessages.CustomerNotActive, customer.AcctCD);
				if (customer.CuryID == null)
				{
					string branchCuryID = branch?.BaseCuryID;
					if (branchCuryID != impl.CurrencyID.Value) throw new PXException(BCMessages.OrderCurrencyNotMatchBaseCurrency, impl.CurrencyID.Value, branchCuryID, customer.AcctCD);
				}
				else if (customer.CuryID != impl.CurrencyID.Value && !customer.AllowOverrideCury.Value) throw new PXException(BCMessages.OrderCurrencyNotMathced, impl.CurrencyID.Value, customer.CuryID);

				impl.CustomerID = customer.AcctCD?.Trim().ValueField();
				impl.ContactID = result?.GetItem<PX.Objects.CR.Contact>()?.ContactID?.ToString().ValueField();

				billingResult = new PXResult<PX.Objects.CR.Address, PX.Objects.CR.Contact>(result?.GetItem<PX.Objects.CR.Address>(), result?.GetItem<PX.Objects.CR.Contact>());

				//Location
				PXResult<PX.Objects.CR.Location> syncedLocation = PXSelectJoin<PX.Objects.CR.Location,
						LeftJoin<PX.Objects.CR.Address, On<PX.Objects.CR.Location.defAddressID, Equal<PX.Objects.CR.Address.addressID>>,
						LeftJoin<PX.Objects.CR.Contact, On<PX.Objects.CR.Location.defContactID, Equal<PX.Objects.CR.Contact.contactID>>>>,
						Where<PX.Objects.CR.Location.noteID, Equal<Required<PX.Objects.CR.Location.noteID>>>>
					.Select(this, locationLocalID);
				if (syncedLocation != null)
				{
					location = syncedLocation?.GetItem<PX.Objects.CR.Location>();
					impl.LocationID = location.LocationCD?.Trim().ValueField();

					shippingResult = new PXResult<PX.Objects.CR.Location, PX.Objects.CR.Address, PX.Objects.CR.Contact>(
						syncedLocation?.GetItem<PX.Objects.CR.Location>(),
						syncedLocation?.GetItem<PX.Objects.CR.Address>(),
						syncedLocation?.GetItem<PX.Objects.CR.Contact>());
				}
			}

			impl.FinancialSettings = new FinancialSettings();
			impl.FinancialSettings.Branch = branch?.BranchCD?.Trim().ValueField();
			impl.FinancialSettings.Terms = GetPaymentTerms(data?.PaymentTerms?.PaymentTermsName, customer);
			#endregion

			#region ShippingSettings
			//Freight
			impl.Totals = new Totals();
			impl.Totals.OverrideFreightAmount = new BooleanValue() { Value = true };
			impl.Totals.OrderWeight = data.TotalWeightInGrams.ValueField();

			List<OrderAdjustmentGQL> refundOrderAdjustments = null;
			List<OrderRefundLineItemGQL> refundItems = null;
			bool hasRefund = data.Refunds.CheckedAny();
			refundOrderAdjustments = hasRefund && !IsPOSExchangeOrder(data) ? data.Refunds.SelectMany(x => x.OrderAdjustmentsList)?.ToList() : null;
			refundItems = hasRefund && !IsPOSExchangeOrder(data) ? data.Refunds.SelectMany(x => x.RefundLineItemsList)?.ToList() : null;

			if (hasRefund)
				impl.ExternalRefundRef = string.Join(";", data.Refunds.Select(x => x.GetNumericId())).ValueField();

			var refundShippingLines = hasRefund && !IsPOSExchangeOrder(data) ? data.Refunds.SelectMany(x => x.RefundShippingLinesList)?.ToList() : null;

			MapFreight(bucket, impl, presented, data.TotalRefundedShippingSet?.MoneyToUse?.Amount ?? decimal.Zero);

			//ShippingSettings
			impl.ShippingSettings = new ShippingSettings();
			PXCache cache = base.Caches[typeof(BCShippingMappings)];

			var shippingLine = data.ShippingLine;
			bool hasMappingError = false;
			String zoneName = string.Empty;
			String shippingMethod = shippingLine?.Title?.Trim() ?? string.Empty;
			if (shippingLine != null)
			{
				//To do AC-339320: Should change from rest API to GraphQL when Shopify has a solution for getting the Shipping zones and methods
				StoreShippingZones = StoreShippingZones ?? await StoreDataProvider.GetShippingZones(cancellationToken);
				BCShippingMappings mappingValue = null;

				// for Delivery method Pickp Shipping address is not present in that case keep shippingzone as empty.
				if (data.ShippingAddress != null)
				{
					//Compare ShippingZones data to find ShippingMapping record first, and then search wtih ShippingLine data again if no record is found.
					ShippingZoneData shippingZone = StoreShippingZones.FirstOrDefault(storeShippingZone =>
						storeShippingZone.Countries?.Any(country => string.Equals(country.Code, data.ShippingAddress.CountryCode, StringComparison.OrdinalIgnoreCase)
							&& country.Provinces.Any(province => string.Equals(province.Code, data.ShippingAddress.ProvinceCode, StringComparison.OrdinalIgnoreCase))) == true)
					?? StoreShippingZones.FirstOrDefault(shippingZoneData => shippingZoneData.Countries?.Any(c => c.Code == "*") == true);
					zoneName = shippingZone != null ? shippingZone.Name?.Trim() : shippingLine.Code ?? string.Empty;
				}
				mappingValue = Helper.ShippingMethods().FirstOrDefault(m =>
						string.Equals(m.ShippingZone, zoneName, StringComparison.OrdinalIgnoreCase)
						&& string.Equals(m.ShippingMethod, shippingMethod, StringComparison.OrdinalIgnoreCase));
				if (mappingValue != null)
				{
					if (mappingValue.Active == true && mappingValue.CarrierID == null)
					{
						hasMappingError = true;
					}
					else if (mappingValue.Active == true && mappingValue.CarrierID != null)
					{
						impl.ShipVia = impl.ShippingSettings.ShipVia = mappingValue.CarrierID.ValueField();
						impl.ShippingSettings.ShippingZone = mappingValue.ZoneID.ValueField();
						impl.ShippingSettings.ShippingTerms = mappingValue.ShipTermsID.ValueField();
					}
				}
				else
				{
					hasMappingError = true;
					BCShippingMappings inserted = new BCShippingMappings() { BindingID = Operation.Binding, ShippingZone = zoneName, ShippingMethod = shippingMethod, Active = true };
					cache.Insert(inserted);
				}
			}

			if (cache.Inserted.Count() > 0)
				cache.Persist(PXDBOperation.Insert);
			if (hasMappingError)
			{
				throw new PXException(BCMessages.OrderShippingMappingIsMissing, zoneName, shippingMethod);
			}

			#endregion

			#region Ship-To Address && Contact

			if (data.ShippingAddress != null)
			{
				impl.ShipToAddress = new()
				{
					AddressLine1 = (data.ShippingAddress.Address1 ?? string.Empty).ValueField(),
					AddressLine2 = (data.ShippingAddress.Address2 ?? string.Empty).ValueField(),
					City = data.ShippingAddress.City.ValueField(),
					Country = data.ShippingAddress.CountryCode.ValueField(),
					State = data.ShippingAddress.CountryCode is not null && !string.IsNullOrEmpty(data.ShippingAddress.ProvinceCode)
								? Helper.SearchStateID(data.ShippingAddress.CountryCode, data.ShippingAddress.Province, data.ShippingAddress.ProvinceCode)?.ValueField()
								: string.Empty.ValueField(),
					PostalCode = data.ShippingAddress.Zip?.ToUpperInvariant()?.ValueField()
				};

				impl.ShipToContact = new()
				{
					Phone1 = data.ShippingAddress.Phone.ValueField(),
					Email = data.Email.ValueField(),
					Attention = data.ShippingAddress.Name.ValueField(),
					BusinessName = data.ShippingAddress.Company.ValueField()
				};

				impl.ShipToAddressOverride = true.ValueField();
				impl.ShipToContactOverride = true.ValueField();
				if (customer.BAccountID != GetBindingExt<BCBindingExt>()?.GuestCustomerID)
				{
					address = shippingResult?.GetItem<PX.Objects.CR.Address>();
					if (address != null && CompareAddress(impl.ShipToAddress, address))
						impl.ShipToAddressOverride = false.ValueField();

					contact = shippingResult?.GetItem<PX.Objects.CR.Contact>();
					location = shippingResult?.GetItem<PX.Objects.CR.Location>();
					if (contact != null && CompareContact(impl.ShipToContact, contact, location))
						impl.ShipToContactOverride = false.ValueField();
				}

			}
			else
			{
				impl.ShipToAddress = new()
				{
					AddressLine1 = string.Empty.ValueField(),
					AddressLine2 = string.Empty.ValueField(),
					City = string.Empty.ValueField(),
					State = string.Empty.ValueField(),
					PostalCode = string.Empty.ValueField(),
					Country = (data.Customer?.DefaultAddress?.CountryCode ?? data.Customer?.Addresses?.FirstOrDefault()?.CountryCode ?? address?.CountryID)?.ValueField()
				};

				impl.ShipToContact = new()
				{
					Phone1 = string.Empty.ValueField(),
					Email = string.Empty.ValueField(),
					Attention = string.Empty.ValueField(),
					BusinessName = string.Empty.ValueField()
				};

				impl.ShipToAddressOverride = true.ValueField();
				impl.ShipToContactOverride = true.ValueField();
			}
			#endregion

			#region	Bill-To Address && Contact

			impl.BillToAddress = new Core.API.Address();
			impl.BillToContact = new DocContact();
			if (data.BillingAddress == null && data.ShippingAddress != null)
			{
				impl.BillToAddress.AddressLine1 = impl.ShipToAddress.AddressLine1;
				impl.BillToAddress.AddressLine2 = impl.ShipToAddress.AddressLine2;
				impl.BillToAddress.City = impl.ShipToAddress.City;
				impl.BillToAddress.Country = impl.ShipToAddress.Country;
				impl.BillToAddress.State = impl.ShipToAddress.State;
				impl.BillToAddress.PostalCode = impl.ShipToAddress.PostalCode;

				impl.BillToContact.Phone1 = impl.ShipToContact.Phone1;
				impl.BillToContact.Email = impl.ShipToContact.Email;
				impl.BillToContact.BusinessName = impl.ShipToContact.BusinessName;
				impl.BillToContact.Attention = impl.ShipToContact.Attention;
			}
			else if (data.BillingAddress != null)
			{
				impl.BillToAddress.AddressLine1 = (data.BillingAddress.Address1 ?? string.Empty).ValueField();
				impl.BillToAddress.AddressLine2 = (data.BillingAddress.Address2 ?? string.Empty).ValueField();
				impl.BillToAddress.City = data.BillingAddress.City.ValueField();
				impl.BillToAddress.Country = data.BillingAddress.CountryCode.ValueField();
				if (!string.IsNullOrEmpty(data.BillingAddress.ProvinceCode) && data.BillingAddress.ProvinceCode.Equals(data.ShippingAddress?.ProvinceCode))
				{
					impl.BillToAddress.State = impl.ShipToAddress.State;
				}
				else if (impl.BillToAddress.Country?.Value != null && !string.IsNullOrEmpty(data.BillingAddress.ProvinceCode))
				{
					impl.BillToAddress.State = Helper.SearchStateID(impl.BillToAddress.Country?.Value, data.BillingAddress.Province, data.BillingAddress.ProvinceCode)?.ValueField();
				}
				else
					impl.BillToAddress.State = string.Empty.ValueField();
				impl.BillToAddress.PostalCode = data.BillingAddress.Zip?.ToUpperInvariant()?.ValueField();

				impl.BillToContact.Phone1 = data.BillingAddress.Phone.ValueField();
				impl.BillToContact.Email = data.Email.ValueField();
				impl.BillToContact.BusinessName = data.BillingAddress.Company.ValueField();
				impl.BillToContact.Attention = data.BillingAddress.Name.ValueField();
			}
			else if (data.BillingAddress == null && data.Customer?.DefaultAddress != null)
			{
				impl.BillToAddress.AddressLine1 = (data.Customer?.DefaultAddress.Address1 ?? string.Empty).ValueField();
				impl.BillToAddress.AddressLine2 = (data.Customer?.DefaultAddress.Address2 ?? string.Empty).ValueField();
				impl.BillToAddress.City = data.Customer?.DefaultAddress.City.ValueField();
				impl.BillToAddress.Country = data.Customer?.DefaultAddress.CountryCode.ValueField();
				if (!string.IsNullOrEmpty(data.Customer.DefaultAddress.ProvinceCode) && data.Customer.DefaultAddress.ProvinceCode.Equals(data.ShippingAddress?.ProvinceCode))
				{
					impl.BillToAddress.State = impl.ShipToAddress.State;
				}
				if (impl.BillToAddress.Country?.Value != null && !string.IsNullOrEmpty(data.Customer?.DefaultAddress.ProvinceCode))
				{
					impl.BillToAddress.State = Helper.SearchStateID(impl.BillToAddress.Country?.Value, data.Customer?.DefaultAddress.Province, data.Customer?.DefaultAddress.ProvinceCode)?.ValueField();
				}
				else
					impl.BillToAddress.State = string.Empty.ValueField();
				impl.BillToAddress.PostalCode = data.Customer?.DefaultAddress.Zip?.ToUpperInvariant()?.ValueField();

				impl.BillToContact.Phone1 = data.Customer?.DefaultAddress.Phone.ValueField();
				impl.BillToContact.Email = data.Email.ValueField();
				impl.BillToContact.BusinessName = data.Customer?.DefaultAddress.Company.ValueField();
				impl.BillToContact.Attention = data.Customer?.DefaultAddress.Name.ValueField();
			}
			impl.BillToContactOverride = true.ValueField();
			impl.BillToAddressOverride = true.ValueField();
			if (customer.BAccountID != GetBindingExt<BCBindingExt>()?.GuestCustomerID)
			{
				address = billingResult?.GetItem<PX.Objects.CR.Address>();
				if (address != null && CompareAddress(impl.BillToAddress, address))
					impl.BillToAddressOverride = false.ValueField();

				contact = billingResult?.GetItem<PX.Objects.CR.Contact>();
				if (contact != null && CompareContact(impl.BillToContact, contact))
					impl.BillToContactOverride = false.ValueField();
			}
			#endregion

			#region Products
			impl.Details = [];
			decimal? totalDiscount = decimal.Zero;

			foreach (var orderItem in data.LineItemsList)
			{
				//The new exhcnage item should be added to the MO order instead of the original order
				if (IsPOSExchangeNewItem(data, orderItem.GetNumericId()))
					continue;

				decimal? quantity = orderItem.Quantity;
				decimal? unitPrice = orderItem.OriginalUnitPriceSet.MoneyToUse.Amount;
				//Check refund data whether have this orderItem data
				List<OrderRefundLineItemGQL> matchedRefundItems = refundItems?.Where(x => x.LineItem.GetNumericId() == orderItem.GetNumericId()).ToList() ?? [];
				decimal? refundSubtotal = decimal.Zero;
				decimal? refundQuantity = decimal.Zero;

				if (matchedRefundItems.CheckedAny())
				{
					//Should not change the original order quantity if RestockType is Return or NoRestock(We cannot support Unfulfilled item that set to NoRestock) because it's from fulfilled item, we should create RC order instead
					refundQuantity = matchedRefundItems.Where(x => x.RestockType == OrderRefundRestockTypeGQL.Cancel).Sum(x => x.Quantity);

					//If Admin modifies the item quantity and then changes back to original quantity, Shopify will keep the total quantity and use it to do the calculation in the item;
					//and add a new record to the refund item to keep the same amount. So we have to use this data to re-calculate the tax and discount if they applied.
					quantity = orderItem.Quantity - refundQuantity;
					refundSubtotal = matchedRefundItems.Sum(x => x.SubtotalSet.MoneyToUse.Amount);
				}

				decimal? subTotal = unitPrice * quantity;
				decimal? itemDiscount = CalculateItemDiscount(orderItem, matchedRefundItems, refundSubtotal);
				totalDiscount += (quantity != decimal.Zero) ? itemDiscount : decimal.Zero;

				//Sometimes Shopify API returns a product and variants with SKU, but without SKU for a line item, what causes an improper mapping. This is NOT expected of Shopify.
				//As a fix for the connector, we added the following condition to fetch the product in case SKU is empty. However, it is possible that one orderItem doesn't exist
				//externally ("Tip" as example), so we have to bypass here and try to get from the helper.
				if (string.IsNullOrEmpty(orderItem.Sku) && orderItem.VariantId is not null && !orderItem.IsGiftCard)
				{
					orderItem.Sku = string.IsNullOrEmpty(orderItem.Variant?.Sku)
						? (await OrderDataGQLProvider.GetSingleNodeByIdAsync<ProductVariantGQL>(orderItem.VariantId))?.Sku
						: orderItem.Variant.Sku;
				}

				SearchInventoryItemOption searchInventoryItemOption = new()
				{
					ExternProductId = orderItem.ProductId,
					ExternVariantId = orderItem.VariantId,
					ExternSku = orderItem.Sku,
					ExternName = orderItem.Name,
					IsGiftCard = orderItem.IsGiftCard
				};
				SearchInventoryItemResult inventoryItemResult = Helper.GetInventoryCDByExternID(searchInventoryItemOption);

				if (inventoryItemResult.IsTemplateItem == true)
					throw new PXException(BCMessages.CannotApplyTemplateItemToOrder, orderItem.Sku, binding.BindingName, orderItem.Sku);

				decimal? detailUnitPrice = unitPrice;
				HandleNegativePriceItem(data, orderItem, inventoryItemResult.IsStockItem, inventoryItemResult.NonStockShip, ref detailUnitPrice, ref quantity, ref subTotal);
				(string warehouseCD, string locationCD) = GetWarehouseLocationMappingForImport(orderItem.LocationId?.ConvertGidToId());

				SalesOrderDetail detail = new()
				{
					DiscountAmount = bindingExt?.PostDiscounts == BCPostDiscountAttribute.LineDiscount
						? itemDiscount.ValueField()
						: decimal.Zero.ValueField(),
					Branch = impl.FinancialSettings.Branch,
					InventoryID = inventoryItemResult.InventoryCD.ValueField(),
					OrderQty = quantity.ValueField(),
					UOM = inventoryItemResult.UOM.ValueField(),
					UnitPrice = detailUnitPrice.ValueField(),
					LineDescription = orderItem.Name.ValueField(),
					ExtendedPrice = subTotal.ValueField(),
					ManualPrice = true.ValueField(),
					ExternalRef = orderItem.GetNumericId().ValueField(),
					AlternateID = inventoryItemResult.AlternateID?.ValueField(),
					WarehouseID = warehouseCD?.ValueField(),
					Location = locationCD?.ValueField(),
				};

				//Check for existing
				DetailInfo matchedDetail = existing?.Details?.FirstOrDefault(d => d.EntityType == BCEntitiesAttribute.OrderLine && orderItem.GetNumericId() == d.ExternID);
				if (matchedDetail != null) detail.Id = matchedDetail.LocalID; //Search by Details

				if (presented?.Details != null && presented.Details.Any()) //Serach by Existing line
				{
					SalesOrderDetail matchedLine = presented?.Details?.FirstOrDefault(x =>
						(x.ExternalRef?.Value != null && x.ExternalRef?.Value == orderItem.GetNumericId()));
					if (matchedLine == null)
					{
						//if there is no ExternalRef data, try to find the item by InventoryID, but if there are more than 1 item with the same InventoryID, we cannot match the correct one, in this case we should skip matching.
						var matchedItemsList = presented?.Details?.Where(x => x.InventoryID?.Value?.Trim() == detail?.InventoryID?.Value?.Trim() && (detail?.UOM == null || detail?.UOM.Value == x.UOM?.Value)).ToList();
						if (matchedItemsList.Count == 1)
							matchedLine = matchedItemsList.First();
					}

					if (matchedLine != null && !impl.Details.Any(i => i.Id == matchedLine.Id))
					{
						detail.Id = matchedLine.Id;
						//If order quantity changed because of fulfilled item, we should keep original quantity in SalesOrder because we have created a refund order for fulfilled item
						//Otherwise we should apply the changes to existing SalesOrder in AC
						int unfulfilledQuantity = Helper.CalculateRemainingUnfufilledQuantity(data.FulfillmentOrdersList, orderItem.Id);
						bool hasDifferentFulfilledQty = (quantity - unfulfilledQuantity) != matchedLine.QtyOnShipments.Value;
						//If order doesn't have any no-restock refund, we don't need to change the item qty.
						bool hasNoRestockRefund = matchedRefundItems?.Any(x => x.RestockType == OrderRefundRestockTypeGQL.NoRestock) == true;
						if (hasDifferentFulfilledQty && hasNoRestockRefund)
						{
							//Fulfillable Qty (eStore) > Open Qty(ERP) => Raise an error
							if (unfulfilledQuantity > matchedLine.OpenQty.Value)
								throw new PXException(BCMessages.OrderFulfillableQtyNotMatch);

							decimal? newQty = unfulfilledQuantity + matchedLine.QtyOnShipments.Value;

							detail.OrderQty = newQty.ValueField();
							detail.ExtendedPrice = (unitPrice * newQty).ValueField();
						}
					}
				}

				if (detail.Id == null && inventoryItemResult.ItemStatus.IsIn(BCINItemStatus.Inactive, BCINItemStatus.NoSales, BCINItemStatus.ToDelete))
					throw new PXException(BCMessages.InvalidItemStatus, inventoryItemResult.InventoryCD, BCINItemStatus.Convert(inventoryItemResult.ItemStatus));

				impl.Details.Add(detail);
			}
			#endregion

			#region Add RefundItem Line

			foreach (var oneRefund in data.Refunds ?? [])
			{
				//Should ignore order adjustment if there is no transaction in the refund.
				//If there is no Refund Transaction it means the payment is not captured. So shouldn't import the Order Adjustment. Otherwise, it would be treated as double refund.
				//Should ignore order adjustment if it comes from the fulfilled items only, and import these adjustment in customer refund payment
				bool shouldSkipAdjustment = oneRefund.OrderAdjustmentsList.IsNullOrEmpty() || oneRefund.TransactionsList.IsNullOrEmpty() ||
					(oneRefund.RefundLineItemsList.CheckedAny() && oneRefund.RefundLineItemsList.All(x => x.RestockType != OrderRefundRestockTypeGQL.Cancel));
				if (shouldSkipAdjustment)
					continue;

				var adjustAmount = oneRefund.OrderAdjustmentsList.Sum(x => x.AmountSet.MoneyToUse.Amount) ?? decimal.Zero;
				if (adjustAmount == decimal.Zero) continue;

				//The admustAmount from Shopify data has  the +/- symbol already, we should keep the symbol when order adjustment imported into Acumatica
				var detail = InsertRefundAmountItem(adjustAmount, impl.FinancialSettings.Branch);
				detail.ExternalRef = oneRefund.GetNumericId().ValueField();
				//Put the refund adjustment reason to the Description.
				detail.LineDescription = oneRefund.OrderAdjustmentsList.FirstOrDefault().Reason.ValueField();

				if (presented?.Details.CheckedAny() == true)
				{
					presented.Details.FirstOrDefault(x => string.Equals(x.InventoryID.Value, detail.InventoryID.Value) && string.Equals(x.ExternalRef?.Value, detail.ExternalRef?.Value))
						?.Apply(e => detail.Id = e.Id);
				}
				impl.Details.Add(detail);
			}

			#endregion

			#region Taxes
			impl.TaxDetails = [];

			if (data.TaxLines.CheckedAny())
			{
				if (GetBindingExt<BCBindingExt>()?.TaxSynchronization == true)
				{
					impl.IsTaxValid = true.ValueField();
					var updatedOrderDetailIds = impl.Details.ToDictionary(orderDetail => orderDetail.ExternalRef.Value);
					Dictionary<string, List<string>> taxableAmountProcessedIds = new();
					foreach (OrderTaxLineGQL tax in data.TaxLines)
					{
						var order = bucket.Order.Extern;
						string countryCode = order.ShippingAddress?.CountryCode ?? order.BillingAddress?.CountryCode;
						string provinceCode = order.ShippingAddress?.ProvinceCode ?? order.BillingAddress?.ProvinceCode;

						if (countryCode == null && provinceCode == null)
						{
							var firstFulfillmentOrder = order.FulfillmentOrdersList?.FirstOrDefault();
							countryCode = firstFulfillmentOrder?.AssignedLocation?.CountryCode;
							provinceCode = firstFulfillmentOrder?.AssignedLocation?.Province;
						}

						TaxNameSubstitutionFilter filter = new()
						{
							CountryCode = countryCode,
							ProvinceCode = provinceCode,
							TaxID = tax.Title,
							TaxRate = tax.Rate ?? decimal.Zero,
							TaxSubstitutionListID = bindingExt.TaxSubstitutionListID
						};
						bool isTaxNameSubstitutionValueFound = Helper.TryGetSubstituteTaxName(filter, out string taxName);

						if (string.IsNullOrWhiteSpace(taxName))
							throw new PXException(BCObjectsMessages.TaxNameDoesntExist);

						IEnumerable<OrderLineItemGQL> lineItemsWithTax = updatedOrderDetailIds.Any()
							? data.LineItemsList.Where(x => updatedOrderDetailIds.ContainsKey(x.GetNumericId()))
							: data.LineItemsList.Where(x => !IsPOSExchangeNewItem(data, x.GetNumericId()));
						LineItemsWithCurrentTaxGQL lineItemsWithCurrentTax = new(lineItemsWithTax, tax);
						decimal? taxable = decimal.Zero;

						foreach (OrderLineItemGQL lineItemWithTax in lineItemsWithCurrentTax.LineItemWithTaxes)
						{
							// This condition is used to accommodate Shopify and ERP divergences.
							// Such as refunded items that still appears as accountable quantity in Shopify.
							int? quantity = updatedOrderDetailIds.Any()
								? (int)updatedOrderDetailIds[lineItemWithTax.GetNumericId()].OrderQty.Value
								: lineItemWithTax.Quantity;

							if (quantity is > 0)
							{
								decimal price = lineItemWithTax.OriginalUnitPriceSet.MoneyToUse.Amount ?? decimal.Zero;
								decimal discountAllocationsTotal = lineItemWithTax.DiscountAllocations?
									.Sum(discountAllocation => discountAllocation.AllocatedAmountSet.MoneyToUse.Amount) ?? decimal.Zero;
								taxable += price * quantity - discountAllocationsTotal;
							}
						}

						ShippingItemsWithTax shippingItemsWithTax = new(order.ShippingLinesList, tax);
						ShippingItemsWithTax refundShippingItemsWithTax = new(refundShippingLines, tax);
						taxable += shippingItemsWithTax.TotalDiscountedShippingPrice - refundShippingItemsWithTax.RefundShippingLineTaxableAmount;
						decimal? taxAmount = IsPOSExchangeOrder(data)
							? (lineItemsWithCurrentTax.GetTaxAmount + shippingItemsWithTax.TotalTaxAmount)
							: (tax.PriceSet.MoneyToUse.Amount - refundShippingItemsWithTax.RefundShippingLineTaxAmount);

						// if a tax rate is not received, we need to calculate it
						bool needToCalculateTaxRate = tax.Rate == decimal.Zero && taxAmount != decimal.Zero && taxable != decimal.Zero;
						if (needToCalculateTaxRate)
						{
							tax.Rate = taxAmount / taxable;
						}

						decimal? taxableExcludeRefundItems = taxable;

						if (cancelledOrder == false && refundItems.CheckedAny())
						{
							taxAmount = await Helper.RoundToStoreSetting((decimal)(taxableExcludeRefundItems * tax.Rate), null);
						}
						else if (cancelledOrder == true)
						{
							taxableExcludeRefundItems = decimal.Zero;
							taxAmount = decimal.Zero;
						}

						TaxDetail inserted = GetInsertedTaxDetail(
							Helper.GetSOOrderType(impl.OrderType.Value)?.DisableAutomaticTaxCalculation,
							impl.TaxDetails,
							tax.Rate,
							taxName,
							isTaxNameSubstitutionValueFound);

						//collect itemids that are already added in taxable amount for specific taxname
						List<string> itemIds = lineItemsWithTax.Select(x => x.Id).ToList();
						itemIds.AddRange(shippingItemsWithTax.ShippingLinesWithTaxes.Select(x=>x.Id.ConvertGidToId()));

						if (inserted == null)
						{
							impl.TaxDetails.Add(new TaxDetail()
							{
								TaxID = taxName.ValueField(),
								TaxAmount = taxAmount.ValueField(),
								TaxRate = (tax.RatePercentage).ValueField(),
								TaxableAmount = taxableExcludeRefundItems.ValueField()
							});

							taxableAmountProcessedIds[taxName] = itemIds;
						}
						else if (inserted.TaxAmount != null && taxable == taxableExcludeRefundItems)
						{
							inserted.TaxAmount.Value += taxAmount;
							if (!itemIds.All(x => taxableAmountProcessedIds[taxName].Contains(x)))// if item amount not added to taxable then add
							{
								inserted.TaxableAmount.Value += taxableExcludeRefundItems;
								taxableAmountProcessedIds[taxName].AddRange(itemIds);
							}
						}
					}
				}
			}

			//Check for tax Ids with more than 30 characters
			String[] tooLongTaxIDs = ((impl.TaxDetails ?? new List<TaxDetail>()).Select(x => x.TaxID?.Value).Where(x => (x?.Length ?? 0) > PX.Objects.TX.Tax.taxID.Length).ToArray());
			if (tooLongTaxIDs != null && tooLongTaxIDs.Length > 0)
			{
				throw new PXException(BCObjectsMessages.CannotFindSaveTaxIDs, string.Join(",", tooLongTaxIDs), PX.Objects.TX.Tax.taxID.Length, bindingExt.TaxSubstitutionListID);
			}

			bool isAutomaticTax = bindingExt.TaxSynchronization == true && bindingExt.DefaultTaxZoneID != null && bindingExt.UseAsPrimaryTaxZone == true;
			if (isAutomaticTax)
			{
				impl.FinancialSettings.OverrideTaxZone = presented?.FinancialSettings?.OverrideTaxZone ?? true.ValueField();
				impl.FinancialSettings.CustomerTaxZone = presented?.FinancialSettings?.CustomerTaxZone ?? GetBindingExt<BCBindingExt>()?.DefaultTaxZoneID.ValueField();
			}
			//Calculate tax mode
			impl.TaxCalcMode = data.TaxesIncluded == true ? PX.Objects.TX.TaxCalculationMode.Gross.ValueField() : PX.Objects.TX.TaxCalculationMode.Net.ValueField();

			#endregion

			#region Discounts

			impl.DisableAutomaticDiscountUpdate = true.ValueField();
			impl.DiscountDetails = [];
			if (data.DiscountApplicationsList.CheckedAny())
			{
				List<SalesOrdersDiscountDetails> tmpDiscountDetails = [];
				SalesOrdersDiscountDetails itemDiscountDetail = null;
				List<DiscountAllocationGQL> totalItemDiscounts = data.LineItemsList
					.Where(x => !IsPOSExchangeNewItem(data, x.GetNumericId()))
					.SelectMany(x => x.DiscountAllocations)
					.ToList();

				bool hasRefundItemWithDiscount = HasDiscountsApplied(refundItems, data.LineItemsList);

				//If there is a shipping discount, it has been applied to the Freight fee calculation above.
				for (int i = 0; i < data.DiscountApplicationsList.Count(); i++)
				{
					DiscountApplicationGQL discountItem = data.DiscountApplicationsList[i];
					SalesOrdersDiscountDetails detail = new()
					{
						Type = PX.Objects.Common.Discount.DiscountType.ExternalDocument.ValueField(),
						ExternalDiscountCode = string.IsNullOrEmpty(discountItem.Code)
							? (discountItem.Title ?? discountItem.Description ?? string.Empty).ValueField()
							: discountItem.Code.ValueField(),
					};
					detail.Description = (discountItem.Description ?? detail.ExternalDiscountCode.Value).ValueField();

					if (discountItem.TargetType == DiscountTargetTypeGQL.ShippingLine)
					{
						detail.Description = ShopifyMessages.DiscountAppliedToShippingItem.ValueField();
						detail.DiscountAmount = decimal.Zero.ValueField();
						tmpDiscountDetails.Add(detail);
					}
					else
					{
						var matchedDiscounts = totalItemDiscounts.Where(x => x.DiscountApplication.Index == i);
						if (bindingExt?.PostDiscounts == BCPostDiscountAttribute.DocumentDiscount)
						{
							detail.DiscountAmount = cancelledOrder ? decimal.Zero.ValueField() : matchedDiscounts
								.Sum(x => x.AllocatedAmountSet.MoneyToUse.Amount).ValueField();
						}
						else
						{
							detail.Description = ShopifyMessages.DiscountAppliedToLineItem.ValueField();
							detail.DiscountAmount = decimal.Zero.ValueField();
						}

						//If the refund items have discount, we cannot get the accurate discount amount, we have to combine all discounts to the order level.
						if (cancelledOrder == false
							&& hasRefundItemWithDiscount
							&& bindingExt.PostDiscounts == BCPostDiscountAttribute.DocumentDiscount)
						{
							itemDiscountDetail = detail;
							itemDiscountDetail.ExternalDiscountCode = ShopifyMessages.RefundDiscount.ValueField();
							itemDiscountDetail.DiscountAmount = totalDiscount.ValueField();
							break;
						}
						else
						{
							tmpDiscountDetails.Add(detail);
						}
					}
				}
				// extra step to make sure all discounts are grouped by discount code before adding them to impl.DiscountDetails
				// as there are cases where SP sends multiple entries for a same discount code in the discount_applications field
				foreach (SalesOrdersDiscountDetails discountDetail in tmpDiscountDetails)
				{
					// unlike in BC, in SP discount can be differentiated using Description where the original code will be stored
					// so we will group discounts based on the original codes
					SalesOrdersDiscountDetails matchingDiscount = impl.DiscountDetails
						.FirstOrDefault(x => x.ExternalDiscountCode.Value == discountDetail.ExternalDiscountCode.Value);
					if (matchingDiscount is null)
						impl.DiscountDetails.Add(discountDetail);
					else
						matchingDiscount.DiscountAmount.Value += discountDetail.DiscountAmount.Value;
				}

				if (itemDiscountDetail != null)
				{
					impl.DiscountDetails.Add(itemDiscountDetail);
				}
			}

			#endregion

			#region Payment
			//skip creation of payments if there are refunds as Applied to order amount will be greater than order total
			// Also skip payment creation with order if tax synchronization is false because even if taxes are not sent from connector they may or may not
			// be recalculated by ERP based on taxzone is external or not. Thus resulting in incorrect amount applied to the order(eg if tax is recalculated applied to order amount
			// would be less than order total).
			bool shouldCreatePaymentWithSalesOrder = existing == null
				&& GetEntity(BCEntitiesAttribute.Payment)?.IsActive == true
				&& !PaymentProcessor.ImportMappings.Select().Any()
				&& data.FinancialStatus.IsNotIn(OrderFinancialStatusGQL.PartiallyRefunded, OrderFinancialStatusGQL.Refunded)
				&& bindingExt.TaxSynchronization == true
				&& !bucket.Payments.Any(x => Helper.ShouldCalculateReciprocalRate(x.Extern.AmountSet, branch.BaseCuryID)); //Because Reciprocal Rate doesn't exist in SalesOrderPayment.

			if (shouldCreatePaymentWithSalesOrder)
			{
				impl.Payments = new List<SalesOrderPayment>();
				decimal? totalOrderAmount = data.CurrentTotalPriceSet.MoneyToUse.Amount;
				decimal? totalAmountAppliedToOrder = decimal.Zero;

				foreach (MappedPayment payment in bucket.Payments)
				{
					if (!payment.IsNew)
						continue;

					OrderTransactionGQL dataPayment = payment.Extern;
					// skip if payment is Shopify payment because fees can only be handled properly in payment processor
					if (dataPayment.Gateway == ShopifyConstants.ShopifyPayments)
						continue;

					BCPaymentMethods methodMapping = Helper
						.GetPaymentMethodMapping(
						dataPayment.Gateway.ReplaceEmptyString(BCConstants.NoneGateway),
						operationCurrency,
						out string cashAccount);

					if (methodMapping.ReleasePayments ?? false)
						continue; //don't save payment with the order if the require release.

					//Payment
					SalesOrderPayment implPayment = new()
					{
						ExternalID = payment.ExternID,
						DocType = PX.Objects.AR.Messages.Prepayment.ValueField(),
						Currency = operationCurrency.ValueField(),
						PaymentAmount = dataPayment.AmountSet.MoneyToUse.Amount.ValueField(),
						PaymentMethod = methodMapping?.PaymentMethodID.ValueField(),
						CashAccount = cashAccount?.Trim()?.ValueField(),
						ExternalRef = dataPayment.GetNumericId().ValueField(),
						PaymentRef = Helper.ParseTransactionNumber(dataPayment, out bool isCreditCardTran).ValueField(),
						Hold = false.ValueField()
					};

					var appDate = dataPayment.DateCreatedAt.ToDate(false, PXTimeZoneInfo.FindSystemTimeZoneById(GetBindingExt<BCBindingExt>()?.OrderTimeZone));
					if (appDate.HasValue)
						implPayment.ApplicationDate = (new DateTime(appDate.Value.Date.Ticks)).ValueField();

					if (totalAmountAppliedToOrder >= totalOrderAmount)
						implPayment.AppliedToOrder = decimal.Zero.ValueField();
					else
					{
						decimal paymentAmount = dataPayment.AmountSet.MoneyToUse.Amount.Value;
						var toApply = paymentAmount > (totalOrderAmount - totalAmountAppliedToOrder) ? totalOrderAmount - totalAmountAppliedToOrder : paymentAmount;
						totalAmountAppliedToOrder += toApply;
						implPayment.AppliedToOrder = toApply.ValueField();
					}

					PX.Objects.AR.ARRegister existingPayment = PXSelect<PX.Objects.AR.ARRegister,
						Where<PX.Objects.AR.ARRegister.externalRef, Equal<Required<PX.Objects.AR.ARRegister.externalRef>>>>.Select(this, implPayment.ExternalRef.Value);
					if (existingPayment != null)
						continue; //skip if payment with same ref nbr exists already.

					string lastStatus = data.Transactions.LastOrDefault(x => x.ParentId == data.Id && x.Status == OrderTransactionStatusGQL.Success)?.Status ?? dataPayment.Status;
					var paymentDesc = PXMessages.LocalizeFormat(ShopifyMessages.PaymentDescription,
						binding.BindingName,
						bucket.Order?.Extern?.Name,
						dataPayment.Kind.Capitalize(),
						lastStatus,
						Helper.GetGatewayDescription(dataPayment));
					implPayment.Description = paymentDesc.ValueField();

					//Credit Card:
					if (methodMapping?.ProcessingCenterID != null && isCreditCardTran)
					{
						implPayment.NewCard = true.ValueField();
						implPayment.SaveCard = false.ValueField();
						implPayment.ProcessingCenterID = methodMapping?.ProcessingCenterID?.ValueField();

						SalesOrderCreditCardTransactionDetail creditCardDetail = new()
						{
							TranNbr = implPayment.PaymentRef
						};

						if (appDate != null && appDate.HasValue)
							creditCardDetail.TranDate = implPayment.ApplicationDate;

						creditCardDetail.TranType = Helper.GetTransactionType(dataPayment.LastKind);
						implPayment.CreditCardTransactionInfo = [creditCardDetail];
					}

					impl.Payments.Add(implPayment);
				}
			}
			#endregion

			#region Order Risks

			impl.OrderRisks = [];
			impl.MaxRiskScore = new DecimalValue() { Value = null };
			obj.Local.OrderRisks?.AddRange(presented?.OrderRisks == null ? []
				: presented.OrderRisks.Select(n => new OrderRisks() { Id = n.Id, Delete = true }));
			if (bindingExt.ImportOrderRisks == true && data.Risk is not null)
			{
				foreach (OrderRiskAssessmentGQL shopifyRisk in data.Risk.Assessments ?? [])
				{
					foreach (OrderRiskFactGQL fact in shopifyRisk.Facts ?? [])
					{
						impl.OrderRisks.Add(new()
						{
							Message = fact.Description.ValueField(),
							Recommendation = shopifyRisk.RiskLevel.ValueField(),
						});
					}
				}
				impl.MaxRiskScore = data.Risk.RiskScore.ValueField();
			}
			#endregion

			#region Adjust for Existing
			if (presented != null)
			{
				obj.Local.OrderType = presented.OrderType; //Keep the same order Type

				//remap entities if existing
				presented.DiscountDetails?.ForEach(e => obj.Local.DiscountDetails?.FirstOrDefault(n =>
					// if code has less than 15 characters then comparing the code itself is enough
					((n.ExternalDiscountCode?.Value != null && n.ExternalDiscountCode.Value.Length < 15 && n.ExternalDiscountCode.Value == e.ExternalDiscountCode.Value) ||
					// if code has 15 characters or more then also take into account discount's Description as it should contain the original code
					(n.ExternalDiscountCode?.Value != null && n.ExternalDiscountCode.Value.Length >= 15 && n.ExternalDiscountCode.Value.Contains(e.ExternalDiscountCode.Value) &&
					(e.Description.Value == string.Empty || n.Description.Value == e.Description.Value))) &&
					// as a preventive mesure, in case any scenario is missing, also make sure Id is null before mapping it
					n.Id == null)?.Apply(n => n.Id = e.Id));

				presented.Payments?.ForEach(e => obj.Local.Payments?.FirstOrDefault(n => n.PaymentRef.Value == e.PaymentRef.Value)?.Apply(n => n.Id = e.Id));

				//delete unnecessary entities
				obj.Local.Details?.AddRange(presented.Details == null ? Enumerable.Empty<SalesOrderDetail>()
					: presented.Details.Where(e => obj.Local.Details == null || (!string.IsNullOrEmpty(e.ExternalRef.Value) && !obj.Local.Details.Any(n => e.Id == n.Id))).Select(n => new SalesOrderDetail() { Id = n.Id, Delete = true }));

				obj.Local.DiscountDetails?.AddRange(presented.DiscountDetails == null ? Enumerable.Empty<SalesOrdersDiscountDetails>()
					: presented.DiscountDetails.Where(e => obj.Local.DiscountDetails == null || !obj.Local.DiscountDetails.Any(n => e.Id == n.Id)).Select(n => new SalesOrdersDiscountDetails() { Id = n.Id, Delete = true }));

				obj.Local.Payments?.AddRange(presented.Payments == null ? Enumerable.Empty<SalesOrderPayment>()
					: presented.Payments.Where(e => obj.Local.Payments == null || !obj.Local.Payments.Any(n => e.Id == n.Id)).Select(n => new SalesOrderPayment() { Id = n.Id, Delete = true }));
			}
			#endregion
		}

		/// <summary>
		/// Determines whether any discounts have been applied to the given refund items.
		/// </summary>
		/// <param name="refundItems">A collection of refund line items to check for discounts.</param>
		/// <param name="orderLineItemGQLs">A collection of order line items to match against the refund items.</param>
		/// <returns>
		/// <c>true</c> if any of the refund items have discounts applied; otherwise, <c>false</c>.
		/// </returns>
		protected bool HasDiscountsApplied(IEnumerable<OrderRefundLineItemGQL> refundItems, IEnumerable<OrderLineItemGQL> orderLineItemGQLs)
		{
			if (refundItems.IsNullOrEmpty() || orderLineItemGQLs.IsNullOrEmpty())
				return false;

			foreach (OrderRefundLineItemGQL refundItem in refundItems)
			{
				OrderLineItemGQL matchingOrderItem = orderLineItemGQLs.FirstOrDefault(orderItem =>
					orderItem.GetNumericId().Equals(refundItem.LineItemId));
				if (matchingOrderItem?.DiscountAllocations.Any() == true)
					return true;
			}

			return false;
		}

		/// <summary>
		/// Searches and retrieves payment terms.
		/// </summary>
		/// <returns>TermID or null</returns>
		public virtual StringValue GetPaymentTerms(string externalPaymentTerms, PX.Objects.AR.Customer customer)
		{
			string paymentTerm = Helper.GetSubstituteLocalByExtern(GetBindingExt<BCBindingExt>().PaymentTermsListID, externalPaymentTerms, string.Empty);
			if (string.IsNullOrEmpty(paymentTerm) == false)
				return paymentTerm.ValueField();

			Terms terms = Terms.PK.Find(this, externalPaymentTerms?.Trim());
			//We can't invalidate in null cases yet, because we have to wait the RemapBucketImport to support mapping.
			return string.IsNullOrEmpty(terms?.TermsID) ? customer?.TermsID?.ValueField() : terms.TermsID.ValueField();
		}

		/// <summary>
		/// Maps the freight (shipping) information and adjusting for any applicable shipping refund.
		/// </summary>
		/// <param name="bucket">The sales order bucket containing data related to the freight to be mapped.</param>
		/// <param name="impl">The implemented sales order to which the freight data will be applied.</param>
		/// <param name="presented">The presented sales order.</param>
		/// <param name="shippingRefundTotal">The total shipping refund amount to be applied to the freight data.</param>
		protected virtual void MapFreight(SPSalesOrderBucket bucket, SalesOrder impl, SalesOrder presented, decimal shippingRefundTotal)
		{
			OrderDataGQL data = bucket.Order.Extern;
			decimal calculatedFreight = data.CurrentShippingPriceSet.MoneyToUse.Amount ?? decimal.Zero;
			//for existing order in only open/backorder state freight is updated as below
			// unpaid order - update freight (added or removed)
			//paid order - update only if freight added or removed
			if ((presented != null && calculatedFreight != (presented.Totals.Freight.Value ?? decimal.Zero)
				&& data.FinancialStatus != OrderFinancialStatusGQL.Pending)
				|| data.FinancialStatus == OrderFinancialStatusGQL.Pending || presented == null || data.Edited == false)
			{
				impl.Totals.Freight = calculatedFreight.ValueField();
			}
		}

		/// <summary>
		/// Returns the customerOrder field value with PONumber in case of B2B and with the order name when not B2B
		/// </summary>
		/// <param name="orderData">External Order Entity</param>
		/// <param name="salesOrder">ERP Order Entity</param>
		public virtual StringValue GetCustomerOrderForImport(OrderDataGQL orderData, SalesOrder salesOrder)
		{
			if (orderData.PurchasingEntity?.Company is null)
				return orderData.Name.ValueField();

			return orderData.PONumber.ValueField(createValueObjIfNull: true);
		}

		/// <summary>
		/// Calculates the item discount for the given item, considering their refund discounts.
		/// </summary>
		/// <param name="orderItem"></param>
		/// <param name="matchedRefundItems">All the Refund items associated with orderItem</param>
		/// <param name="refundSubtotal"></param>
		/// <returns>The calculated discount amount for the given item.</returns>
		public virtual decimal CalculateItemDiscount(OrderLineItemGQL orderItem, List<OrderRefundLineItemGQL> matchedRefundItems, decimal? refundSubtotal = null)
		{
			decimal itemDiscount = orderItem.DiscountAllocations?.Sum(discount => discount.AllocatedAmountSet?.MoneyToUse?.Amount ?? decimal.Zero)
				?? decimal.Zero;
			if (itemDiscount <= decimal.Zero) return decimal.Zero;

			refundSubtotal ??= matchedRefundItems.Sum(x => x.SubtotalSet.MoneyToUse.Amount);

			if (refundSubtotal != decimal.Zero)
			{
				/* Discount allocations shows the initial discount for the product, then it doesn't consider refunds.
				 * We have different behaviors between Acumatica and Shopify when there is restock_Type return:
				 * While Acumatica do the adjustment using a RC Order and keep the quantity in original order, Shopify does the adjustment directly in the order.
				 * So, they disregard the value and we don't. As consequence we have to adjust this by removing cancel type discounts.*/
				decimal refundItemDiscounts = matchedRefundItems?
					.Where(refundedLineItem => refundedLineItem?.RestockType == OrderRefundRestockTypeGQL.Cancel)?
					.Sum(CalculateRefundItemDiscount) ?? decimal.Zero;
				itemDiscount -= refundItemDiscounts;
			}

			return itemDiscount;
		}

		/// <summary>
		/// When the connector imports SO that has line item with price is less than 0 and quantity is greater than 0, the following logic should be applied:
		/// 1. If order item is not a Non-stock item, or it's a Non-stock item but "Require Shipment" is checked, throw error message
		/// 2. If order total is less than 0, throw error message
		/// 3. Otherwise should convert SO line item with the Quantity to negative value, Ext.Price to Positive value.
		/// </summary>
		protected virtual void HandleNegativePriceItem(OrderDataGQL data, OrderLineItemGQL orderItem, bool? stkItem, bool? nonStockShip, ref decimal? unitPrice, ref decimal? quantity, ref decimal? subTotal)
		{
			if (unitPrice >= decimal.Zero || quantity <= decimal.Zero)
				return;

			if (stkItem != false || nonStockShip == true)
				throw new PXException(BCMessages.NegativePriceOrderWithNotMatchItem, data?.GetNumericId(), orderItem?.GetNumericId());
			else if (data?.TotalPriceSet.MoneyToUse.Amount < decimal.Zero)
				throw new PXException(BCMessages.NegativePriceOrder, data?.GetNumericId());

			quantity = -quantity;
			unitPrice = -unitPrice;

			if (subTotal > decimal.Zero)
				subTotal = -subTotal;
		}

		/// <summary>
		/// Compares the properties of a mapped address with an existing address to determine if they are equivalent.
		/// </summary>
		/// <param name="mappedAddress">The mapped address to be compared.</param>
		/// <param name="address">The address to compare against.</param>
		/// <returns>True if all properties of the addresses match; otherwise, false.</returns>
		protected bool CompareAddress(Core.API.Address mappedAddress, PX.Objects.CR.Address address)
		{
			return Compare(mappedAddress.City?.Value, address.City)
				&& Compare(mappedAddress.Country?.Value, address.CountryID)
				&& Compare(mappedAddress.State?.Value, address.State)
				&& Compare(mappedAddress.AddressLine1?.Value, address.AddressLine1)
				&& Compare(mappedAddress.AddressLine2?.Value, address.AddressLine2)
				&& Compare(mappedAddress.PostalCode?.Value, address.PostalCode);
		}

		/// <summary>
		/// Compares the properties of a mapped contact with an existing contact or location to determine if they are equivalent.
		/// </summary>
		/// <param name="mappedContact">The mapped contact to be compared.</param>
		/// <param name="contact">The contact to compare against.</param>
		/// <param name="location">An optional location object to compare against in case the contact's business name matches the location's description.</param>
		/// <returns>True if all properties of the contact match; otherwise, false.</returns>
		protected bool CompareContact(DocContact mappedContact, PX.Objects.CR.Contact contact, PX.Objects.CR.Location location = null)
		{
			return (Compare(mappedContact.BusinessName?.Value, contact.FullName) || Compare(mappedContact.BusinessName?.Value, location?.Descr))
				&& Compare(mappedContact.Attention?.Value, contact.Attention)
				&& Compare(mappedContact.Email?.Value, contact.EMail)
				&& Compare(mappedContact.Phone1?.Value, contact.Phone1);
		}

		/// <summary>
		/// Compares two strings for equality, ignoring case and trimming any leading or trailing whitespace.
		/// </summary>
		/// <param name="value1">The first string to compare.</param>
		/// <param name="value2">The second string to compare.</param>
		/// <returns>True if the strings are equal (case-insensitive and after trimming); otherwise, false.</returns>
		protected bool Compare(string value1, string value2)
		{
			return string.Equals(value1?.Trim() ?? string.Empty, value2?.Trim() ?? string.Empty, StringComparison.OrdinalIgnoreCase);
		}

		/// <summary>
		/// Calculates the reciprocal exchange rate between the external order currency and the ERP branch currency.
		/// </summary>
		/// <param name="branchCurrency">The currency used in the ERP system.</param>
		/// <param name="data">The external order containing amounts in two currencies.</param>
		/// <param name="existingSalesOrder">The existing sales order, used to check payment update eligibility.</param>
		/// <returns>
		/// The calculated exchange rate if applicable; otherwise, <c>null</c>.
		/// </returns>
		public virtual decimal? GetSalesOrderReciprocalRate(string branchCurrency, OrderDataGQL data, SalesOrder existingSalesOrder)
		{
			if (!Helper.ShouldCalculateReciprocalRate(data, branchCurrency))
				return null;

			IEnumerable<OrderTransactionGQL> transactionWithoutParent = data.Transactions?
				.Where(transaction => transaction.Status == OrderTransactionStatusGQL.Success && transaction.ParentId.IsNullOrEmpty())
				?? [];
			bool hasOnlyOneAuthorizedTransaction = transactionWithoutParent?.Count() == 1
				&& transactionWithoutParent.First().LastKind == OrderTransactionTypeGQL.Authorization;
			bool onlyUsesShopifyPayments = transactionWithoutParent
				.All(transaction => transaction.Gateway == ShopifyConstants.ShopifyPayments);

			if (onlyUsesShopifyPayments && transactionWithoutParent.CheckedAny() && !hasOnlyOneAuthorizedTransaction)
			{
				IEnumerable<string> editableStatuses = [PX.Objects.AR.Messages.CCHold, PX.Objects.AR.Messages.Hold, PX.Objects.AR.Messages.Balanced];
				bool allPaymentsAllowUpdates = existingSalesOrder?.Payments?
					.All(relatedPayment => relatedPayment.Status.Value.IsIn(editableStatuses)) != false;

				HashSet<decimal?> calculatedRates = [];
				foreach (OrderTransactionGQL parentTransactionGQL in transactionWithoutParent)
				{
					calculatedRates.Add(Helper.GetPaymentReciprocalRate(parentTransactionGQL, data.Transactions, branchCurrency));

					if (calculatedRates.Count > 1)
						break;
				}

				if (calculatedRates.Count == 1)
				{
					decimal? calculatedRate = calculatedRates.First();
					bool hasChangedRate = existingSalesOrder?.ReciprocalRate.Value is decimal existingRate && existingRate == calculatedRate;
					if (!hasChangedRate || (hasChangedRate && allPaymentsAllowUpdates))
					{
						return calculatedRate;
					}
				}
			}

			return data.CurrentTotalPriceSet.MoneyToUse.Amount / data.CurrentTotalPriceSet.ShopMoney.Amount;
		}

		/// <inheritdoc/>
		public override async Task SaveBucketImport(SPSalesOrderBucket bucket, IMappedEntity existing, string operation, CancellationToken cancellationToken = default)
		{
			MappedOrder obj = bucket.Order;
			BCBindingExt bindingExt = GetBindingExt<BCBindingExt>();

			ValidatePaymentTerms(obj.Local, obj.Extern);

			// If custom mapped orderType, this will prevent attempt to modify existing SO type and following error
			if (existing != null)
				obj.Local.OrderType = ((MappedOrder)existing).Local.OrderType;

			SalesOrder impl;

			DetailInfo[] oldDetails = obj.Details.ToArray();
			obj.ClearDetails();

			//If we need to cancel the order in Acumatica
			//sort solines by deleted =true first because of api bug  in case if lines are deleted
			obj.Local.Details = [.. obj.Local.Details.OrderByDescending(o => o.Delete)];
			obj.Local.DiscountDetails = [.. obj.Local.DiscountDetails.OrderByDescending(o => o.Delete)];

			if (bindingExt.TaxSynchronization == true)
			{
				obj.AddDetail(BCEntitiesAttribute.TaxSynchronization, null, BCObjectsConstants.BCSyncDetailTaxSynced, true);
			}

			using (var transaction = new PXTransactionScope())
			{
				#region Taxes
				Helper.LogTaxDetails(obj.SyncID, obj.Local);
				#endregion

				impl = cbapi.Put<SalesOrder>(obj.Local, obj.LocalID);

				bool shouldResyncOrder = obj?.Local?.Details.Sum(item => item?.DiscountAmount?.Value ?? decimal.Zero) != impl?.Details?.Sum(item => item?.DiscountAmount?.Value ?? decimal.Zero)
										&& GetHelper<SPHelper>().GetSOOrderType(impl.OrderType.Value)?.DisableAutomaticDiscountCalculation == false;
				if (shouldResyncOrder)
					impl = cbapi.Put<SalesOrder>(new() { Details = [.. obj.Local.Details] }, obj.LocalID);

				#region Taxes
				await Helper.ValidateTaxes(obj.SyncID, impl, obj.Local);
				#endregion

				transaction.Complete();
			}

			//If we need to cancel the order in Acumatica
			bool criteriaForCancelOrder = impl.Status.Value != PX.Objects.SO.Messages.Cancelled
				&& (obj.Extern?.CancelledAt != null || obj.Extern.FinancialStatus == OrderFinancialStatusGQL.Refunded)
				&& (impl.Details?.Count == 0 || impl.Details?.All(x => x.QtyOnShipments.Value == decimal.Zero) == true);
			if (criteriaForCancelOrder)
			{
				impl = CancelSalesOrder(bucket, impl);
			}
			else
			{
				impl = UpdateOrderStatus(bucket, impl) ?? impl;
			}

			obj.ExternHash = obj.Extern.CalculateHash();
			obj.AddLocal(impl, impl.SyncID, impl.SyncTime);

			// Save Details
			if (bucket.Location?.Extern != null && bucket.Location?.ExternID != null)
			{
				obj.AddDetail(BCEntitiesAttribute.OrderAddress, impl.SyncID, bucket.Location.ExternID); //Shipment ID detail
			}

			#region Verify and Update Sync Details with Order Details Info

			UpdateSyncDetailsWithOrderDetails(bucket, impl, existing, oldDetails);

			#endregion

			#region Update Order To Shopify

			await UpdateExternalOrderWithOrderData(bucket, impl, existing, cancellationToken);

			#endregion

			UpdateStatus(obj, operation);

			#region Payments

			UpdateSyncDetailsWtihOrderPayments(bucket, impl, existing, operation);

			#endregion
		}

		/// <summary>
		/// Validates mapped payment terms.
		/// </summary>
		/// <param name="salesOrder">Local salesOrder to be validated.</param>
		/// <param name="externOrder">External order.</param>
		/// <exception cref="PXException">Thrown if validation fails.</exception>
		public virtual void ValidatePaymentTerms(SalesOrder salesOrder, OrderDataGQL externOrder)
		{
			if (salesOrder is null) throw new ArgumentNullException(nameof(salesOrder));
			if (externOrder is null) throw new ArgumentNullException(nameof(externOrder));

			string paymentTermID = salesOrder.FinancialSettings?.Terms?.Value;
			if (!string.IsNullOrEmpty(paymentTermID) && Terms.PK.Find(this, paymentTermID) is not null) return;

			if (externOrder.FinancialStatus == OrderFinancialStatusGQL.Pending)
				throw new PXException(ShopifyMessages.MissingOrderFinancialTermsMapping, paymentTermID ?? externOrder.PaymentTerms?.PaymentTermsName);

			if (!string.IsNullOrEmpty(salesOrder.CustomerID?.Value))
				throw new PXException(ShopifyMessages.MissingOrderFinancialTerms, salesOrder.CustomerID.Value);
		}

		/// <summary>
		/// Cancels the given sales order.
		/// </summary>
		/// <param name="bucket">The sales order bucket</param>
		/// <param name="existingOrder">The existing sales order to cancel.</param>
		/// <param name="cancellationToken">An optional token used to cancel the operation if needed (default is no cancellation).</param>
		/// <returns>The canceled sales order if the SyncID is valid, otherwise null.</returns>
		public virtual SalesOrder CancelSalesOrder(SPSalesOrderBucket bucket, SalesOrder existingOrder, CancellationToken cancellationToken = default)
		{
			if (existingOrder?.SyncID == null)
				return null;

			return cbapi.InvokeWithReturn<SalesOrder, CancelSalesOrder>(new SalesOrder() { Id = existingOrder?.Id }, existingOrder.SyncID);
		}

		/// <summary>
		/// Updates the status of an existing sales order based on the criteria of its line items.
		/// </summary>
		/// <param name="bucket">The sales order bucket</param>
		/// <param name="existingOrder">The existing sales order to update.</param>
		/// <param name="cancellationToken">An optional token used to cancel the operation if needed (default is no cancellation).</param>
		/// <returns>The updated sales order, or null if no status change is made.</returns>
		public virtual SalesOrder UpdateOrderStatus(SPSalesOrderBucket bucket, SalesOrder existingOrder, CancellationToken cancellationToken = default)
		{
			SalesOrder impl = null;
			bool criteriaForUpdateSOStatus = existingOrder.Status.Value != PX.Objects.SO.Messages.Completed && existingOrder.Status.Value != PX.Objects.SO.Messages.Cancelled && existingOrder.Details?.All(x => x.OpenQty.Value == 0m) == true;
			if (criteriaForUpdateSOStatus) //Change order status if no item needs to ship
			{
				//if some items have shipped and no open qty in all line items, change the order status to Completed
				if (existingOrder.Details?.Any(x => x.QtyOnShipments.Value != 0m) == true)
				{
					impl = cbapi.Put<SalesOrder>(new SalesOrder()
					{
						Id = existingOrder.Id,
						Details = existingOrder.Details.Select(d => new SalesOrderDetail() { Id = d.Id, Completed = true.ValueField() }).ToList()
					}, existingOrder.SyncID);
				}
				else if (existingOrder.Details?.All(x => x.OrderQty.Value == 0m) == true)//if no item has shipped and no open qty in all line items, change the order status to Cancelled
				{
					impl = CancelSalesOrder(bucket, existingOrder);
				}
			}

			return impl;
		}

		/// <summary>
		/// Asynchronously updates an external order with the provided sales order data,
		/// using the specified mapped entity to ensure consistency between systems.
		/// </summary>
		/// <param name="bucket">The sales order bucket</param>
		/// <param name="order">The sales order in ERP.</param>
		/// <param name="existing">The existing mapped entity representing the external order data to be updated.</param>
		/// <param name="cancellationToken">An optional token used to cancel the operation if needed (default is no cancellation).</param>
		public virtual async Task UpdateExternalOrderWithOrderData(SPSalesOrderBucket bucket, SalesOrder order, IMappedEntity existing, CancellationToken cancellationToken = default)
		{
			if (GetBindingExt<BCBindingExt>().SyncOrderNbrToStore == true && bucket.Order.Extern?.Tags?.Contains(order.OrderNbr?.Value, StringComparison.OrdinalIgnoreCase) != true)
			{
				OrderDataGQL exportOrderData = new();
				exportOrderData.SetNumericIdToGid(bucket.Order.ExternID);

				if (string.IsNullOrEmpty(bucket.Order.Extern.Tags) || !bucket.Order.Extern.Tags.Contains(BCObjectsConstants.ImportedInAcumatica, StringComparison.OrdinalIgnoreCase))
					exportOrderData.Tags = string.IsNullOrEmpty(bucket.Order.Extern.Tags) ? BCObjectsConstants.ImportedInAcumatica : $"{bucket.Order.Extern.Tags},{BCObjectsConstants.ImportedInAcumatica}";
				else
					exportOrderData.Tags = bucket.Order.Extern.Tags;
				exportOrderData.Tags = string.IsNullOrEmpty(exportOrderData.Tags) ? order.OrderNbr.Value : $"{exportOrderData.Tags},{order.OrderNbr.Value}";

				var existedMetafield = bucket.Order.Extern.MetafieldList?.FirstOrDefault(x => x.Key == BCObjectsConstants.ImportedInAcumatica);
				if (existedMetafield == null)
				{
					existedMetafield = new MetafieldGQL()
					{
						Key = BCObjectsConstants.ImportedInAcumatica,
						Value = order.OrderNbr.Value,
						Type = ShopifyConstants.ValueType_SingleString,
						Namespace = BCObjectsConstants.Namespace_Global
					};
					exportOrderData.MetafieldList = [existedMetafield];
				}
				else if (existedMetafield.Value?.Contains(order.OrderNbr.Value, StringComparison.OrdinalIgnoreCase) != true)
				{
					existedMetafield.Value = string.IsNullOrEmpty(existedMetafield.Value) ? order.OrderNbr.Value : $"{existedMetafield.Value},{order.OrderNbr.Value}";
					exportOrderData.MetafieldList = [existedMetafield];
				}

				try
				{
					var returnOrderData = await OrderDataGQLProvider.UpdateOrderAsync(exportOrderData, cancellationToken);
					bucket.Order.ExternTimeStamp = returnOrderData?.DateModifiedAt.ToDate(false);
				}
				catch (Exception ex)
				{
					Logger.LogCommerceWarning(BCLogScopeFactory.ForMappedEntity(Operation, bucket.Order), ex.Message);
				}
			}
		}

		/// <summary>
		/// Updates the synchronization details
		/// </summary>
		/// <param name="bucket">The sales order bucket</param>
		/// <param name="order">The sales order in the ERP</param>
		/// <param name="existing">The existing mapped entity representing the external order data to be updated.</param>
		/// <param name="existingDetails">The current synchronization details</param>
		public virtual void UpdateSyncDetailsWithOrderDetails(SPSalesOrderBucket bucket, SalesOrder order, IMappedEntity existing, DetailInfo[] existingDetails)
		{
			var refundItems = bucket.Order.Extern?.Refunds.CheckedAny() == true ? bucket.Order.Extern.Refunds.SelectMany(x => x.RefundLineItemsList)?.ToList() : [];
			foreach (var orderItem in bucket.Order.Extern.LineItemsList) //Line ID detail
			{
				//The new exhcnage item should be added to the MO order instead of the original order
				if (IsPOSExchangeNewItem(bucket.Order.Extern, orderItem.GetNumericId())) continue;

				SalesOrderDetail detail = null;
				detail = order.Details?.FirstOrDefault(x => x.NoteID.Value == existingDetails.FirstOrDefault(o => o.ExternID == orderItem.GetNumericId())?.LocalID);
				detail ??= order.Details?.FirstOrDefault(x => x.ExternalRef?.Value != null && x.ExternalRef?.Value == orderItem.GetNumericId());

				if (detail == null)
				{
					SearchInventoryItemOption searchInventoryItemOption = new()
					{
						ExternProductId = orderItem.ProductId,
						ExternVariantId = orderItem.VariantId,
						ExternSku = orderItem.Sku,
						ExternName = orderItem.Name,
						IsGiftCard = orderItem.IsGiftCard
					};
					string inventoryCD = Helper.GetInventoryCDByExternID(searchInventoryItemOption).InventoryCD;
					detail = order.Details?.FirstOrDefault(x => !bucket.Order.Details.Any(o => x.NoteID.Value == o.LocalID) && x.InventoryID.Value == inventoryCD);
				}
				if (detail != null)
				{
					bucket.Order.AddDetail(BCEntitiesAttribute.OrderLine, detail.NoteID.Value, orderItem.GetNumericId());
					continue;
				}

				if (refundItems?.Any(x => x.LineItem.Id == orderItem.Id) == true)
				{ //Skip the refunded items
					var refundQuantity = refundItems.Where(x => x.LineItem.Id == orderItem.Id).Sum(q => q.Quantity);
					if (orderItem.Quantity - refundQuantity == 0)
						continue;
				}

				throw new PXException(BCMessages.CannotMapLines);
			}
		}

		/// <summary>
		/// Updates the synchronization details with payment info.
		/// </summary>
		/// <param name="bucket">The sales order bucket</param>
		/// <param name="order">The sales order in the ERP</param>
		/// <param name="existing">The existing mapped entity representing the external order data to be updated.</param>
		/// <param name="operation">The current sync operation</param>
		public virtual void UpdateSyncDetailsWtihOrderPayments(SPSalesOrderBucket bucket, SalesOrder order, IMappedEntity existing, string operation)
		{
			if (existing == null && bucket.Order.Local.Payments != null && bucket.Payments != null)
			{
				for (int i = 0; i < bucket.Order.Local.Payments.Count; i++)
				{
					SalesOrderPayment sent = bucket.Order.Local.Payments[i];
					PX.Objects.AR.ARPayment payment = null;
					String docType = (new PX.Objects.AR.ARDocType()).ValueLabelPairs.First(p => p.Label == sent.DocType.Value).Value;
					string extRef = sent.PaymentRef.Value;
					payment = PXSelectJoin<PX.Objects.AR.ARPayment, InnerJoin<SOAdjust, On<SOAdjust.adjgRefNbr, Equal<PX.Objects.AR.ARPayment.refNbr>>>,
						Where<PX.Objects.AR.ARPayment.extRefNbr, Equal<Required<PX.Objects.AR.ARPayment.extRefNbr>>,
						And<PX.Objects.AR.ARPayment.docType, Equal<Required<PX.Objects.AR.ARPayment.docType>>,
						And<SOAdjust.adjdOrderNbr, Equal<Required<SOAdjust.adjdOrderNbr>>
						>>>>.Select(this, extRef, docType, order.OrderNbr.Value);
					if (payment == null) continue;

					MappedPayment objPayment = bucket.Payments.FirstOrDefault(x => x.ExternID == sent.ExternalID);
					if (objPayment == null) continue;

					objPayment.AddLocal(null, payment.NoteID, payment.LastModifiedDateTime);
					UpdateStatus(objPayment, operation);
				}
			}
		}

		#endregion

		#region Export
		/// <inheritdoc/>
		public override async Task FetchBucketsForExport(DateTime? minDateTime, DateTime? maxDateTime, PXFilterRow[] filters, CancellationToken cancellationToken = default)
		{
			var bindingExt = GetBindingExt<BCBindingExt>();
			var minDate = minDateTime == null || (minDateTime != null && bindingExt.SyncOrdersFrom != null && minDateTime < bindingExt.SyncOrdersFrom) ? bindingExt.SyncOrdersFrom : minDateTime;

			List<string> orderTypesArray = [bindingExt.OrderType];
			if (PXAccess.FeatureInstalled<FeaturesSet.userDefinedOrderTypes>() && !string.IsNullOrEmpty(bindingExt.OtherSalesOrderTypes))
				orderTypesArray.AddRange(bindingExt.OtherSalesOrderTypes.Split(',').Where(i => i != bindingExt.OrderType));

			foreach (var orderType in orderTypesArray)
			{
				if (String.IsNullOrEmpty(orderType)) continue;

				var res = cbapi.GetAll<SalesOrder>(
						new SalesOrder()
						{
							OrderType = orderType.SearchField(),
							OrderNbr = new StringReturn(),
							Status = new StringReturn(),
							CustomerID = new StringReturn(),
							ExternalRef = new StringReturn(),
							Details = new List<SalesOrderDetail>() { new SalesOrderDetail() {
							ReturnBehavior = ReturnBehavior.OnlySpecified,
							InventoryID = new StringReturn() } }
						},
						minDate, maxDateTime, filters, cancellationToken: cancellationToken);
				if (res.CheckedAny())
				{
					int countNum = 0;
					List<IMappedEntity> mappedList = [];
					foreach (SalesOrder impl in res)
					{
						MappedOrder obj = new(impl, impl.SyncID, impl.SyncTime);

						mappedList.Add(obj);
						countNum++;
						if (countNum % BatchFetchCount == 0)
						{
							ProcessMappedListForExport(mappedList);
						}
					}
					if (mappedList.Any())
					{
						ProcessMappedListForExport(mappedList);
					}
				}
			}
		}

		/// <inheritdoc/>
		public override async Task<EntityStatus> GetBucketForExport(SPSalesOrderBucket bucket, BCSyncStatus syncstatus, CancellationToken cancellationToken = default)
		{
			SalesOrder impl = cbapi.GetByID<SalesOrder>(syncstatus.LocalID, GetCustomFieldsForExport());
			if (impl == null) return EntityStatus.None;

			MappedOrder obj = bucket.Order = bucket.Order.Set(impl, impl.SyncID, impl.SyncTime);
			EntityStatus status = EnsureStatus(bucket.Order, SyncDirection.Export);

			if (status.IsNotIn(EntityStatus.Pending, EntityStatus.Synchronized))
				return status;

			if (GetEntity(BCEntitiesAttribute.Shipment)?.IsActive == true && impl.Shipments != null)
			{
				foreach (SalesOrderShipment orderShipmentImpl in impl.Shipments)
				{
					if (orderShipmentImpl.ShippingNoteID?.Value == null) continue;

					BCShipments shipmentImpl = CreateBCShipmentsForOrderExport(orderShipmentImpl, syncstatus.LocalID);
					MappedShipment shipmentObj = new(shipmentImpl, shipmentImpl.ShippingNoteID.Value, orderShipmentImpl.LastModifiedDateTime.Value);
					EntityStatus shipmentStatus = EnsureStatus(shipmentObj, SyncDirection.Export);

					if (shipmentStatus == EntityStatus.Pending)
						bucket.Shipments.Add(shipmentObj);
				}
			}

			Core.API.Customer implCust = cbapi.Get<Core.API.Customer>(new Core.API.Customer() { CustomerID = new StringSearch() { Value = impl.CustomerID.Value } });
			if (implCust == null)
				throw new PXException(BCMessages.NoCustomerForOrder, obj.Local.OrderNbr.Value);

			var isIndividual = BCCustomerCategoryAttribute.IsIndividual(implCust?.CustomerCategory?.Value);
			var targetEntity = isIndividual ? BCEntitiesAttribute.Customer : BCEntitiesAttribute.Company;

			if (GetEntity(targetEntity)?.IsActive != true
				&& GetEntity(BCEntitiesAttribute.Order)?.Direction == BCSyncDirectionAttribute.Import)
				return status;

			//For individual customer order
			if (isIndividual)
			{
				BCSyncStatus customerStatus = CustomerStatus.Select(BCEntitiesAttribute.Customer, impl.CustomerID?.Value);
				if (customerStatus == null || string.IsNullOrEmpty(customerStatus.ExternID) || customerStatus.LocalID == null)
				{
					MappedCustomer objCust = new(implCust, implCust.SyncID, implCust.SyncTime);
					EntityStatus custStatus = EnsureStatus(objCust, SyncDirection.Export);

					if (custStatus == EntityStatus.Pending)
						bucket.Customer = objCust;
				}
			}
			//For Company customer order
			else if (BCCustomerCategoryAttribute.IsOrganization(implCust?.CustomerCategory?.Value))
			{
				//if there is no Contact added in the order.
				if (impl.ContactID?.Value == null)
					throw new PXException(PXMessages.LocalizeFormatNoPrefixNLA(BCMessages.CompanyOrderNoContact, obj.Local.OrderNbr.Value));

				//We cannot ensure all contacs/locations/roleAssignments belong to the Company have synced to Shopify in this moment, so we have to run Company sync first.
				MappedCompany objCust = bucket.Company = new MappedCompany(implCust, implCust.SyncID, implCust.SyncTime);
				EnsureStatus(objCust, SyncDirection.Export);
			}
			return status;
		}

		/// <inheritdoc/>
		public override async Task MapBucketExport(SPSalesOrderBucket bucket, IMappedEntity existing, CancellationToken cancellationToken = default)
		{
			MappedOrder obj = bucket.Order;

			if (obj.Local.Details.IsNullOrEmpty()) throw new PXException(ShopifyMessages.NoOrderDetails, obj.Local.OrderNbr.Value);

			SalesOrder impl = obj.Local;
			OrderDataGQL orderData = obj.Extern = new();
			OrderDataGQL existingExternOrder = existing?.Extern != null ? ((OrderDataGQL)existing.Extern) : null;

			orderData.SetNumericIdToGid(obj.ExternID);

			if (existingExternOrder?.Id is not null)
			{
				orderData.Id = existingExternOrder.Id;
			}

			//Check whether currency is supported in Shopify store.
			if (string.IsNullOrEmpty(impl.CurrencyID.Value) || GetBindingExt<BCBindingExt>().SupportedCurrencies.Contains(impl.CurrencyID.Value) == false)
			{
				throw new PXException(BCMessages.OrderCurrencyNotSupported, impl.CurrencyID.Value, ShopifyConstants.ShopifyName);
			}
			else //Order export must setup Shop currency, the presentment currency is an option only.
				orderData.Currency = impl.CurrencyID.Value;

			orderData.Email = impl.ShipToContact.Email?.Value ?? impl.BillToContact.Email?.Value;
			orderData.Note = impl.Note;
			orderData.InventoryBehaviour = OrderCreateInputsInventoryBehavior.DecrementObeyingPolicy;

			#region Order Transaction
			MapOrderTransactionForExport(bucket, orderData, existing);
			#endregion

			#region Order customer
			//bucket.Customer may be null or have value if order is from individual customer; but if order is from company customer, bucket.Company must have value
			if (bucket.Company == null)
			{
				MapOrderCustomerForExport(bucket, orderData, existing);
			}
			else
			{
				MapOrderCompanyForExport(bucket, orderData, existing);
			}
			#endregion

			#region Order Totals & Shipping fees
			MapOrderShippingLinesForExport(bucket, orderData, existing);
			#endregion

			#region Order BillTo
			MapOrderBillToForExport(bucket, orderData, existing);
			#endregion

			#region Order ShipTo
			MapOrderShipToForExport(bucket, orderData, existing);
			#endregion

			#region Order Details
			MapOrderLinesForExport(bucket, orderData, existing);
			#endregion

			#region Order Tax
			MapOrderTaxesForExport(bucket, orderData, existing);
			#endregion

			#region Order Discount
			MapOrderDiscountsForExport(bucket, orderData, existing);
			#endregion

			#region Order Tags
			MapOrderTagsForExport(bucket, orderData, existing);
			#endregion

			#region Order Metafield data
			MapOrderMetafieldsForExport(bucket, orderData, existing);
			#endregion
		}

		#region Export Mapping

		#region Order Transaction

		/// <summary>
		/// Maps order transaction details.
		/// </summary>
		/// <param name="bucket">The bucket containing related local and external sales order data.</param>
		/// <param name="orderData">The GraphQL order data to be mapped.</param>
		/// <param name="existing">The existing local and external sales order data </param>
		protected virtual void MapOrderTransactionForExport(SPSalesOrderBucket bucket, OrderDataGQL orderData, IMappedEntity existing)
		{
			SalesOrder impl = bucket.Order.Local;
			//We don't export Payment transaction to Shopify, all export orders should be paid in ERP
			orderData.FinancialStatus = OrderFinancialStatusGQL.Paid;
			//Send transaction details only if order is greater than zero
			if (impl.OrderTotal.Value > 0)
			{
				orderData.Transactions = [ new OrderTransactionGQL() {
					Kind = OrderTransactionTypeGQL.Sale,
					Status = OrderTransactionStatusGQL.Success,
					AmountSet = new MoneyBag().SetShopMoney(impl.OrderTotal.Value, impl.CurrencyID.Value),
				} ];
			}
		}

		#endregion

		#region Order customer

		/// <summary>
		/// Maps order customer details.
		/// </summary>
		/// <param name="bucket">The bucket containing related local and external sales order data.</param>
		/// <param name="orderData">The GraphQL order data to be mapped.</param>
		/// <param name="existing">The existing local and external sales order data </param>
		protected virtual void MapOrderCustomerForExport(SPSalesOrderBucket bucket, OrderDataGQL orderData, IMappedEntity existing)
		{
			SalesOrder impl = bucket.Order.Local;
			BCSyncStatus customerStatus = CustomerStatus.Select(BCEntitiesAttribute.Customer, impl.CustomerID?.Value);

			if (customerStatus == null || string.IsNullOrEmpty(customerStatus.ExternID))
			{
				throw new PXException(BCMessages.CustomerNotSyncronized, impl.CustomerID?.Value);
			}
			else
			{
				orderData.Customer ??= new();
				orderData.Customer.SetNumericIdToGid(customerStatus.ExternID);
				orderData.PurchasingEntity ??= new PurchasingEntity();
				orderData.PurchasingEntity.Id = orderData.Customer.Id;
			}
		}

		#endregion

		#region Order Company

		/// <summary>
		/// Maps company order details.
		/// </summary>
		/// <param name="bucket">The bucket containing related local and external sales order data.</param>
		/// <param name="orderData">The GraphQL order data to be mapped.</param>
		/// <param name="existing">The existing local and external sales order data </param>
		protected virtual void MapOrderCompanyForExport(SPSalesOrderBucket bucket, OrderDataGQL orderData, IMappedEntity existing)
		{
			SalesOrder impl = bucket.Order.Local;
			if (string.IsNullOrEmpty(impl.ContactID?.Value))
			{
				throw new PXException(PXMessages.LocalizeFormatNoPrefixNLA(BCMessages.CompanyOrderNoContact, impl.OrderNbr.Value));
			}

			//int? BAccountID = null;
			int? contactID = null, locationID = null;
			string companyExternID = null, customerExternID = null, contactExternID = null, locationExternID = null, contactDisplayName = null;
			List<BCRoleAssignment> roleAssignmentsList = new List<BCRoleAssignment>();

			foreach (var syncResult in PXSelectJoin<BCSyncStatus,
				LeftJoin<BCSyncDetail, On<BCSyncDetail.syncID, Equal<BCSyncStatus.syncID>>,
				//LeftJoin<PX.Objects.CR.BAccount, On<PX.Objects.CR.BAccount.noteID, Equal<BCSyncStatus.localID>>,
				LeftJoin<PX.Objects.CR.Contact, On<BCSyncDetail.entityType, Equal<BCEntitiesAttribute.companyContact>, And<PX.Objects.CR.Contact.noteID, Equal<BCSyncDetail.localID>>>,
				LeftJoin<PX.Objects.CR.Location, On<BCSyncDetail.entityType, Equal<BCEntitiesAttribute.companyLocation>, And<PX.Objects.CR.Location.noteID, Equal<BCSyncDetail.localID>>>,
				LeftJoin<BCRoleAssignment, On<BCSyncDetail.entityType, Equal<BCEntitiesAttribute.companyRoleAssignment>, And<BCRoleAssignment.noteID, Equal<BCSyncDetail.localID>>>>>>>,
				Where<BCSyncStatus.connectorType, Equal<Current<BCEntity.connectorType>>,
						And<BCSyncStatus.bindingID, Equal<Current<BCEntity.bindingID>>,
						And<BCSyncStatus.entityType, Equal<Required<BCEntity.entityType>>,
						And<BCSyncStatus.localID, Equal<Required<BCSyncStatus.localID>>>>>>>.
						Select(this, BCEntitiesAttribute.Company, bucket.Company.LocalID))
			{
				companyExternID = syncResult.GetItem<BCSyncStatus>()?.ExternID;
				var companySyncDetail = syncResult.GetItem<BCSyncDetail>();
				var companyContact = syncResult.GetItem<PX.Objects.CR.Contact>();
				var companyLocation = syncResult.GetItem<PX.Objects.CR.Location>();
				var companyRoleAssignment = syncResult.GetItem<BCRoleAssignment>();

				if (companySyncDetail.EntityType == BCEntitiesAttribute.CompanyContact && string.Equals(companyContact.ContactID?.ToString(), impl.ContactID?.Value))
				{
					contactID = companyContact.ContactID;
					contactDisplayName = companyContact.DisplayName?.Trim();
					orderData.Email = companyContact.EMail;
					contactExternID = companySyncDetail.ExternID.KeySplit(1, companySyncDetail.ExternID);
					customerExternID = companySyncDetail.ExternID.KeySplit(0);
				}

				if (companySyncDetail.EntityType == BCEntitiesAttribute.CompanyLocation && string.Equals(companyLocation.LocationCD.Trim(), impl.LocationID?.Value))
				{
					locationID = companyLocation.LocationID;
					locationExternID = companySyncDetail.ExternID;
				}

				if (companySyncDetail.EntityType == BCEntitiesAttribute.CompanyRoleAssignment && companyRoleAssignment != null)
				{
					roleAssignmentsList.Add(companyRoleAssignment);
				}

			}

			if (string.IsNullOrEmpty(companyExternID) || string.IsNullOrEmpty(contactExternID) || string.IsNullOrEmpty(locationExternID) || string.IsNullOrEmpty(customerExternID))
			{
				throw new PXException(PXMessages.LocalizeFormatNoPrefixNLA(BCMessages.CompanyNotSyncronized, impl.CustomerID?.Value));
			}

			if (roleAssignmentsList.Any(x => x.ContactID == contactID && x.LocationID == locationID && !string.IsNullOrEmpty(x.Role)) != true)
			{
				throw new PXException(PXMessages.LocalizeFormatNoPrefixNLA(BCMessages.CompanyOrderNoRoleAssignment, contactDisplayName ?? impl.ContactID?.Value, impl.LocationID?.Value, impl.CustomerID?.Value));
			}

			orderData.Customer ??= new();
			orderData.Customer.SetNumericIdToGid(customerExternID);
			orderData.PurchasingEntity ??= new PurchasingEntity();
			orderData.PurchasingEntity.Id = orderData.Customer.Id;
			orderData.PurchasingEntity.Company = new();
			orderData.PurchasingEntity.Company.SetNumericIdToGid(companyExternID);
			orderData.PurchasingEntity.CompanyLocation = new();
			orderData.PurchasingEntity.CompanyLocation.SetNumericIdToGid(locationExternID);

			if (string.IsNullOrWhiteSpace(impl.CustomerOrder?.Value))
				orderData.PONumber = string.IsNullOrEmpty(bucket.Order.Extern.Id) ? null : string.Empty;
			else
				orderData.PONumber = impl.CustomerOrder.Value;
		}

		#endregion

		#region Order ShipTo

		/// <summary>
		/// Maps order ShipTo details.
		/// </summary>
		/// <param name="bucket">The bucket containing related local and external sales order data.</param>
		/// <param name="orderData">The GraphQL order data to be mapped.</param>
		/// <param name="existing">The existing local and external sales order data </param>
		protected virtual void MapOrderShipToForExport(SPSalesOrderBucket bucket, OrderDataGQL orderData, IMappedEntity existing)
		{
			SalesOrder impl = bucket.Order.Local;
			string attention = !string.IsNullOrWhiteSpace(impl.BillToContact.Attention?.Value) ? impl.BillToContact.Attention?.Value : impl.BillToContact.BusinessName?.Value;
			string firstName = attention.FieldsSplit(0, attention);
			string lastName = attention.FieldsSplit(1, attention);

			orderData.ShippingAddress = new MailingAddress
			{
				Address1 = impl.ShipToAddress.AddressLine1?.Value,
				Address2 = impl.ShipToAddress.AddressLine2?.Value,
				City = impl.ShipToAddress.City?.Value,
				Zip = impl.ShipToAddress.PostalCode?.Value,
				CountryCode = impl.ShipToAddress.Country?.Value,
				ProvinceCode = impl.ShipToAddress.State?.Value,
				Company = impl.ShipToContact.BusinessName?.Value,
				Phone = impl.ShipToContact.Phone1?.Value,
				FirstName = string.Equals(firstName, lastName) ? null : firstName,
				LastName = lastName
			};
		}

		#endregion

		#region Order BillTo

		/// <summary>
		/// Maps order BillTo details.
		/// </summary>
		/// <param name="bucket">The bucket containing related local and external sales order data.</param>
		/// <param name="orderData">The GraphQL order data to be mapped.</param>
		/// <param name="existing">The existing local and external sales order data </param>
		protected virtual void MapOrderBillToForExport(SPSalesOrderBucket bucket, OrderDataGQL orderData, IMappedEntity existing)
		{
			SalesOrder impl = bucket.Order.Local;
			string attention = !string.IsNullOrWhiteSpace(impl.BillToContact.Attention?.Value) ? impl.BillToContact.Attention?.Value : impl.BillToContact.BusinessName?.Value;
			string firstName = attention.FieldsSplit(0, attention);
			string lastName = attention.FieldsSplit(1, attention);

			orderData.BillingAddress = new MailingAddress
			{
				Address1 = impl.BillToAddress.AddressLine1?.Value,
				Address2 = impl.BillToAddress.AddressLine2?.Value,
				City = impl.BillToAddress.City?.Value,
				Zip = impl.BillToAddress.PostalCode?.Value,
				CountryCode = impl.BillToAddress.Country?.Value,
				ProvinceCode = impl.BillToAddress.State?.Value,
				Company = impl.BillToContact.BusinessName?.Value,
				Phone = impl.BillToContact.Phone1?.Value,
				FirstName = string.Equals(firstName, lastName) ? null : firstName,
				LastName = lastName
			};
		}

		#endregion

		#region Order Total and Shipping lines

		/// <summary>
		/// Maps order shipping line details.
		/// </summary>
		/// <param name="bucket">The bucket containing related local and external sales order data.</param>
		/// <param name="orderData">The GraphQL order data to be mapped.</param>
		/// <param name="existing">The existing local and external sales order data </param>
		protected virtual void MapOrderShippingLinesForExport(SPSalesOrderBucket bucket, OrderDataGQL orderData, IMappedEntity existing)
		{
			SalesOrder impl = bucket.Order.Local;
			if (impl.Totals != null)
			{
				orderData.TotalWeightInGrams = impl.Totals.OrderWeight.Value;
				if (impl.Totals.Freight.Value > 0 || impl.Totals.PremiumFreight.Value > 0)
				{
					if (string.IsNullOrEmpty(impl.ShipVia.Value))
					{
						throw new PXException(BCMessages.OrderNotExportWithoutShipVia, impl.OrderNbr.Value);
					}
					var mappingValue = Helper.ShippingMethods().FirstOrDefault(m => m.Active == true &&
						string.Equals(m.CarrierID, impl.ShipVia.Value, StringComparison.OrdinalIgnoreCase));
					if (mappingValue == null)
					{
						throw new PXException(ShopifyMessages.OrderShippingMappingIsMissingForExport, impl.OrderNbr.Value, impl.ShipVia.Value);
					}

					decimal shippingCostExcludedTax = (impl.Totals.Freight.Value ?? 0) + (impl.Totals.PremiumFreight.Value ?? 0);
					orderData.ShippingLinesList = [new OrderShippingLineGQL()
					{
						Code = mappingValue != null? mappingValue.ShippingMethod ?? impl.ShipVia.Value : impl.ShipVia.Value,
						OriginalPriceSet = new MoneyBag().SetShopMoney(shippingCostExcludedTax, impl.CurrencyID.Value),
						SourceName = BCObjectsConstants.ImportedInAcumatica,
						Title = mappingValue != null? mappingValue.ShippingMethod ?? impl.ShipVia.Value : impl.ShipVia.Value
					}];
				}
			}
		}

		#endregion

		#region Order Line items

		/// <summary>
		/// Maps order line item details.
		/// </summary>
		/// <param name="bucket">The bucket containing related local and external sales order data.</param>
		/// <param name="orderData">The GraphQL order data to be mapped.</param>
		/// <param name="existing">The existing local and external sales order data </param>
		protected virtual void MapOrderLinesForExport(SPSalesOrderBucket bucket, OrderDataGQL orderData, IMappedEntity existing)
		{
			SalesOrder impl = bucket.Order.Local;
			List<OrderLineItemGQL> lineItems = [];

			foreach (SalesOrderDetail detail in impl.Details)
			{
				OrderLineItemGQL newLineItem = new();

				string key = Helper.GetProductExternIDByProductCD(detail.InventoryID?.Value.Trim(), out string uom);
				if (key == null) throw new PXException(BCMessages.InvenotryNotSyncronized, detail.InventoryID?.Value);
				if (uom != detail?.UOM?.Value) throw new PXException(BCMessages.NotSalesUOMUsed, detail.InventoryID?.Value);
				if ((detail.OrderQty.Value ?? 0) % 1 != 0) throw new PXException(BCMessages.NotDecimalQtyUsed, detail.InventoryID?.Value);

				newLineItem.SetNumericIdToGid(bucket.Order.Details.Where(x => x.EntityType == BCEntitiesAttribute.OrderLine && x.LocalID == detail.NoteID.Value).FirstOrDefault()?.ExternID);

				if (!String.IsNullOrEmpty(key.KeySplit(1, String.Empty)))
					newLineItem.VariantId = key.KeySplit(1, String.Empty);

				newLineItem.Quantity = (int)detail.OrderQty.Value;
				//Discount in line level cannot be supported in current Shopify API, so we need to re-calculate the unit price.
				decimal? discountedUnitPrice = (detail.OrderQty.Value ?? 0) == 0 ? (detail.Amount.Value ?? decimal.Zero) : (detail.Amount.Value ?? decimal.Zero) / detail.OrderQty.Value;
				newLineItem.OriginalUnitPriceSet = new MoneyBag().SetShopMoney(discountedUnitPrice, impl.CurrencyID.Value);

				string substitutionFoundValue = Helper.GetSubstituteLocalByExtern(GetBindingExt<BCBindingExt>().TaxCategorySubstitutionListID, detail.TaxCategory?.Value, String.Empty);
                newLineItem.Taxable = bool.TryParse(substitutionFoundValue, out bool isTaxable) && isTaxable;

				lineItems.Add(newLineItem);
			}
			orderData.LineItemsList = lineItems;
		}

		#endregion

		#region Order Taxes

		/// <summary>
		/// Maps order taxes details.
		/// </summary>
		/// <param name="bucket">The bucket containing related local and external sales order data.</param>
		/// <param name="orderData">The GraphQL order data to be mapped.</param>
		/// <param name="existing">The existing local and external sales order data </param>
		protected virtual void MapOrderTaxesForExport(SPSalesOrderBucket bucket, OrderDataGQL orderData, IMappedEntity existing)
		{
			//The connector will check the Tax Synchronization settings in the Taxes section of the Shopify Stores (BC201010) screen.
			//If the check box is unchecked, we will not be exporting taxes with the sales order since when the order is imported back to ERP, the recalculation will occur and taxes will be over-ridden.
			//If the check box is checked, the connector shall export the tax ID associated with the order and create the taxes
			SalesOrder impl = bucket.Order.Local;
			if (GetBindingExt<BCBindingExt>().TaxSynchronization != true || impl.TaxDetails.IsNullOrEmpty())
				return;

			orderData.TaxLines = [];
			foreach (var taxLine in impl.TaxDetails)
			{
				OrderTaxLineGQL newTaxLine = new();
				newTaxLine.Title = Helper.GetSubstituteExternByLocal(GetBindingExt<BCBindingExt>().TaxSubstitutionListID, taxLine.TaxID.Value, taxLine.TaxID.Value);
				newTaxLine.Rate = taxLine.TaxRate.Value / 100;
				newTaxLine.PriceSet = new MoneyBag().SetShopMoney(taxLine.TaxAmount.Value, impl.CurrencyID.Value);
				orderData.TaxLines.Add(newTaxLine);
			}
			orderData.TotalTaxSet = new MoneyBag().SetShopMoney(impl.TaxTotal.Value, impl.CurrencyID.Value);
		}

		#endregion

		#region Order Discount

		/// <summary>
		/// Maps order discount details.
		/// </summary>
		/// <param name="bucket">The bucket containing related local and external sales order data.</param>
		/// <param name="orderData">The GraphQL order data to be mapped.</param>
		/// <param name="existing">The existing local and external sales order data </param>
		protected virtual void MapOrderDiscountsForExport(SPSalesOrderBucket bucket, OrderDataGQL orderData, IMappedEntity existing)
		{
			SalesOrder impl = bucket.Order.Local;
			if (impl.DiscountDetails.IsNullOrEmpty())
				return;

			//Shopify only support one discount
			var discountDetail = impl.DiscountDetails.First();
			bool isAmountDiscount = discountDetail.DiscountAmount.Value > 0 ? true : false;
			orderData.OrderDiscountCode = new()
			{
				//If no external discount code will use discount code instead, if no code in the discount, will use the default discount code "External Discount".
				Code = string.IsNullOrEmpty(discountDetail.ExternalDiscountCode.Value) ? (discountDetail.DiscountCode.Value ?? ShopifyConstants.ExternalDiscount) : discountDetail.ExternalDiscountCode.Value,
				Amount = (decimal)(isAmountDiscount ? discountDetail.DiscountAmount.Value : discountDetail.DiscountPercent.Value),
				CurrencyCode = impl.CurrencyID.Value,
				Type = isAmountDiscount ? DiscountTypeGQL.FixedAmount : DiscountTypeGQL.Percentage
			};
		}

		#endregion

		#region Order Tags

		/// <summary>
		/// Maps order tags details.
		/// </summary>
		/// <param name="bucket">The bucket containing related local and external sales order data.</param>
		/// <param name="orderData">The GraphQL order data to be mapped.</param>
		/// <param name="existing">The existing local and external sales order data </param>
		protected virtual void MapOrderTagsForExport(SPSalesOrderBucket bucket, OrderDataGQL orderData, IMappedEntity existing)
		{
			SalesOrder impl = bucket.Order.Local;
			OrderDataGQL existingExternOrder = existing?.Extern != null ? ((OrderDataGQL)existing.Extern) : null;

			if (GetBindingExt<BCBindingExt>().SyncOrderNbrToStore != true || existingExternOrder?.Tags?.Contains(impl.OrderNbr?.Value, StringComparison.OrdinalIgnoreCase) == true)
				return;

			if (string.IsNullOrEmpty(existingExternOrder?.Tags) || !existingExternOrder.Tags.Contains(BCObjectsConstants.ImportedInAcumatica, StringComparison.OrdinalIgnoreCase))
				orderData.Tags = string.IsNullOrEmpty(existingExternOrder?.Tags) ? BCObjectsConstants.ImportedInAcumatica : $"{existingExternOrder?.Tags},{BCObjectsConstants.ImportedInAcumatica}";
			else
				orderData.Tags = existingExternOrder.Tags;

			orderData.Tags = string.IsNullOrEmpty(orderData.Tags) ? impl.OrderNbr.Value : $"{orderData.Tags},{impl.OrderNbr.Value}";
			var existedMetafield = existingExternOrder?.MetafieldList?.FirstOrDefault(x => x.Key == BCObjectsConstants.ImportedInAcumatica);

			var metafieldList = orderData.MetafieldList ?? [];

			if (existedMetafield == null)
			{
				existedMetafield = new()
				{
					Key = BCObjectsConstants.ImportedInAcumatica,
					Value = impl.OrderNbr.Value,
					Type = ShopifyConstants.ValueType_SingleString,
					Namespace = BCObjectsConstants.Namespace_Global
				};
				metafieldList.Add(existedMetafield);
			}
			else if (existedMetafield.Value?.Contains(impl.OrderNbr.Value, StringComparison.OrdinalIgnoreCase) != true)
			{
				existedMetafield.Value = string.IsNullOrEmpty(existedMetafield.Value) ? impl.OrderNbr.Value : $"{existedMetafield.Value},{impl.OrderNbr.Value}";
				metafieldList.Add(existedMetafield);
			}

			orderData.MetafieldList = metafieldList;
		}

		#endregion

		#region Order Metafield Data

		/// <summary>
		/// Maps order metafield details.
		/// </summary>
		/// <param name="bucket">The bucket containing related local and external sales order data.</param>
		/// <param name="orderData">The GraphQL order data to be mapped.</param>
		/// <param name="existing">The existing local and external sales order data </param>
		protected virtual void MapOrderMetafieldsForExport(SPSalesOrderBucket bucket, OrderDataGQL orderData, IMappedEntity existing)
		{
			SalesOrder impl = bucket.Order.Local;
			OrderDataGQL existingExternOrder = existing?.Extern != null ? ((OrderDataGQL)existing.Extern) : null;

			if (existingExternOrder is not null || orderData.Id is not null)
				return;

			MetafieldGQL metafield = new()
			{
				Key = ShopifyConstants.Order,
				Value = impl.Id.Value.ToString(),
				Type = ShopifyConstants.ValueType_SingleString,
				Namespace = BCObjectsConstants.Namespace_Global
			};
			var metafieldList = orderData.MetafieldList ?? [];
			metafieldList.Add(metafield);
			orderData.MetafieldList = metafieldList;
		}

		#endregion

		#endregion

		/// <inheritdoc/>
		public override async Task SaveBucketExport(SPSalesOrderBucket bucket, IMappedEntity existing, string operation, CancellationToken cancellationToken = default)
		{
			List<PXDataFieldParam> fieldParams = [];

			MappedOrder obj = bucket.Order;
			BCBindingExt bindingExt = GetBindingExt<BCBindingExt>();
			OrderDataGQL existingExternOrder = existing?.Extern != null ? ((OrderDataGQL)existing.Extern) : null;
			OrderDataGQL data = null;

			if (obj.Extern.Id == null)
			{
				data = await OrderDataGQLProvider.CreateOrderAsync(obj.Extern, cancellationToken);

				#region Update ExternalRef

				string externalRef = APIHelper.ReferenceMake(data.GetNumericId(), GetBinding().BindingName);
				if (externalRef.Length < 40 && obj.Local.SyncID != null)
				{
					fieldParams.Add(new PXDataFieldAssign(typeof(PX.Objects.SO.SOOrder.customerRefNbr).Name, PXDbType.NVarChar, externalRef));
				}

				if (obj.Extern.PurchasingEntity.Company == null)
					fieldParams.Add(new PXDataFieldAssign(typeof(PX.Objects.SO.SOOrder.customerOrderNbr).Name, PXDbType.NVarChar, data.Name));

				//  Reset ExternalOrderOriginal flag to true
				fieldParams.Add(new PXDataFieldAssign(typeof(BCSOOrderExt.externalOrderOriginal).Name, PXDbType.Bit, true));

				if (fieldParams.Count > 0)
				{
					fieldParams.Add(new PXDataFieldRestrict(typeof(PX.Objects.SO.SOOrder.noteID).Name, PXDbType.UniqueIdentifier, obj.Local.SyncID.Value));
					PXDatabase.Update<PX.Objects.SO.SOOrder>([.. fieldParams]);
				}

				#endregion
			}
			else
			{
				//If order is archived in Shopify but it's not Completed Status in ERP, we should re-open order first.
				if (existingExternOrder != null && existingExternOrder?.ClosedAt != null && obj.Local.Status.Value != PX.Objects.SO.Messages.Completed)
				{
					data = await OrderDataGQLProvider.OpenOrderAsync(obj.Extern.Id, cancellationToken);
				}

				if (existingExternOrder != null && existingExternOrder?.CancelledAt == null && obj.Local.Status.Value == PX.Objects.SO.Messages.Cancelled &&
						existingExternOrder?.FulfillmentStatus.IsNotIn(OrderDisplayFulfillmentStatusGQL.Fulfilled, OrderDisplayFulfillmentStatusGQL.PartiallyFulfilled) == true)
				{
					OrderCancelOptions cancelOptions = new() { OrderId = obj.Extern.Id, ShouldRefund = true };
					await OrderDataGQLProvider.CancelOrderAsync(cancelOptions, cancellationToken);
					data = existingExternOrder;
				}
				else
					data = await OrderDataGQLProvider.UpdateOrderAsync(obj.Extern, cancellationToken: cancellationToken);

				//if order in ERP is completed, and order is fullfilled but still opened in Shopify, we should close the order in Shopify after data updated.
				//if user re-open the completed order and add notes to order and we need to sync the changes to Shopify.
				//If user marked the order to Completed in AC later, we should manual close Shopify as well because there is not Shipment in this case.
				if (data is not null && obj.Local.Status.Value == PX.Objects.SO.Messages.Completed && data.ClosedAt == null && data.FulfillmentStatus == OrderDisplayFulfillmentStatusGQL.Fulfilled)
				{
					data = await OrderDataGQLProvider.CloseOrderAsync(data.Id, cancellationToken);
				}
			}

			DetailInfo[] oldDetails = obj.Details.ToArray();
			obj.ClearDetails();

			if (bindingExt.TaxSynchronization == true)
			{
				obj.AddDetail(BCEntitiesAttribute.TaxSynchronization, null, BCObjectsConstants.BCSyncDetailTaxSynced, true);
			}

			foreach (var detail in obj.Local.Details) //Line ID detail
			{
				var lineItem = data.LineItemsList?.FirstOrDefault(x => x.GetNumericId() == oldDetails.FirstOrDefault(o => o.LocalID == detail.NoteID.Value)?.ExternID);
				if (lineItem == null)
				{
					String externalID = Helper.GetProductExternIDByProductCD(detail.InventoryID.Value, out string uom);
					lineItem = data.LineItemsList.FirstOrDefault(x => !obj.Details.Any(o => x.GetNumericId() == o.ExternID && o.EntityType == BCEntitiesAttribute.OrderLine)
								&& x.VariantId == externalID.KeySplit(1, String.Empty));
				}

				//Because Shopify doesn't allow adding/deleting/updating line items after order created through API, it may cause some line details in AC may not show in Shopify order, we should skip them only.
				if (lineItem != null)
				{
					//Update externalRef for order detail
					fieldParams.Clear();
					fieldParams.Add(new PXDataFieldAssign(typeof(BCSOLineExt.externalRef).Name, PXDbType.NVarChar, lineItem.GetNumericId()));
					fieldParams.Add(new PXDataFieldRestrict(typeof(PX.Objects.SO.SOLine.noteID).Name, PXDbType.UniqueIdentifier, detail.NoteID.Value));
					PXDatabase.Update<PX.Objects.SO.SOLine>(fieldParams.ToArray());

					obj.AddDetail(BCEntitiesAttribute.OrderLine, detail.NoteID.Value, lineItem.GetNumericId());
				}
			}

			obj.AddExtern(data, data.GetNumericId(), data.Name, data.DateModifiedAt.ToDate(false));
			UpdateStatus(obj, operation);

		}

		#endregion
	}
}
