using System;
using System.Collections;
using PX.Data;
using System.Collections.Generic;
using PX.Common;
using PX.Objects.AM.Attributes;
using PX.Objects.GL;
using PX.Data.BQL.Fluent;
using PX.Data.BQL;
using System.Linq;

namespace PX.Objects.AM
{
	/// <summary>
	/// Approve Clock Entries (AM516000)
	/// </summary>
	public class ClockApprovalProcess : PXGraph<ClockApprovalProcess>
    {
        public PXCancel<AMClockTran> Cancel;
        public PXSave<AMClockTran> Save;
        [PXFilterable]
        public PXProcessingJoin<AMClockTran,
			InnerJoin<Branch, On<AMClockTran.branchID, Equal<Branch.branchID>>>,
            Where2<Where<AMClockTran.employeeID, Equal<Current<ClockTranFilter.employeeID>>, Or<Current<ClockTranFilter.employeeID>, IsNull>>,
                And2<Where<AMClockTran.orderType, Equal<Current2<ClockTranFilter.orderType>>, Or<Current2<ClockTranFilter.orderType>, IsNull>>,
                    And2<Where<AMClockTran.prodOrdID, Equal<Current<ClockTranFilter.prodOrdID>>, Or<Current<ClockTranFilter.prodOrdID>, IsNull>>,
						And2<Where<AMClockTran.status, Equal<ClockTranStatus.clockedOut>, And<AMClockTran.closeflg, Equal<False>>>,
							And<Branch.baseCuryID, Equal<Current<AccessInfo.baseCuryID>>>>>>>> UnapprovedTrans;
		public PXSelect<AMClockTranSplit, Where<AMClockTranSplit.employeeID, Equal<Current<AMClockTran.employeeID>>,
            And<AMClockTranSplit.lineNbr, Equal<Current<AMClockTran.lineNbr>>>>> splits;
        public PXFilter<ClockTranFilter> Filter;
        public PXSetup<AMPSetup> ampsetup;

        public AMClockTranLineSplittingExtension LineSplittingExt => FindImplementation<AMClockTranLineSplittingExtension>();

        public ClockApprovalProcess()
        {
            ClockTranFilter filter = Filter.Current;
            UnapprovedTrans.SetProcessDelegate(delegate (List<AMClockTran> list)
            {
                // Acuminator disable once PX1088 InvalidViewUsageInProcessingDelegate [Using new instance of process]
                CreateLaborBatch(list, true, filter);
            });

			PXUIFieldAttribute.SetVisible<AMClockTran.employeeID>(UnapprovedTrans.Cache, null, true);

			PXUIFieldAttribute.SetEnabled<AMClockTran.orderType>(UnapprovedTrans.Cache, null, true);
            PXUIFieldAttribute.SetEnabled<AMClockTran.prodOrdID>(UnapprovedTrans.Cache, null, true);
            PXUIFieldAttribute.SetEnabled<AMClockTran.operationID>(UnapprovedTrans.Cache, null, true);
            PXUIFieldAttribute.SetEnabled<AMClockTran.shiftCD>(UnapprovedTrans.Cache, null, true);
            PXUIFieldAttribute.SetEnabled<AMClockTran.qty>(UnapprovedTrans.Cache, null, true);
            PXUIFieldAttribute.SetEnabled<AMClockTran.tranDesc>(UnapprovedTrans.Cache, null, true);
            PXUIFieldAttribute.SetEnabled<AMClockTran.startTime>(UnapprovedTrans.Cache, null, true);
            PXUIFieldAttribute.SetEnabled<AMClockTran.endTime>(UnapprovedTrans.Cache, null, true);
			PXUIFieldAttribute.SetEnabled<AMClockTran.qtyScrapped>(UnapprovedTrans.Cache, null, true);
			PXUIFieldAttribute.SetEnabled<AMClockTran.scrapAction>(UnapprovedTrans.Cache, null, true);
			PXUIFieldAttribute.SetEnabled<AMClockTran.reasonCodeID>(UnapprovedTrans.Cache, null, true);
			PXUIFieldAttribute.SetEnabled<AMClockTran.tranDesc>(UnapprovedTrans.Cache, null, true);
		}

        public PXAction<AMClockTran> delete;
        [PXUIField(DisplayName = "Delete")]
        [PXButton(ImageKey = PX.Web.UI.Sprite.Main.Remove)]
        public virtual IEnumerable Delete(PXAdapter adapter)
        {
            if (UnapprovedTrans.Current == null)
                return adapter.Get();

            UnapprovedTrans.Cache.Delete(UnapprovedTrans.Current);
            return adapter.Get();
        }

		public static void CreateLaborBatch(List<AMClockTran> list, bool isMassProcess, ClockTranFilter filter)
		{
			var laborGraph = CreateInstance<LaborEntry>();
			var approvalProcess = CreateInstance<ClockApprovalProcess>();

			foreach (var finPeriodGroup in list.GroupBy(clock => clock.FinPeriodID))
			{
				laborGraph.Clear();
				laborGraph.ampsetup.Current.RequireControlTotal = false;

				DateTime minTranDate = finPeriodGroup.Min(clock => clock.TranDate.GetValueOrDefault());

				var batch = laborGraph.batch.Insert();
			if (batch == null)
			{
				throw new PXException(Messages.UnableToCreateRelatedTransaction);
			}

				PXDBDefaultAttribute.SetDefaultForInsert<AMMTran.tranDate>(laborGraph.transactions.Cache, null, false);
				PXDBDefaultAttribute.SetDefaultForUpdate<AMMTran.tranDate>(laborGraph.transactions.Cache, null, false);

			batch.TranDesc = Messages.GetLocal(Messages.ClockLine);
			batch.OrigDocType = AMDocType.Clock;
			batch.Hold = false;
				batch.TranDate = minTranDate;
				batch.FinPeriodID = finPeriodGroup.Key;
				laborGraph.batch.Update(batch);

				var finPeriodTrans = finPeriodGroup.ToList();
				approvalProcess.CreateLaborBatch(laborGraph, finPeriodTrans);

				var graphSaved = false;
				try
				{
					if (laborGraph.transactions.Cache.Inserted.Count() > 0)
					{
						laborGraph.Persist();
						graphSaved = true;
						AMDocumentRelease.ReleaseDoc(new List<AMBatch> { laborGraph.batch.Current }, false);
					}
				}
				catch (Exception e)
				{
					foreach (var tran in finPeriodTrans)
					{
						PXProcessing<AMClockTran>.SetCurrentItem(tran);
						var existingMsg = PXProcessing<AMClockTran>.GetItemMessage();
						if (existingMsg == null || existingMsg.ErrorLevel != PXErrorLevel.RowError)
						{
							PXProcessing<AMClockTran>.SetError(e);
						}
					}

					if (e is PXOuterException)
					{
						PXTraceHelper.PxTraceOuterException(e, PXTraceHelper.ErrorLevel.Error);
					}

					if (graphSaved)
					{
						laborGraph.Delete.Press();
					}
				}
			}
		}

		protected virtual void CreateLaborBatch(LaborEntry graph, List<AMClockTran> list)
		{
			foreach (var clock in list)
			{
				PXProcessing<AMClockTran>.SetCurrentItem(clock);
				CreateLaborBatch(graph, clock);
			}
		}

		protected virtual AMMTran CreateLaborBatch(LaborEntry graph, AMClockTran clock)
		{
			if (!IsClockTranValid(clock))
			{
				PXProcessing<AMClockTran>.SetError(Messages.LaborTimeGreaterZeroLessEqual24);
				return null;
			}

			AMMTran existingTran = SelectFrom<AMMTran>
				.Where<AMMTran.origDocType.IsEqual<AMDocType.clock>
				.And<AMMTran.origBatNbr.IsEqual<@AMP.AsUnicodeString>>.And<AMMTran.origLineNbr.IsEqual<@P.AsInt>>>
				.View.Select(graph, clock.EmployeeID, clock.LineNbr);
					if (existingTran != null)
					{
				PXProcessing<AMClockTran>.SetWarning(string.Format(Messages.ClockEntryAlreadyExists, existingTran.BatNbr));
				return null;
					}

					var newTran = graph.transactions.Insert();
					if (newTran == null)
					{
				PXProcessing<AMClockTran>.SetError(Messages.UnableToCreateRelatedTransaction);
				return null;
					}

			try
			{
					newTran.EmployeeID = clock.EmployeeID;
					newTran.OrderType = clock.OrderType;
					newTran.ProdOrdID = clock.ProdOrdID;
					newTran.OperationID = clock.OperationID;
					newTran.ShiftCD = clock.ShiftCD;
					newTran.Qty = clock.LastOper == true ? 0 : clock.Qty;
					newTran.UOM = clock.UOM;
					newTran.StartTime = PXDBDateAndTimeAttribute.CombineDateTime(Common.Dates.BeginOfTimeDate, clock.StartTime);
					newTran.EndTime = PXDBDateAndTimeAttribute.CombineDateTime(Common.Dates.BeginOfTimeDate, clock.EndTime);
					newTran.OrigDocType = AMDocType.Clock;
					newTran.OrigBatNbr = clock.EmployeeID.ToString();
					newTran.OrigLineNbr = clock.LineNbr;
				newTran.FinPeriodID = clock.FinPeriodID;
					newTran.QtyScrapped = clock.QtyScrapped;
					newTran.ScrapAction = clock.ScrapAction;
					newTran.ReasonCodeID = clock.ReasonCodeID;
					newTran.TranDesc = clock.TranDesc;
					newTran = graph.transactions.Update(newTran);
				// Possible LaborTime does not align with StartTime and EndTime as time can be split across multiple orders
					newTran.LaborTime = clock.LaborTime;
				newTran.TranDate = clock.TranDate == null ? graph.batch.Current?.TranDate : clock.TranDate;
					graph.transactions.Update(newTran);
					if (clock.LastOper == true)
					{
						var splitList = PXSelect<AMClockTranSplit, Where<AMClockTranSplit.employeeID, Equal<Required<AMClockTranSplit.employeeID>>,
							And<AMClockTranSplit.lineNbr, Equal<Required<AMClockTranSplit.lineNbr>>>>>.Select(graph, clock.EmployeeID, clock.LineNbr);
						for (var j = 0; j < splitList.Count; j++)
						{
							var split = (AMClockTranSplit)splitList[j];
							var newSplit = graph.splits.Insert();
							newSplit.LocationID = split.LocationID;
							newSplit.LotSerialNbr = split.LotSerialNbr;
							newSplit.ExpireDate = split.ExpireDate;
							newSplit.Qty = split.Qty;
							graph.splits.Update(newSplit);
						}
					}

				PXProcessing<AMClockTran>.SetInfo(ActionsMessages.RecordProcessed);
				return (AMMTran)graph.transactions.Cache.Locate(newTran);
				}
				catch (Exception ex)
				{
				var exMsg = new System.Text.StringBuilder();
				exMsg.AppendLine(ex.Message);
				if (ex is PXOuterException oe && oe.InnerMessages != null)
				{
					foreach (var m in oe.InnerMessages)
					{
						exMsg.AppendLine(m);
				}
			}

				PXTrace.WriteError($"[Employee ID = {clock.EmployeeID}; Line Nbr = {clock.LineNbr}] {exMsg}");
				PXProcessing<AMClockTran>.SetError(exMsg.ToString());
				graph.transactions.Delete(newTran);
			}
			return null;
		}

		/// <summary>
		/// Calculate the time between the user entered start/end times
		/// </summary>
		protected virtual int GetStartEndLaborTime(PXCache cache, AMClockTran tran)
        {
			return AMDateInfo.GetDateMinutes(tran.StartTime.Value, tran.EndTime.Value);
        }

        /// <summary>
        /// Sets the Labor Time field with the calculated start/end labor hours value
        /// </summary>
        /// <param name="cache"></param>
        /// <param name="tran"></param>
        protected virtual void CalcLaborTime(PXCache cache, AMClockTran tran)
        {
            if (tran == null)
            {
                return;
            }

            var newLaborTime = Math.Max(GetStartEndLaborTime(cache, tran), 1);
            cache.SetValueExt<AMClockTran.laborTime>(tran, newLaborTime);
        }

		[AMMoveLotSerialNbr(typeof(AMClockTran.orderType), typeof(AMClockTran.prodOrdID),
            typeof(AMClockTran.inventoryID), typeof(AMClockTran.subItemID), typeof(AMClockTran.locationID), typeof(AMProdItem.costCenterID),
            PersistingCheck = PXPersistingCheck.Nothing)]
        protected virtual void _(Events.CacheAttached<AMClockTranSplit.lotSerialNbr> e) { }

		protected virtual void _(Events.FieldDefaulting<ClockTranFilter.orderType> e)
        {
			if(this.IsScheduler())
			{
				e.Cancel = true;
			}
        }

        protected virtual void _(Events.FieldUpdated<ClockTranFilter.orderType> e)
        {
            e.Cache.SetValueExt<ClockTranFilter.prodOrdID>(e.Row, null);
        }

        protected virtual void _(Events.RowUpdated<AMClockTran> e)
        {
			if((int)(e.Row.EndTime.GetValueOrDefault() - e.OldRow.EndTime.GetValueOrDefault()).TotalMinutes == 0
				&& (int)(e.Row.StartTime.GetValueOrDefault() - e.OldRow.StartTime.GetValueOrDefault()).TotalMinutes == 0)
			{
				return;
			}

            CalcLaborTime(e.Cache, e.Row);

            if(e.Row.StartTime == null)
            {
                return;
            }

            // Keep start and tran date in sync
            var startDate = e.Row.StartTime.GetValueOrDefault().Date;
            if (startDate.Equals(e.Row.TranDate.GetValueOrDefault()))
            {
                return;
            }

            e.Cache.SetValueExt<AMClockTran.tranDate>(e.Row, startDate);
        }

        protected virtual void _(Events.RowPersisting<AMClockTran> e)
        {
            if (string.IsNullOrWhiteSpace(e.Row?.ProdOrdID) || e.Operation == PXDBOperation.Delete)
            {
                return;
            }

            if (e.Row.LaborTime.GetValueOrDefault() == 0 && e.Row.Qty.GetValueOrDefault() == 0 )
            {
                e.Cache.RaiseExceptionHandling<AMClockTran.qty>(
                    e.Row,
                    e.Row.Qty,
                    new PXSetPropertyException(Messages.GetLocal(Messages.FieldCannotBeZero, PXUIFieldAttribute.GetDisplayName<AMClockTran.qty>(e.Cache)),
                        PXErrorLevel.Error));
                e.Cache.RaiseExceptionHandling<AMClockTran.laborTime>(
                    e.Row,
                    e.Row.LaborTime,
                    new PXSetPropertyException(Messages.GetLocal(Messages.FieldCannotBeZero, PXUIFieldAttribute.GetDisplayName<AMClockTran.laborTime>(e.Cache)),
                        PXErrorLevel.Error));
            }

			if (e.Row.QtyScrapped != 0 && e.Row.ScrapAction == ScrapAction.WriteOff && e.Row.ReasonCodeID == null)
            {
                new PXRowPersistingException(typeof(AMClockTran.reasonCodeID).Name, null, ErrorMessages.FieldIsEmpty,
                    typeof(AMClockTran.reasonCodeID).Name);
            }
        }

		protected virtual void _(Events.RowSelected<AMClockTran> e)
		{
			var row = e.Row;
			if (row == null) return;

			AMProdItem aMProdItem = AMProdItem.PK.Find(this, row.OrderType, row.ProdOrdID);

			PXUIFieldAttribute.SetEnabled<AMClockTran.qtyScrapped>(e.Cache, row, row.ScrapAction != ScrapAction.Quarantine && row.IsLotSerialPreassigned == false && aMProdItem?.Function != OrderTypeFunction.Disassemble);
			PXUIFieldAttribute.SetEnabled<AMClockTran.reasonCodeID>(e.Cache, row, row.QtyScrapped != 0 && (row.ScrapAction == ScrapAction.WriteOff || row.ScrapAction == ScrapAction.NoAction) && row.IsLotSerialPreassigned == false);
			PXUIFieldAttribute.SetEnabled<AMClockTran.scrapAction>(e.Cache, row, row.IsLotSerialPreassigned == false);
			PXUIFieldAttribute.SetEnabled<AMClockTran.finPeriodID>(e.Cache, row, true);
		}

		// Used in AM315000.aspx.cs and AM516000.aspx.cs
		public static bool IsClockTranValid(AMClockTran clockTran)
        {
            return clockTran?.LaborTime != null && clockTran.LaborTime.GetValueOrDefault().BetweenInclusive(1, 1440);
        }
    }

	/// <summary>
	/// An optional filter for information on the Approve Clock Entries (AM516000) form (corresponding to the <see cref="ClockApprovalProcess"/> graph).
	/// </summary>
	[Serializable]
    [PXCacheName("Clock Filter")]
    public class ClockTranFilter : PXBqlTable, IBqlTable
    {
        #region EmployeeID
        public abstract class employeeID : PX.Data.BQL.BqlInt.Field<employeeID> { }

        protected Int32? _EmployeeID;
        [PXInt]
        [ProductionEmployeeSelector]
        [PXUIField(DisplayName = "Employee ID")]
        public virtual Int32? EmployeeID
        {
            get
            {
                return this._EmployeeID;
            }
            set
            {
                this._EmployeeID = value;
            }
        }
        #endregion
        #region OrderType
        public abstract class orderType : PX.Data.BQL.BqlString.Field<orderType> { }

        protected String _OrderType;
        [PXDefault(typeof(AMPSetup.defaultOrderType))]
        [AMOrderTypeField(Required = false)]
        [PXRestrictor(typeof(Where<AMOrderType.function, NotEqual<OrderTypeFunction.planning>>), Messages.IncorrectOrderTypeFunction)]
        [PXRestrictor(typeof(Where<AMOrderType.active, Equal<True>>), PX.Objects.SO.Messages.OrderTypeInactive)]
        [AMOrderTypeSelector]
        public virtual String OrderType
        {
            get
            {
                return this._OrderType;
            }
            set
            {
                this._OrderType = value;
            }
        }
        #endregion
        #region ProdOrdID
        public abstract class prodOrdID : PX.Data.BQL.BqlString.Field<prodOrdID> { }

        protected String _ProdOrdID;
        [ProductionNbr]
        [ProductionOrderSelector(typeof(orderType), true)]
        [PXRestrictor(typeof(Where<AMProdItem.isOpen, Equal<True>>),
            Messages.ProdStatusInvalidForProcess, typeof(AMProdItem.orderType), typeof(AMProdItem.prodOrdID), typeof(AMProdItem.statusID))]
        public virtual String ProdOrdID
        {
            get
            {
                return this._ProdOrdID;
            }
            set
            {
                this._ProdOrdID = value;
            }
        }
        #endregion
    }
}
