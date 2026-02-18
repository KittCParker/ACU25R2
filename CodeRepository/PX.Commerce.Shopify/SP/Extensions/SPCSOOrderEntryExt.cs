using System;
using System.Collections.Generic;
using System.Linq;
using PX.Commerce.Core;
using PX.Data;
using PX.Objects.SO;
using PX.Commerce.Objects;
using PX.Commerce.Shopify.SP.DACExt;
using PX.Common;
using PX.Commerce.Shopify.API.GraphQL;
using System.Collections;

namespace PX.Commerce.Shopify
{
	public class SPCSOOrderEntryExt : PXGraphExtension<SOOrderEntry>
	{
		public static bool IsActive() { return CommerceFeaturesHelper.ShopifyConnector; }

		protected virtual void _(PX.Data.Events.RowSelected<SOLine> e)
		{
			SOLine row = e.Row;
			if (row == null) return;

			if (Base.Document.Current == null) return;

			SOOrder order = Base.Document.Current;
			if (!BCAPISyncScope.IsScoped())
			{
				BCSOOrderExt orderExt = order.GetExtension<BCSOOrderExt>();

				if (orderExt?.ExternalOrderExported == true)
				{
					BCSOLineExt lineExt = row.GetExtension<BCSOLineExt>();
					//Check the SO line whether exports to external platform
					if (!string.IsNullOrEmpty(lineExt?.ExternalRef))
					{
						PXUIFieldAttribute.SetEnabled<SOLine.orderQty>(e.Cache, row, false);
						PXUIFieldAttribute.SetEnabled<SOLine.curyUnitPrice>(e.Cache, row, false);
						PXUIFieldAttribute.SetEnabled<SOLine.curyExtPrice>(e.Cache, row, false);
						PXUIFieldAttribute.SetEnabled<SOLine.manualPrice>(e.Cache, row, false);
						PXUIFieldAttribute.SetEnabled<SOLine.discPct>(e.Cache, row, false);
						PXUIFieldAttribute.SetEnabled<SOLine.curyDiscAmt>(e.Cache, row, false);
						PXUIFieldAttribute.SetEnabled<SOLine.taxCategoryID>(e.Cache, row, false);
					}
				}
			}
		}

		protected virtual void _(PX.Data.Events.RowDeleting<SOLine> e)
		{
			if (Base.Document.Current == null) return;

			SOOrder order = Base.Document.Current;
			if (e.ExternalCall && !BCAPISyncScope.IsScoped()
				&& ((bool?)Base.Document.Cache.GetValue<BCSOOrderExt.externalOrderExported>(order) == true))
			{
				BCSOLineExt lineExt = e.Row.GetExtension<BCSOLineExt>();
				if (!string.IsNullOrEmpty(lineExt?.ExternalRef))
				{
					throw new PXSetPropertyException(e.Row, BCMessages.OrderLineNotAllowDeletion, PXErrorLevel.RowError);
				}

			}
		}

		protected virtual void _(PX.Data.Events.RowUpdated<SOLine> e)
		{
			if (Base.Document.Current == null) return;

			List<Type> monitoringTypes = new List<Type>();
			monitoringTypes.Add(typeof(SOLine.orderQty));
			monitoringTypes.Add(typeof(SOLine.curyUnitPrice));
			monitoringTypes.Add(typeof(SOLine.curyExtPrice));
			monitoringTypes.Add(typeof(SOLine.manualPrice));
			monitoringTypes.Add(typeof(SOLine.discPct));
			monitoringTypes.Add(typeof(SOLine.inventoryID));
			monitoringTypes.Add(typeof(SOLine.curyDiscAmt));
			monitoringTypes.Add(typeof(SOLine.curyLineAmt));
			monitoringTypes.Add(typeof(SOLine.taxCategoryID));

			if (e.ExternalCall && !BCAPISyncScope.IsScoped()
				&& ((bool?)Base.Document.Cache.GetValue<BCSOOrderExt.externalOrderOriginal>(Base.Document.Current) == true)
				&& monitoringTypes.Any(t => !object.Equals(e.Cache.GetValue(e.Row, t.Name), e.Cache.GetValue(e.OldRow, t.Name))))
			{
				Base.Document.Cache.SetValueExt<BCSOOrderExt.externalOrderOriginal>(Base.Document.Current, false);
			}
		}

		protected virtual void _(PX.Data.Events.RowSelecting<SOLine> e)
		{
			SetExcludeFromExtport(e.Cache, e.Row);
		}

		protected virtual void _(PX.Data.Events.RowInserted<SOLine> e)
		{
			SetExcludeFromExtport(e.Cache, e.Row);
		}

		protected virtual void _(PX.Data.Events.RowSelected<SOTaxTran> e)
		{
			SOTaxTran row = e.Row;
			if (row == null) return;

			if (Base.Document.Current == null) return;

			SOOrder order = Base.Document.Current;
			if (!BCAPISyncScope.IsScoped())
			{
				BCSOOrderExt orderExt = order.GetExtension<BCSOOrderExt>();

				if (orderExt?.ExternalOrderExported == true)
				{
					PXUIFieldAttribute.SetEnabled<SOTaxTran.curyTaxableAmt>(e.Cache, row, false);
					PXUIFieldAttribute.SetEnabled<SOTaxTran.curyTaxAmt>(e.Cache, row, false);
				}
			}
		}

		protected virtual void _(PX.Data.Events.FieldUpdated<SOTaxTran.curyTaxAmt> e)
		{
			ResetExternalOrderOriginal(e.ExternalCall);
		}

		protected virtual void _(PX.Data.Events.RowSelected<SOOrderDiscountDetail> e)
		{
			SOOrderDiscountDetail row = e.Row;
			if (row == null) return;

			if (Base.Document.Current == null) return;

			SOOrder order = Base.Document.Current;
			if (!BCAPISyncScope.IsScoped() && !string.IsNullOrEmpty(order.CustomerRefNbr))
			{
				BCSOOrderExt orderExt = order.GetExtension<BCSOOrderExt>();

				if (orderExt?.ExternalOrderExported == true)
				{
					PXUIFieldAttribute.SetEnabled<SOOrderDiscountDetail.isManual>(e.Cache, row, false);
					PXUIFieldAttribute.SetEnabled<SOOrderDiscountDetail.freeItemID>(e.Cache, row, false);
					PXUIFieldAttribute.SetEnabled<SOOrderDiscountDetail.freeItemQty>(e.Cache, row, false);
					PXUIFieldAttribute.SetEnabled<SOOrderDiscountDetail.curyDiscountAmt>(e.Cache, row, false);
					PXUIFieldAttribute.SetEnabled<SOOrderDiscountDetail.discountPct>(e.Cache, row, false);
				}
			}
		}

		protected virtual void _(PX.Data.Events.FieldUpdated<SOOrderDiscountDetail.curyDiscountAmt> e)
		{
			ResetExternalOrderOriginal(e.ExternalCall);
		}

		protected virtual void _(PX.Data.Events.FieldUpdated<SOOrderDiscountDetail.discountPct> e)
		{
			ResetExternalOrderOriginal(e.ExternalCall);
		}

		protected virtual void _(PX.Data.Events.RowSelected<SOOrder> e)
		{
			SOOrder row = e.Row;
			if (row == null) return;

			BCSOOrderExt orderExt = row.GetExtension<BCSOOrderExt>();
			if (!BCAPISyncScope.IsScoped() && orderExt?.ExternalOrderExported == true)
			{
				PXUIFieldAttribute.SetEnabled<SOOrder.overrideFreightAmount>(e.Cache, row, false);
				PXUIFieldAttribute.SetEnabled<SOOrder.curyFreightAmt>(e.Cache, row, false);
				PXUIFieldAttribute.SetEnabled<SOOrder.curyPremiumFreightAmt>(e.Cache, row, false);

				Base.recalculateDiscountsAction.SetEnabled(false);
				Base.Taxes.AllowDelete = Base.Taxes.AllowInsert = false;
				Base.DiscountDetails.AllowDelete = Base.DiscountDetails.AllowInsert = false;

				//If the value is true, the Add and Delete action in the Details tab of the Sales Order (BC301000) form will be enabled,and the user would be able to add items to synchronized orders.
				//Otherwise the Add and Delete action will be disabled in the Details tab
				if (orderExt?.AllowModifyingItems != true)
				{
					Base.Transactions.AllowInsert = Base.Transactions.AllowDelete = false;
				}
			}

			PXUIFieldAttribute.SetVisible<BCSOLineExt.excludedFromExport>(Base.Transactions.Cache, null, orderExt?.ExternalOrderExported == true);

			foreach (BCBindingShopify store in PXSelectJoin<BCBindingShopify,
													InnerJoin<BCBinding,
															On<BCBindingShopify.bindingID, Equal<BCBinding.bindingID>>>,
																Where<BCBinding.isActive, Equal<True>>>
												.Select(Base))
			{
				if (store.QuoteOrderType == row.OrderType || row.OrderType.IsIn(store.ExportQuoteOrderTypes?.Split(',') ?? []))
				{
					string externalStatus = row.GetExtension<ShopifyDraftOrderSOOrderExt>()?.ExternalQuoteStatus;
					string externalOrderNbr = row.GetExtension<ShopifyDraftOrderSOOrderExt>()?.ExternalQuoteNbr;
					bool showBannerIfCompletedORCancelled = string.Equals(externalStatus, DraftOrderStatus.Completed.ToEnumMemberAttrValue(), StringComparison.OrdinalIgnoreCase)
					|| string.Equals(externalStatus, ShopifyCaptions.Deleted, StringComparison.OrdinalIgnoreCase);

					if (showBannerIfCompletedORCancelled)
					{
						e.Cache.RaiseExceptionHandling<ShopifyDraftOrderSOOrderExt.externalQuoteStatus>(e.Row, null,
							  new PXSetPropertyException<ShopifyDraftOrderSOOrderExt.externalQuoteStatus>(ShopifyMessages.QuoteStatusBanner, PXErrorLevel.RowInfo,
								externalOrderNbr, externalStatus?.ToLower()));
					}

					PXUIFieldAttribute.SetVisible<ShopifyDraftOrderSOOrderExt.externalQuoteNbr>(e.Cache, row, true);
					PXUIFieldAttribute.SetVisible<ShopifyDraftOrderSOOrderExt.externalQuoteStatus>(e.Cache, row, true);
					break;
				}
			}
		}

		public delegate IEnumerable CopyOrderDelegate(PXAdapter adapter);

		/// Overrides <seealso cref="SOOrderEntry.CopyOrder(PXAdapter)"/>
		[PXOverride]
		public IEnumerable CopyOrder(PXAdapter adapter,
			CopyOrderDelegate base_CopyOrder) // TODO: use generic delegate instead (Action<...> or Func<...>)
		{
			if (Base.Document.Current != null && string.Equals(Base.Document.Current.GetExtension<ShopifyDraftOrderSOOrderExt>()?.ExternalQuoteStatus,
					DraftOrderStatus.Completed.ToEnumMemberAttrValue(), StringComparison.OrdinalIgnoreCase))
			{
				throw new PXException(ShopifyMessages.QuoteCannotBeCompleted);
			}

			return base_CopyOrder(adapter);
		}

		public delegate void CopyOrderProcHandler(SOOrder sourceOrder, CopyParamFilter copyFilter);

		/// <inheritdoc/>
		[PXOverride]
		public void CopyOrderProc(SOOrder sourceOrder, CopyParamFilter copyFilter, CopyOrderProcHandler handler)
		{
			handler(sourceOrder, copyFilter);

			if (Base.Document.Current is not null)
				Base.Document.Current.CustomerRefNbr = null;
		}

		protected virtual void _(PX.Data.Events.RowSelecting<SOOrder> e)
		{
			SOOrder row = e.Row;
			if (row == null) return;

			if (!BCAPISyncScope.IsScoped() && !string.IsNullOrEmpty(row.CustomerRefNbr))
			{
				BCSOOrderExt orderExt = row.GetExtension<BCSOOrderExt>();

				if (orderExt?.ExternalOrderExported != true)
				{
					BCSyncStatus syncStatus = null;
					BCBindingExt bindingExt = null;
					BCEntity entity = null;
					using (new PXConnectionScope())
					{
						var result = PXSelectReadonly2<BCSyncStatus,
										InnerJoin<BCBindingExt, On<BCBindingExt.bindingID, Equal<BCSyncStatus.bindingID>>,
										LeftJoin<BCEntity, On<BCEntity.connectorType, Equal<BCSyncStatus.connectorType>,
											And<BCEntity.entityType, Equal<BCSyncStatus.entityType>, And<BCEntity.bindingID, Equal<BCSyncStatus.bindingID>>>>>>,
										Where<BCSyncStatus.connectorType, Equal<Required<BCSyncStatus.connectorType>>,
											And<BCSyncStatus.entityType, Equal<Required<BCSyncStatus.entityType>>,
											And<BCSyncStatus.localID, Equal<Required<BCSyncStatus.localID>>>>>>
										.Select(Base, ShopifyConstants.ShopifyConnector, BCEntitiesAttribute.Order, row.NoteID).FirstOrDefault();
						if (result != null)
						{
							syncStatus = result.GetItem<BCSyncStatus>();
							bindingExt = result.GetItem<BCBindingExt>();
							entity = result.GetItem<BCEntity>();
						}
					}

					e.Cache.SetValueExt<BCSOOrderExt.externalOrderExported>(row, entity?.Direction != BCSyncDirectionAttribute.Import && syncStatus?.ExternID != null && syncStatus?.LocalID != null);
					e.Cache.SetValueExt<BCSOOrderExt.allowModifyingItems>(row, bindingExt?.AllowOrderEdit == true);
				}
			}

		}

		protected virtual void SetExcludeFromExtport(PXCache cache, SOLine row)
		{
			if (Base.Document.Current == null) return;

			if (!BCAPISyncScope.IsScoped()
				&& ((bool?)Base.Document.Cache.GetValue<BCSOOrderExt.externalOrderExported>(Base.Document.Current) == true))
			{
				cache.SetValueExt<BCSOLineExt.excludedFromExport>(row, string.IsNullOrEmpty(row.GetExtension<BCSOLineExt>()?.ExternalRef));
			}
		}

		protected virtual void ResetExternalOrderOriginal(bool externalCall)
		{
			if (Base.Document.Current == null) return;

			if (externalCall && !BCAPISyncScope.IsScoped()
				&& ((bool?)Base.Document.Cache.GetValue<BCSOOrderExt.externalOrderOriginal>(Base.Document.Current) == true))
			{
				Base.Document.Cache.SetValueExt<BCSOOrderExt.externalOrderOriginal>(Base.Document.Current, false);
			}
		}

		protected virtual void _(PX.Data.Events.RowSelected<CopyParamFilter> e)
		{
			if (e.Row is null)
				return;

			BCBindingExt binding = GetStoreForCurrentOrder();
			if (binding == null)
				return;

			BCEntity entity = GetSOEntity(binding);
			if (entity.Direction == BCSyncDirectionAttribute.Import)
				return;

			string[] exportOrderTypes = binding.OtherSalesOrderTypes.Split(',');

			if (!string.IsNullOrEmpty(e.Row.OrderType) && !exportOrderTypes.Contains(e.Row.OrderType))
			{
				string message = string.Format(ShopifyMessages.InvalidOrderTypeForCopyOrder, binding.OtherSalesOrderTypes);
				PXUIFieldAttribute.SetError<CopyParamFilter.orderType>(e.Cache, e.Row, message);
				Base.checkCopyParams.SetEnabled(false);
			}
		}

		protected void CopyParamFilter_OrderType_FieldDefaulting(PXCache sender, PXFieldDefaultingEventArgs e, PXFieldDefaulting baseHandler)
		{
			BCBindingExt binding = GetStoreForCurrentOrder();
			if (binding == null)
				return;

			BCEntity entity = GetSOEntity(binding);
			if (entity.Direction == BCSyncDirectionAttribute.Import)
				return;

			string exportOrderType = binding.OtherSalesOrderTypes.Split([',']).FirstOrDefault();
			if (exportOrderType == null)
				return;

			SOOrderType type = SOOrderType.PK.Find(Base, exportOrderType);
			e.NewValue = type.OrderType;
		}

		protected virtual BCEntity GetSOEntity(BCBindingExt binding)
		{
			return PXSelect<BCEntity,
						Where<BCEntity.connectorType, Equal<Required<BCEntity.connectorType>>,
							And<BCEntity.bindingID, Equal<Required<BCEntity.bindingID>>,
							And<BCEntity.entityType, Equal<Required<BCEntity.entityType>>>>>>
						.Select(Base, ShopifyConstants.ShopifyConnector, binding.BindingID, BCEntitiesAttribute.Order);
		}

		protected virtual BCBindingExt GetStoreForCurrentOrder()
		{
			if (Base.Document.Current == null)
				return null;

			return PXSelectJoin<BCSyncStatus,
							InnerJoin<BCBindingExt, On<BCSyncStatus.bindingID, Equal<BCBindingExt.bindingID>,
									And<BCSyncStatus.localID, Equal<Required<BCSyncStatus.localID>>>>>,
							Where<BCSyncStatus.connectorType, Equal<Required<BCSyncStatus.connectorType>>>>
							.Select(Base, Base.Document.Current.NoteID, ShopifyConstants.ShopifyConnector)
							.FirstOrDefault()?
							.GetItem<BCBindingExt>();
		}
	}
}
