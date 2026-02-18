using PX.Data;
using PX.Data.BQL.Fluent;
using PX.Objects.AM.Attributes;
using System;
using System.Collections.Generic;
using System.Linq;

namespace PX.Objects.AM
{
    public class ProdOrderDatesProcess : PXGraph<ProdOrderDatesProcess>
    {
		public PXSave<DatesFilter> Save;
        public PXCancel<DatesFilter> Cancel;

		public SelectFrom<AMProdItem>
			.Where<AMProdItem.closed.IsEqual<False>
				.And<AMProdItem.canceled.IsEqual<False>
				.And<AMProdItem.locked.IsEqual<False>
				.And<AMProdItem.completed.IsEqual<False>
				.And<AMProdItem.schedulingMethod.IsEqual<ScheduleMethod.userDates>>>>>>.View ProdOrders;

        public SelectFrom<AMProdOper>
			.Where<AMProdOper.orderType.IsEqual<AMProdItem.orderType.FromCurrent>
				.And<AMProdOper.prodOrdID.IsEqual<AMProdItem.prodOrdID.FromCurrent>>
				.And<AMProdOper.statusID.IsNotEqual<ProductionOrderStatus.closed>
					.And<AMProdOper.statusID.IsNotEqual<ProductionOrderStatus.completed>
					.And<AMProdOper.statusID.IsNotEqual<ProductionOrderStatus.cancel>
					.And<AMProdOper.statusID.IsNotEqual<ProductionOrderStatus.locked>>>>>>.View Operations;

		public PXFilter<DatesFilter> DatesFilter;

		public ProdOrderDatesProcess()
		{
			DatesFilter.AllowInsert =
				DatesFilter.AllowDelete = false;

			ProdOrders.AllowInsert =
				ProdOrders.AllowDelete = false;

			Operations.AllowInsert =
				Operations.AllowDelete = false;
		}

		#region Overrides
		public override void Persist()
        {
            if (PXUIFieldAttribute.GetErrors(ProdOrders.Cache, null, PXErrorLevel.Error, PXErrorLevel.RowError).Any()) return;
            if (PXUIFieldAttribute.GetErrors(Operations.Cache, null, PXErrorLevel.Error, PXErrorLevel.RowError).Any()) return;

			ProdDetail baseDetailGraph = PXGraph.CreateInstance<ProdDetail>();
			var opers = Operations.Cache.Updated.RowCast<AMProdOper>().ToList();
			var updatedOrders = new Dictionary<AMProdItem, List<AMProdOper>>();
			using(var ts = new PXTransactionScope())
			{
				foreach (AMProdItem row in ProdOrders.Cache.Updated)
				{
					baseDetailGraph.Clear();
					baseDetailGraph.FieldUpdated.RemoveHandler<AMProdOper.wcID>(baseDetailGraph.AMProdOper_WcID_FieldUpdated);
					if(ValidateProdItem(row, ProdOrders.Cache, true))
						baseDetailGraph.ProdItemRecords.Update(row);

					foreach (AMProdOper oper in opers
						.Where(t => t.OrderType == row.OrderType && t.ProdOrdID == row.ProdOrdID)
						.ToList())
					{
						opers.Remove(oper);
						if(ValidateProdItem(row, ProdOrders.Cache, true) && ValidateProdOper(oper, true))
							baseDetailGraph.ProdOperRecords.Update(oper);
					}

					baseDetailGraph.Save.Press();
					baseDetailGraph.LongOperationManager.WaitCompletion();
				}

				foreach(var group in opers.GroupBy(t => new { t.OrderType, t.ProdOrdID }))
				{
					AMProdItem parent = null;
					baseDetailGraph.Clear();
					baseDetailGraph.FieldUpdated.RemoveHandler<AMProdOper.wcID>(baseDetailGraph.AMProdOper_WcID_FieldUpdated);
					foreach (AMProdOper oper in group)
					{
						parent = parent?? PXParentAttribute.SelectParent<AMProdItem>(baseDetailGraph.ProdOperRecords.Cache, oper);
						baseDetailGraph.ProdItemRecords.Current = parent;
						if(ValidateProdItem(parent, ProdOrders.Cache, true) && ValidateProdOper(oper, true))
							baseDetailGraph.ProdOperRecords.Update(oper);
					}

					baseDetailGraph.Save.Press();
					baseDetailGraph.LongOperationManager.WaitCompletion();
				}

				ts.Complete();
			}

			ProdOrders.Cache.IsDirty = false;
			Operations.Cache.IsDirty = false;
			Operations.Cache.Clear();
			ProdOrders.Cache.Clear();
        }
		#endregion

		[PXMergeAttributes(Method = MergeMethod.Merge)]
		[PXFormula(typeof(Selector<AMProdOper.wcID, AMWC.defaultMoveTime>))]
		protected virtual void _(Events.CacheAttached<AMProdOper.moveTime> e) { }

		[PXMergeAttributes(Method = MergeMethod.Merge)]
		[PXFormula(typeof(Selector<AMProdOper.wcID, AMWC.defaultFinishTime>))]
		protected virtual void _(Events.CacheAttached<AMProdOper.finishTime> e) { }

		[PXMergeAttributes(Method = MergeMethod.Merge)]
		[PXFormula(typeof(Selector<AMProdOper.wcID, AMWC.defaultQueueTime>))]
		protected virtual void _(Events.CacheAttached<AMProdOper.queueTime> e) { }

		[PXMergeAttributes(Method = MergeMethod.Merge)]
		[PXFormula(typeof(Selector<AMProdOper.wcID, AMWC.scrapAction>))]
		protected virtual void _(Events.CacheAttached<AMProdOper.scrapAction> e) { }

		[PXMergeAttributes(Method = MergeMethod.Merge)]
		[PXFormula(typeof(Selector<AMProdOper.wcID, AMWC.outsideFlg>))]
		protected virtual void _(Events.CacheAttached<AMProdOper.outsideProcess> e) { }

		[PXMergeAttributes(Method = MergeMethod.Merge)]
		[PXFormula(typeof(Selector<AMProdOper.wcID, AMWC.descr>))]
		protected virtual void _(Events.CacheAttached<AMProdOper.descr> e) { }

		#region Event Handlers
		protected virtual void _(Events.RowSelected<AMProdItem> e)
		{
			bool isEditable = e.Row?.StatusID == null
				|| (e.Row?.StatusID != ProductionOrderStatus.Completed
				&& e.Row?.StatusID != ProductionOrderStatus.Cancel
				&& e.Row?.StatusID != ProductionOrderStatus.Locked
				&& e.Row?.StatusID != ProductionOrderStatus.Closed);
			e.Cache.AdjustUI()
				.For<AMProdItem.orderType>(t => { t.Enabled = false; })
					.SameFor<AMProdItem.prodOrdID>()
					.SameFor<AMProdItem.schedulingMethod>()
				.For<AMProdItem.startDate>(t => { t.Enabled = true; })
					.SameFor<AMProdItem.endDate>();
		}

		protected virtual void _(Events.RowUpdating<AMProdItem> e)
        {
            AMProdItem row = (AMProdItem)e.NewRow;
            if (row == null) return;

			e.Cancel &= ValidateProdItem(row, e.Cache);
        }

		protected virtual void _(Events.RowSelected<AMProdOper> e)
		{
			AMProdOper row = e.Row;
			bool isEditable = e.Row?.StatusID == null
				|| (e.Row?.StatusID != ProductionOrderStatus.Completed
				&& e.Row?.StatusID != ProductionOrderStatus.Cancel
				&& e.Row?.StatusID != ProductionOrderStatus.Locked
				&& e.Row?.StatusID != ProductionOrderStatus.Closed);
			e.Cache.AdjustUI()
				.For<AMProdOper.operationCD>(t => { t.Enabled = false; })
				.For<AMProdOper.startDate>(t => { t.Enabled = true; })
					.SameFor<AMProdOper.endDate>()
					.SameFor<AMProdOper.wcID>();
		}

		protected virtual void _(Events.RowUpdating<AMProdOper> e)
        {
			AMProdOper oper = e.NewRow;
			if (oper == null) return;

			AMProdItem prodOrder = PXParentAttribute.SelectParent<AMProdItem>(e.Cache, oper);
			if (prodOrder == null) return;

			if(!oper.BFlush.GetValueOrDefault() && oper.WcID != e.Row?.WcID)
			{
				bool? result = false;
				object value = oper.BFlush;
				BqlFormula.Verify(e.Cache, oper, PXFormulaAttribute.InitFormula(typeof(Selector<AMProdOper.wcID, AMWC.bflushLbr>)), ref result, ref value);
				if(value is bool boolVal) oper.BFlush = boolVal;

			}
			e.Cancel &= ValidateProdItem(prodOrder, ProdOrders.Cache);
        }

		/// <summary>
		/// Validate Production Order
		/// </summary>
		protected virtual bool ValidateProdItem(AMProdItem prodItem, PXCache cache, bool throwError = false)
		{
			bool valid = true;
			PXException ex = null;

			if (prodItem?.SchedulingMethod != ScheduleMethod.UserDates)
            {
                cache.RaiseExceptionHandling<AMProdItem.schedulingMethod>(prodItem, prodItem.SchedulingMethod, new PXSetPropertyException<AMProdItem.schedulingMethod>(Messages.ProductionOrderNotEditable));
				ex = new PXSetPropertyException<DatesFilter.errorMessages>(Messages.ProductionOrderNotEditable, prodItem?.OrderType, prodItem?.ProdOrdID);
				DatesFilter.Cache.RaiseExceptionHandling<DatesFilter.errorMessages>(DatesFilter.Cache.Current, prodItem?.SchedulingMethod, ex);
				valid = false;
			}

			bool isEditableOrder = prodItem?.FirmSchedule == false
				&& (prodItem?.Canceled == false && prodItem?.Completed == false && prodItem?.Closed == false && prodItem?.Locked == false);
            if (!isEditableOrder)
            {
                cache.RaiseExceptionHandling<AMProdItem.prodOrdID>(prodItem, prodItem?.ProdOrdID, new PXSetPropertyException<AMProdItem.prodOrdID>(Messages.ProductionOrderNotEditable));
				ex = new PXSetPropertyException<DatesFilter.errorMessages>(Messages.ProductionOrderNotEditable, prodItem?.OrderType, prodItem?.ProdOrdID);
				DatesFilter.Cache.RaiseExceptionHandling<DatesFilter.errorMessages>(DatesFilter.Cache.Current, prodItem?.ProdOrdID, ex);
				valid = false;
            }

			if(throwError && !valid) throw ex;
			return valid;
		}

		/// <summary>
		/// Validate Production Operation
		/// </summary>
		protected virtual bool ValidateProdOper(AMProdOper prodOper, bool throwError = false)
		{
			if(prodOper == null) return true;

			var orig = (AMProdOper)Operations.Cache.GetOriginal(prodOper)?? prodOper;
			if(Operations.Cache.ObjectsEqual<AMProdOper.wcID, AMProdOper.startDate, AMProdOper.endDate>(prodOper, orig)) return true;

			PXException ex = null;
			bool valid = true;
			bool isEditableOrder =  prodOper.StatusID == null || prodOper.StatusID != ProductionOrderStatus.Completed;
            if (!isEditableOrder)
            {
				ex = new PXSetPropertyException<DatesFilter.errorMessages>(Messages.ProductionOrderNotEditable, prodOper.OrderType, prodOper.ProdOrdID);
				DatesFilter.Cache.RaiseExceptionHandling<DatesFilter.errorMessages>(DatesFilter.Cache.Current, null, ex);
				valid = false;
            }

			if(throwError && !valid) throw ex;
			return valid;
		}
		#endregion
    }

	/// <summary>
	/// Dates Filter
	/// </summary>
	[Serializable]
	[PXCacheName("Dates Filter")]
    public class DatesFilter : PXBqlTable, IBqlTable
    {
        #region ErrorMessages
        public abstract class errorMessages : PX.Data.BQL.BqlString.Field<errorMessages> { }

		/// <summary>
		/// Display error message on the response body without expanding fields
		/// </summary>
        [PXString]
		[PXUIField(DisplayName = "Error Messages", Visible = false, Enabled = false)]
        public virtual string ErrorMessages { get; set; }
        #endregion
    }
}
