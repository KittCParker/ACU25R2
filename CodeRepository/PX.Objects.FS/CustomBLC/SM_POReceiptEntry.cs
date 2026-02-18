using PX.Data;
using PX.Data.BQL;
using PX.Data.BQL.Fluent;
using PX.Objects.BQLConstants;
using PX.Objects.CS;
using PX.Objects.IN;
using PX.Objects.PO;
using PX.Objects.PO.GraphExtensions.POReceiptEntryExt;
using System;
using System.Collections.Generic;

namespace PX.Objects.FS
{
    public class SM_POReceiptEntry : PXGraphExtension<SO2POSync, UpdatePOOnRelease, POReceiptEntry.MultiCurrency, POReceiptEntry>
    {
        public static bool IsActive()
        {
            return PXAccess.FeatureInstalled<FeaturesSet.serviceManagementModule>();
        }

		public class FSSODetSplitPlanSyncOnly : IN.GraphExtensions.ItemPlanSyncOnly<POReceiptEntry, FSSODetSplit>
		{
			public static bool IsActive() => PXAccess.FeatureInstalled<FeaturesSet.serviceManagementModule>();
		}

        #region Views
        public PXSelect<FSServiceOrder> serviceOrderView;
        public PXSelect<FSSODetSplit> soDetSplitView;
        public PXSelect<FSSODet> soDetView;
        public PXSelect<FSAppointment> appointmentView;
        public PXSelect<FSAppointmentDet> apptDetView;
        public PXSelect<FSApptLineSplit> apptSplitView;
        #endregion

        #region  CacheAttached
        #region FSSODetSplit.refNbr
        [PXDBString(15, IsKey = true, IsUnicode = true)]
        [PXParent(typeof(Select<FSServiceOrder, Where<FSServiceOrder.srvOrdType, Equal<Current<FSSODetSplit.srvOrdType>>, And<FSServiceOrder.refNbr, Equal<Current<FSSODetSplit.refNbr>>>>>))]
        [PXDefault()]
        protected virtual void FSSODetSplit_RefNbr_CacheAttached(PXCache sender)
        {
        }
        #endregion
        #region FSSODetSplit.orderDate
        [PXDBDate()]
        [PXDefault()]
        protected virtual void FSSODetSplit_OrderDate_CacheAttached(PXCache sender)
        {
        }
        #endregion

        [PXDBInt()]
        protected virtual void FSSODetSplit_SiteID_CacheAttached(PXCache sender)
        {
        }

        [PXDBInt()]
        protected virtual void FSSODetSplit_LocationID_CacheAttached(PXCache sender)
        {
        }

        // The selector is removed to avoid validation.
        #region Remove LotSerialNbr Selector
        [PXDBString]
        protected void _(Events.CacheAttached<FSSODetSplit.lotSerialNbr> e) { }

        [PXDBString]
        protected void _(Events.CacheAttached<FSAppointmentDet.lotSerialNbr> e) { }

        [PXDBString]
        protected void _(Events.CacheAttached<FSApptLineSplit.lotSerialNbr> e) { }
        #endregion

        // Attribute PXDBDefault is removed to prevent values ​​explicitly assigned by code from being changed in the Persist.
        #region Remove PXDBDefault
        [PXDBString(20, IsKey = true, IsUnicode = true, InputMask = "")]
        protected void _(Events.CacheAttached<FSApptLineSplit.apptNbr> e) { }

        [PXDBString(15, IsUnicode = true, InputMask = "")]
        protected void _(Events.CacheAttached<FSApptLineSplit.origSrvOrdNbr> e) { }

        [PXDBInt()]
        protected void _(Events.CacheAttached<FSApptLineSplit.origLineNbr> e) { }

        [PXDBDate()]
        protected void _(Events.CacheAttached<FSApptLineSplit.apptDate> e) { }
        #endregion

        #endregion

        #region Overrides
        public delegate void CopyOrig(POReceiptLine aDest, POLine aSrc, decimal aQtyAdj, decimal aBaseQtyAdj);

        /// Overrides <seealso cref="POReceiptEntry.Copy(POReceiptLine, POLine, decimal, decimal)"/>
        [PXOverride]
        public void Copy(POReceiptLine aDest, POLine aSrc, decimal aQtyAdj, decimal aBaseQtyAdj,
            CopyOrig base_Copy) // TODO: use generic delegate instead (Action<...> or Func<...>)
        {
            base_Copy(aDest, aSrc, aQtyAdj, aBaseQtyAdj);

            INItemPlan inItemPlanRow = PXSelect<INItemPlan,
                                       Where<
                                           INItemPlan.supplyPlanID, Equal<Required<INItemPlan.supplyPlanID>>,
                                           And<INItemPlan.planType, Equal<Required<INItemPlan.planType>>>>>
                                       .Select(Base, aSrc.PlanID, INPlanConstants.PlanF6);

            if (inItemPlanRow != null && inItemPlanRow.LocationID != null)
            {
				if(aDest.SiteID != inItemPlanRow.SiteID)
				{
					INItemSite itemSite = SelectFrom<PX.Objects.IN.INItemSite>
						.Where<INItemSite.inventoryID.IsEqual<P.AsInt>
						.And<INItemSite.siteID.IsEqual<P.AsInt>>>
						.View
						.SelectSingleBound(Base, null, aDest.InventoryID, aDest.SiteID);

					aDest.LocationID = itemSite?.DfltReceiptLocationID;
				}
				else
				{
					aDest.LocationID = inItemPlanRow.LocationID;
				}
            }
        }

		/// Overrides <seealso cref="SO2POSync.ReduceSOAllocationOnReleaseReturn(PXResult{POReceiptLine}, POReceiptLineSplit, POLine)" />
		[PXOverride] // TODO: use full overriding (include base method)
		public void ReduceSOAllocationOnReleaseReturn(PXResult<POReceiptLine> row, POReceiptLineSplit posplit, POLine poline)
		{
			POReceiptLine2 origLine = row.GetItem<POReceiptLine2>();
			var cachedPOLine = (POLine)Base.Caches<POLine>().Locate(poline) ?? poline;

			if (POOrderType.IsNormalType(origLine?.POType) && origLine.LineType == POLineType.GoodsForServiceOrder && cachedPOLine.Completed != true)
			{
				var splits = SelectFrom<FSSODetSplit>
					.InnerJoin<FSSODetFSSODetSplit>.On<FSSODetSplit.srvOrdType.IsEqual<FSSODetFSSODetSplit.srvOrdType>
						.And<FSSODetSplit.refNbr.IsEqual<FSSODetFSSODetSplit.refNbr>>
						.And<FSSODetSplit.lineNbr.IsEqual<FSSODetFSSODetSplit.lineNbr>>
						.And<FSSODetSplit.parentSplitLineNbr.IsEqual<FSSODetFSSODetSplit.splitLineNbr>>>
					.Where<FSSODetSplit.pOReceiptType.IsEqual<POReceiptLine.receiptType.FromCurrent>
						.And<FSSODetSplit.pOReceiptNbr.IsEqual<POReceiptLine.receiptNbr.FromCurrent>>
						.And<FSSODetFSSODetSplit.pOType.IsEqual<POReceiptLine.pOType.FromCurrent>>
						.And<FSSODetFSSODetSplit.pONbr.IsEqual<POReceiptLine.pONbr.FromCurrent>>
						.And<FSSODetFSSODetSplit.pOLineNbr.IsEqual<POReceiptLine.pOLineNbr.FromCurrent>>
						.And<POReceiptLineSplit.lotSerialNbr.FromCurrent.NoDefault.IsNull.
							Or<POReceiptLineSplit.lotSerialNbr.FromCurrent.NoDefault.IsEqual<EmptyString>>.
							Or<FSSODetSplit.lotSerialNbr.IsNull>.
							Or<FSSODetSplit.lotSerialNbr.IsEqual<EmptyString>>.
							Or<FSSODetSplit.lotSerialNbr.IsEqual<POReceiptLineSplit.lotSerialNbr.FromCurrent.NoDefault>>>>
					.OrderBy<FSSODetSplit.lotSerialNbr.Desc>
					.View.ReadOnly.SelectMultiBound(Base, new object[] { origLine, posplit }).RowCast<FSSODetSplit>();

				decimal returnQty = posplit.BaseQty ?? 0m;

				foreach (var sosplit in splits)
				{
					returnQty -= UpdateFSAllocation(sosplit, cachedPOLine, returnQty);
					if (returnQty <= 0)
						break;
				}
			}
		}

		/// Overrides <seealso cref="SO.GraphExtensions.SO2PO.SO2POSyncFromPOReceiptExtension{TGraph}.Process(ValueTuple{string, string}, IEnumerable{PXResult{INItemPlan, INPlanType}})"/>
		[PXOverride]
		public void Process((string Type, string Nbr) poReceiptKey, IEnumerable<PXResult<INItemPlan, INPlanType>> poDemands,
			Action<(string Type, string Nbr), IEnumerable<PXResult<INItemPlan, INPlanType>>> base_Process)
		{
			var updatedPODemands = ProcessPOReceipt(Base, poDemands, poReceiptKey.Type, poReceiptKey.Nbr);
			base_Process(poReceiptKey, updatedPODemands);
		}
		#endregion

		protected virtual decimal UpdateFSAllocation(FSSODetSplit split, POLine poline, decimal returnQty)
		{
			decimal currentReturnQty = 0;

			FSSODetSplit activeSplit = FindActiveSplit(split);
			if (activeSplit?.IsAllocated != true || activeSplit.ShippedQty != 0)
				return currentReturnQty;

			INItemPlan plan = SelectFrom<INItemPlan>.
				Where<INItemPlan.planID.IsEqual<FSSODetSplit.planID.FromCurrent>>.
				View.SelectSingleBound(Base, new object[] { activeSplit });

			if (plan?.PlanType != INPlanConstants.PlanF2)
				return currentReturnQty;

			currentReturnQty = SplitAllocation(activeSplit, plan, returnQty);
			FSSODetSplit parent = FindParent(split);
			UpdateParent(parent, poline, currentReturnQty);

			return currentReturnQty;
		}

		protected virtual FSSODetSplit FindActiveSplit(FSSODetSplit split)
		{
			FSSODetSplit currentSplit = split;

			while (currentSplit?.Completed == true)
			{
				var childSplit =
					SelectFrom<FSSODetSplit>.
					Where<FSSODetSplit.srvOrdType.IsEqual<FSSODetSplit.srvOrdType.FromCurrent>
						.And<FSSODetSplit.refNbr.IsEqual<FSSODetSplit.refNbr.FromCurrent>>
						.And<FSSODetSplit.lineNbr.IsEqual<FSSODetSplit.lineNbr.FromCurrent>>
						.And<FSSODetSplit.parentSplitLineNbr.IsEqual<FSSODetSplit.splitLineNbr.FromCurrent>>
						.And<FSSODetSplit.lotSerialNbr.IsNull.Or<FSSODetSplit.lotSerialNbr.IsEqual<FSSODetSplit.lotSerialNbr.FromCurrent>>>>.
					View.SelectSingleBound(Base, new object[] { currentSplit });

				currentSplit = childSplit;
			}

			return currentSplit;
		}

		protected virtual decimal SplitAllocation(FSSODetSplit split, INItemPlan plan, decimal returnQty)
		{
			decimal currentReturnQty = Math.Min(returnQty, split.BaseQty ?? 0m);

			split.BaseQty -= currentReturnQty;
			split.Qty = INUnitAttribute.ConvertFromBase(soDetSplitView.Cache, split.InventoryID, split.UOM, (decimal)split.BaseQty, INPrecision.QUANTITY);

			if (split.BaseQty == 0m)
				split.Completed = true;

			soDetSplitView.Update(split);


			if (plan.PlanQty != currentReturnQty)
			{
				plan.PlanQty -= currentReturnQty;
				Base.Caches<INItemPlan>().Update(plan);
			}
			else
			{
				Base.Caches<INItemPlan>().Delete(plan);
			}

			return currentReturnQty;
		}

		protected virtual FSSODetSplit FindParent(FSSODetSplit split)
		{
			return SelectFrom<FSSODetSplit>.
				Where<FSSODetSplit.srvOrdType.IsEqual<FSSODetSplit.srvOrdType.FromCurrent>
					.And<FSSODetSplit.refNbr.IsEqual<FSSODetSplit.refNbr.FromCurrent>>
					.And<FSSODetSplit.lineNbr.IsEqual<FSSODetSplit.lineNbr.FromCurrent>>
					.And<FSSODetSplit.splitLineNbr.IsEqual<FSSODetSplit.parentSplitLineNbr.FromCurrent>>>.
				View.SelectSingleBound(Base, new object[] { split });
		}

		protected virtual void UpdateParent(FSSODetSplit parent, POLine poline, decimal returnQty)
		{
			parent.BaseReceivedQty -= returnQty;
			parent.ReceivedQty = INUnitAttribute.ConvertFromBase(soDetSplitView.Cache, parent.InventoryID, parent.UOM, (decimal)parent.BaseReceivedQty, INPrecision.QUANTITY);

			if (parent.Completed != true)
			{
				soDetSplitView.Update(parent);

				INItemPlan plan = SelectFrom<INItemPlan>.
					Where<INItemPlan.planID.IsEqual<FSSODetSplit.planID.FromCurrent>>.
					View.SelectSingleBound(Base, new object[] { parent });

				if (plan == null)
					throw new Common.Exceptions.RowNotFoundException(Base.Caches<INItemPlan>(), parent.PlanID);

				plan.PlanQty += returnQty;
				Base.Caches<INItemPlan>().Update(plan);
			}
			else
			{
				parent.Completed = false;
				parent.PlanID = InsertParentPlan(parent, poline, returnQty);
				soDetSplitView.Update(parent);
			}
		}

		protected virtual long? InsertParentPlan(FSSODetSplit parent, POLine poline, decimal returnQty)
		{
			INItemPlan plan = SelectFrom<INItemPlan>.
				Where<INItemPlan.planID.IsEqual<POLine.planID.FromCurrent>>.
				View.SelectSingleBound(Base, new object[] { poline });

			if (plan == null)
				throw new Common.Exceptions.RowNotFoundException(Base.Caches<INItemPlan>(), poline.PlanID);

			var poorder = PXParentAttribute.SelectParent<POOrder>(Base.poline.Cache, poline);
			if (poorder == null)
				throw new Common.Exceptions.RowNotFoundException(Base.poOrderUPD.Cache, poline.OrderType, poline.OrderNbr);

			var fsorder = PXParentAttribute.SelectParent<FSServiceOrder>(soDetSplitView.Cache, parent);
			if (fsorder == null)
				throw new Common.Exceptions.RowNotFoundException(serviceOrderView.Cache, parent.SrvOrdType, parent.RefNbr);

			var fsline = PXParentAttribute.SelectParent<FSSODet>(soDetSplitView.Cache, parent);
			if (fsline == null)
				throw new Common.Exceptions.RowNotFoundException(soDetView.Cache, parent.SrvOrdType, parent.RefNbr, parent.LineNbr);

			var newPlan = PXCache<INItemPlan>.CreateCopy(plan);
			newPlan.PlanID = null;
			newPlan.SupplyPlanID = plan.PlanID;
			newPlan.SiteID = fsline.SiteID;
			newPlan.SourceSiteID = fsline.SiteID;
			newPlan.CostCenterID = CostCenter.FreeStock;
			newPlan.PlanType = INPlanConstants.PlanF6;
			newPlan.VendorID = poorder.VendorID;
			newPlan.VendorLocationID = poorder.VendorLocationID;
			newPlan.UOM = parent.UOM;
			newPlan.BAccountID = fsorder.CustomerID;
			newPlan.Hold = fsorder.Hold;
			newPlan.RefNoteID = fsorder.NoteID;
			newPlan.RefEntityType = typeof(FSServiceOrder).FullName;
			newPlan.PlanQty = returnQty;
			newPlan.PlanDate = fsline.ShipDate;

			newPlan = (INItemPlan)Base.Caches<INItemPlan>().Insert(newPlan);

			return newPlan.PlanID;
		}
		#region Event Handlers
		protected virtual void _(Events.RowPersisted<POOrder> e)
        {
            if (e.TranStatus == PXTranStatus.Open && e.Operation == PXDBOperation.Update)
            {
                POOrder poOrderRow = (POOrder)e.Row;
                string poOrderOldStatus = (string)e.Cache.GetValueOriginal<POOrder.status>(poOrderRow);

                if (poOrderOldStatus != poOrderRow.Status)
                {
                    FSPOReceiptProcess.UpdateSrvOrdLinePOStatus(e.Cache.Graph, poOrderRow);
                }
            }
        }

        protected virtual void _(Events.RowPersisted<POLine> e)
        {
            if (e.TranStatus == PXTranStatus.Open
                && e.Operation == PXDBOperation.Update
                && Base.Document.Current?.ReceiptType == POReceiptType.POReceipt)
            {
                POLine POLineRow = e.Row;
                
                FSSODet fsSODetRow = PXSelect<FSSODet, 
                                        Where<FSSODet.poType, Equal<Required<FSSODet.poType>>,
                                        And<FSSODet.poNbr, Equal<Required<FSSODet.poNbr>>,
                                        And<FSSODet.poLineNbr, Equal<Required<FSSODet.poLineNbr>>>>>>
                                        .Select(Base, POLineRow.OrderType, POLineRow.OrderNbr, POLineRow.LineNbr);

                INItemPlan inItemPlanRow = PXSelect<INItemPlan, 
                                            Where<INItemPlan.supplyPlanID, Equal<Required<INItemPlan.supplyPlanID>>>>
                                            .Select(Base, POLineRow.PlanID);

				Base.poOrderUPD.Current = (POOrder)PXParentAttribute.SelectParent(Base.Caches<POLine>(), POLineRow, typeof(POOrder));

				// Acuminator disable once PX1043 SavingChangesInEventHandlers [Legacy]
                FSPOReceiptProcess.UpdatePOReferenceInSrvOrdLine(Base, serviceOrderView, soDetView, soDetSplitView, appointmentView, apptDetView,
                    fsSODetRow, Base.poOrderUPD.Current, POLineRow.LineNbr, POLineRow.Completed, null, inItemPlanRow, false, persistAppointmentLines: true);
            }
        }
        #endregion

        #region Methods
        public virtual List<PXResult<INItemPlan, INPlanType>> ProcessPOReceipt(PXGraph graph, IEnumerable<PXResult<INItemPlan, INPlanType>> list, string POReceiptType, string POReceiptNbr)
        {
            return FSPOReceiptProcess.ProcessPOReceipt(graph, list, POReceiptType, POReceiptNbr, stockItemProcessing: false);
        }
        #endregion
    }
}
