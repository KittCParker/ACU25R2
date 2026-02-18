using PX.Data;
using PX.Data.WorkflowAPI;
using PX.Objects.AM.Attributes;
using PX.Objects.IN;
using PX.Objects.PO;
using PX.Objects.AM.CacheExtensions;
using System.Collections;
using System;
using PX.Data.BQL.Fluent;
using PX.Data.BQL;
using PX.Common;
using System.Linq;
using System.Collections.Generic;
using PX.Objects.Common;
using PX.Objects.AM.GraphExtensions;
using PX.Objects.CS;

namespace PX.Objects.AM
{
	public abstract class ProdMaintBase<TGraph> : PXGraph<TGraph, AMProdItem>
		where TGraph : ProdMaintBase<TGraph>, new()
	{
		[PXHidden]
		public PXSetup<AMPSetup> ampsetup;

		[PXCopyPasteHiddenView]
		public SelectFrom<AMProdItemRelated>
			.Where<Brackets<AMProdItem.parentOrderType.FromCurrent.IsNotNull
					.And<AMProdItem.parentOrdID.FromCurrent.IsNotNull>
					.And<AMProdItemRelated.orderType.IsEqual<AMProdItem.parentOrderType.FromCurrent>>
					.And<AMProdItemRelated.prodOrdID.IsEqual<AMProdItem.parentOrdID.FromCurrent>>>
				.Or<Brackets<AMProdItemRelated.parentOrderType.IsEqual<AMProdItem.orderType.FromCurrent>
					.And<AMProdItemRelated.parentOrdID.IsEqual<AMProdItem.prodOrdID.FromCurrent>>>>>
			.OrderBy<Asc<AMProdItemRelated.prodOrdID>>.View relatedProdOrders;

		public ProdMaintBase()
		{
			relatedProdOrders.AllowDelete =
				relatedProdOrders.AllowUpdate =
					relatedProdOrders.AllowInsert = false;
		}

		#region CACHE ATTACHED

		[PXMergeAttributes(Method = MergeMethod.Append)]
		[PXFormula(typeof(Parent<AMProdOper.totalQty>))]
		protected virtual void _(Events.CacheAttached<AMProdMatl.baseOperTotalQty> e) { }

		[PXMergeAttributes(Method = MergeMethod.Append)]
		[PXFormula(typeof(Switch<Case<Where<AMProdMatl.qtyRoundUp, Equal<True>>,
				MathCeiling<Switch<Case<Where<AMProdMatl.batchSize, Equal<decimal0>>, Mult<AMProdMatl.qtyReq, Add<decimal1, AMProdMatl.scrapFactor>>>,
					Mult<Mult<AMProdMatl.qtyReq, Add<decimal1, AMProdMatl.scrapFactor>>, Div<AMProdMatl.baseOperTotalQty, AMProdMatl.batchSize>>>>>,
				Switch<Case<Where<AMProdMatl.batchSize, Equal<decimal0>>, Mult<AMProdMatl.qtyReq, Add<decimal1, AMProdMatl.scrapFactor>>>,
					Mult<Mult<AMProdMatl.qtyReq, Add<decimal1, AMProdMatl.scrapFactor>>, Div<AMProdMatl.baseOperTotalQty, AMProdMatl.batchSize>>>>))]
		protected virtual void _(Events.CacheAttached<AMProdMatl.totalQtyRequired> e) { }

		#endregion

		/// <summary>
		/// Clear Product and Parent references of the specified Production Order
		/// </summary>
		/// <param name="amProdItem"></param>
		private AMProdItem ClearProductParentReferences(AMProdItem amProdItem)
		{
			if(amProdItem == null)
				return null;

			PXCache prodItemCache = Caches[typeof(AMProdItem)];
			if (prodItemCache.GetStatus(amProdItem).IsNotIn(PXEntryStatus.InsertedDeleted, PXEntryStatus.Deleted))
			{
				amProdItem = ModifyProductAndParentReferences(amProdItem, null, null, null, null);
				amProdItem = (AMProdItem)prodItemCache.Update(amProdItem);
				UndoSupplyProdAllocationType(amProdItem);
				amProdItem = prodItemCache.LocateElse(amProdItem);
			}
			return amProdItem;
		}

		/// <summary>
		/// Move Product reference to all the children to the specified Production Order
		/// Used when a subassembly material is removed.
		/// Subassembly and it's children will move Product Order control to the removing Subassembly
		/// </summary>
		/// <param name="amProdItem"></param>
		protected virtual void MoveProductReferenceControl(AMProdItem amProdItem)
		{
			if(amProdItem.ParentOrdID == null || amProdItem.ParentOrderType == null)
				return;

			amProdItem = ClearProductParentReferences(amProdItem);
			MoveChildrenProductControlTopDown(Utilities.Clone<AMProdItem, AMProdItemRelated>(this, amProdItem), amProdItem.OrderType, amProdItem.ProdOrdID);
		}

		/// <inheritdoc cref="MoveProductReferenceControl(AMProdItem)"/>
		/// <param name="amProdItem">Child Order</param>
		/// <param name="toProductOrdType">To Product Order's Order Type</param>
		/// <param name="toProductProdOrdId">To Product Order's Production Order</param>
		protected virtual void MoveChildrenProductControlTopDown(AMProdItemRelated amProdItem, string toProductOrdType, string toProductProdOrdId)
		{
			if (relatedProdOrders.Cache.GetStatus(amProdItem).IsIn(PXEntryStatus.InsertedDeleted, PXEntryStatus.Deleted)  || amProdItem.OrderType == null || amProdItem.ProdOrdID == null)
				return;

			foreach (AMProdItemRelated child in PXSelect<AMProdItemRelated,
				Where<Where2<Where<AMProdItemRelated.parentOrderType, Equal<Required<AMProdItemRelated.parentOrderType>>,
						And<AMProdItemRelated.parentOrderType, IsNotNull>>,
					And<Where<AMProdItemRelated.parentOrdID, Equal<Required<AMProdItemRelated.parentOrdID>>,
						And<AMProdItemRelated.parentOrdID, IsNotNull>>>>>>
				.Select(this, amProdItem.OrderType, amProdItem.ProdOrdID))
			{
				AMProdItemRelated childItemRelated = ModifyProductAndParentReferences(child, child.ParentOrderType, child.ParentOrdID, toProductOrdType, toProductProdOrdId);
				MoveChildrenProductControlTopDown(relatedProdOrders.Update(childItemRelated), toProductOrdType, toProductProdOrdId);
			}
		}

		/// <summary>
		/// Change Product and Parent Order references in a given Production Item
		/// </summary>
		/// <param name="relatedOrder">order to modify</param>
		/// <param name="parentOrderType">New Parent Order Type</param>
		/// <param name="parentOrdId">New Parent Order ID</param>
		/// <param name="productOrderType">New Product Order Type</param>
		/// <param name="productOrdId">New Product Order ID</param>
		/// <returns></returns>
		protected virtual AMProdItemRelated ModifyProductAndParentReferences(AMProdItemRelated relatedOrder, string parentOrderType, string parentOrdId, string productOrderType, string productOrdId)
		{
			if (relatedOrder?.InventoryID == null)
			{
				return relatedOrder;
			}

			relatedOrder.ParentOrderType = parentOrderType;
			relatedOrder.ParentOrdID = parentOrdId;
			relatedOrder.ProductOrderType = productOrderType;
			relatedOrder.ProductOrdID = productOrdId;
			return relatedOrder;
		}

		/// <inheritdoc cref="ModifyProductAndParentReferences(AMProdItemRelated, string, string, string, string)"/>
		protected virtual AMProdItem ModifyProductAndParentReferences(AMProdItem relatedOrder, string parentOrderType, string parentOrdId, string productOrderType, string productOrdId)
		{
			if (relatedOrder?.InventoryID == null)
			{
				return relatedOrder;
			}

			relatedOrder.ParentOrderType = parentOrderType;
			relatedOrder.ParentOrdID = parentOrdId;
			relatedOrder.ProductOrderType = productOrderType;
			relatedOrder.ProductOrdID = productOrdId;
			return relatedOrder;
		}

		/// <summary>
		/// Remove Product and parent references to  it and it's children
		/// Used when a linked Production Order is removed.
		/// </summary>
		/// <param name="amProdItem">The top level Production to remove references from it and it's children</param>
		protected virtual void RemoveProductAndParentReferences(AMProdItem amProdItem)
		{
			amProdItem = ClearProductParentReferences(amProdItem);
			RemoveChildrenProductAndParentReferencesTopDown(Utilities.Clone<AMProdItem, AMProdItemRelated>(this, amProdItem));
		}

		/// <summary>
		/// Remove Product and parent references to  it and it's children
		/// Used when a linked Production Order is removed.
		/// </summary>
		/// <param name="amProdItem">The top level Production to remove references from it and it's children</param>
		protected virtual void RemoveChildrenProductAndParentReferencesTopDown(AMProdItemRelated amProdItem)
		{
			if (relatedProdOrders.Cache.GetStatus(amProdItem) == PXEntryStatus.InsertedDeleted || amProdItem.OrderType == null || amProdItem.ProdOrdID == null)
				return;

			foreach (var child in PXSelectJoin<AMProdItemRelated,
				InnerJoin<AMProdItem, On<AMProdItemRelated.orderType, Equal<AMProdItem.orderType>,
					And<AMProdItemRelated.prodOrdID, Equal<AMProdItem.prodOrdID>>>>,
				Where<Where2<Where<AMProdItemRelated.parentOrderType, Equal<Required<AMProdItemRelated.parentOrderType>>,
						And<AMProdItemRelated.parentOrderType, IsNotNull>>,
					And<Where<AMProdItemRelated.parentOrdID, Equal<Required<AMProdItemRelated.parentOrdID>>,
						And<AMProdItemRelated.parentOrdID, IsNotNull>>>>>>
				.Select(this, amProdItem.OrderType, amProdItem.ProdOrdID))
			{
				UndoSupplyProdAllocationTypeForRelatedItems(child.GetItem<AMProdItem>());
				AMProdItemRelated childItemRelated = RemoveProductAndParentReferences((AMProdItemRelated)relatedProdOrders.Cache.Locate(child.GetItem<AMProdItemRelated>()) ?? child.GetItem<AMProdItemRelated>());
				childItemRelated = relatedProdOrders.Update(childItemRelated);
				RemoveChildrenProductAndParentReferencesTopDown(childItemRelated);
			}
		}

		/// <inheritdoc cref="RemoveProductAndParentReferences(AMProdItem)"/>
		protected virtual AMProdItemRelated RemoveProductAndParentReferences(AMProdItemRelated relatedOrder)
		{
			relatedOrder.DemandPlanID = null;
			return ModifyProductAndParentReferences(relatedOrder, null, null, null, null);
		}

		/// <summary>
		/// Changes product reference of the production order item and it's children
		/// </summary>
		/// <param name="prodItem">Production Order to change product reference</param>
		/// <param name="productOrderType">Changing Product Order Type</param>
		/// <param name="productOrdID">Changing Product Order ID</param>
		protected virtual void ChangeProductReference(AMProdItem prodItem, string productOrderType, string productOrdID)
		{
			if(prodItem == null)
				return;
			PXCache prodItemCache = Caches[typeof(AMProdItem)];
			if (prodItemCache.GetStatus(prodItem).IsNotIn(PXEntryStatus.InsertedDeleted, PXEntryStatus.Deleted))
			{
				prodItem.ProductOrderType = productOrderType;
				prodItem.ProductOrdID = productOrdID;
				prodItem = (AMProdItem)prodItemCache.Update(prodItem);
			}

			foreach(AMProdItemRelated child in PXSelect<AMProdItemRelated,
				Where<AMProdItemRelated.productOrderType, Equal<Required<AMProdItemRelated.productOrderType>>,
					And<AMProdItemRelated.productOrdID, Equal<Required<AMProdItemRelated.productOrdID>>>>>
				.Select(this, prodItem.OrderType, prodItem.ProdOrdID))
			{
				child.ProductOrderType = productOrderType;
				child.ProductOrdID = productOrdID;
				relatedProdOrders.Update(child);
			}
		}

		/// <summary>
		/// Modify allocation type in the case of a linked production order is unlinked
		/// </summary>
		/// <param name="relatedOrder"></param>
		protected virtual void UndoSupplyProdAllocationType(AMProdItem relatedOrder)
		{
			if (relatedOrder == null || Caches[typeof(AMProdItem)].GetStatus(relatedOrder) == PXEntryStatus.InsertedDeleted ||
				relatedOrder.OrderType == null || relatedOrder.ProdOrdID == null)
				return;
			relatedOrder.SupplyType = ProductionSupplyType.Inventory;
			relatedOrder = (AMProdItem)Caches[typeof(AMProdItem)].Update(relatedOrder);
			var prodItemSplitsCache = Caches[typeof(AMProdItemSplit)];
			// update after Prod Item
			foreach (AMProdItemSplit prodItemSplit in PXSelect<AMProdItemSplit,
				Where<AMProdItemSplit.orderType, Equal<Required<AMProdItemSplit.orderType>>,
			And<AMProdItemSplit.prodOrdID, Equal<Required<AMProdItemSplit.prodOrdID>>>>>.Select(this, relatedOrder.OrderType, relatedOrder.ProdOrdID))
			{
				// Triggers AMProdItemSplitPlan
				prodItemSplitsCache.RaiseRowUpdated(prodItemSplit, prodItemSplit);
			}
		}

		/// <summary>
		/// Modify allocation type in the case of a linked production order is unlinked
		/// </summary>
		/// <param name="relatedProdOrder"></param>
		protected virtual void UndoSupplyProdAllocationTypeForRelatedItems(AMProdItem relatedProdOrder)
		{
			var prodItemCache = Caches[typeof(AMProdItem)];
			if (relatedProdOrder == null)
				return;

			var currentProdOrd = prodItemCache.Current;
			UndoSupplyProdAllocationType(relatedProdOrder);

			var cachedProdItem = prodItemCache.LocateElse(relatedProdOrder);
			if(prodItemCache.GetStatus(cachedProdItem) == PXEntryStatus.Updated)
			{
				var clonedProdItemRelated = Utilities.Clone<AMProdItem, AMProdItemRelated>(this, cachedProdItem);
				relatedProdOrders.Update(clonedProdItemRelated);
			}

			prodItemCache.Remove(cachedProdItem);
			prodItemCache.Current = currentProdOrd;
		}

		public virtual string GetMaterialStatus(AMProdItem prodItem, AMProdMatl prodMatl, bool forceComplete = false)
			=> GetExtension<ProductionOrderBaseProdMaintExt>()?.GetMaterialStatus(prodItem, prodMatl, forceComplete);

		public virtual void SetAllMaterialStatus(AMProdItem prodItem, bool forceComplete = false)
		{
			if (prodItem?.ProdOrdID == null) return;

			UpdateMaterialAllocationOnForceComplete(prodItem, forceComplete);
			foreach (AMProdMatl productionMaterial in SelectFrom<AMProdMatl>
				.Where<AMProdMatl.orderType.IsEqual<@P.AsString.Fixed.ASCII>
					.And<AMProdMatl.prodOrdID.IsEqual<@AMP.AsUnicodeString>>>
				.View.Select(this, prodItem.OrderType, prodItem.ProdOrdID))
			{
				SetMaterialStatus(prodItem, productionMaterial, forceComplete);
			}
		}

		public virtual void SetMaterialStatus(AMProdItem prodItem, AMProdMatl productionMaterial, bool forceComplete = false)
		{
			if (prodItem?.ProdOrdID == null) return;

			var cachedMatl = Caches[typeof(AMProdMatl)].LocateElse(productionMaterial);
			if (cachedMatl == null) return;

			var matlStatus = GetMaterialStatus(prodItem, productionMaterial, forceComplete);
			if (matlStatus != null && matlStatus != cachedMatl.StatusID)
			{
				cachedMatl.StatusID = matlStatus;
				if (!string.IsNullOrEmpty(cachedMatl.LotSerialNbr))
				{
					cachedMatl.LotSerialNbr = null;
				}

				Caches[typeof(AMProdMatl)].Update(cachedMatl);
			}
		}

		/// <summary>
		/// Update material status on force complete.
		/// </summary>
		/// <param name="prodItem"></param>
		protected virtual void UpdateMaterialAllocationOnForceComplete(AMProdItem prodItem, bool forceComplete)
		{
			if (forceComplete)
			{
				foreach (AMProdMatlSplit split in SelectFrom<AMProdMatlSplit>
										.Where<AMProdMatlSplit.orderType.IsEqual<@P.AsString.Fixed.ASCII>
											.And<AMProdMatlSplit.prodOrdID.IsEqual<@AMP.AsUnicodeString>
											.And<AMProdMatlSplit.isAllocated.IsEqual<True>>>>
										.View.Select(this, prodItem.OrderType, prodItem.ProdOrdID).RowCast<AMProdMatlSplit>())
				{
					split.IsAllocated = false;
				}
			}
		}

		/// <summary>
		/// Update Production Material's Supply production order's due date
		/// </summary>
		public static void UpdateProdOrderSupplyDueDate(PXGraph graph, List<long> demandPlanIDs)
		{
			if(demandPlanIDs == null || demandPlanIDs.Count == 0) return;

			PXCache planCache = graph.Caches[typeof(INItemPlan)];
			PXCache cache = graph.Caches[typeof(AMProdItemRelated)];
			INItemPlan[] updatedPlans = planCache.Updated.RowCast<INItemPlan>().Where(t => t.PlanID != null && t.PlanID.GetValueOrDefault().IsIn(demandPlanIDs)).ToArray();
			if(!updatedPlans.Any_()) return;

			foreach (PXResult<AMProdItemSplit, INItemPlan, AMProdItemRelated> split in PXSelectJoin<AMProdItemSplit,
				InnerJoin<INItemPlan, On<AMProdItemSplit.FK.ItemPlan>,
				InnerJoin<AMProdItemRelated, On<AMProdItemRelated.orderType, Equal<AMProdItemSplit.orderType>,
					And<AMProdItemRelated.prodOrdID, Equal<AMProdItemSplit.prodOrdID>>>>>,
				Where<INItemPlan.planType, In3<INPlanConstants.planMB, INPlanConstants.planMC, INPlanConstants.planMD, INPlanConstants.planME>,
				And<AMProdItemRelated.demandPlanID, In<Required<AMProdItemRelated.demandPlanID>>,
				And<AMProdItemRelated.statusID, NotIn3<ProductionOrderStatus.closed, ProductionOrderStatus.cancel, ProductionOrderStatus.locked>>>>>.Select(graph, demandPlanIDs))
			{
				INItemPlan plan = split;
				AMProdItemRelated prodItemRelated = split;
				if(prodItemRelated?.ProdOrdID == null) continue;

				INItemPlan cachedPlan = updatedPlans.FirstOrDefault(t => t.PlanID == prodItemRelated.DemandPlanID);
				if(cachedPlan?.PlanDate == plan.PlanDate) continue;

				plan = cachedPlan?.PlanDate != null? cachedPlan: plan;
				DateTime? dueDate = plan?.PlanDate; 
				prodItemRelated.DueDate = dueDate;
				cache.Update(prodItemRelated);
			}
		}

		/// <inheritdoc cref="UpdateProdOrderSupplyDueDate(PXGraph, List{long})"/>
		protected virtual void UpdateProdOrderSupplyDueDate(AMProdItem parentProdItem)
		{
			if(parentProdItem == null) return;

			List<long> planIds = new List<long>();
			PXCache splitCache = this.Caches<AMProdMatlSplit>();
			foreach(AMProdMatlSplit split in SelectFrom<AMProdMatlSplit>
				.Where<AMProdMatlSplit.orderType.IsEqual<@P.AsString.Fixed.ASCII>
					.And<AMProdMatlSplit.prodOrdID.IsEqual<@AMP.AsUnicodeString>>
					.And<AMProdMatlSplit.aMProdOrdID.IsNotNull>>
				.AggregateTo<GroupBy<AMProdMatlSplit.orderType>,
					GroupBy<AMProdMatlSplit.prodOrdID>,
					GroupBy<AMProdMatlSplit.operationID>,
					GroupBy<AMProdMatlSplit.lineID>,
					Min<AMProdMatlSplit.planID>>
				.View.Select(this, parentProdItem.OrderType, parentProdItem.ProdOrdID))
			{
				var origSplit = (AMProdMatlSplit)splitCache.GetOriginal(split)?? split;
				if(split.TranDate == origSplit?.TranDate || split.PlanID == null) continue;

				planIds.Add(split.PlanID.GetValueOrDefault());
			}

			UpdateProdOrderSupplyDueDate(this, planIds);
		}

		public virtual void SetProductionOrderStatus(AMProdItem prodItem, string newStatusID)
		{
			if (prodItem == null
			|| string.IsNullOrWhiteSpace(prodItem.OrderType))
			{
				throw new PXArgumentException(nameof(prodItem));
			}
			if (string.IsNullOrWhiteSpace(prodItem.StatusID))
			{
				throw new PXArgumentException(nameof(prodItem.StatusID));
			}

			var origStatusID = prodItem.StatusID;
			PXCache prodItemCache = Caches[typeof(AMProdItem)];

			try
			{
				var newProdEvent = new AMProdEvnt();
				AMProdTotal amProdTotal = SelectFrom<AMProdTotal>.
					Where<AMProdTotal.orderType.IsEqual<@P.AsString.Fixed.ASCII>.
						And<AMProdTotal.prodOrdID.IsEqual<@AMP.AsUnicodeString>>>.
					View.Select(this, prodItem.OrderType, prodItem.ProdOrdID);

				switch (newStatusID)
				{
					case ProductionOrderStatus.Planned:
						prodItem.RelDate = null;
						newProdEvent = ProductionEventHelper.BuildStatusEvent(prodItemCache, prodItem, origStatusID, newStatusID);
						ProductionTransactionHelper.UpdatePlannedProductionTotals(this, prodItem, amProdTotal);
						break;
					case ProductionOrderStatus.Released:

						if (prodItem.DetailSource == ProductionDetailSource.Configuration)
						{
							// If order is marked as a configuration - the configuration must be complete before releasing
							AMConfigurationResults config = SelectFrom<AMConfigurationResults>.
								Where<AMConfigurationResults.prodOrderType.IsEqual<@P.AsString.Fixed.ASCII>.
									And<AMConfigurationResults.prodOrderNbr.IsEqual<@AMP.AsUnicodeString>>>
								.View.Select(this, prodItem.OrderType, prodItem.ProdOrdID);
							if (config == null || !config.Completed.GetValueOrDefault())
							{
								throw new PXException(Messages.ProdConfigNotFinish, prodItem.OrderType.TrimIfNotNullEmpty(), prodItem.ProdOrdID.TrimIfNotNullEmpty());
							}
						}

						prodItem.RelDate = Accessinfo.BusinessDate;
						newProdEvent = ProductionEventHelper.BuildStatusEvent(prodItemCache, prodItem, origStatusID, newStatusID);
						BOMCostRoll.UpdatePlannedMaterialCosts(this, prodItem);
						ProductionTransactionHelper.UpdatePlannedProductionTotals(this, prodItem, amProdTotal);
						break;
					case ProductionOrderStatus.Completed:
						prodItem.Completed = true;
						newProdEvent = ProductionEventHelper.BuildStatusEvent(prodItemCache, prodItem, origStatusID, newStatusID);
						break;
					case ProductionOrderStatus.Hold:
						newProdEvent = ProductionEventHelper.BuildStatusEvent(prodItemCache, prodItem, origStatusID, newStatusID);
						break;
					case ProductionOrderStatus.Cancel:
						prodItem.Canceled = true;
						ProductionTransactionHelper.UpdateProdOperActualCostTotals(this, prodItem);
						newProdEvent = ProductionEventHelper.BuildStatusEvent(prodItemCache, prodItem, origStatusID, newStatusID);
						break;
					case ProductionOrderStatus.Closed:
						prodItem.Closed = true;
						ProductionTransactionHelper.UpdateProdOperActualCostTotals(this, prodItem);
						newProdEvent = ProductionEventHelper.BuildStatusEvent(prodItemCache, prodItem, origStatusID, newStatusID);
						break;
				}

				prodItem.TranDate = this.Accessinfo.BusinessDate;

				if (prodItem.DemandPlanID != null)
				{
					var itemPlan = IN.INItemPlan.PK.Find(this, prodItem.DemandPlanID);
					if (itemPlan == null)
					{
						prodItem.DemandPlanID = null;
					}
				}
				prodItem = (AMProdItem)this.Caches[typeof(AMProdItem)].Update(prodItem);

				foreach (AMProdItemSplit prodItemSplit in PXSelect<AMProdItemSplit,
				Where<AMProdItemSplit.orderType, Equal<Required<AMProdItemSplit.orderType>>,
				And<AMProdItemSplit.prodOrdID, Equal<Required<AMProdItemSplit.prodOrdID>>>>>
				.Select(this, prodItem.OrderType, prodItem.ProdOrdID))
				{
					prodItemSplit.StatusID = prodItem.StatusID;
					this.Caches[typeof(AMProdItemSplit)].Update(prodItemSplit);
				}

				SetAllOperationStatus(prodItem, newStatusID);
				PXTrace.WriteInformation(Messages.GetLocal(Messages.ProductionOrderStatusUpdatedTo,
				prodItem.OrderType.TrimIfNotNullEmpty(),
				prodItem.ProdOrdID.TrimIfNotNullEmpty(),
				ProductionOrderStatus.GetStatusDescription(prodItemCache, prodItem.StatusID)));

				if (newProdEvent != null && !string.IsNullOrWhiteSpace(newProdEvent.ProdOrdID))
				{
					if (this.Caches[typeof(AMProdItem)].Current == null)
					{
						this.Caches[typeof(AMProdItem)].Current = prodItem;
					}
					this.Caches[typeof(AMProdEvnt)].Insert(newProdEvent);
				}
			}
			catch (Exception e)
			{
				PXTraceHelper.PxTraceException(e);
				throw new PXException(Messages.GetLocal(Messages.ProductionOrderStatusChangeError,
											prodItem.OrderType.TrimIfNotNullEmpty(),
											prodItem.ProdOrdID.TrimIfNotNullEmpty(),
											ProductionOrderStatus.GetStatusDescription(prodItemCache, origStatusID),
											ProductionOrderStatus.GetStatusDescription(prodItemCache, newStatusID),
											e.Message));
			}
		}

		protected virtual AMProdOper SetOperationStatus(AMProdItem prodItem, AMProdOper operation, string newStatusID)
		{
			if (prodItem?.ProdOrdID == null || operation?.OperationCD == null || string.IsNullOrWhiteSpace(newStatusID))
			{
				return operation;
			}

			operation.StatusID = newStatusID;
			switch (newStatusID)
			{
				case ProductionOrderStatus.Planned:
					break;
				case ProductionOrderStatus.Released:
					if (prodItem.FirstOperationID == operation.OperationID)
					{
						operation.QtytoProd = prodItem.QtytoProd;
						operation.BaseQtytoProd = prodItem.BaseQtytoProd;
					}
					break;
				case ProductionOrderStatus.InProcess:
					break;
				case ProductionOrderStatus.Completed:
					operation.ActEndDate = Common.Dates.Now;
					break;
			}

			return (AMProdOper)Caches[typeof(AMProdOper)].Update(operation);
		}

		protected virtual void SetAllOperationStatus(AMProdItem prodItem, string newStatusID)
		{
			if (prodItem?.ProdOrdID == null || string.IsNullOrWhiteSpace(newStatusID))
			{
				return;
			}

			foreach (AMProdOper operation in PXSelectReadonly<AMProdOper,
			Where<AMProdOper.orderType, Equal<Required<AMProdOper.orderType>>,
			And<AMProdOper.prodOrdID, Equal<Required<AMProdOper.prodOrdID>>>>
			>.Select(this, prodItem.OrderType, prodItem.ProdOrdID))
			{
				Caches[typeof(AMProdOper)].Current = SetOperationStatus(prodItem, Caches[typeof(AMProdOper)].LocateElse(operation), newStatusID);
			}
		}

		public virtual void EndProductionOrder(AMProdItem prodItem, FinancialPeriod financialPeriod, WIPAdjustmentEntry wipAdjustmentEntry)
		{
			if (prodItem?.ProdOrdID == null)
			{
				return;
			}
			var prodItemCache = Caches[typeof(AMProdItem)];

			foreach (AMProdMatlSplit prodMatlSplit in PXSelect<AMProdMatlSplit,
			Where<AMProdMatlSplit.orderType, Equal<Required<AMProdMatlSplit.orderType>>,
			And<AMProdMatlSplit.prodOrdID, Equal<Required<AMProdMatlSplit.prodOrdID>>
			>>>.Select(this, prodItem?.OrderType, prodItem?.ProdOrdID))
			{
				if (prodMatlSplit == null)
				{
					continue;
				}

				Caches[typeof(AMProdMatlSplit)].Delete(prodMatlSplit);
			}

			var needsWipAdjustment = prodItem.WIPBalance.GetValueOrDefault() != 0;
			if (!needsWipAdjustment)
			{
				return;
			}

			if (financialPeriod == null || string.IsNullOrWhiteSpace(financialPeriod.FinancialPeriodID))
			{
				DateTime financialDate = wipAdjustmentEntry == null
				? this.Accessinfo.BusinessDate.GetValueOrDefault()
				: wipAdjustmentEntry.Accessinfo.BusinessDate.GetValueOrDefault();
				financialPeriod = new FinancialPeriod
				{
					FinancialPeriodID = ProductionTransactionHelper.PeriodFromDate(this, financialDate)
				};
			}

			if (wipAdjustmentEntry == null)
			{
				wipAdjustmentEntry = CreateInstance<WIPAdjustmentEntry>();
			}

			wipAdjustmentEntry.ampsetup.Current.RequireControlTotal = false;

			if (wipAdjustmentEntry.batch.Current == null)
			{
				var aAMBatch = wipAdjustmentEntry.batch.Insert();
				aAMBatch.Hold = false;
				aAMBatch.FinPeriodID = financialPeriod.FinancialPeriodID;
				aAMBatch.TranDesc = AMTranType.GetTranDescription(AMTranType.WIPvariance);
				wipAdjustmentEntry.batch.Update(aAMBatch);
			}

			var ammTranWipVar = wipAdjustmentEntry.transactions.Insert();
			ammTranWipVar.OrderType = prodItem.OrderType;
			ammTranWipVar.ProdOrdID = prodItem.ProdOrdID;

			ammTranWipVar.OperationID = prodItem.LastOperationID;
			ammTranWipVar.TranAmt = prodItem.WIPBalance * -1;
			ammTranWipVar.TranType = AMTranType.WIPvariance;

			ammTranWipVar.TranDesc = $"{AMTranType.GetTranDescription(AMTranType.WIPvariance)} - {prodItem.OrderType} {prodItem.ProdOrdID}";
			if (prodItem.Canceled == true
			&& !string.IsNullOrWhiteSpace(ProductionOrderStatus.GetStatusDescription(prodItemCache, prodItem.StatusID)))
			{
				ammTranWipVar.TranDesc = Messages.GetLocal(Messages.StatusChangedTo, ammTranWipVar.TranDesc, ProductionOrderStatus.GetStatusDescription(prodItemCache, prodItem.StatusID));
			}
			ammTranWipVar.FinPeriodID = financialPeriod.FinancialPeriodID;
			ammTranWipVar.WIPAcctID = prodItem.WIPAcctID;
			ammTranWipVar.WIPSubID = prodItem.WIPSubID;
			ammTranWipVar.AcctID = prodItem.WIPVarianceAcctID;
			ammTranWipVar.SubID = prodItem.WIPVarianceSubID;
			wipAdjustmentEntry.transactions.Update(ammTranWipVar);
		}

		public virtual void DeleteProductionSchedule(AMProdItem prodItem, ProductionScheduleEngine scheduleEngine)
		{
			scheduleEngine.DeleteSchedule(prodItem);
			if (scheduleEngine.IsDirty)
			{
				scheduleEngine.Persist();
			}
		}

		public static AMProdItem RaiseProdItemEvent(PXGraph graph, AMProdItem doc, SelectedEntityEvent<AMProdItem> prodEvent)
		{
			var productionItemCache = graph.Caches[typeof(AMProdItem)];
			var productionItem = productionItemCache.Locate(doc) as AMProdItem;

			if (productionItem == null)
			{
				productionItemCache.Hold(doc);
				productionItem = doc;
			}

			prodEvent.FireOn(graph, productionItem);
			productionItemCache.Update(productionItem);
			return productionItem;
		}
		public override void Persist()
		{
			PXCache cache = Caches[typeof(AMProdItem)];
			var current = (AMProdItem)cache.Current;
			var prodItemCacheStatus = cache.GetStatus(current);
			if (current != null && cache.GetStatus(current) == PXEntryStatus.Updated)
			{
				var original = (AMProdItem)cache.GetOriginal(current);
				if (original != null && current.Hold.GetValueOrDefault() != original.Hold.GetValueOrDefault())
				{
					var putOnHold = current.Hold.GetValueOrDefault() && !original.Hold.GetValueOrDefault();
					var prodEvent = ProductionEventHelper.BuildStatusEvent(cache, current, original.StatusID, current.StatusID,
					putOnHold ? ProductionEventType.OrderPlaceOnHold : ProductionEventType.OrderRemoveFromHold);
					if (prodEvent?.Description != null)
					{
						this.Caches[typeof(AMProdEvnt)].Insert(prodEvent);
					}
				}
			}

			if(current != null) UpdateProdOrderSupplyDueDate(current);

			if (prodItemCacheStatus == PXEntryStatus.Inserted)
			{
				var setup = (AMPSetup)ampsetup.Select();
				cache.SetValueExt<AMProdItem.isOnTimeOverhead>((AMProdItem)cache.Current, setup?.UseNewReleaseProcess); 
			}

			base.Persist();
		}

		protected virtual void _(Events.RowSelected<AMProdItem> e)
		{
			var amProdItem = e.Row;
			var editableOrder = amProdItem.Released == false || amProdItem.Hold.GetValueOrDefault() || ((IsImport || IsContractBasedAPI)
				&& amProdItem.Released == true && amProdItem.Completed == false && amProdItem.Canceled == false);
            var firmSchedule = amProdItem.FirmSchedule.GetValueOrDefault();
			bool isDatesEditable = IsUserDatesEditable(amProdItem);
			PXUIFieldAttribute.SetEnabled<AMProdItem.schedulingMethod>(e.Cache, null, editableOrder && !firmSchedule);
			PXUIFieldAttribute.SetEnabled<AMProdItem.startDate>(e.Cache, null, isDatesEditable);
			PXUIFieldAttribute.SetEnabled<AMProdItem.endDate>(e.Cache, null, isDatesEditable);
			PXUIFieldAttribute.SetVisible<AMProdItem.productOrderType>(e.Cache, null, !string.IsNullOrEmpty(amProdItem.ProductOrderType));
			PXUIFieldAttribute.SetVisible<AMProdItem.productOrdID>(e.Cache, null, !string.IsNullOrEmpty(amProdItem.ProductOrdID));
		}

		protected virtual bool IsUserDatesEditable(AMProdItem amProdItem, AMProdOper prodOper = null)
		{
			if (amProdItem == null)
            {
                return false;
            }

			var editableOrder = amProdItem.Released == false || amProdItem.Hold.GetValueOrDefault() || ((IsImport || IsContractBasedAPI)
				&& amProdItem.Released == true && amProdItem.Completed == false && amProdItem.Canceled == false);
            var firmSchedule = amProdItem.FirmSchedule.GetValueOrDefault();
			var userDates = amProdItem.SchedulingMethod == ScheduleMethod.UserDates;
			return userDates && editableOrder && !firmSchedule && (prodOper?.StatusID == null || prodOper.StatusID != ProductionOrderStatus.Completed);
		}
		protected virtual void _(Events.FieldUpdated<AMProdMatl.subcontractSource> e)
        {
            var prodMatl = (AMProdMatl)e.Row;
            if (prodMatl?.SubcontractSource != null && prodMatl.MaterialType == AMMaterialType.Subcontract)
            {
                prodMatl.POCreate = prodMatl.SubcontractSource.IsIn(AMSubcontractSource.Purchase, AMSubcontractSource.PurchaseAndMove);
            }
        }

		protected virtual void _(Events.FieldVerifying<AMProdMatl.subcontractSource> e)
        {
            var prodMatl = (AMProdMatl)e.Row;
            var newContractSource = (int)e.NewValue;
            if (prodMatl?.MaterialType == null)
            {
                return;
            }

            if (prodMatl.MaterialType == AMMaterialType.Regular && newContractSource != AMSubcontractSource.None)
            {
                e.NewValue = AMSubcontractSource.None;
                e.Cancel = true;
            }
            else if (prodMatl.MaterialType == AMMaterialType.Subcontract && newContractSource == AMSubcontractSource.None)
            {
                e.NewValue = prodMatl.SubcontractSource;
                e.Cancel = true;
            }
			else if (prodMatl.MaterialType == AMMaterialType.Subcontract && newContractSource == AMSubcontractSource.PurchaseAndMove)
            {
				foreach(AMProdMatl sibling in PXParentAttribute.SelectSiblings(Caches[typeof(AMProdMatl)], prodMatl, typeof(AMProdOper)))
				{
					if (sibling != null && sibling.MaterialType == AMMaterialType.Subcontract && sibling.SubcontractSource == AMSubcontractSource.PurchaseAndMove)
					{
						e.Cache.RaiseExceptionHandling<AMProdMatl.subcontractSource>(prodMatl, AMSubcontractSource.None,
							new PXSetPropertyException<AMProdMatl.subcontractSource>(Messages.OnePoNMoveLinePerOper));
						e.NewValue = AMSubcontractSource.None;
						e.Cancel = true;
						break;
					}
				}
            }
			var currentValue = (int)e.NewValue;
			if (prodMatl.MaterialType == AMMaterialType.Subcontract && currentValue == AMSubcontractSource.None && prodMatl.SubcontractSource != AMSubcontractSource.None)
			{
				e.NewValue = prodMatl.SubcontractSource;
				e.Cancel = true;
			}
		}

		#region Actions
		public PXInitializeState<AMProdItem> initializeState;

		public PXAction<AMProdItem> putOnHold;
		[PXUIField(DisplayName = "Hold", MapEnableRights = PXCacheRights.Select, MapViewRights = PXCacheRights.Select)]
		[PXButton]
		public virtual IEnumerable PutOnHold(PXAdapter adapter) => adapter.Get();

		public PXAction<AMProdItem> releaseFromHold;
		[PXUIField(DisplayName = "Remove Hold", MapEnableRights = PXCacheRights.Select, MapViewRights = PXCacheRights.Select)]
		[PXButton]
		public virtual IEnumerable ReleaseFromHold(PXAdapter adapter)
		{
			PXCache cache = Caches[typeof(AMProdItem)];
			var current = (AMProdItem)cache.Current;
			if (current != null)
			{				
				if (current.Released == true)
				{
				if (!ValidatePreassignLotSerQty(current))
					{
					throw new PXException(
						Messages.GetLocal(
							Messages.PreassignedLotSerialQuantityOutOfSync,
							UomHelper.FormatQty(GetPreassignLotSerQty(current)),
							current.OrderType, current.ProdOrdID,
							UomHelper.FormatQty(current.BaseQtytoProd)),
							PXErrorLevel.Error
							);
			}
				}
			}
			return adapter.Get();
		}

		protected virtual bool ValidatePreassignLotSerQty(AMProdItem item)
		{
			var preassignLotSerQty = GetPreassignLotSerQty(item);
			return preassignLotSerQty == null || item.BaseQtytoProd == preassignLotSerQty;
		}

		protected virtual decimal? GetPreassignLotSerQty(AMProdItem item)
		{
			if (InventoryHelper.LotSerialTrackingFeatureEnabled && item.PreassignLotSerial == true)
			{
				PXResultset<AMProdItemSplit> splits = PXSelect<AMProdItemSplit,
				Where<AMProdItemSplit.orderType, Equal<Current<AMProdItem.orderType>>,
					And<AMProdItemSplit.prodOrdID, Equal<Current<AMProdItem.prodOrdID>>>>>.Select(this);
				if (splits != null)
				{
					return splits.RowCast<AMProdItemSplit>().Where(x => !string.IsNullOrEmpty(x.LotSerialNbr))?.Select(x => x.BaseQty)?.Sum() ?? 0m;
				}
			}
			return null;
		}

		public PXAction<AMProdItem> CriticalMatl;
		[PXUIField(DisplayName = Messages.CriticalMaterial, MapEnableRights = PXCacheRights.Select, MapViewRights = PXCacheRights.Select)]
		[PXButton]
		public virtual IEnumerable criticalMatl(PXAdapter adapter)
		{
			PXCache cache = Caches[typeof(AMProdItem)];
			var current = (AMProdItem)cache.Current;
			if (current != null)
			{
				CriticalMaterialsInq cm = PXGraph.CreateInstance<CriticalMaterialsInq>();
				cm.ProdItemRecs.Current.OrderType = current.OrderType;
				cm.ProdItemRecs.Current.ProdOrdID = current.ProdOrdID;
				cm.ProdItemRecs.Current.ShowAll = false;
				throw new PXRedirectRequiredException(cm, Messages.CriticalMaterial);
			}
			return adapter.Get();
		}

		public PXAction<AMProdItem> InventoryAllocationDetailInq;

		[PXUIField(DisplayName = "Allocation Details", MapEnableRights = PXCacheRights.Select, MapViewRights = PXCacheRights.Select)]
		[PXButton]
		public virtual IEnumerable inventoryAllocationDetailInq(PXAdapter adapter)
		{
			PXCache cache = Caches[typeof(AMProdItem)];
			var current = (AMProdItem)cache.Current;
			if (((AMProdItem)cache?.Current)?.InventoryID != null)
			{
				var allocGraph = CreateInstance<InventoryAllocDetEnq>();
				allocGraph.Filter.Current.InventoryID = current.InventoryID;
				if (InventoryHelper.SubItemFeatureEnabled)
				{
					var subItem = (INSubItem)PXSelectorAttribute.Select<AMProdItem.subItemID>(cache, current);
					if (!string.IsNullOrWhiteSpace(subItem?.SubItemCD))
					{
						allocGraph.Filter.Current.SubItemCD = subItem.SubItemCD;
					}
				}
				allocGraph.Filter.Current.SiteID = current.SiteID;
				allocGraph.RefreshTotal.Press();
				PXRedirectHelper.TryRedirect(allocGraph, PXRedirectHelper.WindowMode.New);
			}

			return adapter.Get();
		}

		public PXAction<AMProdItem> AttributesInq;
		[PXUIField(DisplayName = Messages.Attributes, MapEnableRights = PXCacheRights.Select, MapViewRights = PXCacheRights.Select)]
		[PXButton]
		public virtual IEnumerable attributesInq(PXAdapter adapter)
		{
			PXCache cache = Caches[typeof(AMProdItem)];
			var current = (AMProdItem)cache.Current;
			if (current != null)
			{
				ProductionAttributesInq.RedirectGraph(current);
			}
			return adapter.Get();
		}

		public PXAction<AMProdItem> ProductionScheduleBoardRedirect;
		[PXUIField(DisplayName = "Production Schedule Board", MapEnableRights = PXCacheRights.Select, MapViewRights = PXCacheRights.Select)]
		[PXButton]
		public virtual IEnumerable productionScheduleBoardRedirect(PXAdapter adapter)
		{
			PXCache cache = Caches[typeof(AMProdItem)];
			var current = (AMProdItem)cache.Current;
			if (current?.OrderType == null)
			{
				return adapter.Get();
			}

			ManufacturingDiagram.RedirectTo(new ManufacturingDiagram.ManufacturingDiagramFilter
			{
				OrderType = current.OrderType,
				ProdOrdId = current.ProdOrdID,
				IncludeOnHold = true
			});

			return adapter.Get();
		}

		public PXAction<AMProdItem> LateAssignmentEntry;
		[PXUIField(DisplayName = "Late Assignment", MapEnableRights = PXCacheRights.Select, MapViewRights = PXCacheRights.Select)]
		[PXButton]
		public virtual IEnumerable lateAssignmentEntry(PXAdapter adapter)
		{
			PXCache cache = Caches[typeof(AMProdItem)];
			var currentOrder = (AMProdItem)cache?.Current;
			if (currentOrder == null || cache.GetStatus(currentOrder) == PXEntryStatus.Inserted)
			{
				return adapter.Get();
			}

			LateAssignmentMaint.Redirect(currentOrder.OrderType, currentOrder.ProdOrdID, null);

			return adapter.Get();
		}

		public PXAction<AMProdItem> CreatePurchaseOrderInq;
		[PXUIField(DisplayName = Messages.CreatePurchaseOrdersInq, MapEnableRights = PXCacheRights.Select, MapViewRights = PXCacheRights.Select)]
		[PXButton]
		public virtual IEnumerable createPurchaseOrderInq(PXAdapter adapter)
		{
			PXCache cache = Caches[typeof(AMProdItem)];
			var prodItem = (AMProdItem)cache?.Current;
			if (prodItem?.InventoryID == null || cache.GetStatus(prodItem) == PXEntryStatus.Inserted)
			{
				return adapter.Get();
			}

			var poGraph = CreateInstance<POCreate>();
			var filterExt = PXCache<POCreate.POCreateFilter>.GetExtension<POCreateFilterExt>(poGraph.Filter?.Current);
			if (filterExt == null)
			{
				return adapter.Get();
			}

			filterExt.AMOrderType = prodItem.OrderType;
			filterExt.ProdOrdID = prodItem.ProdOrdID;

			PXRedirectHelper.TryRedirect(poGraph, PXRedirectHelper.WindowMode.New);

			return adapter.Get();
		}

		public PXAction<AMProdItem> CreateProductionOrderInq;
		[PXUIField(DisplayName = Messages.CreateProductionOrdersInq, MapEnableRights = PXCacheRights.Select, MapViewRights = PXCacheRights.Select)]
		[PXButton]
		public virtual IEnumerable createProductionOrderInq(PXAdapter adapter)
		{
			PXCache cache = Caches[typeof(AMProdItem)];
			var prodItem = (AMProdItem)cache?.Current;
			if (prodItem?.InventoryID == null || cache.GetStatus(prodItem) == PXEntryStatus.Inserted)
			{
				return adapter.Get();
			}

			var cpGraph = CreateInstance<CreateProductionOrdersProcess>();
			cpGraph.Filter.Current.OrderType = prodItem.OrderType;
			cpGraph.Filter.Current.ProdOrdID = prodItem.ProdOrdID;

			PXRedirectHelper.TryRedirect(cpGraph, PXRedirectHelper.WindowMode.New);

			return adapter.Get();
		}

		public PXWorkflowEventHandler<AMProdItem> OnUpdateStatus;

		public PXAction<AMProdItem> SetMaterialsOpen;
		[PXUIField(DisplayName = Messages.SetMaterialsOpen, MapEnableRights = PXCacheRights.Select, MapViewRights = PXCacheRights.Select)]
		[PXButton]
		public virtual IEnumerable setMaterialsOpen(PXAdapter adapter)
		{
			PXCache cache = Caches[typeof(AMProdItem)];
			var prodItem = (AMProdItem)cache?.Current;

			SetAllMaterialStatus(prodItem);
			Actions.PressSave();
			return adapter.Get();
		}

		public PXAction<AMProdItem> SetMaterialsCompleted;
		[PXUIField(DisplayName = Messages.SetMaterialsCompleted, MapEnableRights = PXCacheRights.Select, MapViewRights = PXCacheRights.Select)]
		[PXButton]
		public virtual IEnumerable setMaterialsCompleted(PXAdapter adapter)
		{
			PXCache cache = Caches[typeof(AMProdItem)];
			var prodItem = (AMProdItem)cache?.Current;

			SetAllMaterialStatus(prodItem, true);
			Actions.PressSave();
			return adapter.Get();
		}

		public PXAction<AMProdItem> CloseOrderWorkflow;
		[PXUIField(DisplayName = "", MapEnableRights = PXCacheRights.Select, MapViewRights = PXCacheRights.Select, Visible = false)]
		[PXButton]
		public virtual IEnumerable closeOrderWorkflow(PXAdapter adapter)
		{
			return adapter.Get();
		}

		public PXAction<AMProdItem> ProdOrderPerformance;
		[PXButton(CommitChanges = true), PXUIField(DisplayName = "Production Order Performance", MapEnableRights = PXCacheRights.Select)]
		public virtual IEnumerable prodOrderPerformance(PXAdapter adapter)
		{
			PXCache cache = Caches[typeof(AMProdItem)];
			var doc = (AMProdItem)cache?.Current;

			if (doc == null || cache.GetStatus(doc) == PXEntryStatus.Inserted)
			{
				return adapter.Get();
			}

			var reportException = ProductionReportRequiredException(doc, "AM652000", false);

			if (reportException == null)
			{
				return adapter.Get();
			}

			if (cache.IsDirty)
			{
				cache.Persist(PXDBOperation.Update);
			}

			throw reportException;
		}
		#endregion

		protected virtual PXReportRequiredException ProductionReportRequiredException(AMProdItem prodItem, string reportID, bool markReportPrinted)
		{
			if (prodItem?.OrderType == null || string.IsNullOrWhiteSpace(reportID))
			{
				return null;
			}

			if (markReportPrinted)
			{
				MarkReportPrinted(prodItem, reportID);
			}

			return new PXReportRequiredException(GetReportParameters(prodItem, reportID), reportID, $"Report {reportID}");
		}

		protected virtual Dictionary<string, string> GetReportParameters(AMProdItem prodItem, string reportId)
		{
			var parameters = new Dictionary<string, string>();
			parameters[Reports.ReportHelper.GetDacFieldNameString<AMProdItem.orderType>()] = prodItem.OrderType;
			parameters[Reports.ReportHelper.GetDacFieldNameString<AMProdItem.prodOrdID>()] = prodItem.ProdOrdID;
			return parameters;
		}

		protected virtual void MarkReportPrinted(AMProdItem prodItem, string reportId)
		{
			if (prodItem?.OrderType == null)
			{
				return;
			}

			if (string.IsNullOrWhiteSpace(reportId))
			{
				throw new ArgumentNullException(nameof(reportId));
			}

			if (!prodItem.IsReportPrinted.GetValueOrDefault())
			{
				prodItem.IsReportPrinted = true;
				this.Caches[typeof(AMProdItem)].Update(prodItem);
			}

			CreatePrintReportProductionEvent(prodItem);
		}

		protected virtual void CreatePrintReportProductionEvent(AMProdItem prodItem)
		{
			ProductionEventHelper.InsertReportPrintedEvent(this, prodItem);
		}

		/// <summary>
        /// Is the production order queued for a reschedule
        /// </summary>
        protected virtual bool IsReschedule(AMProdItem prodItem, PXCache prodOrderCache)
        {
            if (prodItem?.InventoryID == null)
            {
                return false;
            }

            var cacheStatus = prodOrderCache.GetStatus(prodItem);
            return (cacheStatus == PXEntryStatus.Inserted ||
                    cacheStatus == PXEntryStatus.Updated)
                   && prodItem.Reschedule.GetValueOrDefault()
                   && (prodItem.Completed != true && prodItem.Canceled != true);
        }

		public virtual bool HasUnreleasedTransactions(AMProdItem prodItem, out PXException exception)
		{
			exception = null;
			if (ProductionTransactionHelper.ProductionOrderHasUnreleasedTransactions(this, prodItem, out var unreleasedMsg))
			{
				exception = new PXException(unreleasedMsg);
			}
			return exception != null;
		}

		public virtual Dictionary<string, string> CheckProductionOrderHasUnreleasedTransactions(List<AMProdItem> prodItems, int batchSize)
			=> ProductionTransactionHelper.CheckProductionOrderHasUnreleasedTransactions(this, prodItems, batchSize);
	}
}
