using System;
using System.Collections.Generic;
using System.Linq;
using PX.Data;
using PX.Objects.AM.Attributes;
using PX.Objects.CS;
using PX.Objects.IN;
using PX.Objects.PM;
using PX.Objects.PO;
using PX.Objects.PO.GraphExtensions.POReceiptEntryExt;
using POLineS = PX.Objects.PO.POLineS;

namespace PX.Objects.AM.GraphExtensions
{
	public class POReceiptEntryAMExtension : PXGraphExtension<POReceiptEntry>
    {
        public static bool IsActive()
        {
            return PXAccess.FeatureInstalled<CS.FeaturesSet.manufacturing>();
        }

		[PXCopyPasteHiddenView]
		public PXSelect<AMBatch, Where<AMBatch.docType, Equal<AMDocType.move>, 
			And<AMBatch.pOReceiptNbr, Equal<Current<POReceipt.receiptNbr>>, 
			And<POReceiptType.poreceipt, Equal<Current<POReceipt.receiptType>>>>>> POReceiptAMBatch;

		[PXMergeAttributes(Method = MergeMethod.Merge)]
		[PXUIField(DisplayName = "MFG Document Type", Enabled = false)]
		protected virtual void _(Events.CacheAttached<AMBatch.docType> e) { }

		[PXMergeAttributes(Method = MergeMethod.Merge)]
		[PXUIField(DisplayName = "MFG Batch Nbr.", Enabled = false)]
		protected virtual void _(Events.CacheAttached<AMBatch.batNbr> e) { }

		[PXMergeAttributes(Method = MergeMethod.Merge)]
        [POReceiptLineTypeListMfg(typeof(POReceiptLine.inventoryID))]
		protected virtual void _(Events.CacheAttached<POReceiptLine.lineType> e) { }

        //Used for Add PO Lines Panel. Adding 2 MFG line types to list
        [PXStringList(
            new string[]
            {
                POLineType.GoodsForInventory, POLineType.GoodsForSalesOrder, POLineType.GoodsForReplenishment,
                POLineType.GoodsForDropShip, POLineType.NonStockForDropShip, POLineType.NonStockForSalesOrder,
                POLineType.NonStock, POLineType.Service, POLineType.Freight, POLineType.Description,
                POLineType.GoodsForManufacturing, POLineType.NonStockForManufacturing,
            },
            new string[]
            {
                PX.Objects.PO.Messages.GoodsForInventory, PX.Objects.PO.Messages.GoodsForSalesOrder, PX.Objects.PO.Messages.GoodsForReplenishment,
                PX.Objects.PO.Messages.GoodsForDropShip, PX.Objects.PO.Messages.NonStockForDropShip, PX.Objects.PO.Messages.NonStockForSalesOrder,
                PX.Objects.PO.Messages.NonStockItem, PX.Objects.PO.Messages.Service, PX.Objects.PO.Messages.Freight, PX.Objects.PO.Messages.Description,
                Messages.GoodsForManufacturing, Messages.NonStockForManufacturing,
            }
        )]
        [PXMergeAttributes(Method = MergeMethod.Merge)]
		protected virtual void _(Events.CacheAttached<POLineS.lineType> e) { }

		[PXProtectedAccess(typeof(SO2POSync))]
		public abstract class SO2PO : PXGraphExtension<SO2POSync, POReceiptEntry>
		{
			/// Uses <seealso cref="SO.GraphExtensions.SO2PO.SO2POSyncBase{TGraph}.PlanCache"/>
			[PXProtectedAccess] protected abstract PXCache<INItemPlan> PlanCache { get; }

			/// Uses <seealso cref="SO2POSync.POSupply"/>
			[PXProtectedAccess] protected abstract List<INItemPlan> POSupply { get; }

			/// Uses <seealso cref="SO2POSync.PODemand"/>
			[PXProtectedAccess] protected abstract HashSet<PXResult<INItemPlan, INPlanType>> PODemand { get; }

			/// Overrides <seealso cref="SO2POSync.TryProcessReceiptLinkedAllocation(POReceipt, POLine, INTran)"/>
			[PXOverride]
			public bool TryProcessReceiptLinkedAllocation(POReceipt receipt, POLine poLine, INTran newLine,
				Func<POReceipt, POLine, INTran, bool> base_TryProcessReceiptLinkedAllocation)
			{
				if (poLine?.LineType == POLineType.NonStockForManufacturing)
				{
					var nonStockPlanType = new INPlanType { ReplanOnEvent = INPlanConstants.Plan60 };
					PXResult<INItemPlan, INPlanType> ToPlanWithType(INItemPlan plan) => new PXResult<INItemPlan, INPlanType>(PlanCache.Insert(plan), nonStockPlanType);

					var demands = PODemand.Concat(POSupply.Select(ToPlanWithType)).ToList();
#if DEBUG
					//TODO: process to handle non stock MFG receipt from PO to allocate to the production order (similar to SO2POSync.Process)
					//POReceiptEntry.SO2POSync.Process((receiptDoc.ReceiptType, receiptDoc.ReceiptNbr), demands);
					return true;
#endif
				}

				return base_TryProcessReceiptLinkedAllocation(receipt, poLine, newLine);
			}
		}

		public delegate void ReleaseReceiptDelegate(POReceipt aDoc, DocumentList<INRegister> aINCreated, DocumentList<AP.APInvoice> aAPCreated, bool aIsMassProcess);

		/// Overrides <seealso cref="POReceiptEntry.ReleaseReceipt(POReceipt, DocumentList{INRegister}, DocumentList{AP.APInvoice}, bool)"/>
		[PXOverride]
		public void ReleaseReceipt(POReceipt aDoc, DocumentList<INRegister> aINCreated, DocumentList<AP.APInvoice> aAPCreated, bool aIsMassProcess,
			ReleaseReceiptDelegate base_ReleaseReceipt) // TODO: use generic delegate instead (Action<...> or Func<...>)
		{
			base_ReleaseReceipt(aDoc, aINCreated, aAPCreated, aIsMassProcess);

			(AMBatch, List<AMMTran>) BatchToMoveOnRelease = (null, null);
			 bool ReleaseMove = true;

			bool autoReleaseIN = Base.posetup.Current?.AutoReleaseIN.GetValueOrDefault(false) ?? false;
			Common.Cache.AddCacheView<POMoveProdMatlDemand>(Base);
			foreach(POMoveProdMatlDemand matl in PXSelect<POMoveProdMatlDemand,
					Where<POMoveProdMatlDemand.pOReceiptNbr, Equal<Required<POMoveProdMatlDemand.pOReceiptNbr>>>>
						.Select(Base, aDoc.ReceiptNbr))
			{
				if(matl == null)
					continue;

				if((matl.StatusID == ProductionOrderStatus.Completed && matl.MoveCompletedOrders == SetupMessage.ErrorMsg) ||
					(!autoReleaseIN && matl.BackflushUnderIssueMaterial == SetupMessage.AllowMsg))
					continue;

				if(BatchToMoveOnRelease.Item2 == null)
				{
					BatchToMoveOnRelease.Item1 = new AMBatch(){ POReceiptNbr = aDoc.ReceiptNbr };
				}

				string moveUom = matl.ProdUOM;
				decimal? moveQty = matl.Qty;
				if (UomHelper.TryConvertToBaseQty<POMoveProdMatlDemand.prodInventoryID>(Base.Caches<POMoveProdMatlDemand>(), matl, matl.UOM, matl.Qty.GetValueOrDefault(), out decimal? receiptBaseQty) &&
					!matl.UOM.Equals(matl.ProdUOM) &&
					UomHelper.TryConvertFromBaseQty<POMoveProdMatlDemand.prodInventoryID>(Base.Caches<POMoveProdMatlDemand>(), matl, moveUom, receiptBaseQty.GetValueOrDefault(), out decimal? prodUomQty))
				{
					moveQty = prodUomQty;	
				}
				
				AMMTran aMMTran = new AMMTran();
				aMMTran.OrderType = matl.OrderType;
				aMMTran.ProdOrdID = matl.ProdOrdID;
				aMMTran.OperationID = matl.OperationID;
				aMMTran.UOM = moveUom;
				aMMTran.Qty = moveQty;
				aMMTran.POReceiptNbr = aDoc.ReceiptNbr;
				aMMTran.POReceiptLineNbr = matl?.POReceiptLineNbr;
				aMMTran.SiteID = matl.SiteID;
				aMMTran.LocationID = matl?.LocationID;
				aMMTran.ProjectID = matl?.ProjectID;
				aMMTran.TaskID = matl?.TaskID;
				aMMTran.CostCodeID = matl?.CostCodeID;

				
				if(matl.BaseQtyRemaining < receiptBaseQty.GetValueOrDefault())
				{
					ReleaseMove = false;
				}

				if(BatchToMoveOnRelease.Item2 == null)
				{
					BatchToMoveOnRelease.Item2 = new List<AMMTran>();
				}
				BatchToMoveOnRelease.Item2.Add(aMMTran);
			}

			if(BatchToMoveOnRelease.Item1 == null || BatchToMoveOnRelease.Item2 == null || BatchToMoveOnRelease.Item2.Count == 0)
				return;

			MoveEntry graph = PXGraph.CreateInstance<MoveEntry>();
			HashSet<(string, string)> uniqueProdOrders = new HashSet<(string, string)>();
			foreach(AMMTran tran in BatchToMoveOnRelease.Item2)
			{
				uniqueProdOrders.Add((tran.OrderType, tran.ProdOrdID));
			}
			AMBatch batch = null;
			Common.Cache.AddCacheView<AMProdItem>(graph);
			Common.Cache.AddCacheView<AMProdEvnt>(graph);

			try
			{
				using (PXTransactionScope ts = new PXTransactionScope())
				{
					batch = graph.batch.Insert(BatchToMoveOnRelease.Item1);
					graph.batch.Current = batch;
					foreach(AMMTran tran in BatchToMoveOnRelease.Item2)
					{
						graph.transactions.Insert(tran);
					}
					graph.Actions.PressSave();
					ts.Complete();
				}				
			}
			catch
			{
				graph.Clear();
				foreach(var prodOrd in uniqueProdOrders)
				{
					ProductionEventHelper.InsertEvent(graph, ProductionEventType.Warning,
						string.Format(Messages.POReceiptReleasedMoveNotCreatedtReleasedEvent, aDoc.ReceiptType, aDoc.ReceiptNbr),
						prodOrd.Item2, prodOrd.Item1);					
				}
				graph.Actions.PressSave();
				throw new PXOperationCompletedWithWarningException(Messages.MoveNotCreated, string.Join(", ", uniqueProdOrders.Select(e => e.Item1+" "+e.Item2)));
			}
			
			if(!ReleaseMove)
			{
				graph.Clear();
				foreach(var prodOrd in uniqueProdOrders)
				{
					AMProdEvnt prodEvnt = ProductionEventHelper.InsertEvent(graph, ProductionEventType.Error,
						string.Format(Messages.MoveCreatedNotReleasedEvent, batch?.BatNbr, aDoc.ReceiptType, aDoc.ReceiptNbr),
						prodOrd.Item2, prodOrd.Item1);
					if(prodEvnt != null)
					{
						prodEvnt.RefDocType = batch?.DocType;
						prodEvnt.RefBatNbr = batch?.BatNbr;
						prodEvnt.RefNoteID = batch?.NoteID;
						graph.Caches<AMProdEvnt>().Update(prodEvnt);
					}
				}
				graph.Actions.PressSave();
				throw new PXOperationCompletedWithWarningException(Messages.MoveCreatedNotReleased, batch.BatNbr);
			}
			else
			{
				PXException exception = null;
				try
				{
					using (PXTransactionScope ts = new PXTransactionScope())
					{
						batch.Hold = false;
						batch = graph.batch.Update(batch);
						graph.Actions.PressSave();
						AMDocumentRelease.ReleaseDoc(new List<AMBatch>() { batch });
						ts.Complete();
					}	
				}
				catch(PXOperationCompletedSingleErrorException ex)
				{
					exception = ex;
				}
				finally
				{
					if(exception != null)
					{
						throw new PXOperationCompletedWithWarningException(exception, Messages.MoveCreatedNotReleased, batch.BatNbr);
					}
					
					BatchToMoveOnRelease.Item1 = null;
					BatchToMoveOnRelease.Item2 = null;
					ReleaseMove = false;
					throw new PXOperationCompletedException(Messages.MoveCreatedAndReleased, string.Join(", ", uniqueProdOrders.Select(e => e.Item1+" "+e.Item2)));
				}
			}
		}

		/// <summary>
		/// Projection used to process POReceiptLines coming from
		/// AMProdMatl marked for PO and subcontract source as Purchase and Move.
		/// This will be used to process and release move transaction after the release of receipt.
		/// </summary>
		[Serializable]
		[PXCacheName("Purchase History by Production Order")]
		[PXProjection(typeof(Select2<AMProdMatl,
					InnerJoin<AMProdMatlSplit, On<AMProdMatl.orderType, Equal<AMProdMatlSplit.orderType>,
						And<AMProdMatl.prodOrdID, Equal<AMProdMatlSplit.prodOrdID>,
						And<AMProdMatl.operationID, Equal<AMProdMatlSplit.operationID>>>>,
					InnerJoin<AMProdItem, On<AMProdMatlSplit.orderType, Equal<AMProdItem.orderType>,
						And<AMProdMatlSplit.prodOrdID, Equal<AMProdItem.prodOrdID>>>,
					InnerJoin<AMProdOper, On<AMProdMatl.orderType, Equal<AMProdOper.orderType>,
						And<AMProdMatl.prodOrdID, Equal<AMProdOper.prodOrdID>,
						And<AMProdMatl.operationID, Equal<AMProdOper.operationID>>>>,
					InnerJoin<AMOrderType, On<AMProdMatl.orderType, Equal<AMOrderType.orderType>>,
					InnerJoin<POLine, On<AMProdMatlSplit.pOOrderType, Equal<POLine.orderType>,
						And<AMProdMatlSplit.pOOrderNbr, Equal<POLine.orderNbr>,
						And<AMProdMatlSplit.pOLineNbr, Equal<POLine.lineNbr>>>>,
					InnerJoin<POReceiptLine, On<POLine.orderNbr, Equal<POReceiptLine.pONbr>,
						And<POLine.orderType, Equal<POReceiptLine.pOType>,
						And<POLine.lineNbr, Equal<POReceiptLine.pOLineNbr>>>>>>>>>>,
					Where<AMProdMatlSplit.completed, Equal<False>,
						And<AMProdMatlSplit.parentSplitLineNbr, IsNull,
						And<AMProdMatl.materialType, Equal<AMMaterialType.subcontract>,
						And<AMProdMatl.subcontractSource, Equal<AMSubcontractSource.purchaseAndMove>,
						And<AMProdMatl.statusID, NotIn3<ProductionOrderStatus.cancel, ProductionOrderStatus.closed, ProductionOrderStatus.locked>,
						And<POReceiptLine.lineType, In3<POLineType.goodsForManufacturing, POLineType.nonStockForManufacturing>,
						And<POReceiptLine.receiptType, Equal<POReceiptType.poreceipt>>>>>>>>>), Persistent = false)]
		public class POMoveProdMatlDemand : PXBqlTable, IBqlTable
		{			
			#region OrderType
			/// <inheritdoc cref="AMProdMatl.orderType"/>
			public abstract class orderType : PX.Data.BQL.BqlString.Field<orderType> { }

			/// <inheritdoc cref="AMProdMatl.OrderType"/>
			[AMOrderTypeField(BqlField = typeof(AMProdMatl.orderType), IsKey = true)]
			[AMOrderTypeSelector]
			public virtual String OrderType { get; set; }
			#endregion
			#region ProdOrdID
			/// <inheritdoc cref="AMProdMatl.prodOrdID"/>
			public abstract class prodOrdID : PX.Data.BQL.BqlString.Field<prodOrdID> { }

			/// <inheritdoc cref="AMProdMatl.ProdOrdID"/>
			[PXDependsOnFields(typeof(orderType))]
			[ProductionNbr(BqlField = typeof(AMProdMatl.prodOrdID), IsKey = true)]
			[ProductionOrderSelector(typeof(orderType), true)]
			public virtual String ProdOrdID { get; set; }
			#endregion
			#region OperationID
			/// <inheritdoc cref="AMProdMatl.operationID"/>
			public abstract class operationID : PX.Data.BQL.BqlInt.Field<operationID> { }

			/// <inheritdoc cref="AMProdMatl.OperationID"/>
			[OperationIDField(BqlField = typeof(AMProdMatl.operationID), DisplayName = "Operation DB ID",IsKey = true)]
			public virtual int? OperationID { get; set; }
			#endregion
			#region OperationCD
			/// <inheritdoc cref="AMProdOper.operationCD"/>
			public abstract class operationCD : PX.Data.BQL.BqlString.Field<operationCD> { }

			/// <inheritdoc cref="AMProdOper.OperationCD"/>
			[OperationCDField(BqlField = typeof(AMProdOper.operationCD))]
			public virtual String OperationCD { get; set; }
			#endregion
			#region ProdInventoryID
			public abstract class prodInventoryID : PX.Data.BQL.BqlInt.Field<prodInventoryID> { }

			/// <inheritdoc cref="AMProdItem.InventoryID"/>
			[PXDBInt(BqlField = typeof(AMProdItem.inventoryID))]
			public virtual Int32? ProdInventoryID { get; set; }
			#endregion
			#region InventoryID
			public abstract class inventoryID : PX.Data.BQL.BqlInt.Field<inventoryID> { }

			/// <inheritdoc cref="AMProdMatl.InventoryID"/>
			[Inventory(BqlField = typeof(AMProdMatl.inventoryID), Enabled = false)]
			public virtual Int32? InventoryID { get; set; }
			#endregion
			#region SiteID
			/// <inheritdoc cref="POReceiptLine.siteID"/>
			public abstract class siteID : PX.Data.BQL.BqlInt.Field<siteID> { }

			/// <inheritdoc cref="POReceiptLine.SiteID"/>
			[PXDBInt(BqlField = typeof(POReceiptLine.siteID))]
			public virtual Int32? SiteID { get; set; }
			#endregion
			#region LocationID
			/// <inheritdoc cref="POReceiptLine.locationID"/>
			public abstract class locationID : PX.Data.BQL.BqlInt.Field<locationID> { }

			/// <inheritdoc cref="POReceiptLine.LocationID"/>
			[PXDBInt(BqlField = typeof(POReceiptLine.locationID))]
			public virtual Int32? LocationID { get; set; }
			#endregion
			#region Qty
			/// <inheritdoc cref="POReceiptLine.receiptQty"/>
			public abstract class qty : PX.Data.BQL.BqlDecimal.Field<qty> { }

			/// <inheritdoc cref="POReceiptLine.ReceiptQty"/>
			[PXDBQuantity(BqlField = typeof(POReceiptLine.receiptQty))]
			public virtual Decimal? Qty { get; set; }
			#endregion
			#region UOM
			/// <inheritdoc cref="POReceiptLine.uOM"/>
			public abstract class uOM : PX.Data.BQL.BqlString.Field<uOM> { }

			/// <inheritdoc cref="POReceiptLine.UOM"/>
			[INUnit(BqlField = typeof(POReceiptLine.uOM))]
			public virtual String UOM { get; set; }
			#endregion
			#region ProdUOM
			/// <inheritdoc cref="AMProdItem.uOM"/>
			public abstract class prodUOM : PX.Data.BQL.BqlString.Field<prodUOM> { }

			/// <inheritdoc cref="AMProdItem.UOM"/>
			[INUnit(BqlField = typeof(AMProdItem.uOM))]
			public virtual String ProdUOM { get; set; }
			#endregion
			#region MatlLineID
			public abstract class matlLineID : PX.Data.BQL.BqlInt.Field<matlLineID> { }

			/// <inheritdoc cref="AMProdMatl.LineID"/>
			[PXDBInt(BqlField = (typeof(AMProdMatl.lineID)), IsKey = true)]			
			public virtual Int32? MatlLineID { get; set; }
			#endregion
			#region MatlSplitLineNbr
			public abstract class matlSplitLineNbr : PX.Data.BQL.BqlInt.Field<matlSplitLineNbr> { }

			/// <inheritdoc cref="AMProdMatlSplit.SplitLineNbr"/>
			[PXDBInt(BqlField = (typeof(AMProdMatlSplit.splitLineNbr)), IsKey = true)]
			public virtual Int32? MatlSplitLineNbr { get; set; }
			#endregion
			#region SortOrder
			/// <inheritdoc cref="AMProdMatl.sortOrder"/>
			public abstract class sortOrder : PX.Data.BQL.BqlInt.Field<sortOrder> { }

			/// <inheritdoc cref="AMProdMatl.SortOrder"/>
			[PXDBInt(BqlField = typeof(AMProdMatl.sortOrder))]
			[PXUIField(DisplayName = "Material Line ID", Enabled = false)]
			public virtual int? SortOrder { get; set; }
			#endregion
			#region QtyActual
			public abstract class qtyActual : PX.Data.BQL.BqlDecimal.Field<qtyActual> { }

			/// <inheritdoc cref="AMProdMatl.QtyActual"/>
			[PXDBQuantity(BqlField = typeof(AMProdMatl.qtyActual))]
			[PXUIField(DisplayName = "Qty Issued", Enabled = false)]
			public virtual Decimal? QtyActual { get; set; }
			#endregion
			#region QtyRemaining
			public abstract class qtyRemaining : PX.Data.BQL.BqlDecimal.Field<qtyRemaining> { }

			/// <inheritdoc cref="AMProdMatl.QtyRemaining"/>
			[PXDecimal]
			[PXDBCalced(typeof(Switch<Case<Where<AMProdMatl.isByproduct, Equal<True>>,
                MathMin<Sub<AMProdMatl.totalQtyRequired, AMProdMatl.qtyActual>, decimal0>>,
				SubNotLessThanZero<AMProdMatl.totalQtyRequired, AMProdMatl.qtyActual>>), typeof(decimal?))]
			[PXUIField(DisplayName = "Qty Remaining", Enabled = false)]
			public virtual Decimal? QtyRemaining { get; set; }
			#endregion
			#region BaseQtyRemaining
			/// <inheritdoc cref="AMProdMatl.baseQtyRemaining"/>
			public abstract class baseQtyRemaining : PX.Data.BQL.BqlDecimal.Field<baseQtyRemaining> { }

			/// <inheritdoc cref="AMProdMatl.BaseQtyRemaining"/>
			[PXDecimal]
			[PXDBCalced(typeof(Switch<Case<Where<AMProdMatl.isByproduct, Equal<True>>,
				MathMin<Sub<AMProdMatl.baseTotalQtyRequired, AMProdMatl.baseQtyActual>, decimal0>>,
				SubNotLessThanZero<AMProdMatl.baseTotalQtyRequired, AMProdMatl.baseQtyActual>>), typeof(decimal?))]
			public virtual Decimal? BaseQtyRemaining { get; set; }
			#endregion
			#region RemainingAllocatedQty
			public abstract class remainingAllocatedQty : PX.Data.BQL.BqlDecimal.Field<remainingAllocatedQty> { }

			/// <summary>
			/// Remaining Allocated Qty
			/// </summary>
			[PXDecimal]
			[PXDBCalced(typeof(IIf<Where<AMProdMatlSplit.isAllocated, Equal<False>>, decimal0, AMProdMatlSplit.qty.IfNullThen<decimal0>>), typeof(decimal?))]
			[PXUIField(DisplayName = "Remaining Allocated Qty.", Enabled = false)]
			public virtual Decimal? RemainingAllocatedQty { get; set; }
			#endregion
			#region ProjectID
			/// <inheritdoc cref="POReceiptLine.projectID"/>
			public abstract class projectID : PX.Data.BQL.BqlInt.Field<projectID> { }

			/// <inheritdoc cref="POReceiptLine.ProjectID"/>
			[ProjectBase(BqlField = typeof(POReceiptLine.projectID))]
			public virtual Int32? ProjectID { get; set; }
			#endregion
			#region TaskID
			/// <inheritdoc cref="POReceiptLine.taskID"/>
			public abstract class taskID : PX.Data.BQL.BqlInt.Field<taskID> { }

			/// <inheritdoc cref="POReceiptLine.TaskID"/>
			[BaseProjectTask(typeof(POMoveProdMatlDemand.projectID), BqlField = typeof(POReceiptLine.taskID))]
			public virtual Int32? TaskID { get; set; }
			#endregion
			#region CostCodeID
			/// <inheritdoc cref="POReceiptLine.costCodeID"/>
			public abstract class costCodeID : PX.Data.BQL.BqlInt.Field<costCodeID> { }

			/// <inheritdoc cref="POReceiptLine.CostCodeID"/>
			[PXDBInt(BqlField = typeof(POReceiptLine.costCodeID))]
			public virtual Int32? CostCodeID { get; set; }
			#endregion
			#region StatusID
			/// <inheritdoc cref="AMProdMatl.statusID"/>
			public abstract class statusID : PX.Data.BQL.BqlString.Field<statusID> { }

			/// <inheritdoc cref="AMProdMatl.StatusID"/>
			[PXDBString(BqlField = typeof(AMProdMatl.statusID))]
			public virtual String StatusID { get; set; }
			#endregion
			#region BackflushUnderIssueMaterial
			/// <inheritdoc cref="AMOrderType.backflushUnderIssueMaterial"/>
			public abstract class backflushUnderIssueMaterial : PX.Data.BQL.BqlString.Field<backflushUnderIssueMaterial> { }

			/// <inheritdoc cref="AMOrderType.BackflushUnderIssueMaterial"/>
			[PXDBString(BqlField = typeof(AMOrderType.backflushUnderIssueMaterial))]
			public virtual String BackflushUnderIssueMaterial { get; set; }
			#endregion
			#region MoveCompletedOrders
			/// <inheritdoc cref="AMOrderType.moveCompletedOrders"/>
			public abstract class moveCompletedOrders : PX.Data.BQL.BqlString.Field<moveCompletedOrders> { }

			/// <inheritdoc cref="AMOrderType.MoveCompletedOrders"/>
			[PXDBString(BqlField = typeof(AMOrderType.moveCompletedOrders))]
			public virtual String MoveCompletedOrders { get; set; }
			#endregion
			#region POOrderType
			public abstract class poOrderType : PX.Data.BQL.BqlString.Field<poOrderType> { }

			/// <inheritdoc cref="POLine.OrderType"/>
			[PXDBString(BqlField = typeof(POLine.orderType))]
			public virtual String POOrderType { get; set; }
			#endregion
			#region PONbr
			/// <inheritdoc cref="POLine.orderNbr"/>
			public abstract class pONbr : PX.Data.BQL.BqlString.Field<pONbr> { }

			/// <inheritdoc cref="POLine.OrderNbr"/>
			[PXDBString(BqlField = typeof(POLine.orderNbr))]
			[PXUIField(DisplayName = "PO Order Nbr.", Enabled = false)]
			public virtual String PONbr { get; set; }
			#endregion
			#region POReceiptNbr
			/// <inheritdoc cref="POReceiptLine.receiptNbr"/>
			public abstract class pOReceiptNbr : PX.Data.BQL.BqlString.Field<pOReceiptNbr> { }

			/// <inheritdoc cref="POReceiptLine.ReceiptNbr"/>
			[PXDBString(BqlField = typeof(POReceiptLine.receiptNbr))]
			[PXUIField(DisplayName = "PO Receipt Nbr.", Enabled = false)]
			public virtual String POReceiptNbr { get; set; }
			#endregion
			#region POReceiptLineNbr
			/// <inheritdoc cref="POReceiptLine.lineNbr"/>
			public abstract class pOReceiptLineNbr : PX.Data.BQL.BqlInt.Field<pOReceiptLineNbr> { }

			/// <inheritdoc cref="POReceiptLine.LineNbr"/>
			[PXDBInt(BqlField = typeof(POReceiptLine.lineNbr))]
			public virtual Int32? POReceiptLineNbr { get; set; }
			#endregion
			#region POOrderDate
			public abstract class poOrderDate : PX.Data.BQL.BqlDateTime.Field<poOrderDate> { }

			/// <inheritdoc cref="POLine.OrderDate"/>
			[PXDBDate(BqlField = typeof(POLine.orderDate))]
			[PXUIField(DisplayName = "PO Order Date", Enabled = false)]
			public virtual DateTime? POOrderDate { get; set; }
			#endregion
			#region POReceiptDate
			public abstract class poReceiptDate : PX.Data.BQL.BqlDateTime.Field<poReceiptDate> { }

			/// <inheritdoc cref="POReceiptLine.ReceiptDate"/>
			[PXDBDate(BqlField = typeof(POReceiptLine.receiptDate))]
			[PXUIField(DisplayName = "Receipt Date", Enabled = false)]
			public virtual DateTime? POReceiptDate { get; set; }
			#endregion
		}
    }
}
