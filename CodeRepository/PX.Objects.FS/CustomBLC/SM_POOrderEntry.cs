using System;
using System.Collections.Generic;
using System.Linq;

using PX.Data;
using PX.Data.BQL;
using PX.Data.BQL.Fluent;

using PX.Objects.CS;
using PX.Objects.IN;
using PX.Objects.PO;
using PX.Objects.PO.GraphExtensions.POOrderEntryExt;

namespace PX.Objects.FS
{
    using static FSPOReceiptProcess;

    public class SM_POOrderEntry : PXGraphExtension<POOrderEntry>
    {
        public static bool IsActive()
        {
            return PXAccess.FeatureInstalled<FeaturesSet.serviceManagementModule>();
        }

		public class FSSODetSplitPlanSyncOnly : IN.GraphExtensions.ItemPlanSyncOnly<POOrderEntry, FSSODetSplit>
		{
			public static bool IsActive() => PXAccess.FeatureInstalled<FeaturesSet.serviceManagementModule>();
		}

		[PXDBTimestamp(VerifyTimestamp = VerifyTimestampOptions.FromRecord)]
		public virtual void _(Events.CacheAttached<FSSODet.Tstamp> e) { }

		[PXDBTimestamp(VerifyTimestamp = VerifyTimestampOptions.FromRecord)]
		public virtual void _(Events.CacheAttached<FSAppointmentDet.Tstamp> e) { }

        [PXHidden]
        public PXSelect<FSServiceOrder> serviceOrderView;

        [PXCopyPasteHiddenView]
        public PXSelectJoin<FSSODetSplit,
               InnerJoin<INItemPlan,
               On<
                   INItemPlan.planID, Equal<FSSODetSplit.planID>,
                   And<INItemPlan.planID, Equal<Required<POLine.planID>>>>>>
               FSSODetSplitFixedDemand;

        [PXCopyPasteHiddenView]
        public PXSelectJoin<FSSODet,
               InnerJoin<FSSODetSplit,
               On<
                   FSSODetSplit.srvOrdType, Equal<FSSODet.srvOrdType>,
                   And<FSSODetSplit.refNbr, Equal<FSSODet.refNbr>,
                   And<FSSODetSplit.lineNbr, Equal<FSSODet.lineNbr>>>>,
                InnerJoin<INItemPlan,
                On<
                    INItemPlan.planID, Equal<FSSODetSplit.planID>,
                    And<INItemPlan.planID, Equal<Required<POLine.planID>>>>>>>
                FSSODetFixedDemand;

        [PXHidden]
        public PXSelect<FSAppointment> AppointmentView;

        [PXHidden]
        public PXSelect<FSAppointmentDet> AppointmentLineView;

        [PXHidden]
        public PXSelect<FSApptLineSplit> apptSplitView;

		[PXHidden]
		public PXSelect<FSSrvOrdType> fsSrvOrdTypeView;

		#region Event Handlers

		#region POOrder
		protected virtual void _(Events.RowPersisted<POOrder> e)
        {
            POOrder poOrderRow = (POOrder)e.Row;
            PXCache cache = e.Cache;

            if (poOrderRow.OrderType != POOrderType.RegularOrder)
            {
                return;
            }

            if (e.TranStatus == PXTranStatus.Open && e.Operation == PXDBOperation.Update)
            {
                string poOrderOldStatus = (string)cache.GetValueOriginal<POOrder.status>(poOrderRow);

                if (poOrderRow.Status != POOrderStatus.Completed && 
                    poOrderRow.Status != POOrderStatus.Cancelled 
                    && poOrderRow.Status != POOrderStatus.Rejected)
                {
                    FSPOReceiptProcess.UpdateSrvOrdLinePOStatus(cache.Graph, poOrderRow);
                }

				if (poOrderRow.Status == POOrderStatus.Open && poOrderOldStatus != poOrderRow.Status)
				{
					FSPOReceiptProcess.UpdateSrvOrdApptLineUnitCost(cache.Graph, poOrderRow);
				}
			}
        }

		protected virtual void _(Events.RowDeleted<POOrder> e)
		{
			POOrder poOrderRow = (POOrder)e.Row;
			PXCache cache = e.Cache;

			if (poOrderRow == null || poOrderRow.OrderType != POOrderType.RegularOrder)
			{
				return;
			}

			if (!Base.Views.Caches.Contains(typeof(FSAppointment)))
				Base.Views.Caches.Add(typeof(FSAppointment));

			if (!Base.Views.Caches.Contains(typeof(FSAppointmentDet)))
				Base.Views.Caches.Add(typeof(FSAppointmentDet));

			if (!Base.Views.Caches.Contains(typeof(FSApptLineSplit)))
				Base.Views.Caches.Add(typeof(FSApptLineSplit));

			if (!Base.Views.Caches.Contains(typeof(FSServiceOrder)))
				Base.Views.Caches.Add(typeof(FSServiceOrder));

			if (!Base.Views.Caches.Contains(typeof(FSSODet)))
				Base.Views.Caches.Add(typeof(FSSODet));

			var fsSODetSplit = new PXSelect<FSSODetSplit>(Base);
			if (!Base.Views.Caches.Contains(typeof(FSSODetSplit)))
				Base.Views.Caches.Add(typeof(FSSODetSplit));

			var inItemPlan = new PXSelect<INItemPlan>(Base);
			if (!Base.Views.Caches.Contains(typeof(INItemPlan)))
				Base.Views.Caches.Add(typeof(INItemPlan));

			List<FSSODetSplit> splitLinesAssociated =
				PXSelect<FSSODetSplit,
				Where<FSSODetSplit.pOType, Equal<Required<FSSODetSplit.pOType>>,
					And<FSSODetSplit.pONbr, Equal<Required<FSSODetSplit.pONbr>>>>>
				.Select(Base, poOrderRow.OrderType, poOrderRow.OrderNbr)
				.RowCast<FSSODetSplit>()
				.ToList();

			if (splitLinesAssociated.Any())
			{
				// Acuminator disable once PX1045 PXGraphCreateInstanceInEventHandlers [Required to determine newly created INItemPlan.Type]
				ServiceOrderEntry soEntrygraph = PXGraph.CreateInstance<ServiceOrderEntry>();

				foreach (FSSODetSplit res in splitLinesAssociated)
				{
					serviceOrderView.Current = (FSServiceOrder)PXParentAttribute.SelectParent(fsSODetSplit.Cache, res, typeof(FSServiceOrder));
					FSSODetFixedDemand.Current = (FSSODet)PXParentAttribute.SelectParent(fsSODetSplit.Cache, res, typeof(FSSODet));
					fsSODetSplit.Current = res;

					FSPOReceiptProcess.RemovePOReferenceInSrvOrdLine(Base,
																	soEntrygraph,
																	FSSODetFixedDemand,
																	fsSODetSplit,
																	AppointmentView,
																	AppointmentLineView,
																	inItemPlan,
																	FSSODetFixedDemand.Current,
																	fsSODetSplit.Current);

				}
			}

		}
		#endregion

		#region POOrder Line
		protected virtual void _(Events.RowPersisting<POLine> e)
		{
			if (e.Row == null)
			{
				return;
			}

			POLine poLineRow = (POLine)e.Row;

			var FSSODetLine = SelectFrom<FSSODet>
				.InnerJoin<POLine>.On<POLine.orderType.IsEqual<FSSODet.poType>
							.And<POLine.orderNbr.IsEqual<FSSODet.poNbr>>
							.And<POLine.lineNbr.IsEqual<FSSODet.poLineNbr>>>
						.Where<FSSODet.poType.IsEqual<@P.AsString>
							.And<FSSODet.poNbr.IsEqual<@P.AsString>>
							.And<FSSODet.poLineNbr.IsEqual<@P.AsInt>>>
							.View
				.Select(Base, poLineRow.OrderType, poLineRow.OrderNbr, poLineRow.LineNbr)
				.TopFirst;

			if (FSSODetLine != null && FSSODetLine.ProjectID != poLineRow.ProjectID)
			{
				if (e.Cache.RaiseExceptionHandling<POLine.projectID>(e.Cache.Current, e.Cache.GetValueExt<POLine.projectID>(poLineRow)
					, new PXSetPropertyException(TX.Error.PROJECT_ID_CANNOT_BE_MODIFIED, PXErrorLevel.Error)))
				{
					throw new PXRowPersistingException(nameof(POLine.projectID), e.Cache.GetValueExt<POLine.projectID>(poLineRow),
						TX.Error.PROJECT_ID_CANNOT_BE_MODIFIED);
				}
			}
		}

		protected virtual void _(Events.RowPersisted<POLine> e)
		{
			if (e.Row == null)
			{
				return;
			}

			if (e.TranStatus == PXTranStatus.Open && e.Operation == PXDBOperation.Update)
			{
				// Acuminator disable once PX1043 SavingChangesInEventHandlers [ServiceOrder and Appointment line project id should be updated only when POLine has been successfully saved without errors]
				FSPOReceiptProcess.VerifyAndUpdateSrvOrdApptLineProjectTask(e.Cache.Graph, e.Row, fsSrvOrdTypeView, FSSODetFixedDemand, AppointmentLineView);
			}
		}
		#endregion

		#region INItemPlan
		protected virtual void _(Events.RowPersisted<INItemPlan> e)
        {
            if (e.Row == null)
            {
                return;
            }

            if (e.TranStatus == PXTranStatus.Open)
            {
                INItemPlan inItemPlanRow = (INItemPlan)e.Row;

				if (e.Operation == PXDBOperation.Update)
				{
					if (inItemPlanRow.SupplyPlanID != null && inItemPlanRow.PlanType == INPlanConstants.PlanF6)
					{
						POLine poLine = null;
						if (inItemPlanRow.SupplyPlanID != null)
						{
							poLine = Base.Transactions.Select().Where(x => ((POLine)x).PlanID == inItemPlanRow.SupplyPlanID).First();
						}

						FSSODet fsSODetRow = FSSODetFixedDemand.Select(inItemPlanRow.PlanID);
						// Acuminator disable once PX1043 SavingChangesInEventHandlers [Changes are not persisted via this call for POOrderEntry graph]
						FSPOReceiptProcess.UpdatePOReferenceInSrvOrdLine(Base, serviceOrderView, FSSODetFixedDemand,
							FSSODetSplitFixedDemand, AppointmentView, AppointmentLineView, fsSODetRow, Base.Document.Current,
							poLine.LineNbr, poLine.Completed, e.Cache, inItemPlanRow, false, persistAppointmentLines: true);
					}
				}
				else if (e.Operation == PXDBOperation.Delete)
				{
					if (inItemPlanRow.PlanType == INPlanConstants.PlanF7 || inItemPlanRow.PlanType == INPlanConstants.PlanF8)
					{
						inItemPlanRow = PXSelect<INItemPlan, Where<INItemPlan.supplyPlanID, Equal<Required<INItemPlan.supplyPlanID>>>>.Select(Base, inItemPlanRow.PlanID);

						if (inItemPlanRow != null && inItemPlanRow.SupplyPlanID != null)
						{
							FSSODet fsSODetRow = FSSODetFixedDemand.Select(inItemPlanRow.PlanID);
							// Acuminator disable once PX1043 SavingChangesInEventHandlers [Changes are not persisted via this call for POOrderEntry graph]
							FSPOReceiptProcess.UpdatePOReferenceInSrvOrdLine(Base, serviceOrderView, FSSODetFixedDemand,
								FSSODetSplitFixedDemand, AppointmentView, AppointmentLineView, fsSODetRow, Base.Document.Current,
								null, false, e.Cache, inItemPlanRow, true, persistAppointmentLines: true);
						}
					}
				}
            }
        }
		#endregion

		#endregion

        #region Overrides
        /// Overrides <seealso cref="POOrderEntry.ClearPOLinePlanIDIfPlanIsDeleted"/>
        [PXOverride]
        public void ClearPOLinePlanIDIfPlanIsDeleted(
            Action base_ClearPOLinePlanIDIfPlanIsDeleted)
        {
            ProcessSrvOrder(Base, Base.Document?.Current);
            base_ClearPOLinePlanIDIfPlanIsDeleted();
        }
        #endregion

        public virtual void ProcessSrvOrder(PXGraph graph, POOrder poOrder)
        {
            if (poOrder == null) return;

            graph.EnsureCachePersistence<FSAppointment>();
            graph.EnsureCachePersistence<FSAppointmentDet>();
            graph.EnsureCachePersistence<FSApptLineSplit>();

            graph.EnsureCachePersistence<FSServiceOrder>();
            graph.EnsureCachePersistence<FSSODet>();
            graph.EnsureCachePersistence<FSSODetSplit>();

            var fsSODetSplit = new PXSelect<FSSODetSplit>(graph);
            var initemplan = new PXSelect<INItemPlan>(graph);

            var srvOrdLinesWithModifiedSplits = new List<SrvOrdLineWithSplits>();

            //Search for completed/cancelled POLines with uncompleted linked schedules
            var splitLinesAssociated =
                PXSelectJoin<POLine,
                InnerJoin<POOrder, On<POLine.FK.Order>,
                InnerJoin<INItemPlan, On<INItemPlan.supplyPlanID, Equal<POLine.planID>>,
                InnerJoin<FSSODetSplit, On<FSSODetSplit.planID, Equal<INItemPlan.planID>, And<FSSODetSplit.pOType, Equal<POLine.orderType>, And<FSSODetSplit.pONbr, Equal<POLine.orderNbr>, And<FSSODetSplit.pOLineNbr, Equal<POLine.lineNbr>>>>>>>>,
            Where<POLine.orderType, Equal<Required<POLine.orderType>>, And<POLine.orderNbr, Equal<Required<POLine.orderNbr>>,
                And2<Where<POLine.cancelled, Equal<boolTrue>, Or<POLine.completed, Equal<boolTrue>>>,
                And2<Where<POOrder.orderType, NotEqual<POOrderType.dropShip>, Or<POOrder.isLegacyDropShip, Equal<True>>>,
                And<FSSODetSplit.receivedQty, Less<FSSODetSplit.qty>, And<FSSODetSplit.pOCancelled, NotEqual<boolTrue>, And<FSSODetSplit.completed, NotEqual<boolTrue>>>>>>>>>.Select(graph, poOrder.OrderType, poOrder.OrderNbr);

            if (splitLinesAssociated?.Count > 0)
            {
                foreach (PXResult<POLine, POOrder, INItemPlan, FSSODetSplit> res in splitLinesAssociated)
                {
                    POLine poline = res;
                    INItemPlan plan = PXCache<INItemPlan>.CreateCopy(res);
                    FSSODetSplit parentschedule = PXCache<FSSODetSplit>.CreateCopy(res);

                    serviceOrderView.Current = (FSServiceOrder)PXParentAttribute.SelectParent(fsSODetSplit.Cache, parentschedule, typeof(FSServiceOrder));
                    FSSODetFixedDemand.Current = (FSSODet)PXParentAttribute.SelectParent(fsSODetSplit.Cache, parentschedule, typeof(FSSODet));

                    if (parentschedule.Completed != true && parentschedule.POCancelled != true && parentschedule.BaseQty > parentschedule.BaseReceivedQty)
                    {
                        FSPOReceiptProcess.UpdateSchedulesFromCompletedPOStatic(graph, fsSODetSplit, initemplan, parentschedule, serviceOrderView, plan);

                        if (initemplan.Cache.GetStatus(plan) != PXEntryStatus.Inserted)
                        {
                            initemplan.Delete(plan);
                        }

                        fsSODetSplit.Cache.SetStatus(parentschedule, PXEntryStatus.Notchanged);
                        parentschedule = PXCache<FSSODetSplit>.CreateCopy(parentschedule);

                        parentschedule.PlanID = null;
                        parentschedule.Completed = true;
                        parentschedule.POCompleted = true;
                        parentschedule.POCancelled = true;
                        fsSODetSplit.Cache.Update(parentschedule);

                        srvOrdLinesWithModifiedSplits.Add(new SrvOrdLineWithSplits(FSSODetFixedDemand.Current, parentschedule, plan.PlanQty));

                        INItemPlan inItemPlanRow = PXSelect<INItemPlan,
                                                    Where<INItemPlan.supplyPlanID, Equal<Required<INItemPlan.supplyPlanID>>>>
                                                    .Select(graph, poline.PlanID);


                        FSPOReceiptProcess.UpdatePOReferenceInSrvOrdLine(graph, serviceOrderView, FSSODetFixedDemand, fsSODetSplit, AppointmentView, AppointmentLineView,
                            FSSODetFixedDemand.Current, poOrder, poline.LineNbr, poline.Completed, null, inItemPlanRow, false, persistAppointmentLines: false);


                        foreach (SrvOrdLineWithSplits lineExt in srvOrdLinesWithModifiedSplits)
                        {
                            FSPOReceiptProcess.UpdatePOReceiptInfoInAppointmentsStatic(graph, lineExt, fsSODetSplit, AppointmentView, AppointmentLineView, apptSplitView, false);
                        }
                    }
                }
            }
            else
            {
                FSPOReceiptProcess.UpdateSrvOrdLinePOStatus(graph, poOrder);
            }
        }
    }

    public class CreatePOOrdersFromFSDemandsExtension : PXGraphExtension<CreatePOOrdersFromDemandsExtension, POOrderEntry>
    {
        public static bool IsActive() => PXAccess.FeatureInstalled<FeaturesSet.serviceManagementModule>();

        /// <exclude/>
        // Acuminator disable once PX1016 ExtensionDoesNotDeclareIsActiveMethod extension should be constantly active
        public sealed class FSxPODemandSourceInfo : PXCacheExtension<PODemandSourceInfo>
        {
            public static bool IsActive() => PXAccess.FeatureInstalled<FeaturesSet.serviceManagementModule>();

            public FSSODet Line { get; set; }
            public FSSODetSplit Split { get; set; }

            public static FSxPODemandSourceInfo Of(PODemandSourceInfo target)
                => target?.GetExtension<PODemandSourceInfo, FSxPODemandSourceInfo>();
        }

        /// Overrides <seealso cref="CreatePOOrdersFromDemandsExtension.MakeDemandSourceInfo(POFixedDemand, POCreate.POCreateFilter)"/>
        [PXOverride]
        public PODemandSourceInfo MakeDemandSourceInfo(POFixedDemand demand, POCreate.POCreateFilter processingSettings,
            Func<POFixedDemand, POCreate.POCreateFilter, PODemandSourceInfo> base_MakeDemandSourceInfo)
        {
            var info = base_MakeDemandSourceInfo(demand, processingSettings);

            if (demand.PlanType == INPlanConstants.PlanF6)
            {
                var fsSODetSplitDetRow = (PXResult<FSSODetSplit, FSSODet>)
                    PXSelectJoin<FSSODetSplit,
                    InnerJoin<FSSODet, On<
                        FSSODet.lineNbr, Equal<FSSODetSplit.lineNbr>,
                        And<FSSODet.srvOrdType, Equal<FSSODetSplit.srvOrdType>,
                        And<FSSODet.refNbr, Equal<FSSODetSplit.refNbr>>>>>,
                    Where<
                        FSSODetSplit.planID, Equal<Required<FSSODetSplit.planID>>>>
                    .Select(Base, demand.PlanID);

                if (fsSODetSplitDetRow != null)
                {
                    var fsInfo = FSxPODemandSourceInfo.Of(info);
                    fsInfo.Line = fsSODetSplitDetRow;
                    fsInfo.Split = fsSODetSplitDetRow;

                    info.ProjectID = fsInfo.Line.ProjectID;
                    info.TaskID = fsInfo.Line.TaskID;
                    info.CostCodeID = fsInfo.Line.CostCodeID;
                }
            }

            return info;
        }

        /// Overrides <seealso cref="CreatePOOrdersFromDemandsExtension.FillNewPOLineFromDemand(POLine, POFixedDemand, PODemandSourceInfo)"/>
        [PXOverride]
        public POLine FillNewPOLineFromDemand(POLine poLine, POFixedDemand demand, PODemandSourceInfo demandSource,
            Func<POLine, POFixedDemand, PODemandSourceInfo, POLine> base_FillNewPOLineFromDemand)
        {
            if (demand.PlanType == INPlanConstants.PlanF6)
            {
                var fsInfo = FSxPODemandSourceInfo.Of(demandSource);

                poLine.LineType = fsInfo.Split != null && fsInfo.Split.LineType != SO.SOLineType.Inventory
                    ? POLineType.NonStockForServiceOrder
                    : POLineType.GoodsForServiceOrder;

                if (fsInfo.Line?.ManualCost == true)
                    poLine.CuryUnitCost = fsInfo.Line.CuryUnitCost;
            }

            return base_FillNewPOLineFromDemand(poLine, demand, demandSource);
        }

        /// Overrides <seealso cref="CreatePOOrdersFromDemandsExtension.CopyNoteAndFilesToNewPOLine(POLine, POFixedDemand, PODemandSourceInfo)"/>
        [PXOverride]
        public void CopyNoteAndFilesToNewPOLine(POLine poLine, POFixedDemand demand, PODemandSourceInfo demandSource,
            Action<POLine, POFixedDemand, PODemandSourceInfo> base_CopyNoteAndFilesToNewPOLine)
        {
            base_CopyNoteAndFilesToNewPOLine(poLine, demand, demandSource);

            if (FSxPODemandSourceInfo.Of(demandSource).Line is FSSODet det)
            {
                poLine.TranDesc = det.TranDesc;

                if (Base.POSetup.Current.CopyLineNotesFromServiceOrder == true) // what if a related SOLine also has a note?
                    PXNoteAttribute.SetNote(Base.Transactions.Cache, poLine,
                        PXNoteAttribute.GetNote(Base.Caches<FSSODet>(), det));

                if (Base.POSetup.Current.CopyLineAttachmentsFromServiceOrder == true)
                {
                    Guid[] fileNotes = PXNoteAttribute.GetFileNotes(Base.Caches<FSSODet>(), det);
                    if (fileNotes?.Any() == true)
                        PXNoteAttribute.SetFileNotes(Base.Transactions.Cache, poLine, fileNotes);
                }
            }
        }
    }
}
