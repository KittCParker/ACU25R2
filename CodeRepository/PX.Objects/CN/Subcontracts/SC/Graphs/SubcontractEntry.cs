using System;
using System.Collections;
using System.Linq;
using PX.Data;
using PX.Data.BQL;
using PX.Data.BQL.Fluent;
using PX.Objects.AP;
using PX.Objects.CM.Extensions;
using PX.Objects.CN.Common.Extensions;
using PX.Objects.CN.Common.Helpers;
using PX.Objects.CN.Subcontracts.PO.CacheExtensions;
using PX.Objects.CN.Subcontracts.SC.Views;
using PX.Objects.Common;
using PX.Objects.Common.Extensions;
using PX.Objects.CR;
using PX.Objects.CS;
using PX.Objects.IN;
using PX.Objects.PM;
using PX.Objects.PO;
using PoMessages = PX.Objects.PO.Messages;
using PmMessages = PX.Objects.PM.Messages;
using ScMessages = PX.Objects.CN.Subcontracts.SC.Descriptor.Messages;
using ScInfoMessages = PX.Objects.CN.Subcontracts.SC.Descriptor.InfoMessages;
using PX.Common;
using PX.Objects.Extensions.MultiCurrency;
using System.Collections.Generic;
using PX.Objects.CN.Subcontracts.SC.DAC;
using PX.Objects.Common.Attributes;
using PX.Objects.CN.Subcontracts.SC.Descriptor.Attributes;
using PX.Common.Extensions;

namespace PX.Objects.CN.Subcontracts.SC.Graphs
{
    public class SubcontractEntry : POOrderEntry
    {
        public CRAttributeList<POOrder> Answers;

        public SubcontractSetup SubcontractSetup;

        public SubcontractEntry()
        {
            FeaturesSetHelper.CheckConstructionFeature();
            UpdateDocumentSummaryFormLayout();
            UpdateDocumentDetailsGridLayout();
            RemoveShippingHandlers();
            AddSubcontractType();
        }

        [PXUIField]
        [PXDeleteButton(ConfirmationMessage = ScInfoMessages.SubcontractWillBeDeleted)]
        protected virtual IEnumerable delete(PXAdapter adapter)
        {
            Document.Delete(Document.Current);
            Save.Press();
            return adapter.Get();
        }

		[PXButton(CommitChanges = true), PXUIField(DisplayName = "Reopen Order", MapEnableRights = PXCacheRights.Select)]
		public override IEnumerable ReopenOrder(PXAdapter adapter)
		{
			ValidateClosedProject();

			Document.Current.Hold = true;
			Document.Current.Printed = false;
			Document.Current.Emailed = false;
			Document.Current.Cancelled = false;

			Document.Update(Document.Current);

			return adapter.Get();
		}

        public PXAction<POOrder> printSubcontract;
        [PXButton(CommitChanges = true)]
        [PXUIField(DisplayName = "Print", MapEnableRights = PXCacheRights.Select, MapViewRights = PXCacheRights.Select)]
        public virtual IEnumerable PrintSubcontract(
            PXAdapter adapter,
            [PXString]
            string reportID = null)
            => Report(adapter.Apply(a => a.Menu = "Print Subcontract"), null, "SC641000", false, true);

        public PXAction<POOrder> emailSubcontract;
        [PXButton(CommitChanges = true)]
        [PXUIField(DisplayName = "Email", MapEnableRights = PXCacheRights.Select, MapViewRights = PXCacheRights.Select)]
        public virtual IEnumerable EmailSubcontract(
            PXAdapter adapter,
            [PXString]
            string notificationCD = null) => Notification(adapter, notificationCD ?? "SUBCONTRACT");

		public PXAction<POOrder> subcontractAuditReport;
		[PXButton]
		[PXUIField(DisplayName = "Subcontract Audit", MapEnableRights = PXCacheRights.Select, MapViewRights = PXCacheRights.Select)]
		protected virtual IEnumerable SubcontractAuditReport(PXAdapter adapter)
		{
			if (Document.Current != null)
			{
				var parameters = new Dictionary<string, string>();
				parameters["SubcontractNumber"] = Document.Current.OrderNbr;
				throw new PXReportRequiredException(parameters, "SC644000", PXBaseRedirectException.WindowMode.NewWindow, "SC644000");
			}

			return adapter.Get();
		}

		protected virtual void _(Events.RowSelected<POSetup> e)
        {
	        PoSetupExt posetupExt = e.Row.GetExtension<PoSetupExt>();

			// Acuminator disable once PX1047 RowChangesInEventHandlersForbiddenForArgs [Update cached setup]
			e.Row.RequireOrderControlTotal = posetupExt.RequireSubcontractControlTotal;
		}

		protected virtual void _(Events.RowSelected<POOrder> e)
		{
			if (e.Row != null)
				subcontractAuditReport.SetEnabled(e.Cache.GetStatus(e.Row) != PXEntryStatus.Inserted);
		}

		protected virtual void _(Events.RowInserting<POShipAddress> args)
        {
            args.Cancel = true;
        }

        protected virtual void _(Events.RowInserting<POShipContact> args)
        {
            args.Cancel = true;
        }

        protected virtual void _(Events.RowUpdating<POOrder> args)
        {
            var purchaseOrder = args.NewRow;
            if (purchaseOrder != null)
            {
                purchaseOrder.OrderType = POOrderType.RegularSubcontract;
            }
        }

        [PXRemoveBaseAttribute(typeof(PXDefaultAttribute))]
        protected virtual void _(Events.CacheAttached<POOrder.siteID> e)
        {
        }

        [PXMergeAttributes(Method = MergeMethod.Merge)]
        [PXRemoveBaseAttribute(typeof(Objects.PO.PO.NumberingAttribute))]
        [AutoNumber(typeof(PoSetupExt.subcontractNumberingID), typeof(POOrder.orderDate))]
        protected virtual void _(Events.CacheAttached<POOrder.orderNbr> e)
        {
        }

		[PXMergeAttributes(Method = MergeMethod.Merge)]
		[PXUIField(DisplayName = "Canceled")]
		protected virtual void _(Events.CacheAttached<POLine.cancelled> e)
		{
		}

		[PXMergeAttributes(Method = MergeMethod.Merge)]
		[PXUIField(DisplayName = "Discount Percent", Visible = false)]
		protected virtual void _(Events.CacheAttached<POLine.discPct> e)
		{
		}

		[PXMergeAttributes(Method = MergeMethod.Merge)]
		[PXUIField(DisplayName = "Discount Amount", Visible = false)]
		protected virtual void _(Events.CacheAttached<POLine.curyDiscAmt> e)
		{
		}

		[PXMergeAttributes(Method = MergeMethod.Merge)]
		[PXDefault(true)]
		[PXUIField(DisplayName = "Manual Discount", Visible = false, IsReadOnly = true, Visibility = PXUIVisibility.Visible)]
		protected virtual void _(Events.CacheAttached<POLine.manualDisc> e)
		{
		}

		[PXMergeAttributes(Method = MergeMethod.Merge)]
		[PXUIField(DisplayName = "Discount Code", Visible = false, Enabled = false)]
		protected virtual void _(Events.CacheAttached<POLine.discountID> e)
		{
		}

		[PXMergeAttributes(Method = MergeMethod.Merge)]
		[PXUIField(DisplayName = "Discount Sequence", Visible = false, Enabled = false)]
		protected virtual void _(Events.CacheAttached<POLine.discountSequenceID> e)
		{
		}

		[PXMergeAttributes(Method = MergeMethod.Merge)]
		[PXUIField(DisplayName = "Line Discounts", Visible = false, Enabled = false)]
		protected virtual void _(Events.CacheAttached<POOrder.curyLineDiscTotal> e)
		{
		}

		[PXMergeAttributes(Method = MergeMethod.Merge)]
		[PXUIField(DisplayName = "Document Discounts", Visible = false, Enabled = false)]
		protected virtual void _(Events.CacheAttached<POOrder.curyDiscTot> e)
		{
		}

		[PXMergeAttributes(Method = MergeMethod.Merge)]
		[PXRemoveBaseAttribute(typeof(PXUIVerifyAttribute))]
		protected virtual void _(Events.CacheAttached<POLine.curyLineAmt> e)
		{
		}

		[PXMergeAttributes(Method = MergeMethod.Merge)]
		[PXRemoveBaseAttribute(typeof(PXSearchableAttribute))]
		[PXRemoveBaseAttribute(typeof(PXNoteAttribute))]
		[BorrowedNote(typeof(Subcontract), typeof(SubcontractEntry),
			ShowInReferenceSelector = true, Selector = typeof(Search<POOrder.noteID, Where<POOrder.orderType, Equal<POOrderType.regularSubcontract>>>))]
		[SubcontractSearchable]
		public virtual void _(Events.CacheAttached<POOrder.noteID> e) { }

		protected virtual void _(Events.RowInserted<POLine> args)
        {
            var orderLine = args.Row;
            if (orderLine != null)
            {
                orderLine.LineType = POLineType.Service;
            }
        }

		#region Qty verifying redefinition
		protected override void _(Events.FieldVerifying<POLine, POLine.orderQty> e)
		{
		}

		protected override void _(Events.FieldVerifying<POLine, POLine.orderedQty> e)
		{
		}

		protected override void _(Events.FieldVerifying<POLine, POLine.completedQty> e)
		{
		}

		protected override void _(Events.FieldVerifying<POLine, POLine.billedQty> e)
		{
		}

		protected override void _(Events.FieldVerifying<POLine, POLine.reqPrepaidQty> e)
		{
		}
		#endregion

		protected override void _(Events.FieldVerifying<POLine, POLine.inventoryID> e)
        {
			base._(e);
			RaiseErrorIfReceiptIsRequired((int?) e.NewValue);
        }

        protected override void POOrder_ExpectedDate_FieldVerifying(PXCache cache, PXFieldVerifyingEventArgs args)
        {
            if (Transactions.Any())
            {
                Document.Ask(PoMessages.Warning, ScMessages.SubcontractStartDateChangeConfirmation,
                    MessageButtons.YesNo, MessageIcon.Question);
            }
        }

        protected override void POOrder_OrderDate_FieldVerifying(PXCache cache, PXFieldVerifyingEventArgs args)
        {
            if (Transactions.Any())
            {
                Document.Ask(PoMessages.Warning, ScMessages.SubcontractDateChangeConfirmation,
                    MessageButtons.YesNo, MessageIcon.Question);
            }
        }

        protected override void POOrder_OrderType_FieldDefaulting(PXCache cache, PXFieldDefaultingEventArgs args)
        {
            args.NewValue = POOrderType.RegularSubcontract;
        }

        protected override void POOrder_RowSelected(PXCache cache, PXRowSelectedEventArgs args)
        {
			POSetup.Current.OrderRequestApproval = SubcontractSetupApproval.IsActive;
			base.POOrder_RowSelected(cache, args);
            if (POSetup.Current != null && args.Row is POOrder order)
            {
                var setupExtension = POSetup.Current.GetExtension<PoSetupExt>();
                SetDefaultPurchaseOrderPreferences();
                UpdatePurchaseOrderBasedOnPreferences(cache, order, setupExtension);
            }
        }

        protected override void POOrder_RowDeleting(PXCache cache, PXRowDeletingEventArgs args)
        {
            var purchaseOrder = (POOrder) args.Row;
            if (purchaseOrder == null)
            {
                return;
            }
            ValidateSubcontractOnDelete(purchaseOrder);
        }

        protected override void POOrder_RowUpdated(PXCache cache, PXRowUpdatedEventArgs args)
        {
            if (args.Row is POOrder order)
            {
				var setupApproval = SetupApproval.SelectSingle();
				if (setupApproval != null)
				{
					setupApproval.IsActive = SubcontractSetupApproval.IsActive;
				}
				
				SetControlTotalIfRequired(cache, order);
				// Acuminator disable once PX1074 SetupNotEnteredExceptionInEventHandlers [Justification: disabled in base function]
				base.POOrder_RowUpdated(cache, args);
            }
        }

        protected override void POLine_CuryUnitCost_FieldDefaulting(PXCache cache, PXFieldDefaultingEventArgs args)
        {
            if (!SkipCostDefaulting && args.Row is POLine subcontractLine)
            {
                var subcontract = Document.Current;
                args.NewValue = GetCurrencyUnitCost(subcontract, subcontractLine, cache);
                if (subcontractLine.InventoryID != null && subcontract?.VendorID != null)
                {
                    APVendorPriceMaint.CheckNewUnitCost<POLine, POLine.curyUnitCost>(
                        cache, subcontractLine, args.NewValue);
                }
            }
        }

		public override bool GetRequireControlTotal(string aOrderType)
        {
            if (aOrderType == POOrderType.RegularSubcontract)
            {
                PoSetupExt posetupExt = POSetup.Cache.GetExtension<PoSetupExt>(POSetup.Current);
                return posetupExt?.RequireSubcontractControlTotal == true;
            }

            return base.GetRequireControlTotal(aOrderType);
        }

        private void SetControlTotalIfRequired(PXCache cache, POOrder order)
        {
            if (order.Cancelled == false
                && POSetup.Current.RequireOrderControlTotal == false
                && order.CuryOrderTotal != order.CuryControlTotal)
            {
                var controlTotal = order.CuryOrderTotal.IsNullOrZero()
                    ? decimal.Zero
                    : order.CuryOrderTotal;
                cache.SetValueExt<POOrder.curyControlTotal>(order, controlTotal);
            }
        }

        private static void UpdatePurchaseOrderBasedOnPreferences(PXCache cache, POOrder order, PoSetupExt setup)
        {
            var isControlTotalVisible = setup.RequireSubcontractControlTotal == true;
            PXUIFieldAttribute.SetVisible<POOrder.curyControlTotal>(cache, order, isControlTotalVisible);
        }

        private void RaiseErrorIfReceiptIsRequired(int? inventoryID)
        {
            InventoryItem item = InventoryItem.PK.Find(this, inventoryID);
            if (item != null)
            {
                if (item.StkItem == true || item.NonStockReceipt == true)
                {
                    var ex = new PXSetPropertyException(item, ScMessages.ItemRequiringReceiptIsNotSupported);
                    ex.ErrorValue = item.InventoryCD;

                    throw ex;
                }
            }
        }

        private void SetDefaultPurchaseOrderPreferences()
        {
            POSetup.Current.UpdateSubOnOwnerChange = false;
            POSetup.Current.AutoReleaseAP = false;
            POSetup.Current.UpdateSubOnOwnerChange = false;
        }

        private void UpdateDocumentSummaryFormLayout()
        {
            PXUIFieldAttribute.SetDisplayName<POOrder.orderNbr>(Document.Cache,
                ScMessages.Subcontract.SubcontractNumber);
            PXUIFieldAttribute.SetDisplayName<POOrder.expectedDate>(Document.Cache, ScMessages.Subcontract.StartDate);
            PXUIFieldAttribute.SetDisplayName<POOrder.curyOrderTotal>(Document.Cache,
                ScMessages.Subcontract.SubcontractTotal);
            PXUIFieldAttribute.SetDisplayName<POLine.receivedQty>(Transactions.Cache,
                ScMessages.Subcontract.ReceivedQty);
        }

        private void UpdateDocumentDetailsGridLayout()
        {
            PXUIFieldAttribute.SetVisible<POOrder.orderType>(Document.Cache, null, false);
            PXUIFieldAttribute.SetDisplayName<POLine.promisedDate>(Transactions.Cache, ScMessages.Subcontract.StartDate);
            PXUIFieldAttribute.SetVisible<POLine.rcptQtyAction>(Transactions.Cache, null, false);
            PXUIFieldAttribute.SetVisible<POLine.requestedDate>(Transactions.Cache, null, false);
            PXUIFieldAttribute.SetVisible<POLine.promisedDate>(Transactions.Cache, null, false);
            PXUIFieldAttribute.SetVisible<POLine.completed>(Transactions.Cache, null, false);
            PXUIFieldAttribute.SetVisible<POLine.cancelled>(Transactions.Cache, null, false);
            PXUIFieldAttribute.SetVisible<POLine.pONbr>(Transactions.Cache, null, false);
            PXUIFieldAttribute.SetVisible<POLine.baseOrderQty>(Transactions.Cache, null, true);
            PXUIFieldAttribute.SetVisible<POLine.receivedQty>(Transactions.Cache, null, false);
        }

        private void RemoveShippingHandlers()
        {
            RowInserted.RemoveHandler<POOrder>(POOrder_RowInserted);
            FieldUpdated.RemoveHandler<POOrder.shipDestType>(POOrder_ShipDestType_FieldUpdated);
            FieldUpdated.RemoveHandler<POOrder.siteID>(POOrder_SiteID_FieldUpdated);
            FieldUpdated.RemoveHandler<POOrder.shipToLocationID>(POOrder_ShipToLocationID_FieldUpdated);
        }

        private decimal? GetCurrencyUnitCost(POOrder subcontract, POLine subcontractLine, PXCache cache)
        {
            if (subcontractLine.ManualPrice == true || subcontractLine.UOM == null ||
                subcontractLine.InventoryID == null || subcontract?.VendorID == null)
            {
                return subcontractLine.CuryUnitCost.GetValueOrDefault();
            }
			CurrencyInfo currencyinfo = FindImplementation<IPXCurrencyHelper>().GetCurrencyInfo(subcontract.CuryInfoID);
            return APVendorPriceMaint.CalculateUnitCost(
                cache, subcontractLine.VendorID, subcontract.VendorLocationID, subcontractLine.InventoryID,
                subcontractLine.SiteID, currencyinfo.GetCM(), subcontractLine.UOM, subcontractLine.OrderQty,
                subcontract.OrderDate.GetValueOrDefault(), subcontractLine.CuryUnitCost);
        }

        private void AddSubcontractType()
		{
			if (IsSubcontractAlreadyExists()) return;

			var allowedValues = POOrderType.RegularSubcontract.CreateArray();
			PXStringListAttribute.AppendList<POOrder.orderType>(Document.Cache, null, allowedValues, allowedValues);
		}

		private bool IsSubcontractAlreadyExists()
		{
			var stringListAttributes = Document.Cache.GetAttributes<POOrder.orderType>().OfType<PXStringListAttribute>();

			foreach (PXStringListAttribute attribute in stringListAttributes)
			{
				var existingAllowedValues = attribute.GetAllowedValues(Document.Cache);
				if (Array.IndexOf(existingAllowedValues, POOrderType.RegularSubcontract) > 0)
				{
					return true;
				}
			}
			return false;
		}

		private void ValidateSubcontractOnDelete(POOrder purchaseOrder)
        {
            if (purchaseOrder.Hold != true && purchaseOrder.Behavior == POBehavior.ChangeOrder)
            {
                throw new PXException(ScMessages.CanNotDeleteWithChangeOrderBehavior);
            }
            if (GetSubcontractReceiptsCount(purchaseOrder) > 0)
            {
                throw new PXException(ScMessages.SubcontractHasReceiptsAndCannotBeDeleted);
            }
            if (GetSubcontractBillsReleasedCount(purchaseOrder) > 0)
            {
                throw new PXException(ScMessages.SubcontractHasBillsReleasedAndCannotBeDeleted);
            }
            if (GetSubcontractBillsGeneratedCount(purchaseOrder) > 0)
            {
                throw new PXException(ScMessages.SubcontractHasBillsGeneratedAndCannotBeDeleted);
            }
            Transactions.View.SetAnswer(ScMessages.SubcontractLineLinkedToSalesOrderLine, WebDialogResult.OK);
        }

		public virtual void ValidateClosedProject()
		{
			var doc = Document.Current;

			if (doc.HasMultipleProjects == true)
			{
				var closedProject = SelectFrom<POOrder>
					.InnerJoin<POLine>.On<POLine.FK.Order>
					.InnerJoin<PMProject>.On<POLine.FK.Project>
					.Where<POOrder.orderType.IsEqual<P.AsString>
						.And<POOrder.orderNbr.IsEqual<P.AsString>>
						.And<PMProject.status.IsEqual<ProjectStatus.closed>>>
					.View.ReadOnly
					.SelectWindowed(this, 0, 1, doc.OrderType, doc.OrderNbr)
					.FirstOrDefault();

				if (closedProject != null)
				{
					var projectCD = closedProject.GetItem<PMProject>().ContractCD.Trim();
					throw new PXException(PXMessages.LocalizeFormat(PmMessages.ClosedProject, projectCD));
				}
			}

			var project = PMProject.PK.Find(this, doc.ProjectID);
			if (project?.Status == ProjectStatus.Closed)
				throw new PXException(PXMessages.LocalizeFormat(PmMessages.ClosedProject, project.ContractCD.Trim()));
		}

        private int? GetSubcontractReceiptsCount(POOrder purchaseOrder)
        {
            return PXSelectGroupBy<POOrderReceipt,
                Where<POOrderReceipt.pONbr, Equal<Required<POOrder.orderNbr>>,
                    And<POOrderReceipt.pOType, Equal<Required<POOrder.orderType>>>>,
                Aggregate<Count>>.Select(this, purchaseOrder.OrderNbr, purchaseOrder.OrderType).RowCount;
        }

        private int? GetSubcontractBillsReleasedCount(POOrder purchaseOrder)
        {
            return PXSelectGroupBy<APTran,
                Where<APTran.pONbr, Equal<Required<POOrder.orderNbr>>,
                    And<APTran.pOOrderType, Equal<Required<POOrder.orderType>>,
                    And<APTran.released, Equal<True>>>>,
                Aggregate<Count>>.Select(this, purchaseOrder.OrderNbr, purchaseOrder.OrderType).RowCount;
        }

        private int? GetSubcontractBillsGeneratedCount(POOrder purchaseOrder)
        {
            return PXSelectGroupBy<APTran,
                Where<APTran.pONbr, Equal<Required<POOrder.orderNbr>>,
                    And<APTran.pOOrderType, Equal<Required<POOrder.orderType>>>>,
                Aggregate<Count>>.Select(this, purchaseOrder.OrderNbr, purchaseOrder.OrderType).RowCount;
        }

		protected override void ValidateBeforeOpen()
		{
			if (!POOrderEntryExt.IsCommitmentsEnabled(this)) return;

			var errors = new List<PXException>();

			foreach (POLine line in Transactions.Select())
			{
				var error = POOrderEntryExt.ValidateProjectRelatedLineExpenseAccount(this, Transactions.Cache, line);

				if (error != null)
					errors.Add(error);
			}

			var subcontract = Document.Current;
			if (errors.Any() || subcontract.IsNull())
				throw new PXException(PmMessages.FailedToCreateCommitments);

			if (subcontract.UnbilledOrderTotal < Decimal.Zero && subcontract.Hold == false)
			{
				throw new PXRowPersistingException(typeof(POOrder.unbilledOrderTotal).Name, null,
					PmMessages.SubcontractTotalUnbilledAmountCannotBeNegative, nameof(POOrder.unbilledOrderTotal));
			}
			if (subcontract.UnbilledOrderQty < Decimal.Zero && subcontract.Hold == false)
			{
				throw new PXRowPersistingException(typeof(POOrder.unbilledOrderQty).Name, null,
					PmMessages.SubcontractTotalUnbilledQuantityCannotBeNegative, nameof(POOrder.unbilledOrderQty));
			}
		}

        protected override bool IsMigrationModeAllowed => true;

		protected override string GetPOOrderAPDocStatusText()
		{
			return GetAPDocStatusText(GetPOOrderAPDocTranSigned(false), GetPOOrderAPDocTranSigned(true));
		}

		protected virtual string GetAPDocStatusText(PX.Objects.PO.APTranSigned apTranTotal, PX.Objects.PO.APTranSigned apTranReleased)
		{
			int documentCuryPrecision = GetFieldPrecision<PX.Objects.PO.APTranSigned, PX.Objects.PO.APTranSigned.signedCuryTranAmt>(apTranTotal);
			int baseCuryPrecision = GetFieldPrecision<PX.Objects.PO.APTranSigned, PX.Objects.PO.APTranSigned.pOPPVAmt>(apTranTotal);

			var total = GetAPDocStatusValues(apTranTotal);
			var released = GetAPDocStatusValues(apTranReleased);

			if (PXAccess.FeatureInstalled<FeaturesSet.inventory>())
			{
				return PXMessages.LocalizeFormatNoPrefix(
					ScMessages.StatusTotalBilledTotalPPV,
					FormatQty(total.TotalBilledQty),
					FormatAmt(total.TotalBilledAmt, documentCuryPrecision),
					FormatAmt(released.TotalBilledAmt, documentCuryPrecision),
					FormatAmt(total.TotalPPVAmt, baseCuryPrecision));
			}
			else
			{
				return PXMessages.LocalizeFormatNoPrefix(
					ScMessages.StatusTotalBilled,
					FormatQty(total.TotalBilledQty),
					FormatAmt(total.TotalBilledAmt, documentCuryPrecision),
					FormatAmt(released.TotalBilledAmt, documentCuryPrecision));
			}
		}
	}
}
