using PX.Data;
using PX.Data.BQL;
using PX.Data.BQL.Fluent;
using PX.Objects.AP;
using PX.Objects.CS;
using PX.Objects.IN;
using PX.Objects.PO;
using PX.Objects.PO.GraphExtensions.APReleaseProcessExt;
using System;
using System.Linq;

namespace PX.Objects.FS
{
    public class SM_APReleaseProcess : PXGraphExtension<UpdatePOOnRelease, APReleaseProcess.MultiCurrency, APReleaseProcess>
    {
		#region Views

		[PXHidden]
		public PXSelect<FSSODet> FsSODet;
		[PXHidden]
		public PXSelect<FSAppointmentDet> FsAppointmentDet;
		[PXHidden]
		public PXSelect<FSSODetSplit> soDetSplitView;
		[PXHidden]
		public PXSelect<FSAppointment> appointmentView;
		[PXHidden]
		public PXSelect<FSApptLineSplit> apptSplitView;
		[PXHidden]
		public PXSelect<FSServiceOrder> serviceOrderView;

		#endregion

		public static bool IsActive()
        {
            return PXAccess.FeatureInstalled<FeaturesSet.serviceManagementModule>();
        }

        #region Overrides
        /// Overrides <seealso cref="APReleaseProcess.VerifyStockItemLineHasReceipt(APRegister)"/>
        [PXOverride]
        public void VerifyStockItemLineHasReceipt(APRegister arRegisterRow,
            Action<APRegister> base_VerifyStockItemLineHasReceipt)
        {
            if (arRegisterRow.CreatedByScreenID != ID.ScreenID.INVOICE_BY_APPOINTMENT
                    && arRegisterRow.CreatedByScreenID != ID.ScreenID.INVOICE_BY_SERVICE_ORDER)
            {
                base_VerifyStockItemLineHasReceipt(arRegisterRow);
            }
        }

        public delegate APRegister OnBeforeReleaseDelegate(APRegister apdoc);

        /// Overrides <seealso cref="APReleaseProcess.OnBeforeRelease(APRegister)"/>
        [PXOverride]
        public APRegister OnBeforeRelease(APRegister apdoc,
            OnBeforeReleaseDelegate base_OnBeforeRelease) // TODO: use generic delegate instead (Action<...> or Func<...>)
        {
            ValidatePostBatchStatus(PXDBOperation.Update, ID.Batch_PostTo.AP, apdoc.DocType, apdoc.RefNbr);

            return base_OnBeforeRelease(apdoc);
        }
		#endregion

		/// Overrides <seealso cref="APReleaseProcess.PerformPersist(PXGraph.IPersistPerformer)"/>
		[PXOverride] // TODO: use full overriding (include base method)
		public void PerformPersist(PXGraph.IPersistPerformer persister)
		{
			persister.Update(FsSODet.Cache);
			persister.Update(serviceOrderView.Cache);
			persister.Update(FsAppointmentDet.Cache);
			persister.Update(soDetSplitView.Cache);
			persister.Update(appointmentView.Cache);
			persister.Update(apptSplitView.Cache);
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
				&& e.Operation == PXDBOperation.Update)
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

				POOrder poOrderRow = (POOrder)PXParentAttribute.SelectParent(Base.Caches<POLine>(), POLineRow, typeof(POOrder));

				//Acuminator disable once PX1043 SavingChangesInEventHandlers[Legacy]
				FSPOReceiptProcess.UpdatePOReferenceInSrvOrdLine(Base, serviceOrderView, FsSODet, soDetSplitView, appointmentView, FsAppointmentDet,
					fsSODetRow, poOrderRow, POLineRow.LineNbr, POLineRow.Completed, null, inItemPlanRow, false, persistAppointmentLines: true);
			}
		}

		/// Overrides <seealso cref="APReleaseProcess.InvoiceTransactionsReleased(InvoiceTransactionsReleasedArgs)"/>
		[PXOverride] // TODO: use full overriding (include base method)
		public void InvoiceTransactionsReleased(InvoiceTransactionsReleasedArgs args)
		{
			PXCache soLineCache = Base.Caches<FSSODet>(); 
			PXCache apptLineCache = Base.Caches<FSAppointmentDet>();
			PXCache soCache = Base.Caches<FSServiceOrder>();
			PXCache apptCache = Base.Caches<FSAppointment>();

			foreach (APTran apRow in Base.APTran_TranType_RefNbr.Cache.Updated)
			{
				var updateRow = SelectFrom<FSSODet>
								.LeftJoin<FSAppointmentDet>.On<FSAppointmentDet.sODetID.IsEqual<FSSODet.sODetID>>
								.Where<FSSODet.poType.IsEqual<@P.AsString>
									.And<FSSODet.poNbr.IsEqual<@P.AsString>>
									.And<FSSODet.poLineNbr.IsEqual<@P.AsInt>>
									.And<FSSODet.curyUnitCost.IsNotEqual<@P.AsDecimal>>
									.And<Brackets<FSSODet.lineType.IsEqual<FSLineType.NonStockItem>
										.Or<FSSODet.lineType.IsEqual<FSLineType.Service>>>>>
								.View
								.Select(Base, apRow.POOrderType, apRow.PONbr, apRow.POLineNbr, apRow.CuryUnitCost)
								.FirstOrDefault();

				if (updateRow != null)
				{
					var soLine = updateRow.GetItem<FSSODet>();
					var apLine = updateRow.GetItem<FSAppointmentDet>();

					if (soLine != null)
					{
						var convertedUnitCost = INUnitAttribute.ConvertFromBase(soLineCache, apRow.InventoryID, apRow.UOM, apRow.UnitCost ?? 0m, INPrecision.UNITCOST);

						FSSODet soLineCopy = (FSSODet)soLineCache.CreateCopy(soLine);
						soLineCopy.CuryUnitCost = convertedUnitCost;
						soLineCopy.UnitCost = convertedUnitCost;
						soLineCache.Update(soLineCopy);

						if (apLine != null)
						{
							FSAppointmentDet apptLineCopy = (FSAppointmentDet)apptLineCache.CreateCopy(apLine);
							apptLineCopy.CuryUnitCost = convertedUnitCost;
							apptLineCopy.UnitCost = convertedUnitCost;
							apptLineCache.Update(apptLineCopy);
						}
					}
				}
			}
			soLineCache.Persist(PXDBOperation.Update);
			apptLineCache.Persist(PXDBOperation.Update);
			soCache.Persist(PXDBOperation.Update);
			apptCache.Persist(PXDBOperation.Update);
						
		}

		#endregion

		#region Cache Attached
		[PXMergeAttributes(Method = MergeMethod.Merge)]
		[PXRemoveBaseAttribute(typeof(PXCheckUnique))]
		protected virtual void _(Events.CacheAttached<FSSODet.lineNbr> e)
		{
		}

		[PXMergeAttributes(Method = MergeMethod.Merge)]
		[PXRemoveBaseAttribute(typeof(PXCheckUnique))]
		protected virtual void _(Events.CacheAttached<FSAppointmentDet.lineNbr> e)
		{
		}

		[PXMergeAttributes(Method = MergeMethod.Merge)]
		[PXRemoveBaseAttribute(typeof(PXUIVerifyAttribute))]
		[PXRemoveBaseAttribute(typeof(FSDBTimeSpanLongAllowNegativeAttribute))]
		protected virtual void _(Events.CacheAttached<FSAppointmentDet.actualDuration> e)
		{
		}

		[PXMergeAttributes(Method = MergeMethod.Merge)]
		[PXRemoveBaseAttribute(typeof(PXUIVerifyAttribute))]
		protected virtual void _(Events.CacheAttached<FSAppointmentDet.actualQty> e)
		{
		}

		[PXMergeAttributes(Method = MergeMethod.Merge)]
		[PXRemoveBaseAttribute(typeof(PXUIVerifyAttribute))]
		protected virtual void _(Events.CacheAttached<FSAppointmentDet.billableQty> e)
		{
		}
		#endregion

		#region Validations
		public virtual void ValidatePostBatchStatus(PXDBOperation dbOperation, string postTo, string createdDocType, string createdRefNbr)
        {
            DocGenerationHelper.ValidatePostBatchStatus<APRegister>(Base, dbOperation, postTo, createdDocType, createdRefNbr);
        }
        #endregion
    }
}
