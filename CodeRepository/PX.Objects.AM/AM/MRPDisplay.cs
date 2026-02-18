using System;
using System.Collections;
using PX.Data;
using System.Collections.Generic;
using System.Linq;
using PX.Objects.AM.Attributes;
using PX.Common;
using PX.Objects.AM.CacheExtensions;
using PX.Objects.PO;
using PX.Objects.SO;
using PX.Objects.IN;
using PX.Objects.CS;
using PX.Objects.AP;
using CRLocation = PX.Objects.CR.Standalone.Location;
using PX.Objects.CR;
using PX.Data.BQL.Fluent;
using PX.Data.BQL;
using PX.Objects.GL;
using PX.Data.WorkflowAPI;

namespace PX.Objects.AM
{
    /// <summary>
    /// Results of running MRP Regeneration. Displays planned recommendations
    /// </summary>
    public class MRPDisplay : PXGraph<MRPDisplay>
    {
        public PXSelectJoin<AMRPDetail,
			InnerJoin<Branch, On<AMRPDetail.branchID, Equal<Branch.branchID>>,
			LeftJoin<Vendor, On<Vendor.bAccountID, Equal<AMRPDetail.preferredVendorID>>>>,
			Where<Branch.baseCuryID, Equal<Current<AccessInfo.baseCuryID>>>,
			OrderBy<Asc<AMRPDetail.actionDate>>> Detailrecs;

		public PXSetup<AMRPSetup> setup;
        public PXSetup<SOSetup> SOSetup;
        public PXSetup<POSetup> POSetup;
        public PXSetup<AMPSetup> ProdSetup;
		public PXSetup<INSetup> INSetup;

        public PXFilter<PlanTransferFilter> PlanTransferOrderFilter;
        public PXFilter<PlanPurchaseFilter> PlanPurchaseOrderFilter;
        public PXFilter<PlanManufactureFilter> PlanManufactureOrderFilter;
		public PXFilter<PlanKitFilter> PlanKitAssemblyFilter;
		public PXFilter<MRPDisplayFilters> MRPDisplayFilters;

		[PXHidden]
        public PXSelect<AMOrderCrossRef,
            Where<AMOrderCrossRef.userID, Equal<Current<AccessInfo.userID>>>,
            OrderBy<Asc<AMOrderCrossRef.siteID, Asc<AMOrderCrossRef.inventoryID, Asc<AMOrderCrossRef.subItemID, 
            Asc<AMOrderCrossRef.uOM, Asc<AMOrderCrossRef.planDate>>>>>>> ProcessRecords;

        [PXHidden]
        public PXSelectJoin<Numbering, LeftJoin<AMOrderType, On<AMOrderType.prodNumberingID, Equal<Numbering.numberingID>>>,
                    Where<AMOrderType.orderType, Equal<Current<AMOrderType.orderType>>>> ProductionNumbering;

        [PXHidden]
        public PXSelectJoin<Numbering, LeftJoin<SOOrderType, On<SOOrderType.orderNumberingID, Equal<Numbering.numberingID>>>,
                    Where<SOOrderType.orderType, Equal<Current<PlanTransferFilter.orderType>>>> TransferNumbering;

        [PXHidden]
        public PXSelect<Numbering, Where<Numbering.numberingID, Equal<Current<POSetup.regularPONumberingID>>>> PurchaseNumbering;

		[PXHidden]
		public PXSelect<Numbering, Where<Numbering.numberingID, Equal<Current<INSetup.kitAssemblyNumberingID>>>> KitAssemblyNumbering;

		//For cache attached only
		[PXHidden]
        public PXSelect<AMSchdItem> SchdItem;

        // For cache attached
        [PXHidden]
        public PXSelect<AMProdOper> ProdOper;

        #region CacheAttahed

        //Changing the production order keys for display of related document
        [OperationIDField(IsKey = false, Visible = false, Enabled = false)]
        protected virtual void _(Events.CacheAttached<AMProdOper.operationID> e) { }

        //Changing the production order keys for display of related document
        [OperationCDField(IsKey = true, Visibility = PXUIVisibility.SelectorVisible)]
        protected virtual void _(Events.CacheAttached<AMProdOper.operationCD> e) { }
        
        [PXDBInt]
        [PXDefault(0)]
        [PXUIField(DisplayName = "Schedule ID", Enabled = false, Visible = false)]
        protected virtual void _(Events.CacheAttached<AMSchdItem.schdID> e)
        {
            //Removing this field as a key so the display of Related Document looks better
        }

		#endregion

		protected virtual bool IsConsolidateOrdersVisible
		{
			get
			{
				return setup.Current?.UseDaysSupplytoConsolidateOrders == true;
			}
		}

		public bool HasCrossRefRecords
        {
            get
            {
                AMOrderCrossRef xref = PXSelectReadonly<AMOrderCrossRef,
                        Where<AMOrderCrossRef.userID, Equal<Current<AccessInfo.userID>>>>.Select(this);

                return xref != null;
            }
        }

        protected Numbering CurrentTransferNumbering
        {
            get
            {
                TransferNumbering.Current = PXSelectJoin
                    <Numbering, LeftJoin<SOOrderType, On<SOOrderType.orderNumberingID, Equal<Numbering.numberingID>>>,
                        Where<SOOrderType.orderType, Equal<Required<SOOrderType.orderType>>>
                        >.Select(this, PlanTransferOrderFilter.Current.OrderType);
                return TransferNumbering.Current;
            }
        }

        protected Numbering GetProductionNumbering(string orderType)
        {
            Numbering numbering = PXSelectJoin
                    <Numbering, LeftJoin<AMOrderType, On<AMOrderType.prodNumberingID,
                        Equal<Numbering.numberingID>>>, Where<AMOrderType.orderType, Equal<Required<AMOrderType.orderType>>>
                        >.Select(this, orderType);
            
           return numbering;
        }

        protected Numbering CurrentPurchaseNumbering
        {
            get
            {
                PurchaseNumbering.Current = PXSelect
                    <Numbering, Where<Numbering.numberingID, Equal<Required<Numbering.numberingID>>>
                        >.Select(this, POSetup.Current.RegularPONumberingID);
                return PurchaseNumbering.Current;
            }
        }

		protected Numbering CurrentKitAssemblyNumbering
		{
			get
			{
				KitAssemblyNumbering.Current = PXSelect
					<Numbering, Where<Numbering.numberingID, Equal<Required<Numbering.numberingID>>>
						>.Select(this, INSetup.Current.KitAssemblyNumberingID);
				return KitAssemblyNumbering.Current;
			}
		}

		protected virtual void PlanTransferFilter_OrderType_FieldUpdated(PXCache cache, PXFieldUpdatedEventArgs e)
        {
            PlanTransferFilter row = (PlanTransferFilter) e.Row;
            if (row == null)
            {
                return;
            }

            row.OrderNbr = null;

            if (CurrentTransferNumbering != null && !CurrentTransferNumbering.UserNumbering.GetValueOrDefault())
            {
                row.OrderNbr = CurrentTransferNumbering.NewSymbol;
            }
        }

        protected virtual void PlanTransferFilter_RowSelected(PXCache cache, PXRowSelectedEventArgs e)
        {
            PlanTransferFilter row = (PlanTransferFilter) e.Row;
            if (row == null)
            {
                return;
            }

            PXUIFieldAttribute.SetEnabled<PlanTransferFilter.orderNbr>(cache, row,
                CurrentTransferNumbering != null && CurrentTransferNumbering.UserNumbering.GetValueOrDefault());
        }

        public virtual void PlanTransferFilter_OrderNbr_FieldUpdated(PXCache cache, PXFieldUpdatedEventArgs e)
        {
            PlanTransferFilter planTransferFilter = (PlanTransferFilter) e.Row;

            if (planTransferFilter == null)
            {
                return;
            }

            if (CurrentTransferNumbering.UserNumbering == true)
            {
                SOOrder soOrder = PXSelect
                    <SOOrder, Where<SOOrder.orderType, Equal<Required<SOOrder.orderType>>,
                        And<SOOrder.orderNbr, Equal<Required<SOOrder.orderNbr>>>
                        >>.Select(this, planTransferFilter.OrderType, planTransferFilter.OrderNbr);
                if (soOrder != null)
                {
                    throw new PXSetPropertyException(Messages.GetLocal(Messages.TransferIDIsAlreadyUsed,
                            planTransferFilter.OrderNbr, planTransferFilter.OrderType));
                }
            }
        }

        protected virtual void PlanPurchaseFilter_OrderType_FieldUpdated(PXCache cache, PXFieldUpdatedEventArgs e)
        {
            var row = (PlanPurchaseFilter) e.Row;
            if (row == null)
            {
                return;
            }

            row.OrderNbr = null;

            if (CurrentPurchaseNumbering != null && !CurrentPurchaseNumbering.UserNumbering.GetValueOrDefault())
            {
                row.OrderNbr = CurrentPurchaseNumbering.NewSymbol;
            }
        }

        protected virtual void PlanPurchaseFilter_RowSelected(PXCache cache, PXRowSelectedEventArgs e)
        {
            var row = (PlanPurchaseFilter) e.Row;
            if (row == null)
            {
                return;
            }

            PXUIFieldAttribute.SetEnabled<PlanPurchaseFilter.orderNbr>(cache, row,
                CurrentPurchaseNumbering != null && CurrentPurchaseNumbering.UserNumbering.GetValueOrDefault());
        }

        protected virtual void PlanPurchaseFilter_OrderNbr_FieldUpdated(PXCache cache, PXFieldUpdatedEventArgs e)
        {
            var planPurchaseFilter = (PlanPurchaseFilter) e.Row;
            if (planPurchaseFilter == null)
            {
                return;
            }

            if (CurrentPurchaseNumbering.UserNumbering == true)
            {
                POOrder poOrder = PXSelect
                    <POOrder, Where<POOrder.orderType, Equal<Required<POOrder.orderType>>,
                        And<POOrder.orderNbr, Equal<Required<POOrder.orderNbr>>>
                        >>.Select(this, planPurchaseFilter.OrderType, planPurchaseFilter.OrderNbr);
                if (poOrder != null)
                {
                    throw new PXSetPropertyException(Messages.GetLocal(Messages.PurchaseOrderIDIsAlreadyUsed,
                            planPurchaseFilter.OrderNbr, planPurchaseFilter.OrderType));
                }
            }
        }

        #region Buttons

        public PXAction<AMRPDetail> PurchaseButton;
        [PXUIField(DisplayName = "Purchase", Enabled = true)]
        [PXButton(CommitChanges = true)]
        public virtual IEnumerable purchaseButton(PXAdapter adapter)
        {
            if (!HasCrossRefRecords)
            {
                try
                {
                    GeneratePurchaseProcessRecords();
                }
                catch (Exception e)
                {
                    ResetOrderCrossRef();

					if (e is PXOuterException oe && oe.InnerMessages != null
						&& PXTraceHelper.TryGetOuterExceptionFieldError(oe, out var fieldMessages)
						&& !string.IsNullOrEmpty(fieldMessages))
					{
						var firstRef = oe?.Row as AMOrderCrossRef;
						if (firstRef != null)
						{
							fieldMessages = GetInventoryFieldLabelAndValue(this, firstRef) + " " + fieldMessages;
						}
						throw new PXException(fieldMessages);						
					}

					PXTraceHelper.PxTraceException(e);
                    throw;
                }
            }

            if (CurrentPurchaseNumbering != null && !CurrentPurchaseNumbering.UserNumbering.GetValueOrDefault())
            {
                PlanPurchaseOrderFilter.Current.OrderNbr = CurrentPurchaseNumbering.NewSymbol;
            }

            if (PlanPurchaseOrderFilter.AskExt(true) == WebDialogResult.OK)
            {
                try
                {
                    this.Persist();
                    GeneratePurchaseOrder();
                }
                catch (Exception e)
                {
                    ResetOrderCrossRef();
					if (e is PXOuterException oe && oe.InnerMessages != null
						&& PXTraceHelper.TryGetOuterExceptionFieldError(oe, out var fieldMessages)
						&& !string.IsNullOrEmpty(fieldMessages))
					{
						var firstRef = oe?.Row as AMOrderCrossRef;
						if (firstRef != null)
						{
							fieldMessages = GetInventoryFieldLabelAndValue(this, firstRef) + " " + fieldMessages;
						}
						throw new PXException(fieldMessages);						
					}

					PXTraceHelper.PxTraceException(e);
                    throw;
                }
            }

            ResetOrderCrossRef();

            return adapter.Get();
        }

        public PXAction<AMRPDetail> ManufactureButton;

        [PXUIField(DisplayName = "Manufacture", FieldClass = Features.MANUFACTURINGFIELDCLASS, Enabled = true)]
        [PXButton(CommitChanges = true)]
        public virtual IEnumerable manufactureButton(PXAdapter adapter)
        {
            if (!HasCrossRefRecords)
            {
                try
                {
                    GenerateManufactureProcessRecords();
                }
                catch (Exception e)
                {
                    ResetOrderCrossRef();

					if (e is PXOuterException oe && oe.InnerMessages != null
						&& PXTraceHelper.TryGetOuterExceptionFieldError(oe, out var fieldMessages)
						&& !string.IsNullOrEmpty(fieldMessages))
					{
						var firstRef = oe?.Row as AMOrderCrossRef;
						if (firstRef != null)
						{
							fieldMessages = GetInventoryFieldLabelAndValue(this, firstRef) + " " + fieldMessages;
						}
						throw new PXException(fieldMessages);						
					}

					PXTraceHelper.PxTraceException(e);
                    throw;
                }
            }
            if (PlanManufactureOrderFilter.AskExt(true) == WebDialogResult.OK)
            {
                try
                {
					var invalidLines = ProcessRecords.Select().RowCast<AMOrderCrossRef>().Where(l => l.OrderType == null).ToList();
					if (invalidLines.Any())
					{
						var displayName = (ProcessRecords.Cache.GetStateExt<AMOrderCrossRef.orderType>(invalidLines.First()) as PXFieldState)?.DisplayName;
						throw new PXException(ErrorMessages.FieldIsEmpty, displayName);
					}

                    this.Persist();
                    GenerateProductionOrders();
                }
                catch (Exception e)
                {
                    ResetOrderCrossRef();

					if (e is PXOuterException oe && oe.InnerMessages != null
						&& PXTraceHelper.TryGetOuterExceptionFieldError(oe, out var fieldMessages)
						&& !string.IsNullOrEmpty(fieldMessages))
					{
						var firstRef = oe?.Row as AMOrderCrossRef;
						if (firstRef != null)
						{
							fieldMessages = GetInventoryFieldLabelAndValue(this, firstRef) + " " + fieldMessages;
						}
						throw new PXException(fieldMessages);						
					}

					PXTraceHelper.PxTraceException(e);
					throw;
				}
			}

            ResetOrderCrossRef();

            return adapter.Get();
        }

        public PXAction<AMRPDetail> TransferButton;
        [PXUIField(DisplayName = "Transfer", Enabled = true)]
        [PXButton(CommitChanges = true)]
        public virtual IEnumerable transferButton(PXAdapter adapter)
        {
            if (!HasCrossRefRecords)
            {
                try
                {
                    GenerateTransferProcessRecords();
                }
                catch (Exception e)
                {
                    ResetOrderCrossRef();

					if (e is PXOuterException oe && oe.InnerMessages != null
						&& PXTraceHelper.TryGetOuterExceptionFieldError(oe, out var fieldMessages)
						&& !string.IsNullOrEmpty(fieldMessages))
					{
						var firstRef = oe?.Row as AMOrderCrossRef;
						if (firstRef != null)
						{
							fieldMessages = GetInventoryFieldLabelAndValue(this, firstRef) + " " + fieldMessages;
						}
						throw new PXException(fieldMessages);						
					}

					PXTraceHelper.PxTraceException(e);
                    throw;
                }
            }
            if (CurrentTransferNumbering != null && !CurrentTransferNumbering.UserNumbering.GetValueOrDefault())
            {
                PlanTransferOrderFilter.Current.OrderNbr = CurrentTransferNumbering.NewSymbol;
            }

            if (PlanTransferOrderFilter.AskExt(true) == WebDialogResult.OK)
            {
                try
                {
                    this.Persist();
                    GenerateTransferOrder();
                }
                catch (Exception e)
                {
                    ResetOrderCrossRef();

					if (e is PXOuterException oe && oe.InnerMessages != null
						&& PXTraceHelper.TryGetOuterExceptionFieldError(oe, out var fieldMessages)
						&& !string.IsNullOrEmpty(fieldMessages))
					{
						var firstRef = oe?.Row as AMOrderCrossRef;
						if (firstRef != null)
						{
							fieldMessages = GetInventoryFieldLabelAndValue(this, firstRef) + " " + fieldMessages;
						}
						throw new PXException(fieldMessages);
					}

					PXTraceHelper.PxTraceException(e);
                    throw;
                }
            }

            ResetOrderCrossRef();

            return adapter.Get();
        }

        public PXAction<AMRPDetail> MrpDetailInquiry;

        [PXUIField(DisplayName = Messages.MRPDetailInquiry, MapEnableRights = PXCacheRights.Select, MapViewRights = PXCacheRights.Select)]
        [PXButton]
        public virtual IEnumerable mrpDetailInquiry(PXAdapter adapter)
        {
            if (Detailrecs.Current != null)
            {
                MRPDetail.Redirect(new InvLookup
                {
                    InventoryID = Detailrecs.Current.InventoryID,
                    SiteID = Detailrecs.Current.SiteID,
                    SubItemID = AM.InventoryHelper.SubItemFeatureEnabled ? Detailrecs.Current.SubItemID : null
                });
            }

            return adapter.Get();
        }

		public PXAction<AMRPDetail> KitAssemblyButton;
		[PXUIField(DisplayName = "Assemble Kit", Enabled = true)]
		[PXButton]
		public virtual IEnumerable kitAssemblyButton(PXAdapter adapter)
		{
			if (!HasCrossRefRecords)
			{
				try
				{
					GenerateKitAssemblyProcessRecords();
				}
				catch (Exception e)
				{
					ResetOrderCrossRef();

					if (e is PXOuterException oe && oe.InnerMessages != null
						&& PXTraceHelper.TryGetOuterExceptionFieldError(oe, out var fieldMessages)
						&& !string.IsNullOrEmpty(fieldMessages))
					{
						var firstRef = oe?.Row as AMOrderCrossRef;
						if (firstRef != null)
						{
							fieldMessages = GetInventoryFieldLabelAndValue(this, firstRef) + " " + fieldMessages;
						}
						throw new PXException(fieldMessages);
					}
					PXTraceHelper.PxTraceException(e);
					throw;
				}
			}

			if (PlanKitAssemblyFilter.AskExt(true) == WebDialogResult.OK)
			{
				try
				{
					this.Persist();
					GenerateKitAssemblies();
				}
				catch (Exception e)
				{
					ResetOrderCrossRef();

					if (e is PXOuterException oe && oe.InnerMessages != null
						&& PXTraceHelper.TryGetOuterExceptionFieldError(oe, out var fieldMessages)
						&& !string.IsNullOrEmpty(fieldMessages))
					{
						var firstRef = oe?.Row as AMOrderCrossRef;
						if (firstRef != null)
						{
							fieldMessages = GetInventoryFieldLabelAndValue(this, firstRef) + " " + fieldMessages;
						}
						throw new PXException(fieldMessages);
					}
					PXTraceHelper.PxTraceException(e);
					throw;
				}
			}

			ResetOrderCrossRef();

			return adapter.Get();
		}

		#endregion

		[Api.Export.PXOptimizationBehavior(IgnoreBqlDelegate = true)]
		protected virtual IEnumerable detailrecs()
		{
			return EnumerateAndPrepareDetailRecs(SelectFromDetailRecsView());
		}

		public virtual IEnumerable EnumerateAndPrepareDetailRecs(PXResultset<AMRPDetail> detailRecs)
		{
			foreach (PXResult<AMRPDetail> rec in detailRecs)
			{
				yield return rec;
			}
		}

		public virtual PXResultset<AMRPDetail> SelectFromDetailRecsView()
		{
			PXView query = new PXView(this, false, Detailrecs.View.BqlSelect);

			var detailRecs = new PXResultset<AMRPDetail>();
			var startRow = PXView.StartRow;
			var totalRows = 0;
			object[] parameters = null;

			var filter = MRPDisplayFilters.Current;

			query.WhereAnd<Where<AMRPDetail.processed, NotEqual<True>>>();

			if (!IsConsolidateOrdersVisible)
			{
				if (filter.RefNbr != null | filter.ParentRefNbr != null | filter.ProductRefNbr != null)
				{
					if (filter.ProductRefNbr != null)
					{
						query.WhereAnd<
								Where<AMRPDetail.productRefNbr, Equal<Required<AMRPDetail.productRefNbr>>>>();
						parameters = parameters.Append(filter.ProductRefNbr);
					}

					if (filter.ParentRefNbr != null)
					{
						query.WhereAnd<
								Where<AMRPDetail.parentRefNbr, Equal<Required<AMRPDetail.parentRefNbr>>>>();
						parameters = parameters.Append(filter.ParentRefNbr);
					}

					if (filter.RefNbr != null)
					{
						query.WhereAnd<
								Where<AMRPDetail.refNbr, Equal<Required<AMRPDetail.refNbr>>>>();
						parameters = parameters.Append(filter.RefNbr);
					}
				}
			}
			else if (filter.RefNbr != null | filter.ParentRefNbr != null | filter.ProductRefNbr != null)
			{

				var fpRecList = new List<int?>();

				var baseRecs = GetAMRPDetailFPBaseRecs(filter);

				foreach (var rec in baseRecs)
				{
					if (!fpRecList.Contains(rec.RecordID)) { fpRecList.Add(rec.RecordID); }

					bool doRecurse = false;
					if (filter.ProductRefNbr != null) { doRecurse = true; }

					// If consoliated, Add the Parent Consolidation record into list and potentially recursive calls
					filterDetailRecsGetConsChildren(doRecurse, rec, fpRecList, filter);
				}

				query.WhereAnd<Where<AMRPDetail.detailFPRecordID, In<Required<AMRPDetail.detailFPRecordID>>>>();

				parameters = parameters.Append(fpRecList.ToArray());
			}

			using (new PXFieldScope(query, GetDetailRecsFieldScope()))
			{
				foreach (PXResult<AMRPDetail> demand in query.Select(PXView.Currents, parameters,
					PXView.Searches, PXView.SortColumns, PXView.Descendings, PXView.Filters,
					ref startRow, PXView.MaximumRows, ref totalRows))
				{
					detailRecs.Add(demand);
				}
			}

			PXView.StartRow = 0;

			return detailRecs;
		}

		public virtual IEnumerable<Type> GetDetailRecsFieldScope()
		{
			yield return typeof(AMRPDetail);
			yield return typeof(Vendor.acctName);
		}

		private void filterDetailRecsGetConsChildren(bool doRecurse, AMRPDetailFP rec, List<int?> fpRecList, MRPDisplayFilters filter)
		{
			if (rec.ConsolidatedRecordID != null & !fpRecList.Contains(rec.ConsolidatedRecordID))
			{
				fpRecList.Add(rec.ConsolidatedRecordID);

				if (filter.RefNbr == null)
				{

					var childFilter = new MRPDisplayFilters();
					childFilter.ParentRefNbr = string.Format("CONS, {0}", rec.ConsolidatedRecordID);

					var childRecs = GetAMRPDetailFPBaseRecs(childFilter);
					foreach (var childrec in childRecs)
					{
						if (!fpRecList.Contains(childrec.RecordID)) { fpRecList.Add(childrec.RecordID); }

						if (childrec.ConsolidatedRecordID != null & !fpRecList.Contains(childrec.ConsolidatedRecordID))
						{
							fpRecList.Add(childrec.ConsolidatedRecordID);

						}

						if (doRecurse)
						{
							filterDetailRecsGetConsChildren(doRecurse, childrec, fpRecList, filter);
						}

					}
				}

			}

		}

		private List<AMRPDetailFP> GetAMRPDetailFPBaseRecs(MRPDisplayFilters filter)
		{
			return SelectFrom<AMRPDetailFP>.
				   Where<Brackets<AMRPDetailFP.refNbr.IsEqual<@AMP.AsUnicodeString>.Or<@AMP.AsUnicodeString.IsNull>>
				   .And<Brackets<AMRPDetailFP.refNbr.IsEqual<@AMP.AsUnicodeString>.Or<AMRPDetailFP.parentRefNbr.IsEqual<@AMP.AsUnicodeString>.Or<@AMP.AsUnicodeString.IsNull>>>>
				   .And<Brackets<AMRPDetailFP.refNbr.IsEqual<@AMP.AsUnicodeString>.Or<AMRPDetailFP.parentRefNbr.IsEqual<@AMP.AsUnicodeString>.Or<AMRPDetailFP.productRefNbr.IsEqual<@AMP.AsUnicodeString>.Or<@AMP.AsUnicodeString.IsNull>>>>>>
				   .View.Select(this, filter.RefNbr, filter.RefNbr
								, filter.ParentRefNbr, filter.ParentRefNbr, filter.ParentRefNbr
								, filter.ProductRefNbr, filter.ProductRefNbr, filter.ProductRefNbr, filter.ProductRefNbr)?.FirstTableItems.ToList();
		}

		public MRPDisplay()
        {
            Detailrecs.AllowInsert = false;
            Detailrecs.AllowDelete = false;

            ProcessRecords.AllowInsert = false;
            ProcessRecords.AllowDelete = false;
            ProcessRecords.AllowUpdate = true;

			if (!InventoryHelper.KitAssembliesFeatureEnabled)
			{
				KitAssemblyButton.SetVisible(false);
				KitAssemblyButton.SetEnabled(false);
			}
		}

        public virtual void ProcessNotCompletedOkMsg()
        {
            ProcessCompletedOkMsg(Messages.ProcessError, Messages.CreateOrdersError);
        }

        /// <summary>
        /// Use to display a pop-up message to the user with an OK button
        /// </summary>
        /// <param name="header">Message box header</param>
        /// <param name="message">Message</param>
        public virtual void ProcessCompletedOkMsg(string header, string message)
        {
            if (string.IsNullOrWhiteSpace(message))
            {
                return;
            }

            PXTrace.WriteInformation($"{header}: {message}");
            this.Detailrecs.Ask(header, message, MessageButtons.OK);
        }

        protected virtual void AMRPDetail_RowSelected(PXCache cache, PXRowSelectedEventArgs e)
        {
            //Disable all fields
            PXUIFieldAttribute.SetEnabled(cache, e.Row, false);

            //Then enable these fields only
            PXUIFieldAttribute.SetEnabled<AMRPDetail.preferredVendorID>(Detailrecs.Cache, null, true);
            PXUIFieldAttribute.SetEnabled<AMRPDetail.replenishmentSource>(Detailrecs.Cache, null, true);
            PXUIFieldAttribute.SetEnabled<AMRPDetail.selected>(Detailrecs.Cache, null, true);
        }

        protected virtual void AMOrderCrossRef_RowSelected(PXCache cache, PXRowSelectedEventArgs e)
        {
            AMOrderCrossRef orderCrossRef = (AMOrderCrossRef)e.Row;

            if (orderCrossRef == null)
            {
                return;
            }

            if (orderCrossRef.OrderType == null && orderCrossRef.Action == OrderCrossRefAction.Manufacture)
            {
				ProcessRecords.Cache.RaiseExceptionHandling<AMOrderCrossRef.orderType>(
					orderCrossRef,
					orderCrossRef.OrderType,
					new PXSetPropertyException<AMOrderCrossRef.orderType>(Messages.GetLocal(Messages.OrderTypeIsRequiredForProductionOrderCreation),
					PXErrorLevel.Warning));
			}

            PXUIFieldAttribute.SetEnabled<AMOrderCrossRef.prodOrdID>(cache, orderCrossRef, orderCrossRef.ManualNumbering.GetValueOrDefault());
        }

        protected virtual void AMOrderCrossRef_OrderType_FieldUpdated(PXCache cache, PXFieldUpdatedEventArgs e)
        {
            AMOrderCrossRef orderCrossRef = (AMOrderCrossRef)e.Row;

            if (orderCrossRef == null)
            {
                return;
            }

            Numbering numbering = GetProductionNumbering(orderCrossRef.OrderType);

            if (numbering != null && !numbering.UserNumbering.GetValueOrDefault())
            {
                orderCrossRef.ProdOrdID = numbering.NewSymbol;
                orderCrossRef.ManualNumbering = false;
            }
            else
            {
                orderCrossRef.ProdOrdID = String.Empty;
                orderCrossRef.ManualNumbering = true;
            }
        }

        protected virtual void AMOrderCrossRef_ProdOrdID_FieldUpdated(PXCache cache, PXFieldUpdatedEventArgs e)
        {
            var orderCrossRef = (AMOrderCrossRef)e.Row;
            if (orderCrossRef == null)
            {
                return;
            }

            if (orderCrossRef.ManualNumbering == true)
            {
                AMProdItem amProdItem = PXSelect
                    <AMProdItem, Where<AMProdItem.orderType, Equal<Required<AMProdItem.orderType>>,
                        And<AMProdItem.prodOrdID, Equal<Required<AMProdItem.prodOrdID>>>
                        >>.Select(this, orderCrossRef.OrderType, orderCrossRef.ProdOrdID);
                if (amProdItem != null)
                {
                    throw new PXSetPropertyException(Messages.GetLocal(Messages.ProductionOrderIDIsAlreadyUsed,
                            orderCrossRef.ProdOrdID, orderCrossRef.OrderType));
                }

                AMOrderCrossRef amOrderCrossRef = PXSelect
                    <AMOrderCrossRef, Where<AMOrderCrossRef.orderType, Equal<Required<AMOrderCrossRef.orderType>>,
                        And<AMOrderCrossRef.prodOrdID, Equal<Required<AMOrderCrossRef.prodOrdID>>,
                            And<AMOrderCrossRef.lineNbr, NotEqual<Required<AMOrderCrossRef.lineNbr>>>
                            >>>.Select(this, orderCrossRef.OrderType, orderCrossRef.ProdOrdID, orderCrossRef.LineNbr);
                if (amOrderCrossRef != null)
                {
                    throw new PXSetPropertyException(Messages.GetLocal(Messages.ProductionOrderIDIsAlreadyUsedOrderCreate,
                            orderCrossRef.ProdOrdID, orderCrossRef.OrderType));
                }
            }
        }

        protected virtual void ResetOrderCrossRef()
        {
            DeleteProcessRecords();

            //Clear the cache for Purchase and Transfer Filters
            PlanPurchaseOrderFilter.Current = null;
            PlanPurchaseOrderFilter.Cache.Clear();
            PlanPurchaseOrderFilter.Cache.ClearQueryCache();

            PlanTransferOrderFilter.Current = null;
            PlanTransferOrderFilter.Cache.Clear();
            PlanTransferOrderFilter.Cache.ClearQueryCache();

            this.Actions.PressSave();
        }

        protected virtual void GeneratePurchaseProcessRecords()
        {
            int groupNumber = 0;
            int inventoryID = 0;
            int? subItemID = null;
            int siteID = 0;
            int windowDays = 0;
            string uom = string.Empty;
            DateTime? windowDate = null;

            DeleteProcessRecords();

            PlanPurchaseOrderFilter.Current.VendorID = null;

            Purchase(Detailrecs.Cache.Cached.Cast<AMRPDetail>().Where(row => row.Selected == true).ToList());

            foreach (AMOrderCrossRef crossRefRecord in ProcessRecords.Select())
            {
                if (crossRefRecord.InventoryID == inventoryID
                    && crossRefRecord.SubItemID.GetValueOrDefault() == subItemID.GetValueOrDefault()
                    && crossRefRecord.SiteID == siteID && crossRefRecord.UOM == uom
                    && windowDate != null)
                {
                    if (Common.Dates.Compare(crossRefRecord.PlanDate, windowDate) <= 0)
                    {
                        crossRefRecord.GroupNumber = groupNumber;
                    }
                    else
                    {
                        windowDate = crossRefRecord.PlanDate.GetValueOrDefault().AddDays(windowDays);
                        groupNumber++;
                        crossRefRecord.GroupNumber = groupNumber;
                    }
                    continue;
                }

                inventoryID = crossRefRecord.InventoryID.GetValueOrDefault();
                subItemID = crossRefRecord.SubItemID;
                siteID = crossRefRecord.SiteID.GetValueOrDefault();
                uom = crossRefRecord.UOM;
                windowDate = null;
                crossRefRecord.GroupNumber = null;

                windowDays = GetWindowDays(inventoryID, siteID);
                if (windowDays > 0)
                {
                    windowDate = crossRefRecord.PlanDate.GetValueOrDefault().AddDays(windowDays);
                    groupNumber++;
                    crossRefRecord.GroupNumber = groupNumber;
                }
            }

            Actions.PressSave();
        }

        protected virtual void GenerateTransferProcessRecords()
        {
            int groupNumber = 0;
            int inventoryID = 0;
            int? subItemID = null;
            int siteID = 0;
            int windowDays = 0;
            string uom = string.Empty;
            DateTime? windowDate = null;

            DeleteProcessRecords();

            PlanTransferOrderFilter.Current.FromSiteID = null;

            Transfer(Detailrecs.Cache.Cached.Cast<AMRPDetail>().Where(row => row.Selected == true).ToList());

            foreach (AMOrderCrossRef crossRefRecord in ProcessRecords.Select())
            {
                if (crossRefRecord.InventoryID == inventoryID
                    && crossRefRecord.SubItemID.GetValueOrDefault() == subItemID.GetValueOrDefault()
                    && crossRefRecord.SiteID == siteID && crossRefRecord.UOM == uom
                    && windowDate != null)
                {
                    if (Common.Dates.Compare(crossRefRecord.PlanDate, windowDate) <= 0)
                    {
                        crossRefRecord.GroupNumber = groupNumber;
                    }
                    else
                    {
                        windowDate = crossRefRecord.PlanDate.GetValueOrDefault().AddDays(windowDays);
                        groupNumber++;
                        crossRefRecord.GroupNumber = groupNumber;
                    }
                    continue;
                }

                inventoryID = crossRefRecord.InventoryID.GetValueOrDefault();
                subItemID = crossRefRecord.SubItemID;
                siteID = crossRefRecord.SiteID.GetValueOrDefault();
                uom = crossRefRecord.UOM;
                windowDate = null;
                crossRefRecord.GroupNumber = null;

                windowDays = GetWindowDays(inventoryID, siteID);
                if (windowDays > 0)
                {
                    windowDate = crossRefRecord.PlanDate.GetValueOrDefault().AddDays(windowDays);
                    groupNumber++;
                    crossRefRecord.GroupNumber = groupNumber;
                }
            }
            Actions.PressSave();
        }

        protected virtual void GenerateManufactureProcessRecords()
        {
            int groupNumber = 0;
            int inventoryID = 0;
            int? subItemID = null;
            int siteID = 0;
            int windowDays = 0;
            string uom = string.Empty;
            DateTime? windowDate = null;

            DeleteProcessRecords();

            Manufacture(Detailrecs.Cache.Cached.Cast<AMRPDetail>().Where(row => row.Selected == true).ToList());

            foreach (AMOrderCrossRef crossRefRecord in ProcessRecords.Select())
            {
                if (crossRefRecord.InventoryID == inventoryID
                    && crossRefRecord.SubItemID.GetValueOrDefault() == subItemID.GetValueOrDefault()
                    && crossRefRecord.SiteID == siteID && crossRefRecord.UOM == uom
                    && windowDate != null)
                {
                    if (Common.Dates.Compare(crossRefRecord.PlanDate, windowDate) <= 0)
                    {
                        crossRefRecord.GroupNumber = groupNumber;
                    }
                    else
                    {
                        windowDate = crossRefRecord.PlanDate.GetValueOrDefault().AddDays(windowDays);
                        groupNumber++;
                        crossRefRecord.GroupNumber = groupNumber;
                    }
                    continue;
                }

                inventoryID = crossRefRecord.InventoryID.GetValueOrDefault();
                subItemID = crossRefRecord.SubItemID;
                siteID = crossRefRecord.SiteID.GetValueOrDefault();
                uom = crossRefRecord.UOM;
                windowDate = null;
                crossRefRecord.GroupNumber = null;

                windowDays = GetWindowDays(inventoryID, siteID);
                if (windowDays > 0)
                {
                    windowDate = crossRefRecord.PlanDate.GetValueOrDefault().AddDays(windowDays);
                    groupNumber++;
                    crossRefRecord.GroupNumber = groupNumber;
                }
            }

            Actions.PressSave();
        }

		protected virtual void GenerateKitAssemblyProcessRecords()
		{
			int groupNumber = 0;
			int inventoryID = 0;
			int? subItemID = null;
			int siteID = 0;
			int windowDays = 0;
			string uom = string.Empty;
			DateTime? windowDate = null;

			DeleteProcessRecords();

			KitAssemble(Detailrecs.Cache.Cached.Cast<AMRPDetail>().Where(row => row.Selected == true).ToList());

			foreach (AMOrderCrossRef crossRefRecord in ProcessRecords.Select())
			{
				if (crossRefRecord.InventoryID == inventoryID
					&& crossRefRecord.SubItemID.GetValueOrDefault() == subItemID.GetValueOrDefault()
					&& crossRefRecord.SiteID == siteID && crossRefRecord.UOM == uom
					&& windowDate != null)
				{
					if (Common.Dates.Compare(crossRefRecord.PlanDate, windowDate) <= 0)
					{
						crossRefRecord.GroupNumber = groupNumber;
					}
					else
					{
						windowDate = crossRefRecord.PlanDate.GetValueOrDefault().AddDays(windowDays);
						groupNumber++;
						crossRefRecord.GroupNumber = groupNumber;
					}
					continue;
				}

				inventoryID = crossRefRecord.InventoryID.GetValueOrDefault();
				subItemID = crossRefRecord.SubItemID;
				siteID = crossRefRecord.SiteID.GetValueOrDefault();
				uom = crossRefRecord.UOM;
				windowDate = null;
				crossRefRecord.GroupNumber = null;

				windowDays = GetWindowDays(inventoryID, siteID);
				if (windowDays > 0)
				{
					windowDate = crossRefRecord.PlanDate.GetValueOrDefault().AddDays(windowDays);
					groupNumber++;
					crossRefRecord.GroupNumber = groupNumber;
				}
			}

			Actions.PressSave();
		}

		/// <summary>
		/// Lookup the window date in item warehouse/item order
		/// </summary>
		public virtual int GetWindowDays(int inventoryID, int siteID)
        {
            INItemSite inItemSite = PXSelect
                <INItemSite, Where<INItemSite.inventoryID, Equal<Required<INItemSite.inventoryID>>,
                    And<INItemSite.siteID, Equal<Required<INItemSite.siteID>>>>>.Select(this, inventoryID, siteID);

            if (inItemSite != null)
            {
                INItemSiteExt extItemSite = PXCache<INItemSite>.GetExtension<INItemSiteExt>(inItemSite);
                if (extItemSite != null && extItemSite.AMGroupWindow.GetValueOrDefault() > 0)
                {
                    return extItemSite.AMGroupWindow.GetValueOrDefault();
                }
            }

            InventoryItem inventoryItem = PXSelect
                <InventoryItem, Where<InventoryItem.inventoryID, Equal<Required<InventoryItem.inventoryID>>
                    >>.Select(this, inventoryID);

            if (inventoryItem != null)
            {
                InventoryItemExt extInv =
                    PXCache<InventoryItem>.GetExtension<InventoryItemExt>(inventoryItem);
                if (extInv != null && extInv.AMGroupWindow.GetValueOrDefault() > 0)
                {
                    return extInv.AMGroupWindow.GetValueOrDefault();
                }
            }

            return 0;
        }

        /// <summary>
        /// Delete old selected records if exist
        /// </summary>
        public virtual void DeleteProcessRecords()
        {
            foreach (AMOrderCrossRef orderCrossRef in PXSelectReadonly<AMOrderCrossRef,
                    Where<AMOrderCrossRef.userID, Equal<Current<AccessInfo.userID>>>>.Select(this))
            {
                this.ProcessRecords.Cache.Delete(orderCrossRef);
            }

            if (ProcessRecords.Cache.Deleted.Any_())
            {
                ProcessRecords.Cache.Persist(PXDBOperation.Delete);
            }
            ProcessRecords.Cache.Clear();
            ProcessRecords.Cache.ClearQueryCache();
        }

        protected virtual void MarkProcessed(List<AMOrderCrossRef> list)
        {
            if (list == null)
            {
                return;
            }

            foreach (AMOrderCrossRef amOrderCrossRef in list)
            {
                if ((amOrderCrossRef.DmdDetRecNbr ?? 0) == 0)
                {
                    continue;
                }

                //Make sure the record is not already recently processed by someone else
                AMRPDetail mrpDetail = PXSelectReadonly<AMRPDetail
                    , Where<AMRPDetail.recordID, Equal<Required<AMRPDetail.recordID>>>
                    >.Select(this, amOrderCrossRef.DmdDetRecNbr);

                if (mrpDetail == null || (mrpDetail.Processed ?? false))
                {
                    continue;
                }

                mrpDetail.Processed = true;

                Detailrecs.Update(mrpDetail);
            }
            Actions.PressSave();
        }

        protected static void MarkProcessed(PXGraph graph, int? demandDetailRecNbr)
        {
            if (demandDetailRecNbr == null)
            {
                return;
            }

            AMRPDetail mrpDetail = PXSelect<
                AMRPDetail, 
                Where<AMRPDetail.recordID, Equal<Required<AMRPDetail.recordID>>>
            >.Select(graph, demandDetailRecNbr);

            if (mrpDetail?.RecordID == null || mrpDetail.Processed == true)
            {
                return;
            }
#if DEBUG
            AMDebug.TraceWriteMethodName($"RecordID = {mrpDetail.RecordID}");
#endif

            try
            {
                mrpDetail.Processed = true;
                graph.Caches<AMRPDetail>().PersistUpdated(graph.Caches<AMRPDetail>().Update(mrpDetail));
            }
            catch (Exception e)
            {
                //Maybe it was already marked as processed?
                PXTrace.WriteWarning(e);
            }
        }

        /// <summary>
        /// Generate the Purchase Order
        /// </summary>
        protected virtual void GeneratePurchaseOrder()
        {
            var purchaseOrderRefs = new List<AMOrderCrossRef>();
            var groupedPurchaseRefs = new List<AMOrderCrossRef>(); //used to mark as processed
            string lastGroup = string.Empty;
            string currentGroup = string.Empty;

            foreach (PXResult<AMOrderCrossRef, InventoryItem> result in PXSelectJoin<AMOrderCrossRef,
				LeftJoin<InventoryItem, On<InventoryItem.inventoryID, Equal<AMOrderCrossRef.inventoryID>>>,
                Where<AMOrderCrossRef.userID, Equal<Current<AccessInfo.userID>>>,
                OrderBy<Asc<AMOrderCrossRef.siteID, Asc<AMOrderCrossRef.inventoryID,
                Asc<AMOrderCrossRef.subItemID, Asc<AMOrderCrossRef.groupNumber>>>>>>.Select(this))
            {
				AMOrderCrossRef detail = (AMOrderCrossRef)result;
				InventoryItem inventoryItem = (InventoryItem)result;

				if (inventoryItem.ItemStatus == InventoryItemStatus.NoPurchases)
				{
					throw new PXException(Messages.StatusWithNoPurchaseInventoryIdIsUsedForPurchasing, inventoryItem.InventoryCD);
				}

				if (detail.Qty.GetValueOrDefault() == 0)
                {
                    continue;
                }

                if (detail.GroupNumber.GetValueOrDefault() == 0)
                {
                    purchaseOrderRefs.Add(detail);
                    continue;
                }

                currentGroup = string.Format("{0}{1}{2}{3}",
                    detail.SiteID.GetValueOrDefault(),
                    detail.InventoryID.GetValueOrDefault(),
                    detail.SubItemID.GetValueOrDefault(),
                    detail.GroupNumber.GetValueOrDefault());

                if (currentGroup.Equals(lastGroup))
                {
                    groupedPurchaseRefs.Add(detail);
                    continue;
                }

                AMOrderCrossRef resultAggregate = PXSelectGroupBy<AMOrderCrossRef,
                    Where<AMOrderCrossRef.siteID, Equal<Required<AMOrderCrossRef.siteID>>,
                        And<AMOrderCrossRef.inventoryID, Equal<Required<AMOrderCrossRef.inventoryID>>,
                            And<IsNull<AMOrderCrossRef.subItemID, int0>, Equal<Required<AMOrderCrossRef.subItemID>>,
                                And<AMOrderCrossRef.groupNumber, Equal<Required<AMOrderCrossRef.groupNumber>>>>>>,
                    Aggregate<Sum<AMOrderCrossRef.qty, Min<AMOrderCrossRef.planDate>>>
                    >.Select(this, detail.SiteID, detail.InventoryID, detail.SubItemID.GetValueOrDefault(),
                        detail.GroupNumber.GetValueOrDefault());

                if (resultAggregate.Qty.GetValueOrDefault() == 0)
                {
                    continue;
                }

				detail.Qty = resultAggregate.Qty;
                detail.PlanDate = resultAggregate.PlanDate;

                lastGroup = string.Format("{0}{1}{2}{3}",
                    detail.SiteID.GetValueOrDefault(),
                    detail.InventoryID.GetValueOrDefault(),
                    detail.SubItemID.GetValueOrDefault(),
                    detail.GroupNumber.GetValueOrDefault());
                    
                purchaseOrderRefs.Add(detail);
            }

            string purchaseOrderNbr = string.Empty;

            if ((PlanPurchaseOrderFilter.Current.VendorID ?? 0) != 0 && purchaseOrderRefs.Any_())
            {
                purchaseOrderNbr = ProcessPurchaseOrder(purchaseOrderRefs, PlanPurchaseOrderFilter.Current, CurrentPurchaseNumbering);
                
                if (purchaseOrderNbr != null)
                {
                    MarkProcessed(purchaseOrderRefs);
                    MarkProcessed(groupedPurchaseRefs);
                    ProcessCompletedOkMsg(Messages.CreatedPurchaseOrder, string.Format("Type '{0}' '{1}'", PlanPurchaseOrderFilter.Current.OrderType, purchaseOrderNbr));
                    return;
                }

                ProcessNotCompletedOkMsg();
            }
        }

        /// <summary>
        /// Create a single Purchase Order for each item in the passed list
        /// </summary>
        /// <param name="list">List of order cross ref records</param>
        /// <param name="filter">Current Plan Purchase filter</param>
        /// <param name="numbering">Current Purchase Order Numbering</param>
        /// <returns>PO Number Created</returns>
        public virtual string ProcessPurchaseOrder(List<AMOrderCrossRef> list, PlanPurchaseFilter filter, Numbering numbering)
        {
            if (filter == null)
            {
                throw new PXArgumentException("filter");
            }

            if (list == null || list.Count == 0)
            {
                return String.Empty;
            }

            MRPDisplay mrpGraph = CreateInstance<MRPDisplay>();
            mrpGraph.PlanPurchaseOrderFilter.Current = filter;

            //Verify filter here...
            var sb = new System.Text.StringBuilder();

            if (numbering != null
                && numbering.UserNumbering.GetValueOrDefault()
                && (string.IsNullOrWhiteSpace(filter.OrderNbr) || filter.OrderNbr.EqualsWithTrim(numbering.NewSymbol)))
            {
                sb.AppendLine(string.Format(PXMessages.Localize(ErrorMessages.FieldIsEmpty),
                    PXUIFieldAttribute.GetDisplayName<CreatePurchaseOrdFilter.orderNbr>(mrpGraph.PlanPurchaseOrderFilter.Cache)));
            }

            if (filter.VendorID.GetValueOrDefault() == 0)
            {
                sb.AppendLine(string.Format(PXMessages.Localize(ErrorMessages.FieldIsEmpty),
                    PXUIFieldAttribute.GetDisplayName<CreatePurchaseOrdFilter.vendorID>(mrpGraph.PlanPurchaseOrderFilter.Cache)));
            }

            if (string.IsNullOrWhiteSpace(filter.OrderType))
            {
                sb.AppendLine(string.Format(PXMessages.Localize(ErrorMessages.FieldIsEmpty),
                    PXUIFieldAttribute.GetDisplayName<CreatePurchaseOrdFilter.orderType>(mrpGraph.PlanPurchaseOrderFilter.Cache)));
            }

            if (sb.Length != 0)
            {
                throw new PXException(sb.ToString());
            }

            string createdPurchaseOrder = null;

            createdPurchaseOrder = CreatePurchaseOrder(list, filter, numbering);

            return createdPurchaseOrder;
        }

        /// <summary>
        /// Create (persist) a new Purchase order
        /// </summary>
        /// <param name="list">List of order cross ref records</param>
        /// <param name="filter">PlanPurchaseFilter used for order creation</param>
        /// <param name="numbering">Create purchase order Numbering </param>
        /// <returns>true when successful in creation, false otherwise</returns>
        public virtual string CreatePurchaseOrder(List<AMOrderCrossRef> list, PlanPurchaseFilter filter, Numbering numbering)
		{
			string purchaseOrderNbr = String.Empty;

			if (list == null || list.Count == 0)
			{
				return purchaseOrderNbr;
			}

			var poOrderEntryGraph = CreateInstance<POOrderEntry>();
			poOrderEntryGraph.Clear();
			poOrderEntryGraph.Document.Current = null;

			DocumentList<POOrder> created = new DocumentList<POOrder>(poOrderEntryGraph);
			DocumentList<POLine> ordered = new DocumentList<POLine>(poOrderEntryGraph);

			using (PXTransactionScope scope = new PXTransactionScope())
			{
				try
				{
					POOrder poOrder = (POOrder)poOrderEntryGraph.Document.Cache.CreateInstance();
					poOrder.OrderType = filter.OrderType;
					poOrder.OrderNbr = numbering != null && numbering.UserNumbering.GetValueOrDefault()
						? filter.OrderNbr : null;

					poOrder = poOrderEntryGraph.Document.Insert(poOrder);

					if (PXAccess.FeatureInstalled<FeaturesSet.multicurrency>())
					{
						poOrder.OverrideCurrency = true;
					}
					poOrder.VendorID = filter.VendorID;
					poOrder.VendorLocationID = filter.VendorLocationID;
					poOrder.SiteID = list.FirstOrDefault()?.SiteID;

					poOrderEntryGraph.Document.Update(poOrder);
					var minExpectedDate = Common.Dates.EndOfTimeDate;

					foreach (var orderCrossRef in list)
					{
						if (orderCrossRef.InventoryID.GetValueOrDefault() == 0 || orderCrossRef.SiteID.GetValueOrDefault() == 0 ||
							orderCrossRef.Qty.GetValueOrDefault() == 0)
						{
							continue;
						}

						var line = InsertPOLine(poOrderEntryGraph, orderCrossRef);
						if (line == null)
						{
							continue;
						}

						ordered.Add(line);
						if (poOrder.SiteID != null && poOrder.SiteID != line.SiteID)
							poOrderEntryGraph.Document.SetValueExt<POOrder.siteID>(poOrder, null);

						minExpectedDate = line.PromisedDate.GetValueOrDefault().LesserDateTime(minExpectedDate);
					}

					if (poOrderEntryGraph.Transactions.Cache.Inserted.Any_())
					{
						var poOrderCurrent = poOrderEntryGraph.Document.Current;
						if(poOrderCurrent != null)
						{
							// Set value without events to avoid ASK on FieldVerifying
							poOrderEntryGraph.Document.Cache.SetValue<POOrder.expectedDate>(poOrderCurrent, minExpectedDate);
						}
						PersistPoOrder(poOrderEntryGraph);

						if (created.Find(poOrderCurrent) == null)
						{
							created.Add(poOrderCurrent);
							purchaseOrderNbr = created[0].OrderNbr;
						}
					}
				}
				catch (Exception e)
				{
					if (e is PXOuterException oe && oe.InnerMessages != null
						&& PXTraceHelper.TryGetOuterExceptionFieldError(oe, out var fieldMessages) && !string.IsNullOrEmpty(fieldMessages))
					{
						var firstRef = oe?.Row as AMOrderCrossRef;
						if (firstRef != null)
						{
							fieldMessages = GetInventoryFieldLabelAndValue(this, firstRef) + " " + fieldMessages;
						}
						throw new PXException(fieldMessages);						
					}
					PXTraceHelper.PxTraceException(e);
					throw;
				}
				scope.Complete();
			}

			return purchaseOrderNbr;
		}

        private static POLine InsertPOLine(POOrderEntry graph, AMOrderCrossRef amOrderCrossRef)
        {
            string lineType = POLineType.GoodsForInventory;

            Decimal? nullable = amOrderCrossRef.Qty;
            if ((!(nullable.GetValueOrDefault() <= new Decimal(0)) ? 0 : (nullable.HasValue ? 1 : 0)) != 0)
            {
                return (POLine)null;
            }

            POLine poLine1 = (POLine)graph.Transactions.Cache.CreateInstance();
            poLine1.OrderType = graph.Document.Current.OrderType;
            poLine1.OrderNbr = graph.Document.Current.OrderNbr;
            poLine1.LineType = POLineType.Description;

            POLine copyX = graph.Transactions.Insert(poLine1);
            copyX.LineType = lineType;
            copyX.InventoryID = amOrderCrossRef.InventoryID;

            graph.Transactions.Cache.RaiseFieldUpdated<POLine.inventoryID>(copyX, null);

            copyX.SubItemID = amOrderCrossRef.SubItemID;

            copyX.UOM = amOrderCrossRef.UOM;
            graph.Transactions.Cache.RaiseFieldUpdated<POLine.uOM>(copyX, null);
            graph.Transactions.Cache.SetDefaultExt<POLine.rcptQtyAction>(copyX);

            copyX = graph.Transactions.Update(copyX);
            if (amOrderCrossRef.SiteID.HasValue)
                graph.Transactions.Cache.RaiseExceptionHandling<POLine.siteID>((object)copyX, (object)null, (Exception)null);
            if (amOrderCrossRef.SiteID.HasValue)
            {
                graph.Transactions.Cache.RaiseExceptionHandling<POLine.siteID>((object)copyX, (object)null, (Exception)null);
                copyX.SiteID = amOrderCrossRef.SiteID;
            }
            copyX.OrderQty = amOrderCrossRef.Qty;
            graph.Transactions.Cache.RaiseFieldUpdated<POLine.uOM>(copyX, null);

			if (DateTime.Compare((amOrderCrossRef.PlanDate ?? Common.Dates.BeginOfTimeDate), (copyX.PromisedDate ?? Common.Current.BusinessDate(graph))) > 0)
			{
				// only set when date is greater than calculated promised date
				copyX.PromisedDate = amOrderCrossRef.PlanDate;
			}

            POLine poLine3 = graph.Transactions.Update(copyX);

            return poLine3;
        }

        private static void PersistPoOrder(POOrderEntry graph)
        {
            POOrder poOrder1 = (POOrder)graph.Document.Cache.CreateCopy((object)graph.Document.Current);
            poOrder1.CuryControlTotal = poOrder1.CuryOrderTotal;
            graph.Document.Update(poOrder1);
            if(poOrder1.Hold != true)
                graph.putOnHold.Press();
            else
                graph.Save.Press();
        }

        public void Purchase(List<AMRPDetail> list)
        {
            int? sharedVendorID = 0;
            bool singleVendorSelected = true;
            int? lineNbrCntr = 0;

            foreach (AMRPDetail detail in list)
            {
                lineNbrCntr++;

                var processRecord = new AMOrderCrossRef
                {
                    ProcessSource = PX.Objects.AM.Attributes.OrderCrossRefProcessSource.MRP,
                    LineNbr = lineNbrCntr,
                    UserID = Accessinfo.UserID,
                    InventoryID = detail.InventoryID,
                    SubItemID = detail.SubItemID,
                    SiteID = detail.SiteID,
                    PlanDate = detail.PromiseDate,
                    VendorID = detail.PreferredVendorID,
                    DmdDetRecNbr = detail.RecordID,
                    Source = detail.ReplenishmentSource,
                    UOM = detail.BaseUOM,
                    Qty = detail.BaseQty,
                    Action = OrderCrossRefAction.Purchase
				};

                // Update UOM to Purchase Unit 
                UpdateToPOUnit(processRecord);

                if ((sharedVendorID ?? 0) == 0
                    && (detail.PreferredVendorID ?? 0) != 0
                    && singleVendorSelected)
                {
                    sharedVendorID = detail.PreferredVendorID;
                }

                if ((sharedVendorID ?? 0) != 0
                    && (detail.PreferredVendorID ?? 0) != 0
                    && sharedVendorID != detail.PreferredVendorID)
                {
                    singleVendorSelected = false;
                }
               
                processRecord.ReferenceLineNbr = detail.RecordID;

                ProcessRecords.Insert(processRecord);
            }

            PlanPurchaseOrderFilter.Current.VendorID = null;
            PlanPurchaseOrderFilter.Current.VendorLocationID = null;
            if (singleVendorSelected && (sharedVendorID ?? 0) != 0)
            {
                PlanPurchaseOrderFilter.Current.VendorID = sharedVendorID;
                PlanPurchaseOrderFilter.Cache.RaiseFieldDefaulting<PlanPurchaseFilter.vendorLocationID>(
                    PlanPurchaseOrderFilter.Current, out object newDefault);
                PlanPurchaseOrderFilter.Current.VendorLocationID = (int?)newDefault;
            }

            if (ProcessRecords.Cache.Inserted.Any_()
                && ProcessRecords.Cache.IsDirty != true)
            {
                ProcessRecords.Cache.Persist(PXDBOperation.Insert);
            }
        }

        public void Transfer(List<AMRPDetail> list)
        {
            int? lineNbrCntr = 0;
            int? siteID = 0;
			int? transferSite = null;
			bool sameFromSite = true;

			foreach (AMRPDetail detail in list)
            {
                lineNbrCntr++;
                var processRecord = new AMOrderCrossRef
                {
                    ProcessSource = PX.Objects.AM.Attributes.OrderCrossRefProcessSource.MRP,
                    LineNbr = lineNbrCntr,
                    UserID = Accessinfo.UserID,
                    InventoryID = detail.InventoryID,
                    SubItemID = detail.SubItemID,
                    SiteID = detail.SiteID,
                    PlanDate = detail.PromiseDate,
                    DmdDetRecNbr = detail.RecordID,
                    Source = detail.ReplenishmentSource,
                    UOM = detail.BaseUOM,
                    Qty = detail.BaseQty,
					Action = OrderCrossRefAction.Transfer
				};

                if (lineNbrCntr == 1)
                {
                    siteID = detail.SiteID;
                }

                if (detail.SiteID != siteID)
                {
                    throw new PXException(Messages.GetLocal(Messages.TransferCannotContainMultipleWarehouses));
                }

				if (transferSite == null)
					transferSite = detail.TransferSiteID;
				if (sameFromSite)
				{
					if (transferSite != detail.TransferSiteID)
						sameFromSite = false;
				}

                processRecord.ReferenceLineNbr = detail.RecordID;

                ProcessRecords.Insert(processRecord);
            }

			if (sameFromSite)
				PlanTransferOrderFilter.Current.FromSiteID = transferSite;

			PlanTransferOrderFilter.Current.ToSiteID = siteID;
            
            if (ProcessRecords.Cache.Inserted.Any_()
                && ProcessRecords.Cache.IsDirty != true)
            {
                ProcessRecords.Cache.Persist(PXDBOperation.Insert);
            }
        }

        public void Manufacture(List<AMRPDetail> list)
        {
            int? lineNbrCntr = 0;
            
            foreach (AMRPDetail detail in list)
            {
                lineNbrCntr++;

                var processRecord = new AMOrderCrossRef
                {
                    ProcessSource = OrderCrossRefProcessSource.MRP,
                    LineNbr = lineNbrCntr,
                    UserID = Accessinfo.UserID,
                    InventoryID = detail.InventoryID,
                    SubItemID = detail.SubItemID,
                    SiteID = detail.SiteID,
                    PlanDate = detail.PromiseDate,
                    DmdDetRecNbr = detail.RecordID,
                    Source = detail.ReplenishmentSource,
                    UOM = detail.BaseUOM,
                    Qty = detail.BaseQty,
					Action = OrderCrossRefAction.Manufacture
				};

                processRecord.ReferenceLineNbr = detail.RecordID;

                if (detail.Type == MRPPlanningType.MPS)
                {
                    processRecord.BOMID = detail.BOMID;
                }
                else if (!string.IsNullOrWhiteSpace(detail.BOMID))
                {
                    processRecord.BOMID = detail.BOMID;
                }

                processRecord.OrderType = ProdSetup.Current.DefaultOrderType;

                Numbering numbering = GetProductionNumbering(ProdSetup.Current.DefaultOrderType);

                if (numbering != null && !numbering.UserNumbering.GetValueOrDefault())
                {
                    processRecord.ProdOrdID = numbering.NewSymbol;
                    processRecord.ManualNumbering = false;
                }
                else
                {
                    processRecord.ManualNumbering = true;
                }

                ProcessRecords.Insert(processRecord);
            }

            if (ProcessRecords.Cache.Inserted.Any_()
                && ProcessRecords.Cache.IsDirty != true)
            {
                ProcessRecords.Cache.Persist(PXDBOperation.Insert);
            }

        }

		public void KitAssemble(List<AMRPDetail> list)
		{
			int? lineNbrCntr = 0;

			foreach (AMRPDetail detail in list)
			{
				lineNbrCntr++;

				var processRecord = new AMOrderCrossRef
				{
					ProcessSource = OrderCrossRefProcessSource.MRP,
					LineNbr = lineNbrCntr,
					UserID = Accessinfo.UserID,
					InventoryID = detail.InventoryID,
					SiteID = detail.SiteID,
					PlanDate = detail.PromiseDate,
					DmdDetRecNbr = detail.RecordID,
					Source = detail.ReplenishmentSource,
					UOM = detail.BaseUOM,
					KitRevisionID = detail.KitRevisionID,
					Action = OrderCrossRefAction.KitAssemble
				};
				processRecord.Qty = detail.BaseQty;
				processRecord.ReferenceLineNbr = detail.RecordID;

				Numbering numbering = CurrentKitAssemblyNumbering;

				if (numbering != null && !numbering.UserNumbering.GetValueOrDefault())
				{
					processRecord.ReferenceNbr = numbering.NewSymbol;
					processRecord.ManualNumbering = false;
				}
				else
				{
					processRecord.ManualNumbering = true;
				}

				ProcessRecords.Insert(processRecord);
			}

			if (ProcessRecords.Cache.Inserted.Any_()
				&& ProcessRecords.Cache.IsDirty != true)
			{
				ProcessRecords.Cache.Persist(PXDBOperation.Insert);
			}

		}

		/// <summary>
		/// Create the Transfer Order
		/// </summary>
		protected virtual void GenerateTransferOrder()
        {
            var transferOrderRefs = new List<AMOrderCrossRef>();
            var groupedTransferRefs = new List<AMOrderCrossRef>(); //used to mark as processed
            string lastGroup = string.Empty;
            string currentGroup = string.Empty;

            foreach (AMOrderCrossRef detail in PXSelect<AMOrderCrossRef,
                Where<AMOrderCrossRef.userID, Equal<Current<AccessInfo.userID>>>,
                OrderBy<Asc<AMOrderCrossRef.siteID, Asc<AMOrderCrossRef.inventoryID,
                Asc<AMOrderCrossRef.subItemID, Asc<AMOrderCrossRef.groupNumber>>>>>>.Select(this))
            {
                if (detail.Qty.GetValueOrDefault() == 0)
                {
                    continue;
                }

                if (detail.GroupNumber.GetValueOrDefault() == 0)
                {
                    transferOrderRefs.Add(detail);
                    continue;
                }

                currentGroup = string.Format("{0}{1}{2}{3}",
                    detail.SiteID.GetValueOrDefault(),
                    detail.InventoryID.GetValueOrDefault(),
                    detail.SubItemID.GetValueOrDefault(),
                    detail.GroupNumber.GetValueOrDefault());

                if (currentGroup.Equals(lastGroup))
                {
                    groupedTransferRefs.Add(detail);
                    continue;
                }

                AMOrderCrossRef resultAggregate = PXSelectGroupBy<AMOrderCrossRef,
                    Where<AMOrderCrossRef.siteID, Equal<Required<AMOrderCrossRef.siteID>>,
                        And<AMOrderCrossRef.inventoryID, Equal<Required<AMOrderCrossRef.inventoryID>>,
                            And<IsNull<AMOrderCrossRef.subItemID, int0>, Equal<Required<AMOrderCrossRef.subItemID>>,
                                And<AMOrderCrossRef.groupNumber, Equal<Required<AMOrderCrossRef.groupNumber>>>>>>,
                    Aggregate<Sum<AMOrderCrossRef.qty, Min<AMOrderCrossRef.planDate>>>
                    >.Select(this, detail.SiteID, detail.InventoryID, detail.SubItemID.GetValueOrDefault(),
                        detail.GroupNumber.GetValueOrDefault());

                if (resultAggregate.Qty.GetValueOrDefault() == 0)
                {
                    continue;
                }

                detail.Qty = resultAggregate.Qty;
                detail.PlanDate = resultAggregate.PlanDate;

                lastGroup = string.Format("{0}{1}{2}{3}",
                    detail.SiteID.GetValueOrDefault(),
                    detail.InventoryID.GetValueOrDefault(),
                    detail.SubItemID.GetValueOrDefault(),
                    detail.GroupNumber.GetValueOrDefault());

                transferOrderRefs.Add(detail);
            }

            string transferOrderNbr = string.Empty;

            if ((PlanTransferOrderFilter.Current.FromSiteID ?? 0) != 0 && transferOrderRefs.Any_())
            {
                transferOrderNbr = ProcessTransferOrder(transferOrderRefs, PlanTransferOrderFilter.Current, CurrentTransferNumbering);

                if (transferOrderNbr != null)
                {
                    MarkProcessed(transferOrderRefs);
                    MarkProcessed(groupedTransferRefs);
                    ProcessCompletedOkMsg(Messages.CreatedTransferOrder, string.Format("Type '{0}' '{1}'", PlanTransferOrderFilter.Current.OrderType, transferOrderNbr));
                    return;
                }
                ProcessNotCompletedOkMsg();
            }
        }

        /// <summary>
        /// Create a single Transfer Order for each item in the passed list
        /// </summary>
        /// <param name="list">List of order cross ref records</param>
        /// <param name="filter">Current Plan Transfer </param>
        /// <param name="numbering">Current Transfer Order Numbering</param>
        /// <returns>SO Number Created</returns>
        public virtual string ProcessTransferOrder(List<AMOrderCrossRef> list, PlanTransferFilter filter, Numbering numbering)
        {
            if (filter == null)
            {
                throw new PXArgumentException("filter");
            }

            if (list == null || list.Count == 0)
            {
                return String.Empty;
            }

            MRPDisplay mrpGraph = CreateInstance<MRPDisplay>();
            mrpGraph.PlanTransferOrderFilter.Current = filter;

            //Verify filter here...
            var sb = new System.Text.StringBuilder();
            if (filter.ToSiteID.GetValueOrDefault() == 0)
            {
                sb.AppendLine(string.Format(PXMessages.Localize(ErrorMessages.FieldIsEmpty),
                    PXUIFieldAttribute.GetDisplayName<TROrderFilter.toSiteID>(mrpGraph.PlanTransferOrderFilter.Cache)));
            }

            if (filter.FromSiteID.GetValueOrDefault() == 0)
            {
                sb.AppendLine(string.Format(PXMessages.Localize(ErrorMessages.FieldIsEmpty),
                    PXUIFieldAttribute.GetDisplayName<TROrderFilter.fromSiteID>(mrpGraph.PlanTransferOrderFilter.Cache)));
            }

            if (string.IsNullOrWhiteSpace(filter.OrderType))
            {
                sb.AppendLine(string.Format(PXMessages.Localize(ErrorMessages.FieldIsEmpty),
                    PXUIFieldAttribute.GetDisplayName<TROrderFilter.orderType>(mrpGraph.PlanTransferOrderFilter.Cache)));
            }
            else
            {
                var result = (PXResult<Numbering, SOOrderType>)PXSelectJoin<Numbering,
                    LeftJoin<SOOrderType, On<SOOrderType.orderNumberingID, Equal<Numbering.numberingID>>>,
                    Where<SOOrderType.orderType, Equal<Required<TROrderFilter.orderType>>>>.SelectWindowed(mrpGraph, 0, 1,
                        filter.OrderType);

                if (result != null)
                {
                    numbering = (Numbering)result;
                    var soOrderType = (SOOrderType)result;
                    if (soOrderType == null || !soOrderType.Active.GetValueOrDefault())
                    {
                        sb.AppendLine(PXMessages.Localize(PX.Objects.SO.Messages.OrderTypeInactive));
                    }
                }
            }

            if (numbering != null && numbering.UserNumbering.GetValueOrDefault()
                && (string.IsNullOrWhiteSpace(filter.OrderNbr) || filter.OrderNbr.EqualsWithTrim(numbering.NewSymbol)))
            {
                sb.AppendLine(string.Format(PXMessages.Localize(ErrorMessages.FieldIsEmpty),
                    PXUIFieldAttribute.GetDisplayName<TROrderFilter.orderNbr>(mrpGraph.PlanTransferOrderFilter.Cache)));
            }

            if (sb.Length != 0)
            {
                throw new PXException(sb.ToString());
            }

            string createdTransferOrder = null;

            createdTransferOrder = CreateTransferOrder(list, filter, numbering);

            return createdTransferOrder;
        }

        /// <summary>
        /// Create (persist) a new Transfer order
        /// </summary>
        /// <param name="list">List of order cross ref records</param>
        /// <param name="filter">PlanPurchaseFilter used for order creation</param>
        /// <param name="numbering">Create transfer order Numbering </param>
        /// <returns>true when successful in creation, false otherwise</returns>
        public virtual string CreateTransferOrder(List<AMOrderCrossRef> list, PlanTransferFilter filter, Numbering numbering)
        {
            string transferOrderNbr = String.Empty;

            if (list == null || list.Count == 0)
            {
                return transferOrderNbr;
            }

            SOOrderEntry soOrderEntryGraph = PXGraph.CreateInstance<SOOrderEntry>();
            soOrderEntryGraph.Clear();
            soOrderEntryGraph.Document.Current = (SOOrder)null;

            DocumentList<SOOrder> created = new DocumentList<SOOrder>(soOrderEntryGraph);
            DocumentList<SOLine> ordered = new DocumentList<SOLine>(soOrderEntryGraph);

            using (PXTransactionScope scope = new PXTransactionScope())
            {
                var earliestPromiseDate = Common.Dates.EndOfTimeDate;
                var earliestShipDate = Common.Dates.EndOfTimeDate;

                foreach (var orderCrossRef in list)
                {
                    if (orderCrossRef.InventoryID.GetValueOrDefault() == 0 || orderCrossRef.SiteID.GetValueOrDefault() == 0 ||
                        orderCrossRef.Qty.GetValueOrDefault() == 0)
                    {
                        continue;
                    }

                    try
                    {
                        // Does SO Order ExistMatch
                        var order = created.Find<SOOrder.orderNbr>(transferOrderNbr) ?? new SOOrder();

                        if (order.OrderNbr == null)
                        {
                            SOOrder soOrder = (SOOrder)soOrderEntryGraph.Document.Cache.CreateInstance();
                            soOrder.OrderType = filter.OrderType;

                            soOrder.OrderNbr = numbering != null && numbering.UserNumbering.GetValueOrDefault()
                                ? filter.OrderNbr : null;
                            soOrder = soOrderEntryGraph.Document.Insert(soOrder);
                            soOrder.DestinationSiteID = filter.ToSiteID;
                            soOrderEntryGraph.Document.Update(soOrder);
                        }
                        else
                        {
                            //  SO Exists
                            if (soOrderEntryGraph.Document.Cache.ObjectsEqual(soOrderEntryGraph.Document.Current,
                                    order) == false)
                            {
                                soOrderEntryGraph.Document.Current = soOrderEntryGraph.Document.Search<SOOrder.orderNbr>(order.OrderNbr,
                                        order.OrderType);
                            }
                        }

                        var line = InsertSOLine(soOrderEntryGraph, orderCrossRef, filter.FromSiteID);

                        ordered.Add(line);

                        if (soOrderEntryGraph.Transactions.Select().Any())
                        {
                            // Set the Order Requested Date
                            earliestPromiseDate = earliestPromiseDate >= line.RequestDate.GetValueOrDefault() 
                                ? line.RequestDate.GetValueOrDefault() : earliestPromiseDate;
                            soOrderEntryGraph.Document.Current.RequestDate = earliestPromiseDate;

                            // Set the Order Ship on Date
                            earliestShipDate = earliestShipDate >= line.ShipDate.GetValueOrDefault()
                                ? line.ShipDate.GetValueOrDefault() : earliestShipDate;
                            soOrderEntryGraph.Document.Current.ShipDate = earliestShipDate;

                            PersistSoOrder(soOrderEntryGraph);
                            if (created.Find(soOrderEntryGraph.Document.Current) == null)
                            {
                                created.Add(soOrderEntryGraph.Document.Current);
                                transferOrderNbr = created[0].OrderNbr;
                            }
                        }
                    }
                    catch (Exception e)
                    {
						if (e is PXOuterException oe && oe.InnerMessages != null
							&& PXTraceHelper.TryGetOuterExceptionFieldError(oe, out var fieldMessages) && !string.IsNullOrEmpty(fieldMessages))
						{
							var firstRef = oe?.Row as AMOrderCrossRef;
							if (firstRef != null)
							{
								fieldMessages = GetInventoryFieldLabelAndValue(this, firstRef) + " " + fieldMessages;
							}
							throw new PXException(fieldMessages);
						}
                        PXTraceHelper.PxTraceException(e);
                        throw;
                    }
                }

                scope.Complete();
            }

            return transferOrderNbr;
        }

        protected virtual SOLine InsertSOLine(SOOrderEntry docgraph, AMOrderCrossRef amOrderCrossRef, int? siteID)
        {
            if (docgraph == null
                || amOrderCrossRef == null
                || amOrderCrossRef.Qty.GetValueOrDefault() <= 0
                || siteID == null)
            {
                return null;
            }

            try
            {
                SOLine tran = new SOLine();
                tran = docgraph.Transactions.Insert(tran);
                if (tran == null)
                {
                    return null;
                }

                tran.InventoryID = amOrderCrossRef.InventoryID;
                tran.SubItemID = amOrderCrossRef.SubItemID;
                //tran.TranDesc = amOrderCrossRef.Descr;
                tran.Qty = amOrderCrossRef.Qty;
                tran.UOM = amOrderCrossRef.UOM;
                tran.SiteID = siteID;
                tran.RequestDate = amOrderCrossRef.PlanDate;

                int transferLeadTime = GetTransferLeadTime(tran.InventoryID, siteID, amOrderCrossRef.SiteID);

                DateTime requestDate = (DateTime)tran.RequestDate;
                tran.ShipDate = requestDate.AddDays(-transferLeadTime);

                return docgraph.Transactions.Update(tran);
            }
            catch (Exception e)
            {
				if (e is PXOuterException oe && oe.InnerMessages != null)
				{
					if (amOrderCrossRef != null &&
						PXTraceHelper.TryGetOuterExceptionFieldError(oe, out var fieldMessages) && !string.IsNullOrEmpty(fieldMessages))
					{
						fieldMessages = GetInventoryFieldLabelAndValue(this, amOrderCrossRef) + " " + fieldMessages;

						throw new PXException(fieldMessages);
					}
				}
                InventoryItem inventoryItem = PXSelect<InventoryItem,
                    Where<InventoryItem.inventoryID, Equal<Required<InventoryItem.inventoryID>>>
                    >.SelectWindowed(this, 0, 1, amOrderCrossRef.InventoryID);

                throw new PXException($"Unable to add Inventory ID {inventoryItem?.InventoryCD} to transfer order", e);
            }
        }

        private static void PersistSoOrder(SOOrderEntry graph)
        {
            SOOrder soOrder1 = (SOOrder)graph.Document.Cache.CreateCopy((object)graph.Document.Current);

            SOOrderType orderType = PXSelect<SOOrderType, Where<SOOrderType.orderType, Equal<Required<SOOrderType.orderType>>
                >>.Select(graph, soOrder1.OrderType);

            soOrder1.Hold = orderType?.HoldEntry == true;

            soOrder1.CuryControlTotal = soOrder1.CuryOrderTotal;
            graph.Document.Update(soOrder1);
            graph.Save.Press();
        }

        protected virtual void GenerateProductionOrders()
        {
            GenerateProductionOrders(GroupOrderCrossRef(PXSelect<AMOrderCrossRef,
                    Where<AMOrderCrossRef.userID, Equal<Current<AccessInfo.userID>>>,
                    OrderBy<Asc<AMOrderCrossRef.siteID, Asc<AMOrderCrossRef.inventoryID,
                        Asc<AMOrderCrossRef.subItemID, Asc<AMOrderCrossRef.groupNumber>>>>>>.Select(this)
                .ToFirstTableList()));
        }

        protected virtual void GenerateProductionOrders(List<AMOrderCrossRef> list)
        {
            if (list == null || list.Count == 0)
            {
                return;
            }

			var invalidLines = list.Where(l => l.OrderType == null).ToList();
			if (invalidLines.Any())
			{
				var displayName = (ProcessRecords.Cache.GetStateExt<AMOrderCrossRef.orderType>(invalidLines.First()) as PXFieldState)?.DisplayName;
				foreach (var item in invalidLines)
				{
					ProcessRecords.Cache.RaiseExceptionHandling<AMOrderCrossRef.orderType>(item, null,
												new PXSetPropertyException(Messages.GetLocal(ErrorMessages.FieldIsEmpty, displayName), PXErrorLevel.Error));
				}
			}
			else
			{

				if (list.Count == 1)
				{
					PXLongOperation.StartOperation(this, () =>
					{
						CreateProductionOrders(CreateInstance<ProdMaint>(), list);
					});
					return;
				}

				// ...
				// Continue for 2 or more orders to run in parallel
				// ...

				//Splits our list into 2 equal parts (last list to have more if odd number)
				var split = list.Split(2).ToArray();

				// Run 2 parallel jobs for creating production orders
				var uid1 = GenerateProductionOrdersInLongOperation(split[0].ToList());
				var uid2 = GenerateProductionOrdersInLongOperation(split[1].ToList());

				PXLongOperation.StartOperation(this, () =>
				{
					//This call is only used to show the processing time to the user in the UI
					PXLongOperation.WaitCompletion(uid1);
					PXLongOperation.WaitCompletion(uid2);
				});
			}
        }

        private object GenerateProductionOrdersInLongOperation(List<AMOrderCrossRef> list)
        {
            var prodMaint = CreateInstance<ProdMaint>();
            PXLongOperation.StartOperation(prodMaint, () =>
            {
                CreateProductionOrders(prodMaint, list);
            });
            return prodMaint.UID;
        }

		/// <summary>
		/// Create Production Orders from the passed list
		/// </summary>
		/// <param name="prodMaint"></param>
		/// <param name="list"></param>
		/// <exception cref="PXException"></exception>
		/// <exception cref="PXOperationCompletedWithErrorException"></exception>
        public static void CreateProductionOrders(ProdMaint prodMaint, List<AMOrderCrossRef> list)
        {
            if (list == null || list.Count == 0 || prodMaint == null)
            {
                return;
            }
			var failed = false;

            foreach (var orderCrossRef in list)
            {
				var retryCount = 10;
				for (var attemptCount = 0; attemptCount <= retryCount; attemptCount++)
				{
					try
					{
						CreateProductionOrders(prodMaint, orderCrossRef);
						attemptCount = retryCount;
					}
					catch (PX.Data.PXLockViolationException lve)
					{
						// Only retry on estimate INLotSerClassLotSerNumVal lock
						if (lve.Table == typeof(INLotSerClassLotSerNumVal) && attemptCount < retryCount)
						{
							continue;
						}
						else
						{
							throw new PXException(lve.Message);
						}
					}
					catch (Exception exception)
					{
						if (exception is PXOuterException oe && oe.InnerMessages != null
							&& PXTraceHelper.TryGetOuterExceptionFieldError(oe, out var fieldMessages) && !string.IsNullOrEmpty(fieldMessages))
						{
							var firstRef = oe.Row as AMOrderCrossRef ?? orderCrossRef;
							if (firstRef != null)
							{
								fieldMessages = GetInventoryFieldLabelAndValue(prodMaint, firstRef) + " " + fieldMessages;
							}
							throw new PXException(fieldMessages);
						}				
						failed = true;
						throw;
					}
                }
            }
			if (failed)
			{
				// Acuminator disable once PX1050 HardcodedStringInLocalizationMethod [It has used  translation through GetLocal]
				throw new PXOperationCompletedWithErrorException($"{Messages.GetLocal(Messages.CreatingProductionOrders)}: {Messages.GetLocal(ErrorMessages.SeveralItemsFailed, typeof(PX.Data.ErrorMessages))}");
			}
        }

        public static void CreateProductionOrders(ProdMaint prodMaint, AMOrderCrossRef orderCrossRef)
        {
            prodMaint.Clear();
            prodMaint.IsImport = true;

            if (orderCrossRef == null)
            {
                return;
            }

            var amProdItem = new AMProdItem { OrderType = orderCrossRef.OrderType };

            if (orderCrossRef.ManualNumbering == true)
            {
                AMProdItem amProdItemCheck = PXSelect
                    <AMProdItem, Where<AMProdItem.orderType, Equal<Required<AMProdItem.orderType>>,
                        And<AMProdItem.prodOrdID, Equal<Required<AMProdItem.prodOrdID>>>
                        >>.Select(prodMaint, orderCrossRef.OrderType, orderCrossRef.ProdOrdID);
                if (amProdItemCheck != null)
                {
                    throw new PXException(Messages.GetLocal(Messages.ProductionOrderIDIsAlreadyUsed,
                            orderCrossRef.ProdOrdID, orderCrossRef.OrderType));
                }
                amProdItem.ProdOrdID = orderCrossRef.ProdOrdID;
            }

            amProdItem.DetailSource = ProductionDetailSource.BOM;
            amProdItem.BOMEffDate = orderCrossRef.PlanDate;
            amProdItem = prodMaint.ProdMaintRecords.Insert(amProdItem);

			amProdItem.InventoryID = orderCrossRef.InventoryID;
			amProdItem.SiteID = orderCrossRef.SiteID;
			amProdItem.SubItemID = orderCrossRef.SubItemID;
			amProdItem = prodMaint.ProdMaintRecords.Update(amProdItem);

            amProdItem.QtytoProd = orderCrossRef.Qty.GetValueOrDefault();
            amProdItem.UOM = orderCrossRef.UOM;
			if (orderCrossRef.BOMID != null && amProdItem.BOMID != orderCrossRef.BOMID)
			{
				amProdItem.BOMID = orderCrossRef.BOMID;
				amProdItem.BOMRevisionID = PrimaryBomIDManager.GetActiveRevisionBomItem(prodMaint, orderCrossRef.BOMID)?.RevisionID;
			}
            amProdItem.LocationID = orderCrossRef.LocationID.GetValueOrDefault() == 0
                ? InventoryHelper.DfltLocation.GetDefault(prodMaint, InventoryHelper.DfltLocation.BinType.Receipt,
                    orderCrossRef.InventoryID, orderCrossRef.SiteID, true)
                : orderCrossRef.LocationID;

            amProdItem = prodMaint.ProdMaintRecords.Update(amProdItem);

            if (Common.Dates.Compare(orderCrossRef.PlanDate, prodMaint.Accessinfo.BusinessDate) < 0)
            {
                amProdItem.SchedulingMethod = ScheduleMethod.StartOn;
                amProdItem.ConstDate = prodMaint.Accessinfo.BusinessDate;
            }
            else
            {
                amProdItem.SchedulingMethod = ScheduleMethod.FinishOn;
                amProdItem.ConstDate = orderCrossRef.PlanDate;
            }

            amProdItem.BuildProductionBom = true;
            amProdItem.Reschedule = true;
			amProdItem.DueDate = orderCrossRef.PlanDate;
            prodMaint.ProdMaintRecords.Update(amProdItem);

            prodMaint.Actions.PressSave();

			if(orderCrossRef.CreateSubAssemblyOrders == true)
			{
				prodMaint.createLinkedOrders.Press();
			}

            if (prodMaint?.ProdMaintRecords?.Current?.ProdOrdID == null)
            {
                PXTrace.WriteWarning("Order not created");
                return;
            }

            PXTrace.WriteInformation(Messages.GetLocal(Messages.CreatedProductionOrderFromMrp, prodMaint.ProdMaintRecords.Current.OrderType, prodMaint.ProdMaintRecords.Current.ProdOrdID));

            if (string.IsNullOrWhiteSpace(orderCrossRef.DmdDetGroupedRecNbrs))
            {
                MarkProcessed(prodMaint, orderCrossRef.DmdDetRecNbr);
                return;
            }

            foreach (var demandDetailNbr in orderCrossRef.DmdDetGroupedRecNbrs.Split(AMOrderCrossRef.DmdDetGroupedRecNbrsDelimiter.ToCharArray()))
            {
                if (int.TryParse(demandDetailNbr, out var asInt))
                {
                    MarkProcessed(prodMaint, asInt);
                }
            }
        }

        public static List<AMOrderCrossRef> GroupOrderCrossRef(List<AMOrderCrossRef> orderCrossRefs)
        {
            if (orderCrossRefs == null)
            {
                return null;
            }

            var groupedDemandNbr = new HashSet<int>();
            var grouped = new List<AMOrderCrossRef>();
            foreach (var orderCrossRef in orderCrossRefs)
            {
                if (!groupedDemandNbr.Add(orderCrossRef.DmdDetRecNbr.GetValueOrDefault()))
                {
                    continue;
                }

                if (orderCrossRef.GroupNumber == null)
                {
                    grouped.Add(orderCrossRef);
                    continue;
                }

                var related = orderCrossRefs.Where(x =>
                    x.SiteID == orderCrossRef.SiteID && x.InventoryID == orderCrossRef.InventoryID &&
                    x.SubItemID.GetValueOrDefault() == orderCrossRef.SubItemID.GetValueOrDefault() &&
                    x.GroupNumber == orderCrossRef.GroupNumber).ToList();

                if (related.Count <= 1)
                {
                    grouped.Add(orderCrossRef);
                    continue;
                }

                var groupedCrossRef = PXCache<AMOrderCrossRef>.CreateCopy(orderCrossRef);
                groupedCrossRef.BaseQty = 0;
                groupedCrossRef.Qty = 0;
                var demandNbrs = new List<int>();
                foreach (var crossRef in related)
                {
                    demandNbrs.Add(crossRef.DmdDetRecNbr.GetValueOrDefault());
                    groupedDemandNbr.Add(crossRef.DmdDetRecNbr.GetValueOrDefault());
                    if (groupedCrossRef.PlanDate == null ||
                        crossRef.PlanDate != null && crossRef.PlanDate.LessThan(groupedCrossRef.PlanDate))
                    {
                        groupedCrossRef.PlanDate = crossRef.PlanDate;
                    }

                    groupedCrossRef.BaseQty += crossRef.BaseQty.GetValueOrDefault();
                    //This works because MRP is always in BASE units ...
                    groupedCrossRef.Qty += crossRef.Qty.GetValueOrDefault();
                }
                groupedCrossRef.DmdDetGroupedRecNbrs = string.Join(AMOrderCrossRef.DmdDetGroupedRecNbrsDelimiter, demandNbrs.ToArray());
                grouped.Add(groupedCrossRef);
            }

            return grouped;
        }

        public virtual void UpdateToPOUnit(AMOrderCrossRef amOrderCrossRef)
        {
            if (amOrderCrossRef == null)
            {
                return;
            }

            if (string.IsNullOrWhiteSpace(amOrderCrossRef.UOM))
            {
                return;
            }

            var poUnit = GetPOUnit(amOrderCrossRef);
            if (amOrderCrossRef.UOM != poUnit)
            {
                PXCache cache = this.Caches<AMOrderCrossRef>();

                if (UomHelper.TryConvertFromToQty<AMOrderCrossRef.inventoryID>(cache, amOrderCrossRef,
                    amOrderCrossRef.UOM,
                    poUnit,
                    amOrderCrossRef.Qty.GetValueOrDefault(),
                    out var poQty))
                {
                    amOrderCrossRef.UOM = poUnit;
                    amOrderCrossRef.Qty = poQty.GetValueOrDefault();
                }
            }
        }

        public virtual string GetPOUnit(AMOrderCrossRef amOrderCrossRef)
        {
            return InventoryHelper.GetPurchaseOrderUnit(this, amOrderCrossRef.InventoryID, amOrderCrossRef.VendorID, amOrderCrossRef.UOM);
        }

        protected virtual int GetTransferLeadTime(int? inventoryID, int? fromSiteID, int? toSiteID)
        {
            return InventoryHelper.GetTransferLeadTime(this, inventoryID, fromSiteID, toSiteID);
        }

		protected virtual void GenerateKitAssemblies()
		{
			GenerateKitAssemblies(GroupOrderCrossRef(PXSelect<AMOrderCrossRef,
					Where<AMOrderCrossRef.userID, Equal<Current<AccessInfo.userID>>>,
					OrderBy<Asc<AMOrderCrossRef.siteID, Asc<AMOrderCrossRef.inventoryID,
						Asc<AMOrderCrossRef.subItemID, Asc<AMOrderCrossRef.groupNumber>>>>>>.Select(this)
				.ToFirstTableList()));
		}

		protected virtual void GenerateKitAssemblies(List<AMOrderCrossRef> list)
		{
			if (list == null || list.Count == 0)
			{
				return;
			}

			PXLongOperation.StartOperation(this, () =>
			{
				CreateKitAssemblies(CreateInstance<KitAssemblyEntry>(), list);
			});
		}

		public static void CreateKitAssemblies(KitAssemblyEntry kitAssemblyEntry, List<AMOrderCrossRef> list)
		{
			if (list == null || list.Count == 0 || kitAssemblyEntry == null)
			{
				return;
			}

			foreach (var orderCrossRef in list)
			{
				try
				{
					CreateKitAssemblies(kitAssemblyEntry, orderCrossRef);
				}
				catch (Exception exception)
				{
					if (exception is PXOuterException oe && oe.InnerMessages != null)
					{
						if (PXTraceHelper.TryGetOuterExceptionFieldError(oe, out var fieldMessages) && !string.IsNullOrEmpty(fieldMessages))
						{
							var firstRef = oe.Row as AMOrderCrossRef ?? orderCrossRef;
							if (firstRef != null)
							{								
								fieldMessages = GetInventoryFieldLabelAndValue(kitAssemblyEntry, firstRef) + " " + fieldMessages;
							}
							throw new PXException(fieldMessages);
						}
					}
					var recordNbrs = string.IsNullOrWhiteSpace(orderCrossRef.DmdDetGroupedRecNbrs)
						? orderCrossRef.DmdDetRecNbr.ToString()
						: orderCrossRef.DmdDetGroupedRecNbrs;
					PXTrace.WriteError($"Unable to create Kit Assembly entry for AMRPDetail Record ID {recordNbrs}. {exception.Message}");
					throw exception;
				}
			}
		}

		public static void CreateKitAssemblies(KitAssemblyEntry kitAssemblyEntry, AMOrderCrossRef orderCrossRef)
		{
			if (orderCrossRef == null) return;
			kitAssemblyEntry.Clear();
			kitAssemblyEntry.Document.Current = null;

			PXSelectBase<INKitSpecHdr> iNKitSpecHdrCmd = new PXSelect<INKitSpecHdr,
				Where<INKitSpecHdr.kitInventoryID, Equal<Required<INKitSpecHdr.kitInventoryID>>,
					And<INKitSpecHdr.isActive, Equal<True>>>,
				OrderBy<Desc<INKitSpecHdr.createdDateTime>>>(kitAssemblyEntry);

			INKitSpecHdr iNKitSpecHdr;
			if (orderCrossRef.KitRevisionID != null)
			{
				iNKitSpecHdrCmd.WhereAnd<Where<INKitSpecHdr.revisionID, Equal<Required<INKitSpecHdr.revisionID>>>>();
				iNKitSpecHdr = iNKitSpecHdrCmd.Select(orderCrossRef.InventoryID, orderCrossRef.KitRevisionID);
			}
			else
			{
				iNKitSpecHdr = iNKitSpecHdrCmd.Select(orderCrossRef.InventoryID);
			}

			if (iNKitSpecHdr == null)
			{
				throw new PXException(Messages.GetLocal(Messages.NoActiveKitSpec));
			}

			INKitRegister kitRegister = new INKitRegister(){ DocType = INDocType.Production };

			kitRegister = kitAssemblyEntry.Document.Insert(kitRegister);

			if (orderCrossRef.ManualNumbering == true)
			{
				INKitRegister iNKitRegister = PXSelect
					<INKitRegister, Where<INKitRegister.docType, Equal<Required<INKitRegister.docType>>,
						And<INKitRegister.refNbr, Equal<Required<INKitRegister.refNbr>>>
						>>.Select(kitAssemblyEntry, INDocType.Production, orderCrossRef.ReferenceNbr);
				if (iNKitRegister != null)
				{
					throw new PXException(Messages.GetLocal(Messages.KitIDIsAlreadyUsed,
							orderCrossRef.ReferenceNbr));

				}
				kitRegister.RefNbr = orderCrossRef.ReferenceNbr;
			}

			kitRegister.Qty = orderCrossRef.Qty;
			kitRegister.UOM = orderCrossRef.UOM;
			kitRegister.SubItemID = orderCrossRef.SubItemID;
			kitRegister.SiteID = orderCrossRef.SiteID;
			kitRegister.LocationID = orderCrossRef.LocationID;
			kitRegister.KitInventoryID = iNKitSpecHdr.KitInventoryID;
			kitRegister.KitRevisionID = iNKitSpecHdr.RevisionID;
			kitRegister.KitRequestDate = orderCrossRef.PlanDate;

			kitAssemblyEntry.Document.Update(kitRegister);
			kitAssemblyEntry.Actions.PressSave();

			if (kitAssemblyEntry?.Document?.Current?.RefNbr == null)
			{
				PXTrace.WriteWarning("Kit not assembled");
				return;
			}

			PXTrace.WriteInformation(Messages.GetLocal(Messages.CreatedKitFromMrp, kitAssemblyEntry.Document.Current.DocType, kitAssemblyEntry.Document.Current.RefNbr));

			if (string.IsNullOrWhiteSpace(orderCrossRef.DmdDetGroupedRecNbrs))
			{
				MarkProcessed(kitAssemblyEntry, orderCrossRef.DmdDetRecNbr);
				return;
			}

			foreach (var demandDetailNbr in orderCrossRef.DmdDetGroupedRecNbrs.Split(AMOrderCrossRef.DmdDetGroupedRecNbrsDelimiter.ToCharArray()))
			{
				if (int.TryParse(demandDetailNbr, out var asInt))
				{
					MarkProcessed(kitAssemblyEntry, asInt);
				}
			}
		}

		public sealed override void Configure(PXScreenConfiguration config) =>
			Configure(config.GetScreenConfigurationContext<MRPDisplay, AM.AMRPDetail>());
		protected static void Configure(WorkflowContext<MRPDisplay, AM.AMRPDetail> context)
		{
			#region Categories
			var otherCategory = context.Categories.CreateNew("CustomOther",
				category => category.DisplayName("Other"));			
			#endregion
			context.AddScreenConfigurationFor(screen =>
			{
				return screen
					.WithActions(actions =>
					{
						#region Other
						actions.Add(g => g.PurchaseButton, a => a.WithCategory(otherCategory));
						actions.Add(g => g.ManufactureButton, a => a.WithCategory(otherCategory));
						actions.Add(g => g.TransferButton, a => a.WithCategory(otherCategory));
						actions.Add(g => g.KitAssemblyButton, a => a.WithCategory(otherCategory));
						#endregion

						#region Inquiries
						actions.Add(g => g.MrpDetailInquiry, a => a.WithCategory(PredefinedCategory.Inquiries));
						#endregion

						#region Side Panels

						actions.AddNew("ShowMRPDetailInquiry", a => a
							.DisplayName("Results by Item")
							.IsSidePanelScreen(sp => sp
								.NavigateToScreen<MRPDetail>()
								.WithIcon("visibility")
								.WithAssignments(ass =>
								{
									ass.Add(nameof(AMRPDetail.InventoryID), e => e.SetFromField<AMRPDetail.inventoryID>());
									ass.Add(nameof(AMRPDetail.SiteID), e => e.SetFromField<AMRPDetail.siteID>());
								})));
						#endregion
					})
					.WithCategories(categories =>
					{						
						categories.Add(otherCategory);
						categories.Update(FolderType.InquiriesFolder, category => category.PlaceAfter(otherCategory));
					});
			});
		}

		/// <summary>
		/// Gets the display label and value for the Inventory ID field of the specified AMOrderCrossRef record.
		/// Returns empty string when Inventory CD is not available (do not expose numeric ID).
		/// </summary>
		/// <param name="rec"></param>
		/// <returns></returns>
		private static string GetInventoryFieldLabelAndValue(PXGraph graph, AMOrderCrossRef rec)
		{
			if (rec == null) return string.Empty;

			var cacheToUse = graph.Caches<AMOrderCrossRef>();
			if (cacheToUse == null) return string.Empty;

			var state = cacheToUse.GetStateExt<AMOrderCrossRef.inventoryID>(rec) as PXFieldState;
			string inventoryCD = null;
			if (state is PXStringState sState)
			{
				inventoryCD = sState.Value?.ToString();
			}

			if (string.IsNullOrEmpty(inventoryCD))
			{
				return string.Empty;
			}

			var label = PXUIFieldAttribute.GetDisplayName<AMOrderCrossRef.inventoryID>(cacheToUse);

			return $"{label} '{inventoryCD}'";
		}
	}

	/// <summary>
	/// The settings of the Create Transfer Order dialog box on the Inventory Planning Display (AM400000) form,
	/// which corresponds to the <see cref="MRPDisplay"/> graph.
	/// </summary>
	[Serializable]
    [PXCacheName("Plan Transfer Filter")]
    public class PlanTransferFilter : PXBqlTable, IBqlTable
    {
        #region OrderType
        public abstract class orderType : PX.Data.BQL.BqlString.Field<orderType> { }

        protected String _OrderType;
        [PXString(IsFixed = true, InputMask = ">aa")]
        [PXDefault(typeof(SOSetup.transferOrderType), PersistingCheck = PXPersistingCheck.Nothing)]
        [PXSelector(typeof (Search5<SOOrderType.orderType, InnerJoin<SOOrderTypeOperation,
            On<SOOrderTypeOperation.orderType, Equal<SOOrderType.orderType>,
                And<SOOrderTypeOperation.operation, Equal<SOOrderType.defaultOperation>>>,
            LeftJoin<SOSetupApproval, On<SOOrderType.orderType, Equal<SOSetupApproval.orderType>>>>,
            Where<SOOrderTypeOperation.iNDocType, Equal<INTranType.transfer>>,
            Aggregate<GroupBy<SOOrderType.orderType>>>))]
        [PXRestrictor(typeof (Where<SOOrderType.active, Equal<True>>), PX.Objects.SO.Messages.OrderTypeInactive)]
        [PXUIField(DisplayName = "Order Type")]
        public virtual String OrderType
        {
            get { return this._OrderType; }
            set { this._OrderType = value; }
        }
        #endregion
        #region OrderNbr
        public abstract class orderNbr : PX.Data.BQL.BqlString.Field<orderNbr> { }

        protected String _OrderNbr;
        [PXString(IsUnicode = true, InputMask = ">CCCCCCCCCCCCCCC")]
        [PXUIField(DisplayName = "Order Nbr.")]
        public virtual String OrderNbr
        {
            get { return this._OrderNbr; }
            set { this._OrderNbr = value; }
        }
        #endregion
        #region ToSiteID
        public abstract class toSiteID : PX.Data.BQL.BqlInt.Field<toSiteID> { }

        protected Int32? _ToSiteID;
        [PXDefault]
        [Site(DisplayName = "To Warehouse", DescriptionField = typeof (INSite.descr))]
        public virtual Int32? ToSiteID
        {
            get { return this._ToSiteID; }
            set { this._ToSiteID = value; }
        }
        #endregion
        #region FromSiteID
        public abstract class fromSiteID : PX.Data.BQL.BqlInt.Field<fromSiteID> { }

        protected Int32? _FromSiteID;
        [PXDefault]
        [Site(DisplayName = "From Warehouse", DescriptionField = typeof (INSite.descr))]
        public virtual Int32? FromSiteID
        {
            get { return this._FromSiteID; }
            set { this._FromSiteID = value; }
        }
        #endregion
    }

	/// <summary>
	/// The settings of the Create Purchase Order dialog box on the Inventory Planning Display (AM400000),
	/// which corresponds to the <see cref="MRPDisplay"/> graph.
	/// </summary>
	[Serializable]
    [PXCacheName("Plan Purchase Order Filter")]
    public class PlanPurchaseFilter : PXBqlTable, IBqlTable
    {
        #region OrderType
        public abstract class orderType : PX.Data.BQL.BqlString.Field<orderType> { }

        protected String _OrderType;
        [PXString(2, IsFixed = true)]
        [PXUnboundDefault(POOrderType.RegularOrder)]
        [POOrderType.List()]
        [PXUIField(DisplayName = "Order Type", Visibility = PXUIVisibility.SelectorVisible, Enabled = false)]
        public virtual String OrderType
        {
            get { return this._OrderType; }
            set { this._OrderType = value; }
        }
        #endregion
        #region OrderNbr
        public abstract class orderNbr : PX.Data.BQL.BqlString.Field<orderNbr> { }

        protected String _OrderNbr;
        [PXString(IsUnicode = true, InputMask = ">CCCCCCCCCCCCCCC")]
        [PXUIField(DisplayName = "Order Nbr.")]
        public virtual String OrderNbr
        {
            get { return this._OrderNbr; }
            set { this._OrderNbr = value; }
        }
        #endregion
        #region VendorID
        public abstract class vendorID : PX.Data.BQL.BqlInt.Field<vendorID> { }

        protected Int32? _VendorID;
        [POVendor(Visibility = PXUIVisibility.SelectorVisible, DescriptionField = typeof(Vendor.acctName), CacheGlobal = true, Filterable = true)]
        public virtual Int32? VendorID
        {
            get { return this._VendorID; }
            set { this._VendorID = value; }
        }
        #endregion
        #region VendorLocationID

        public abstract class vendorLocationID : PX.Data.BQL.BqlInt.Field<vendorLocationID> { }
        protected Int32? _VendorLocationID;
        [LocationActive(typeof(Where<Location.bAccountID, Equal<Current<PlanPurchaseFilter.vendorID>>,
            And<MatchWithBranch<Location.vBranchID>>>), DescriptionField = typeof(Location.descr), Visibility = PXUIVisibility.SelectorVisible,
            DisplayName = "Vendor Location")]
        [PXDefault(typeof(Coalesce<Search2<BAccountR.defLocationID,
            InnerJoin<CRLocation, On<CRLocation.bAccountID, Equal<BAccountR.bAccountID>, And<CRLocation.locationID, Equal<BAccountR.defLocationID>>>>,
            Where<BAccountR.bAccountID, Equal<Current<PlanPurchaseFilter.vendorID>>,
                And<CRLocation.isActive, Equal<True>,
                And<MatchWithBranch<CRLocation.vBranchID>>>>>,
            Search<CRLocation.locationID,
            Where<CRLocation.bAccountID, Equal<Current<PlanPurchaseFilter.vendorID>>,
            And<CRLocation.isActive, Equal<True>, And<MatchWithBranch<CRLocation.vBranchID>>>>>>), PersistingCheck = PXPersistingCheck.Nothing)]
        [PXFormula(typeof(Default<PlanPurchaseFilter.vendorID>))]
        public virtual Int32? VendorLocationID
        {
            get
            {
                return this._VendorLocationID;
            }
            set
            {
                this._VendorLocationID = value;
            }
        }
        #endregion
    }

	/// <summary>
	/// The settings of the Create Production Order dialog box on the Inventory Planning Display (AM400000),
	/// which corresponds to the <see cref="MRPDisplay"/> graph.
	/// </summary>
	[Serializable]
    [PXCacheName("Plan Production Order Filter")]
    public class PlanManufactureFilter : PXBqlTable, IBqlTable
    {
        #region OrderType
        public abstract class orderType : PX.Data.BQL.BqlString.Field<orderType> { }


        protected String _OrderType;
        [PXDefault(typeof(AMPSetup.defaultOrderType))]
        [AMOrderTypeField]
        [PXRestrictor(typeof(Where<AMOrderType.active, Equal<True>>), PX.Objects.SO.Messages.OrderTypeInactive)]
        [AMOrderTypeSelector]
        public virtual String OrderType
        {
            get { return this._OrderType; }
            set { this._OrderType = value; }
        }
        #endregion
    }

	/// <summary>
	/// The plan kit assembly filter.
	/// </summary>
	[Serializable]
	[PXCacheName("Plan Kit Assembly Filter")]
	public class PlanKitFilter : PXBqlTable, IBqlTable {}

    /// <summary>
	/// The filter for the Inventory Planning Display (AM400000) form, which corresponds to the <see cref="MRPDisplay"/> graph.
	/// </summary>
	[Serializable]
	[PXCacheName("MRP Display Filters")]
	public class MRPDisplayFilters : PXBqlTable, IBqlTable
	{

		#region RefNbr
		public abstract class refNbr : PX.Data.BQL.BqlString.Field<refNbr> { }

		protected String _RefNbr;
		[PXSelector(typeof(Search<AMRPDetailRelatedDocument.refNbr>))]
		[PXUIField(DisplayName = "Related Document", Visibility = PXUIVisibility.Visible)]
		public virtual String RefNbr
		{
			get
			{
				return this._RefNbr;
			}
			set
			{
				this._RefNbr = value;
			}
		}
		#endregion

		#region ParentRefNbr
		public abstract class parentRefNbr : PX.Data.BQL.BqlString.Field<parentRefNbr> { }

		protected String _ParentRefNbr;
		[PXSelector(typeof(Search<AMRPDetailRelatedParentDocument.parentRefNbr>))]
		[PXUIField(DisplayName = "Related Parent Document", Visibility = PXUIVisibility.Visible)]
		public virtual String ParentRefNbr
		{
			get
			{
				return this._ParentRefNbr;
			}
			set
			{
				this._ParentRefNbr = value;
			}
		}
		#endregion

		#region ProductRefNbr
		public abstract class productRefNbr : PX.Data.BQL.BqlString.Field<productRefNbr> { }

		protected String _ProductRefNbr;
		[PXSelector(typeof(Search<AMRPDetailRelatedProductDocument.productRefNbr>))]
		[PXUIField(DisplayName = "Related Product Document", Visibility = PXUIVisibility.Visible)]
		public virtual String ProductRefNbr
		{
			get
			{
				return this._ProductRefNbr;
			}
			set
			{
				this._ProductRefNbr = value;
			}
		}
		#endregion

	}
}
