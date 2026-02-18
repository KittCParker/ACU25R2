using System;
using System.Linq;
using System.Collections;
using System.Collections.Generic;
using PX.Data;
using PX.Data.BQL;
using PX.Data.BQL.Fluent;
using PX.Objects.Common;
using PX.Objects.Common.Exceptions;
using PX.Objects.IN;
using PX.Objects.CM;
using PX.Objects.CS;
using PX.Objects.AM.Attributes;
using PX.Objects.GL;
using PX.Objects.AM.GraphExtensions;
using static PX.Objects.AM.ProductionTransactionHelper;
using PX.Objects.Common.Extensions;

namespace PX.Objects.AM
{
    public class MaterialEntry : AMBatchEntryBase
    {
        public PXSelectJoin<AMBatch,
			InnerJoinSingleTable<Branch, On<AMBatch.branchID, Equal<Branch.branchID>>>,
			Where<AMBatch.docType, Equal<AMDocType.material>,
				And<Branch.baseCuryID, Equal<Current<AccessInfo.baseCuryID>>>>> batch;
        [PXImport(typeof(AMBatch))]
        public PXSelect<AMMTran, Where<AMMTran.docType, Equal<Current<AMBatch.docType>>, And<AMMTran.batNbr, Equal<Current<AMBatch.batNbr>>>>> transactions;

        [PXCopyPasteHiddenView]
        public PXSelect<AMMTranSplit, Where<AMMTranSplit.docType, Equal<Current<AMMTran.docType>>, And<AMMTranSplit.batNbr, Equal<Current<AMMTran.batNbr>>, And<AMMTranSplit.lineNbr, Equal<Current<AMMTran.lineNbr>>>>>> splits;

        //for cache attached only
        [PXHidden]
        [PXCopyPasteHiddenView]
        public PXSelect<AMProdMatl> ProdMaterial;

        public MaterialEntry()
        {
            GL.OpenPeriodAttribute.SetValidatePeriod<AMBatch.finPeriodID>(batch.Cache, null, GL.PeriodValidation.DefaultSelectUpdate);
        }

        private bool _skipReleasedReferenceDocsCheck;
        public bool IsInternalQtySet;
        internal bool IsInternalCall;

        private bool LotSerialFeatureEnabled => PXAccess.FeatureInstalled<FeaturesSet.lotSerialTracking>();

        public LineSplittingExtension LineSplittingExt => FindImplementation<LineSplittingExtension>();

        // Acuminator disable once PX1016 ExtensionDoesNotDeclareIsActiveMethod extension should be constantly active
        public class LineSplittingExtension : AMBatchLineSplittingExtension<MaterialEntry>
        {
            #region Event Handlers
            #region AMMTran
            protected override void EventHandler(AbstractEvents.IRowUpdated<AMMTran> e)
            {
                base.EventHandler(e);

                if (e.Row != null
                    && e.Row.InventoryID.GetValueOrDefault() != 0
                    && e.Row.SiteID.GetValueOrDefault() != 0
                    && !string.IsNullOrWhiteSpace(e.Row.ProdOrdID)
                    && e.Row.OperationID != null)
                {
                    if (e.OldRow != null && e.OldRow.ParentLotSerialNbr != e.Row.ParentLotSerialNbr)
                        foreach (AMMTranSplit split in PXParentAttribute.SelectSiblings(SplitCache, (AMMTranSplit)e.Row, typeof(AMMTran)))
                            split.ParentLotSerialNbr = e.Row.ParentLotSerialNbr;
                }
            }
            #endregion
            #region AMMTranSplit
            protected override void EventHandler(AbstractEvents.IRowUpdated<AMMTranSplit> e)
            {
                base.EventHandler(e);

                if (e.Row != null)
                    foreach (AMMTranSplit split in PXParentAttribute.SelectSiblings(SplitCache, e.Row, typeof(AMMTran)))
                        if (split.ParentLotSerialNbr != e.Row.ParentLotSerialNbr && LineCurrent != null)
                            LineCurrent.ParentLotSerialNbr = null;
            }

            protected override void EventHandler(AbstractEvents.IFieldDefaulting<AMMTranSplit, AMMTranSplit.invtMult, short?> e)
            {
                if (LineCurrent == null || e.Row == null || e.Row.LineNbr != LineCurrent.LineNbr)
                    return;

                if (e.Row?.DocType == AMDocType.Material && LineCurrent.IsByproduct == true)
                {
                    e.NewValue = AMTranType.InvtMult(e.Row.TranType ?? AMTranType.Issue);
                    e.Cancel = true;
                }
                else
                {
                    e.NewValue = LineCurrent.InvtMult;
                }

            }

			public override void UpdateParent(AMMTran line, AMMTranSplit newSplit, AMMTranSplit oldSplit, out decimal baseQty)
			{
				string lotSerial = line.LotSerialNbr;
				base.UpdateParent(line, newSplit, oldSplit, out baseQty);
				InventoryItem inventoryItem = (InventoryItem)PXSelectorAttribute.Select<AMMTran.inventoryID>(Base.Caches<AMMTran>(), line);
				if (!line.IsByproduct.GetValueOrDefault() && inventoryItem.ValMethod == INValMethod.Specific && line.LotSerialNbr != null
					&& lotSerial != line.LotSerialNbr && (line.BaseQty < 0 || line.TranAmt < 0))
				{
					Base.transactions.Cache.RaiseFieldDefaulting<AMMTran.unitCost>(line, out var _);
				}
			}

			public override void Initialize()
			{
				base.Initialize();
				Base.RowUpdating.AddAbstractHandler<AMMTranSplit>(EventHandler);				
			}
			protected virtual void EventHandler(AbstractEvents.IRowUpdating<AMMTranSplit> e)
			{
				if (e.NewRow?.Qty == null || e.Row == null)
				{
					return;
				}
				e.NewRow.Qty = Math.Abs(e.NewRow.Qty ?? 0m);
			}
            #endregion
            #endregion
        }

        // Acuminator disable once PX1016 ExtensionDoesNotDeclareIsActiveMethod extension should be constantly active
        public class ItemAvailabilityExtension : AMBatchItemAvailabilityExtension<MaterialEntry>
        {
            public override void Initialize()
            {
                base.Initialize();
                Base.RowUpdated.AddAbstractHandler<AMMTran>(EventHandler);
            }

            protected virtual void EventHandler(AbstractEvents.IRowUpdated<AMMTran> e)
            {
                if (e.Row == null || PXLongOperation.Exists(Base.UID))
                    return;

                if (e.Row.InventoryID.GetValueOrDefault() != 0 &&
                    e.Row.SiteID.GetValueOrDefault() != 0 &&
                    !string.IsNullOrWhiteSpace(e.Row.ProdOrdID) &&
                    e.Row.OperationID != null)
                {
                    if (FetchWithLineUOM(e.Row, excludeCurrent: e.Row?.Released != true, e.Row.CostCenterID) is IStatus availability)
                        Check(e.Row, availability);
                }
            }

            protected override void Check(ILSMaster row, IStatus availability)
            {
                if (row != null && row.BaseQty.GetValueOrDefault() != 0)
                {
                    foreach (var errorInfo in GetCheckErrorsQtyOnHand(row, availability))
                        RaiseQtyExceptionHandling(row, errorInfo, row.Qty);
                }

                //base.Check(row, availability);
            }

			public override IEnumerable<PXExceptionInfo> GetCheckErrors(ILSMaster row, int? costCenterID)
			{
				if (row != null && row.InvtMult == -1 && row.BaseQty > 0m)
				{
					IStatus availability = FetchWithLineUOM((AMMTran)row, excludeCurrent: true, costCenterID);

					return GetCheckErrorsQtyOnHand(row, availability);
				}
				return Array.Empty<PXExceptionInfo>();
			}

			protected virtual IEnumerable<PXExceptionInfo> GetCheckErrorsQtyOnHand(ILSMaster row, IStatus availability)
            {
                if (!IsAvailableOnHandQty(row, availability))
                {
                    string message = GetErrorMessageQtyOnHand(GetStatusLevel(availability));

                    if (message != null)
                        yield return new PXExceptionInfo(PXErrorLevel.RowWarning, message);
                }
            }

            protected virtual bool IsAvailableOnHandQty(ILSMaster row, IStatus availability)
            {
                //QtyOnHand should have already been converted to the Trans UOM so don't use BaseQty - use Qty to compare
                if (row.InvtMult == -1 && row.Qty > 0m && availability != null)
                    if (availability.QtyOnHand - row.Qty < 0m && Base.batch.Current?.Released == false)
                        return false;

                return true;
            }
		}

		#region ItemAvailability
		public ItemAvailabilityExtension ItemAvailabilityExt => FindImplementation<ItemAvailabilityExtension>();

		#endregion

		#region Buttons

		public PXAction<AMBatch> release;
        [PXUIField(DisplayName = Messages.Release, MapEnableRights = PXCacheRights.Update, MapViewRights = PXCacheRights.Update)]
        [PXProcessButton]
        public virtual IEnumerable Release(PXAdapter adapter)
        {
            PXCache cache = batch.Cache;
            List<AMBatch> list = new List<AMBatch>();
            foreach (AMBatch amdoc in adapter.Get<AMBatch>())
            {
                if (amdoc.Hold == false && amdoc.Released == false)
                {
                    cache.Update(amdoc);
                    list.Add(amdoc);
                }
            }
            if (list.Count == 0)
            {
                throw new PXException(PX.Objects.IN.Messages.Document_Status_Invalid);
            }
            Save.Press();

            PXLongOperation.StartOperation(this,
                delegate ()
                {
                    AMDocumentRelease.ReleaseDoc(list);
                });

            return list;
        }

        public PXAction<AMBatch> ReleaseMatlWizard;
        [PXUIField(DisplayName = Messages.AddMaterials, MapEnableRights = PXCacheRights.Select, MapViewRights = PXCacheRights.Select)]
        [PXButton]
        public virtual IEnumerable releaseMatlWizard(PXAdapter adapter)
        {
            throw new PXRedirectRequiredException(PXGraph.CreateInstance<MatlWizard1>(), Messages.MaterialTransactionWizard);
        }

        #endregion
        public override void InitCacheMapping(Dictionary<Type, Type> map)
        {
            base.InitCacheMapping(map);

            this.Caches.AddCacheMapping(typeof(INLotSerialStatusByCostCenter), typeof(INLotSerialStatusByCostCenter));
        }

		/// <summary>
		/// During line or batch delete, do we skip deleting the any unreleased related documents.
		/// Default is false as in most cases we will delete related documents. (Only exist on re-release)
		/// </summary>
		public bool SkipReferenceDelete;
		public override void Persist()
        {
            if (!SkipReferenceDelete && ReferenceDeleteGraph.ContainsDeletes<AMBatch, AMMTran>(this))
            {
                using (var ts = new PXTransactionScope())
                {
                    ReferenceDeleteGraph.DeleteReferenceTransactions(this);
                    base.Persist();
                    ts.Complete();
                }

                return;
            }

            base.Persist();
        }

        #region AMBatch Events
        protected virtual void AMBatch_DocType_FieldDefaulting(PXCache cache, PXFieldDefaultingEventArgs e)
        {
            e.NewValue = AMDocType.Material;
        }

        protected virtual void AMBatch_RowDeleting(PXCache sender, PXRowDeletingEventArgs e)
        {
            var row = (AMBatch)e.Row;
            if (row == null)
            {
                return;
            }

            _skipReleasedReferenceDocsCheck = true;

            if (string.IsNullOrWhiteSpace(row.OrigBatNbr) && ReferenceDeleteGraph.HasReleasedReferenceDocs(this, row))
            {
                throw new PXException(Messages.ReleasedBatchExist);
            }
        }

        protected virtual void AMBatch_RowUpdated(PXCache sender, PXRowUpdatedEventArgs e)
        {
            AMBatch ambatch = (AMBatch)e.Row;

            if (ambatch == null)
            {
                return;
            }

            if (ampsetup.Current.RequireControlTotal == false)
            {
                if (PXCurrencyAttribute.IsNullOrEmpty(((AMBatch)e.Row).TotalAmount) == false)
                {
                    sender.SetValue<AMBatch.controlAmount>(e.Row, ((AMBatch)e.Row).TotalAmount);
                }
                else
                {
                    sender.SetValue<AMBatch.controlAmount>(e.Row, 0m);
                }

                if (PXCurrencyAttribute.IsNullOrEmpty(((AMBatch)e.Row).TotalQty) == false)
                {
                    sender.SetValue<AMBatch.controlQty>(e.Row, ((AMBatch)e.Row).TotalQty);
                }
                else
                {
                    sender.SetValue<AMBatch.controlQty>(e.Row, 0m);
                }
            }

            if (((AMBatch)e.Row).Hold == false && ((AMBatch)e.Row).Released == false)
            {
                if ((bool)ampsetup.Current.RequireControlTotal)
                {
                    if (((AMBatch)e.Row).TotalAmount != ((AMBatch)e.Row).ControlAmount)
                    {
                        sender.RaiseExceptionHandling<AMBatch.controlAmount>(e.Row, ((AMBatch)e.Row).ControlAmount, new PXSetPropertyException(PX.Objects.IN.Messages.DocumentOutOfBalance));
                    }
                    else
                    {
                        sender.RaiseExceptionHandling<AMBatch.controlAmount>(e.Row, ((AMBatch)e.Row).ControlAmount, null);
                    }

                    if (((AMBatch)e.Row).TotalQty != ((AMBatch)e.Row).ControlQty)
                    {
                        sender.RaiseExceptionHandling<AMBatch.controlQty>(e.Row, ((AMBatch)e.Row).ControlQty, new PXSetPropertyException(PX.Objects.IN.Messages.DocumentOutOfBalance));
                    }
                    else
                    {
                        sender.RaiseExceptionHandling<AMBatch.controlQty>(e.Row, ((AMBatch)e.Row).ControlQty, null);
                    }
                }
            }

            if (!sender.ObjectsEqual<AMMTran.tranDate>(e.Row, e.OldRow))
            {
                foreach (var tran in PXParentAttribute.SelectChildren(transactions.Cache, e.Row, typeof(AMBatch)))
                {
                    transactions.Cache.MarkUpdated(tran);
                }
            }
        }

        protected virtual void AMBatch_RowSelected(PXCache sender, PXRowSelectedEventArgs e)
        {
            if (e.Row == null)
            {
                return;
            }

            var editablebatch = ((AMBatch)e.Row).EditableBatch.GetValueOrDefault();

            release.SetEnabled(e.Row != null && ((AMBatch)e.Row).Hold == false && editablebatch);

            sender.AllowInsert = true;
            sender.AllowUpdate = editablebatch;
            sender.AllowDelete = editablebatch;

            transactions.Cache.AllowInsert =
                transactions.Cache.AllowUpdate =
                    transactions.Cache.AllowDelete = editablebatch;

            splits.Cache.AllowInsert =
                splits.Cache.AllowUpdate =
                    splits.Cache.AllowDelete = editablebatch;

            PXUIFieldAttribute.SetVisible<AMBatch.controlQty>(sender, e.Row, (ampsetup.Current.RequireControlTotal ?? false));
            PXUIFieldAttribute.SetVisible<AMBatch.controlAmount>(sender, e.Row, (ampsetup.Current.RequireControlTotal ?? false));
            PXUIFieldAttribute.SetEnabled<AMBatch.status>(sender, e.Row, false);
            PXUIFieldAttribute.SetEnabled<AMBatch.hold>(sender, e.Row, editablebatch);
            PXUIFieldAttribute.SetEnabled<AMBatch.finPeriodID>(sender, e.Row, editablebatch);
            PXUIFieldAttribute.SetEnabled<AMBatch.controlQty>(sender, e.Row, (ampsetup.Current.RequireControlTotal ?? false) && editablebatch);
            PXUIFieldAttribute.SetEnabled<AMBatch.controlAmount>(sender, e.Row, (ampsetup.Current.RequireControlTotal ?? false) && editablebatch);

            _skipReleasedReferenceDocsCheck = false;
        }

		protected virtual void _(Events.RowPersisting<AMBatch> e, PXRowPersisting baseMethod)
		{
			if (baseMethod != null)
			{
			baseMethod.Invoke(e.Cache, e.Args);
			}
			CheckForUnreleasing(e);
		}

		protected virtual void CheckForUnreleasing(Events.RowPersisting<AMBatch> e)
		{
			ProductionTransactionHelper.CheckForUnreleasedBatches(e);
		}

        #endregion

        #region AMMTran Events

        protected virtual void AMMTran_RowSelected(PXCache sender, PXRowSelectedEventArgs e)
        {
            AMMTran ammTran = (AMMTran)e.Row;
            if (ammTran == null)
            {
                return;
            }

            bool unitCostEnabled = ammTran.TranType == AMTranType.Receipt && ammTran.IsByproduct.GetValueOrDefault() &&
                                   ammTran.Qty.GetValueOrDefault() < 0 && !ammTran.Released.GetValueOrDefault();
            PXUIFieldAttribute.SetEnabled<AMMTran.unitCost>(sender, e.Row, unitCostEnabled);

            //Reference only exists if batch release attempted but not completed (user needs to delete the line and readd new line)
            if (ammTran.HasReference ?? false)
            {
                //Disable all fields
                PXUIFieldAttribute.SetEnabled(sender, e.Row, false);
            }

            PXUIFieldAttribute.SetVisible<AMMTran.parentLotSerialNbr>(sender, e.Row, LotSerialFeatureEnabled);
        }

        protected virtual void AMMTran_RowDeleting(PXCache sender, PXRowDeletingEventArgs e)
        {
            var row = (AMMTran)e.Row;
            if (row == null)
            {
                return;
            }

            //Only prompt when a non referenced batch
            if (batch.Current != null && string.IsNullOrWhiteSpace(batch.Current.OrigBatNbr)
                && row.DocType == batch.Current.DocType && row.BatNbr == batch.Current.BatNbr
                && !_skipReleasedReferenceDocsCheck
                && ReferenceDeleteGraph.HasReleasedReferenceDocs(this, row))
            {
                throw new PXException(Messages.ReleasedTransactionExist);
            }
        }

        protected virtual void _(Events.FieldUpdated<AMMTran, AMMTran.operationID> e)
        {
            if (e.Row?.OperationID == null || e.Row.InventoryID == null || IsInternalCall)
            {
                return;
            }

            SetItemFields(e.Cache, e.Row);
            object newValue = e.Row.InventoryID;
            e.Cache.RaiseFieldVerifying<AMMTran.inventoryID>(e.Row, ref newValue);
        }

        protected virtual void AMMTran_ProdOrdID_FieldUpdated(PXCache cache, PXFieldUpdatedEventArgs e)
        {
            var ammtran = (AMMTran)e.Row;
            if (ammtran == null)
            {
                return;
            }

            cache.SetDefaultExt<AMMTran.wIPAcctID>(e.Row);
            cache.SetDefaultExt<AMMTran.wIPSubID>(e.Row);

            //if prodordid was changed after inventory, need to refetch the prodmatl record
            if (!string.IsNullOrWhiteSpace(ammtran.ProdOrdID) && ammtran.OperationID != null && ammtran.InventoryID != null)
            {
                SetItemFields(cache, ammtran);
            }

            var prodItem = AMProdItem.PK.Find(this, ammtran.OrderType, ammtran.ProdOrdID);
            ammtran.ParentLotSerialNbr = string.Empty;
            if (prodItem.PreassignLotSerial == true)
            {
                var splits = PXSelect<AMProdItemSplit, Where<AMProdItemSplit.orderType, Equal<Required<AMProdItemSplit.orderType>>,
                    And<AMProdItemSplit.prodOrdID, Equal<Required<AMProdItemSplit.prodOrdID>>>>>.Select(this, ammtran.OrderType, ammtran.ProdOrdID).RowCast<AMProdItemSplit>();
                if (splits != null && splits.Count() == 1)
                {
					cache.SetValueExt<AMMTran.parentLotSerialNbr>(ammtran, splits.First().LotSerialNbr);					
                }                    
            }
        }

        protected virtual AMProdMatl GetRelatedProdMatl(AMMTran ammTran, decimal qtyToProduce)
        {
            if (ammTran == null
                || string.IsNullOrWhiteSpace(ammTran.ProdOrdID)
                || ammTran.OperationID == null
                || ammTran.InventoryID == null)
            {
                return null;
            }

            AMProdMatl prodMatl = null;
            foreach (AMProdMatl row in PXSelect<AMProdMatl,
                Where<AMProdMatl.orderType, Equal<Required<AMProdMatl.orderType>>,
                    And<AMProdMatl.prodOrdID, Equal<Required<AMProdMatl.prodOrdID>>,
                    And<AMProdMatl.operationID, Equal<Required<AMProdMatl.operationID>>,
                    And<AMProdMatl.inventoryID, Equal<Required<AMProdMatl.inventoryID>>,
                    And<Where<AMProdMatl.subItemID, Equal<Required<AMProdMatl.subItemID>>,
                        Or<Not<FeatureInstalled<FeaturesSet.subItem>>>>>>>>>
                    >.Select(this, ammTran.OrderType, ammTran.ProdOrdID, ammTran.OperationID, ammTran.InventoryID, ammTran.SubItemID))
            {
                if (prodMatl == null)
                {
                    prodMatl = row;
                }

                var totalRequiredQty = row.GetTotalReqQty(qtyToProduce);

                decimal newQty = totalRequiredQty - row.QtyActual.GetValueOrDefault();

                if (newQty > 0)
                {
                    //return the first row with available qty to issue
                    return row;
                }
            }
            return prodMatl;
        }

        protected virtual void AMMTran_InventoryID_FieldUpdated(PXCache cache, PXFieldUpdatedEventArgs e)
        {
            var ammtran = (AMMTran)e.Row;
            if (ammtran == null || IsInternalCall)
            {
                return;
            }

            if (ammtran.InventoryID != null && ammtran.InventoryID != (int?)e.OldValue)
            {
                //Reset these fields based on change of Inventory
                cache.SetDefaultExt<AMMTran.qty>(ammtran);
                cache.SetDefaultExt<AMMTran.uOM>(ammtran);
                cache.SetDefaultExt<AMMTran.subItemID>(ammtran);
				cache.SetDefaultExt<AMMTran.unitCost>(ammtran);
            }

            if (!string.IsNullOrWhiteSpace(ammtran.ProdOrdID) && ammtran.OperationID != null && ammtran.InventoryID != null)
            {
                SetItemFields(cache, ammtran);
            }
        }

        protected virtual void AMMTran_SubItemID_FieldUpdated(PXCache cache, PXFieldUpdatedEventArgs e)
        {
            var ammtran = (AMMTran)e.Row;
            if (ammtran == null
                || !InventoryHelper.SubItemFeatureEnabled
                || string.IsNullOrWhiteSpace(ammtran.ProdOrdID)
                || ammtran.OperationID == null
                || ammtran.InventoryID == null
                || ammtran.SubItemID == null
                || IsInternalCall)
            {
                return;
            }

            SetItemFields(cache, ammtran);
        }

        protected virtual void AMMTran_SiteId_FieldUpdated(PXCache sender, PXFieldUpdatedEventArgs e)
        {
            DefaultUnitCost(sender, (AMMTran)e.Row);
        }

        protected virtual void AMMTran_DocType_FieldDefaulting(PXCache cache, PXFieldDefaultingEventArgs e)
        {
            e.NewValue = AMDocType.Material;
        }

		protected void _(Events.FieldUpdated<AMMTran, AMMTran.parentLotSerialNbr> e)
		{
			if (e.Row == null)
				return;

			foreach (AMMTranSplit split in PXParentAttribute.SelectChildren(splits.Cache, e.Row, typeof(AMMTran)))
			{
				splits.Cache.SetValue<AMMTranSplit.parentLotSerialNbr>(split, e.Row.ParentLotSerialNbr);
			}
		}

		protected void _(Events.FieldDefaulting<AMMTranSplit, AMMTranSplit.parentLotSerialNbr> e)
		{
			if (e.Row == null)
				return;

			var parent = (AMMTran)PXParentAttribute.SelectParent(e.Cache, e.Row, typeof(AMMTran));
			if (parent != null && !string.IsNullOrEmpty(parent.ParentLotSerialNbr))
            {
				e.NewValue = parent.ParentLotSerialNbr;
            }
		}

        protected virtual void _(Events.FieldVerifying<AMMTran, AMMTran.parentLotSerialNbr> e)
        {
            if (e.Row == null)
                return;

            if (!IsValidParentLotSerial(e.Row, (string)e.NewValue))
            {
                e.Cache.RaiseExceptionHandling<AMMTran.parentLotSerialNbr>(e.Row, ((AMMTran)e.Row).ParentLotSerialNbr, new PXSetPropertyException(Messages.CouldNotFindItem));
			}
		}

        protected virtual void _(Events.FieldVerifying<AMMTranSplit, AMMTranSplit.parentLotSerialNbr> e)
        {
            var tran = (AMMTran)PXParentAttribute.SelectParent(e.Cache, e.Row, typeof(AMMTran));
            if (tran == null)
                return;

            if(!IsValidParentLotSerial(tran, (string)e.NewValue))
            {
                e.Cache.RaiseExceptionHandling<AMMTranSplit.parentLotSerialNbr>(e.Row, ((AMMTranSplit)e.Row).ParentLotSerialNbr, new PXSetPropertyException(Messages.CouldNotFindItem));
            }
        }

        protected virtual bool IsValidParentLotSerial(AMMTran tran, string parentLotSerial)
        {
            var item = AMProdItem.PK.Find(this, tran.OrderType, tran.ProdOrdID);
            if (!string.IsNullOrEmpty(parentLotSerial) && item != null && item.PreassignLotSerial == true)
            {
                var itemSplit = SelectFrom<AMProdItemSplit>
                    .Where<AMProdItemSplit.orderType.IsEqual<@P.AsString.Fixed.ASCII>
                    .And<AMProdItemSplit.prodOrdID.IsEqual<@AMP.AsUnicodeString>
                    .And<AMProdItemSplit.lotSerialNbr.IsEqual<@AMP.AsUnicodeString>>>>.View.Select(this, item.OrderType, item.ProdOrdID, parentLotSerial).ToList();
                return itemSplit != null && itemSplit.Any();
            }
            return true;
        }

		#region Cache Attached

		[PXDefault(AMTranType.Issue)]
        [PXMergeAttributes(Method = MergeMethod.Merge)]
        protected virtual void _(Events.CacheAttached<AMMTran.tranType> e) { }


        [PXUIField(DisplayName = "Material Line ID", Visible = false)]
        [PXSelector(typeof(Search<AMProdMatl.lineID,
            Where<AMProdMatl.orderType, Equal<Current<AMMTran.orderType>>,
                And<AMProdMatl.prodOrdID, Equal<Current<AMMTran.prodOrdID>>,
                And<AMProdMatl.operationID, Equal<Current<AMMTran.operationID>>,
                And<AMProdMatl.inventoryID, Equal<Current<AMMTran.inventoryID>>,
                And<Where<AMProdMatl.subItemID, Equal<Current<AMMTran.subItemID>>,
                    Or<Not<FeatureInstalled<FeaturesSet.subItem>>>>>>>>>>),
            typeof(AMProdMatl.lineNbr),
            typeof(AMProdMatl.inventoryID),
            typeof(AMProdMatl.subItemID),
            typeof(AMProdMatl.statusID),
            typeof(AMProdMatl.qtyRemaining),
            typeof(AMProdMatl.uOM),
            typeof(AMProdMatl.descr))]
        [PXMergeAttributes(Method = MergeMethod.Merge)]
        protected virtual void _(Events.CacheAttached<AMMTran.matlLineId> e)
        {
        }

        [ParentLotSerialNbr(typeof(AMMTran.orderType), typeof(AMMTran.prodOrdID), ValidateValue = false, PersistingCheck = PXPersistingCheck.Nothing)]
        [PXMergeAttributes(Method = MergeMethod.Replace)]
        protected virtual void _(Events.CacheAttached<AMMTran.parentLotSerialNbr> e)
        {
        }

		[PXRemoveBaseAttribute(typeof(PXDBStringAttribute))]
        [ParentLotSerialNbr(typeof(AMMTran.orderType), typeof(AMMTran.prodOrdID), ValidateValue = false, PersistingCheck = PXPersistingCheck.Nothing)]
        [PXMergeAttributes(Method = MergeMethod.Merge)]
        protected virtual void _(Events.CacheAttached<AMMTranSplit.parentLotSerialNbr> e)
        {
        }

		//Adding this supports the LineID on the MatlLineID selector
		[PXMergeAttributes(Method = MergeMethod.Merge)]
		[PXCustomizeBaseAttribute(typeof(PXUIFieldAttribute), nameof(PXUIFieldAttribute.Visible), true)]
		protected virtual void _(Events.CacheAttached<AMProdMatl.lineID> e)
		{
		}

		[MfgLocationAvail(typeof(AMMTran.inventoryID), typeof(AMMTran.subItemID), typeof(AMMTran.siteID),
			IsSalesType: typeof(Where<AMMTran.tranType, Equal<AMTranType.issue>>),
			IsReceiptType: typeof(Where<AMMTran.tranType, Equal<AMTranType.receipt>, Or<AMMTran.tranType, Equal<AMTranType._return>>>), typeof(AMMTran.costCenterID))]
		[PXFormula(typeof(Validate<AMMTran.tranType>))]
		protected virtual void _(Events.CacheAttached<AMMTran.locationID> e)
		{
		}

		[PXDefault]
		[MfgLocationAvail(typeof(AMMTranSplit.inventoryID), typeof(AMMTranSplit.subItemID), typeof(AMMTranSplit.siteID),
			IsSalesType: typeof(Where<Parent<AMMTran.tranType>, Equal<AMTranType.issue>>),
			IsReceiptType: typeof(Where<Parent<AMMTran.tranType>, Equal<AMTranType.receipt>, Or<Parent<AMMTran.tranType>, Equal<AMTranType._return>>>), typeof(AMMTranSplit.costCenterID))]
		protected virtual void _(Events.CacheAttached<AMMTranSplit.locationID> e)
		{
		}

		[PXMergeAttributes(Method = MergeMethod.Replace)]
		[AMLotSerialNbr(typeof(AMMTran.inventoryID), typeof(AMMTran.subItemID), typeof(AMMTran.locationID), typeof(AMMTran.costCenterID), true,
			PersistingCheck = PXPersistingCheck.Nothing)]
		protected virtual void _(Events.CacheAttached<AMMTran.lotSerialNbr> e) { }


		[PXRestrictor(typeof(Where<AMOrderType.function, NotEqual<OrderTypeFunction.disassemble>>), Messages.IncorrectOrderTypeFunction)]
		[PXMergeAttributes(Method = MergeMethod.Merge)]
		protected virtual void _(Events.CacheAttached<AMMTran.orderType> e)
		{
		}

		[PXMergeAttributes]
		[PXRemoveBaseAttribute(typeof(OperationDBTimeAttribute))]
		[PXDBInt]
		protected virtual void _(Events.CacheAttached<AMProdOper.setupTime> e) { }

		[PXMergeAttributes]
		[PXRemoveBaseAttribute(typeof(OperationDBTimeAttribute))]
		[PXDBInt]
		protected virtual void _(Events.CacheAttached<AMProdOper.runUnitTime> e) { }

		[PXMergeAttributes]
		[PXRemoveBaseAttribute(typeof(OperationDBTimeAttribute))]
		[PXDBInt]
		protected virtual void _(Events.CacheAttached<AMProdOper.machineUnitTime> e) { }

		[PXMergeAttributes]
		[PXRemoveBaseAttribute(typeof(OperationDBTimeAttribute))]
		[PXDBInt]
		protected virtual void _(Events.CacheAttached<AMProdOper.queueTime> e) { }

		[PXMergeAttributes]
		[PXRemoveBaseAttribute(typeof(OperationDBTimeAttribute))]
		[PXDBInt]
		protected virtual void _(Events.CacheAttached<AMProdOper.finishTime> e) { }

		[PXMergeAttributes]
		[PXRemoveBaseAttribute(typeof(OperationDBTimeAttribute))]
		[PXDBInt]
		protected virtual void _(Events.CacheAttached<AMProdOper.moveTime> e) { }

		[PXMergeAttributes]
		[PXRemoveBaseAttribute(typeof(OperationDBTimeAttribute))]
		[PXDBInt]
		protected virtual void _(Events.CacheAttached<AMProdOper.planMachineTime> e) { }

		[PXMergeAttributes]
		[PXRemoveBaseAttribute(typeof(OperationDBTimeAttribute))]
		[PXDBInt]
		protected virtual void _(Events.CacheAttached<AMProdOper.actualMachineTime> e) { }

		[PXMergeAttributes]
		[PXRemoveBaseAttribute(typeof(OperationDBTimeAttribute))]
		[PXDBInt]
		protected virtual void _(Events.CacheAttached<AMBomOper.setupTime> e) { }

		[PXMergeAttributes]
		[PXRemoveBaseAttribute(typeof(OperationDBTimeAttribute))]
		[PXDBInt]
		protected virtual void _(Events.CacheAttached<AMBomOper.runUnitTime> e) { }

		[PXMergeAttributes]
		[PXRemoveBaseAttribute(typeof(OperationDBTimeAttribute))]
		[PXDBInt]
		protected virtual void _(Events.CacheAttached<AMBomOper.machineUnitTime> e) { }

		[PXMergeAttributes]
		[PXRemoveBaseAttribute(typeof(OperationDBTimeAttribute))]
		[PXDBInt]
		protected virtual void _(Events.CacheAttached<AMBomOper.queueTime> e) { }

		[PXMergeAttributes]
		[PXRemoveBaseAttribute(typeof(OperationDBTimeAttribute))]
		[PXDBInt]
		protected virtual void _(Events.CacheAttached<AMBomOper.finishTime> e) { }

		[PXMergeAttributes]
		[PXRemoveBaseAttribute(typeof(OperationDBTimeAttribute))]
		[PXDBInt]
		protected virtual void _(Events.CacheAttached<AMBomOper.moveTime> e) { }

		[PXMergeAttributes]
		[PXRemoveBaseAttribute(typeof(OperationDBTimeAttribute))]
		[PXDBInt]
		protected virtual void _(Events.CacheAttached<AMWC.defaultFinishTime> e) { }

		[PXMergeAttributes]
		[PXRemoveBaseAttribute(typeof(OperationDBTimeAttribute))]
		[PXDBInt]
		protected virtual void _(Events.CacheAttached<AMWC.defaultMoveTime> e) { }
		[PXMergeAttributes]
		[PXRemoveBaseAttribute(typeof(OperationDBTimeAttribute))]
		[PXDBInt]
		protected virtual void _(Events.CacheAttached<AMWC.defaultQueueTime> e) { }

        [PXMergeAttributes(Method = MergeMethod.Append)]
        [PXDefault(AMSubcontractSource.None)]
        protected virtual void _(Events.CacheAttached<AMMTran.subcontractSource> e)
        {
        }

		#endregion

		protected virtual void AMMTranSplit_DocType_FieldDefaulting(PXCache cache, PXFieldDefaultingEventArgs e)
        {
            e.NewValue = AMDocType.Material;
        }

        protected virtual void AMMTran_InvtMult_FieldDefaulting(PXCache sender, PXFieldDefaultingEventArgs e)
        {
            AMMTran ammTran = (AMMTran)e.Row;

            if (ammTran == null)
            {
                return;
            }

            if (!ammTran.IsStockItem.GetValueOrDefault(true))
            {
                e.NewValue = 0;
                return;
            }

            e.NewValue = AMTranType.InvtMult(ammTran.TranType ?? AMTranType.Issue);
        }

        protected virtual void AMMTranSplit_InvtMult_FieldUpdated(PXCache sender, PXFieldUpdatedEventArgs e)
        {
            AMMTranSplit row = (AMMTranSplit)e.Row;

            if (row == null)
            {
                return;
            }

            PXCache parentCache = sender.Graph.Caches[typeof(AMMTran)];
            if (parentCache == null || parentCache.Current == null)
            {
                return;
            }

            AMMTran parentRow = (AMMTran)parentCache.Current;

            if (row.LineNbr == parentRow.LineNbr
                && row.TranType.EqualsWithTrim(parentRow.TranType)
                && parentRow.IsByproduct.GetValueOrDefault())
            {
                var expectedValue =  AMTranType.InvtMult(row.TranType ?? AMTranType.Issue);
                if (expectedValue.GetValueOrDefault() != row.InvtMult.GetValueOrDefault() &&
                    row.InvtMult.GetValueOrDefault() != 0)
                {
                    //Force value as LSSelect thinkgs this is a reverse but it is not for byproduct
                    sender.SetValue<AMMTranSplit.invtMult>(row, expectedValue);
                }
            }
        }

        protected virtual void AMMTran_IsByproduct_FieldUpdated(PXCache sender, PXFieldUpdatedEventArgs e)
        {
            var row = (AMMTran)e.Row;
            if (row == null || row.IsByproduct.GetValueOrDefault() == Convert.ToBoolean(e.OldValue ?? false))
            {
                return;
            }

            SetTranTypeInvtMult(row, sender);
        }

        protected virtual void _(Events.FieldUpdated<AMMTran, AMMTran.matlLineId> e)
        {
            if(IsSetItemFields || IsInternalCall)
            {
                return;
            }
            if (e.Row?.MatlLineId == null)
            {
                e.Cache.SetValueExt<AMMTran.isByproduct>(e.Row, e.Row?.Qty.GetValueOrDefault() < 0);
                return;
            }
            SetItemFields(e.Cache, e.Row, null, AMProdMatl.PK.Find(this, e.Row?.OrderType, e.Row?.ProdOrdID, e.Row?.OperationID, e.Row?.MatlLineId));
        }

		protected virtual void FieldUpdatedUnitCostCalculation(AMMTran row)
		{
			var isByproductReturn = row.IsByproduct.GetValueOrDefault() && row.Qty.GetValueOrDefault() > 0;
			//need to handle returns and update the unit cost accordingly
			//the code further below looks for a regular by product (neg qty) to get production unit cost
			// we will use neg qty for both regular returns and byproduct cost lookup
			if (row.Qty.GetValueOrDefault() < 0 || isByproductReturn)
			{
				//Return entry - find the unit cost to use

				//First check if standard cost item
				var item = InventoryItem.PK.Find(this, row.InventoryID);

				if (item != null && item.ValMethod == INValMethod.Standard)
				{
					if (isByproductReturn || !row.IsByproduct.GetValueOrDefault())
					{
						DeleteLotSerialSplits(transactions.Cache, row);
					}
					// let the default on unit cost get the standard cost. 
					//  The default should already be loaded in the row - nothing to lookup here
					return;
				}

				PXResultset<AMProdMatl> relatedMaterial = PXSelect<AMProdMatl,
					Where<AMProdMatl.orderType, Equal<Required<AMProdMatl.orderType>>,
						And<AMProdMatl.prodOrdID, Equal<Required<AMProdMatl.prodOrdID>>,
							And<AMProdMatl.operationID, Equal<Required<AMProdMatl.operationID>>,
								And<AMProdMatl.inventoryID, Equal<Required<AMProdMatl.inventoryID>>,
									And<IsNull<AMProdMatl.subItemID, int0>, Equal<Required<AMProdMatl.subItemID>>>>>>>
				>.Select(this, row.OrderType, row.ProdOrdID, row.OperationID, row.InventoryID, row.SubItemID.GetValueOrDefault());

				AMProdMatl byproductMaterial = null;
				AMProdMatl foundMaterial = null;
				if (relatedMaterial != null)
				{
					foreach (AMProdMatl material in relatedMaterial)
					{
						if (material.IsByproduct.GetValueOrDefault())
						{
							byproductMaterial = material;
							continue;
						}

						foundMaterial = material;
					}
				}

				//Second check if byproduct
				if (byproductMaterial != null)
				{
					//This indicates a byproduct - use the bom for the source of unit cost
					transactions.Cache.SetValueExt<AMMTran.unitCost>(row, byproductMaterial.UnitCost);
					DefaultUnitCost(transactions.Cache, row);
					return;
				}

				//Last check: get a value based on what was already issued (if an existing item). If the item is added as an on the fly by product we will skip this check
				if (foundMaterial != null)
				{
					var returnResults = GetMaterialReturnCosts(row);
					if (returnResults.IsOverReturn)
						transactions.Cache.RaiseExceptionHandling<AMMTran.qty>(row, row.Qty,
							new PXSetPropertyException<AMMTran.qty>(Messages.MaterialQuantityOverReturnShortMsg, row.UOM, Math.Abs(row.Qty.GetValueOrDefault()), returnResults.BaseQuantity));
					else
					{
						transactions.Cache.ClearFieldSpecificError<AMMTran.qty>(row, Messages.MaterialQuantityOverReturnShortMsg, row.UOM, Math.Abs(row.Qty.GetValueOrDefault()), returnResults.BaseQuantity);
					}
					if (returnResults.TranUnitCost != null)
					{
						transactions.Cache.SetValueExt<AMMTran.unitCost>(row, returnResults.TranUnitCost);
						var returnTranAmt = Math.Abs(returnResults.TotalCost.GetValueOrDefault()) * (row.Qty < 0 ? -1 : 1);
						if (returnTranAmt != row.TranAmt.GetValueOrDefault() && !returnResults.IsOverReturn)
						{
							transactions.Cache.SetValueExt<AMMTran.tranAmt>(row, returnTranAmt);
						}
					}

					if (row.TranTypeChanged == true)
					{
						DeleteLotSerialSplits(transactions.Cache, row);
						row.TranTypeChanged = false;
					}

					return;
				}

				// at this point we have an on the fly by product...
				transactions.Cache.SetValueExt<AMMTran.isByproduct>(row, true);
			}

			//normal/positive entry
			transactions.Cache.SetDefaultExt<AMMTran.unitCost>(row);
			DefaultUnitCost(transactions.Cache, row);
		}

        protected virtual void AMMTran_Qty_FieldUpdated(PXCache sender, PXFieldUpdatedEventArgs e)
        {
            var row = (AMMTran)e.Row;
            if (row == null)
            {
                return;
            }

            row.TranTypeChanged = ProductionTransactionHelper.SignsChanged(row.Qty, e.OldValue);

            if (row.TranTypeChanged == true && row.MatlLineId == null)
            {
                sender.SetValueExt<AMMTran.isByproduct>(row, row.Qty.GetValueOrDefault() < 0);
            }
            else
            {
                SetTranTypeInvtMult(row, sender);
            }

            if (row.ProdOrdID == null || row.OperationID == null || row.InventoryID == null)
            {
                return;
            }

			var isByproductReturn = row.IsByproduct.GetValueOrDefault() && row.Qty.GetValueOrDefault() > 0;
			if (row.TranTypeChanged == true || row.Qty.GetValueOrDefault() < 0 || 	(Convert.ToDecimal(e.OldValue) == 0m && isByproductReturn))
			{
				FieldUpdatedUnitCostCalculation(row);
			}
        }

        protected virtual void DeleteLotSerialSplits(PXCache sender, AMMTran row)
        {
            if (row == null || sender.Graph.IsCopyPasteContext)
            {
                return;
            }

            var splitCache = sender.Graph.Caches[typeof(AMMTranSplit)];

            foreach (AMMTranSplit split in PXSelect<
                AMMTranSplit,
                Where<AMMTranSplit.docType, Equal<Required<AMMTran.docType>>,
                    And<AMMTranSplit.batNbr, Equal<Required<AMMTran.batNbr>>,
                        And<AMMTranSplit.lineNbr, Equal<Required<AMMTran.lineNbr>>>>>>.Select(sender.Graph, row.DocType, row.BatNbr, row.LineNbr))
            {
                if (string.IsNullOrWhiteSpace(split?.LotSerialNbr))
                {
                    continue;
                }

                splitCache.Delete(split);
            }
        }

        protected virtual void AMMTran_Qty_FieldVerifying(PXCache sender, PXFieldVerifyingEventArgs e)
        {
            var row = (AMMTran) e.Row;
            if (row?.ProdOrdID == null || row.OperationID == null || row.InventoryID == null || row.Qty < 0)
            {
                return;
            }
            var totalQty = Convert.ToDecimal(e.NewValue) + GetOverIssuedQtyForSameMaterial(sender, row, false);
            if (!CheckOverIssueMaterialOnEntry(sender, row, totalQty))
            {
                return;
            }
            e.NewValue = row.Qty.GetValueOrDefault();
            e.Cancel = true;
        }

		private decimal GetOverIssuedQtyForSameMaterial(PXCache sender, AMMTran ammTran, bool useBaseQty)
		{
			var returnQty = 0m;

			var rows = sender.Cached.RowCast<AMMTran>().Where(r => r.OrderType == ammTran.OrderType
													&& r.ProdOrdID == ammTran.ProdOrdID
													&& r.OperationID == ammTran.OperationID
													&& r.MatlLineId == ammTran.MatlLineId
													&& r.LineNbr != ammTran.LineNbr).ToList();
			foreach (var row in rows)
			{
				returnQty += useBaseQty ? row.BaseQty.GetValueOrDefault() : row.Qty.GetValueOrDefault();                
			}

			return returnQty;
		}
		private decimal GetOverIssuedQtyForSameMaterial(PXCache sender, AMMTranSplit ammTranSplit)
		{
			var returnQty = 0m;

			var cachedSplitRows = sender.Cached.RowCast<AMMTranSplit>().Where(r => r.DocType == ammTranSplit.DocType
															&& r.BatNbr == ammTranSplit.BatNbr
											&& r.LineNbr == ammTranSplit.LineNbr
											&& r.SplitLineNbr != ammTranSplit.SplitLineNbr).ToList();
			foreach (var row in cachedSplitRows)
			{
				returnQty += row.BaseQty.GetValueOrDefault();
			}

			return returnQty;
		}
		protected virtual void AMMTranSplit_Qty_FieldVerifying(PXCache sender, PXFieldVerifyingEventArgs e)
        {
            var row = (AMMTranSplit)e.Row;
			var parent = transactions.Current;
			var isByProductReceipt = parent != null && parent.DocType == AMDocType.Material && parent.IsByproduct.GetValueOrDefault() && parent.TranType == INTranType.Receipt;

			if (row?.InventoryID == null || row.TranType == INTranType.Return || isByProductReceipt)
            {
                return;
            }

			if (!CheckOverIssueMaterialOnEntry(sender, row, Convert.ToDecimal(e.NewValue)))
            {
                return;
            }
            e.NewValue = row.Qty.GetValueOrDefault();
            e.Cancel = true;
        }

        protected virtual void AMMTran_UOM_FieldUpdated(PXCache sender, PXFieldUpdatedEventArgs e)
        {
            DefaultUnitCost(sender, (AMMTran)e.Row);
        }

        protected virtual void AMMTran_TranType_FieldDefaulting(PXCache cache, PXFieldDefaultingEventArgs e)
        {
            SetTranTypeInvtMult((AMMTran)e.Row, cache);
        }

		#endregion

		protected virtual void _(Events.FieldUpdated<AMMTranSplit, AMMTranSplit.lotSerialNbr> e, PXFieldUpdated baseEvent)
		{
			baseEvent?.Invoke(e.Cache, e.Args);
			if (string.IsNullOrEmpty((string)e.NewValue) || e.Row.TranType != AMTranType.Return) return;

			AMMTran row = (AMMTran)PXParentAttribute.LocateParent(e.Cache, e.Row, typeof(AMMTran));
			if(row == null) return;

			var item = InventoryItem.PK.Find(this, row.InventoryID);
			if (row.IsByproduct != true && row.Qty.GetValueOrDefault() < 0 && item.ValMethod == INValMethod.Specific)
			{
				FieldUpdatedUnitCostCalculation(row);
			}
		}

		protected virtual void _(Events.FieldUpdated<AMMTran, AMMTran.lotSerialNbr> e, PXFieldUpdated baseEvent)
		{
			baseEvent?.Invoke(e.Cache, e.Args);
			if (string.IsNullOrEmpty((string)e.NewValue) || e.Row.TranType != AMTranType.Return) return;
			AMMTran row = e.Row;
			var item = InventoryItem.PK.Find(this, row.InventoryID);
			if (row.IsByproduct != true && row.TranType == AMTranType.Return && item.ValMethod == INValMethod.Specific)
			{
				FieldUpdatedUnitCostCalculation(row);
			}
		}

		protected bool IsSetItemFields;

        protected virtual void SetItemFields(PXCache cache, AMMTran ammTran)
        {
            var item = (AMProdItem)PXSelectorAttribute.Select<AMMTran.prodOrdID>(cache, ammTran);
            if (item != null)
            {
                SetItemFields(cache, ammTran, item);
            }
        }

        protected virtual void SetItemFields(PXCache cache, AMMTran ammTran, AMProdItem amProdItem)
        {
            SetItemFields(cache, ammTran, amProdItem,
                GetRelatedProdMatl(ammTran, amProdItem?.BaseQtytoProd ?? 0m)
                );
        }
        protected virtual void SetItemFields(PXCache cache, AMMTran ammTran, AMProdItem amProdItem, AMProdMatl amprodmatl)
        {
            if (amprodmatl == null)
            {
                cache.SetDefaultExt<AMMTran.matlLineId>(ammTran);
                return;
            }

            try
            {
                IsSetItemFields = true;

                //must set these fields before qty to make sure invtmult/trantypes/qty checks/etc. get set/query correctly
                cache.SetValueExt<AMMTran.isByproduct>(ammTran, amprodmatl.IsByproduct);
                if (ammTran?.MatlLineId == null || ammTran.MatlLineId != amprodmatl.LineID)
                {
                    cache.SetValueExt<AMMTran.matlLineId>(ammTran, amprodmatl.LineID); 
                }

                // Set the SubcontractSource
                cache.SetValueExt<AMMTran.subcontractSource>(ammTran, amprodmatl.SubcontractSource);

                if (!IsImport && !IsContractBasedAPI)
                {
                    IsInternalQtySet = true;
					cache.SetValueExt<AMMTran.qty>(ammTran, GetDefaultValue(cache, ammTran, amprodmatl));
                    IsInternalQtySet = false;
                }

                cache.SetValueExt<AMMTran.uOM>(ammTran, amprodmatl.UOM);

                //Do not use SetValueExt for subitem
                cache.SetValue<AMMTran.subItemID>(ammTran, amprodmatl.SubItemID);
                if (!ammTran.SubItemID.Equals(amprodmatl.SubItemID))
                {
                    object newValue = amprodmatl.SubItemID;
                    cache.RaiseFieldVerifying<AMMTran.subItemID>(ammTran, ref newValue);
                }

                if (amprodmatl.SiteID == null || IsImport || IsContractBasedAPI)
                {
                    return;
                }
                cache.SetValueExt<AMMTran.siteID>(ammTran, amprodmatl.SiteID);

				if (amprodmatl.LocationID != null)
				{
                    cache.SetValueExt<AMMTran.locationID>(ammTran, amprodmatl.LocationID);
                }
				else
				{
					cache.SetDefaultExt<AMMTran.locationID>(ammTran);
				}
            }
            finally
            {
                IsSetItemFields = false;
            }
        }
		protected virtual decimal GetDefaultValue(PXCache cache, AMMTran ammTran, AMProdMatl amProdMatl)
		{
			if (ammTran?.ProdOrdID == null || ammTran.OperationID == null || ammTran.InventoryID == null)
			{
				return 0;
			}

			if (ProductionTransactionHelper.CanSkipOrderTypeCheck<AMOrderType.overIssueMaterial>(this,
				(AMOrderType)PXSelectorAttribute.Select<AMMTran.orderType>(cache, ammTran)))
			{
				return amProdMatl.QtyRemaining.GetValueOrDefault();
			}

			var defaultValue = (amProdMatl.QtyRemaining.GetValueOrDefault() - GetOverIssuedQtyForSameMaterial(cache, ammTran, false)).NotLessZero();
			if (!string.IsNullOrWhiteSpace(ammTran.LotSerialNbr) && ammTran.Qty.GetValueOrDefault() < defaultValue)
			{
				defaultValue = ammTran.Qty.GetValueOrDefault();
			}
			return defaultValue;
		}

        protected virtual void DefaultUnitCost(PXCache sender, AMMTran ammTran)
        {
            object MatlUnitCost;
            if (ammTran == null)
            {
                return;
            }
            sender.RaiseFieldDefaulting<AMMTran.unitCost>(ammTran, out MatlUnitCost);

            if (MatlUnitCost != null && (decimal)MatlUnitCost != 0m)
            {
                try
                {
                    var matlUnitCost = INUnitAttribute.ConvertToBase<AMMTran.inventoryID>(sender, ammTran, ammTran.UOM, (decimal)MatlUnitCost, INPrecision.UNITCOST);
                    sender.SetValueExt<AMMTran.unitCost>(ammTran, matlUnitCost);
                }
                catch (PXUnitConversionException)
                {
                    sender.SetValueExt<AMMTran.unitCost>(ammTran, MatlUnitCost);
                }
            }
        }

		protected void SetTranTypeInvtMult(AMMTran ammTran, PXCache sender)
        {
            if (ammTran == null)
            {
                return;
            }

            string tranType = ammTran.Qty.GetValueOrDefault() < 0
                ? ammTran.IsByproduct.GetValueOrDefault() ? AMTranType.Receipt : AMTranType.Return
                : AMTranType.Issue;
            sender.SetValueExt<AMMTran.tranType>(ammTran, tranType);

            if (!ammTran.IsStockItem.GetValueOrDefault(true))
            {
                sender.SetValueExt<AMMTran.invtMult>(ammTran, (short)0);
                return;
            }

            sender.SetValueExt<AMMTran.invtMult>(ammTran, AMTranType.InvtMult(tranType));
        }

        /// <summary>
        /// Checks for Over Issue of Material for a given material entry.
        /// If over issue found related to check level. (given cache to call RaiseExceptionHandling when condition is met).
        /// </summary>
        /// <returns>True when the condition is an error</returns>
        protected virtual bool CheckOverIssueMaterialOnEntry(PXCache sender, AMMTran ammTran, decimal? newQty)
        {
			return IsInternalCall
				? false
				: GetExtension<MaterialEntryValidationExt>()?.CheckOverIssueMaterialException(sender, ammTran, newQty, !IsInternalQtySet) ?? false;
        }

        /// <summary>
        /// Checks for Over Issue of Material for a given material entry.
        /// If over issue found related to check level. (given cache to call RaiseExceptionHandling when condition is met).
        /// </summary>
        /// <returns>True when the condition is an error</returns>
        protected virtual bool CheckOverIssueMaterialOnEntry(PXCache sender, AMMTranSplit ammTranSplit, decimal? newSplitRowQty)
        {
            if (ammTranSplit == null || newSplitRowQty.GetValueOrDefault() == 0 || IsInternalCall)
            {
                return false;
            }

            var ammTran = transactions.Current;
            if (ammTran == null || ammTran.LineNbr != ammTranSplit.LineNbr)
            {
                ammTran = (AMMTran) PXParentAttribute.SelectParent(sender, ammTranSplit, typeof(AMMTran));
            }
            ammTran = sender.Graph.Caches<AMMTran>().LocateElse(ammTran);
            if (ammTran?.ProdOrdID == null || ammTran.OperationID == null || ammTran.InventoryID == null)
            {
                return false;
            }

            if (ProductionTransactionHelper.CanSkipOrderTypeCheck<AMOrderType.overIssueMaterial>(sender.Graph,
                (AMOrderType)PXSelectorAttribute.Select<AMMTran.orderType>(sender.Graph.Caches<AMMTran>(), ammTran)))
            {
                return false;
            }

            var tranCache = sender.Graph.Caches<AMMTran>();
			var newQty = newSplitRowQty + GetOverIssuedQtyForSameMaterial(sender, ammTranSplit) + GetOverIssuedQtyForSameMaterial(tranCache, ammTran, true);
			if (ammTran.UOM != ammTranSplit.UOM)
			{

				if (UomHelper.TryConvertFromBaseQty<AMMTranSplit.inventoryID>(sender, ammTranSplit, 
					ammTran.UOM, newQty.GetValueOrDefault(), out var convertedQty))
				{
					newQty = convertedQty.GetValueOrDefault();
				}			
			}

			return CheckOverIssueMaterialOnEntry(tranCache, ammTran, newQty);
        }

		/// <summary>
		/// Finds the costs issued to use as the return costs accounting for full and partial transactions.
		/// </summary>
		protected virtual MaterialReturnSummary GetMaterialReturnCosts(AMMTran materialAmmTran)
		{
			if (materialAmmTran == null || materialAmmTran.BaseQty.GetValueOrDefault() == 0
				|| materialAmmTran.DocType != AMDocType.Material)
			{
				return new MaterialReturnSummary();
			}
			InventoryItem inventoryItem = InventoryItem.PK.Find(this, materialAmmTran.InventoryID);

			var targetQty = Math.Abs(materialAmmTran.BaseQty.GetValueOrDefault());
			var runningQty = 0m;
			var runningCost = 0m;

			var cmd =new  PXSelectJoin<AMMTran,
				LeftJoin<AMMTranSplit, On<AMMTran.docType, Equal<AMMTranSplit.docType>,
					And<AMMTran.batNbr, Equal<AMMTranSplit.batNbr>,
					And<AMMTran.lineNbr, Equal<AMMTranSplit.lineNbr>>>>>,
				Where<AMMTran.docType, Equal<AMDocType.material>,
					And<AMMTran.released, Equal<True>,
					And<AMMTran.orderType, Equal<Required<AMMTran.orderType>>,
					And<AMMTran.prodOrdID, Equal<Required<AMMTran.prodOrdID>>,
					And<AMMTran.operationID, Equal<Required<AMMTran.operationID>>,
					And<AMMTran.inventoryID, Equal<Required<AMMTran.inventoryID>>,
					And<IsNull<AMMTran.subItemID, int0>, Equal<Required<AMMTran.subItemID>>>>>>>>>,
						OrderBy<Desc<AMMTran.tranDate, Desc<AMMTran.batNbr, Desc<AMMTran.lineNbr>>>>>(this);
			List<object> param = new List<object>() { materialAmmTran.OrderType, materialAmmTran.ProdOrdID, materialAmmTran.OperationID, materialAmmTran.InventoryID, materialAmmTran.SubItemID.GetValueOrDefault() };
			bool hasLotSerial = false;

			if (inventoryItem.ValMethod == INValMethod.Specific)
			{
				cmd.WhereAnd<Where<AMMTranSplit.lotSerialNbr, In<Required<AMMTranSplit.lotSerialNbr>>>>();
				string lotSerials = string.Empty;
				var splits = PXParentAttribute.SelectChildren(this.Caches<AMMTranSplit>(), materialAmmTran, typeof(AMMTran)).RowCast<AMMTranSplit>()
					.Where(l => !string.IsNullOrEmpty(l.LotSerialNbr)).Select(s => s.LotSerialNbr).ToList();
				if (string.IsNullOrEmpty(materialAmmTran.LotSerialNbr) && splits.Count == 0)
					return new MaterialReturnSummary();
				if (splits.Count <= 1 && !string.IsNullOrEmpty(materialAmmTran.LotSerialNbr))
				{
					lotSerials = materialAmmTran.LotSerialNbr;
					param.Add(lotSerials);
					hasLotSerial = true;
				}
				else if(splits.Count > 0)
				{
					param.Add(new object[] { splits });
					hasLotSerial = true;
				}
			}
			//look for issued material to get the correct unit cost to return
			//Must process from most recent transactions going back

			decimal? qty = 0m;
			decimal? amnt = 0m;
			foreach (PXResult<AMMTran, AMMTranSplit> rec in cmd.Select(param.ToArray()))
			{
				AMMTran ammTran = (AMMTran)rec;
				AMMTranSplit ammTranSplit = (AMMTranSplit)rec;
				if (ammTran.BatNbr == materialAmmTran.BatNbr)
				{
					continue;
				}
				if(inventoryItem.ValMethod == INValMethod.Specific && ammTran.IsSplitUnitCost == true)
				{
					qty = ammTranSplit.BaseQty;
					amnt = ammTranSplit.UnitCost * qty;
				}
				else
				{
					qty = ammTran.BaseQty;
					amnt = ammTran.TranAmt;
				}

				if (runningQty + qty.GetValueOrDefault() > targetQty)
				{
					decimal partialQty = targetQty - runningQty;
					runningQty += partialQty;

					//need to get a base unit cost
					decimal baseUnitCost = 0m;
					if (ammTran.BaseQty.GetValueOrDefault() != 0)
					{
						baseUnitCost = UomHelper.Round(amnt.GetValueOrDefault() / qty.GetValueOrDefault(), 6);
					}

					runningCost += UomHelper.PriceCostRound(baseUnitCost * partialQty);
				}
				else
				{
					runningQty += qty.GetValueOrDefault();
					runningCost += amnt.GetValueOrDefault();
				}

				if (runningQty >= targetQty)
				{
					break;
				}
			}

			var baseCalculatedUnitCost = runningQty == 0m ? 0m : UomHelper.PriceCostRound(runningCost / runningQty);
			var tranCalculatedUnitCost = baseCalculatedUnitCost;
			if (baseCalculatedUnitCost != 0)
			{
				//conversions for cost appear backwards. Use the ToBase to get the value from the base to the AMMTran.UOM
				if (UomHelper.TryConvertToBaseCost<AMMTran.inventoryID>(this.Caches[typeof(AMMTran)], materialAmmTran, materialAmmTran.UOM, baseCalculatedUnitCost, out var convertedUnitCost))
				{
					tranCalculatedUnitCost = convertedUnitCost ?? baseCalculatedUnitCost;
				}
			}

            return new MaterialReturnSummary
			{
				BaseQuantity = runningQty,
				BaseUnitCost = baseCalculatedUnitCost,
				TranUnitCost = tranCalculatedUnitCost,
				TotalCost = runningCost,
				IsOverReturn = hasLotSerial ? runningQty < targetQty : false
			};
        }


        #region InsertAMMTran

        public static AMMTran InsertAMMTran(MaterialEntry releaseMatlGraph, AMMTran newAmmTran)
        {
            return InsertAMMTran(releaseMatlGraph, newAmmTran, null);
        }

        public static AMMTran InsertAMMTran(MaterialEntry releaseMatlGraph, AMMTran newAmmTran, AMMTran origAmmTran)
        {
            if (releaseMatlGraph == null)
            {
                throw new ArgumentNullException(nameof(releaseMatlGraph));
            }

            return releaseMatlGraph.InsertNewTransaction(newAmmTran, null, origAmmTran);
        }

        /// <summary>
        /// Insert Release Material Transaction lines
        /// </summary>
        public virtual AMMTran InsertNewTransaction(AMMTran newAmmTran, List<AMMTranSplit> newAmmTranSplits, AMMTran origAmmTran)
        {
            if (newAmmTran == null)
            {
                throw new PXException(Messages.GetLocal(Messages.RecordMissing,
                        Common.Cache.GetCacheName(typeof(AMMTran))));
            }

            if (newAmmTran.Qty.GetValueOrDefault() == 0 || newAmmTran.InventoryID == null)
            {
                return null;
            }

            if (batch.Current == null)
            {
                batch.Insert();
            }

            if (batch.Current == null ||
                batch.Current.Released.GetValueOrDefault())
            {
                return null;
            }

            if (origAmmTran != null &&
                !string.IsNullOrWhiteSpace(origAmmTran.DocType) &&
                !string.IsNullOrWhiteSpace(origAmmTran.BatNbr) && 
                origAmmTran.LineNbr != null)
            {
                newAmmTran.OrigBatNbr = origAmmTran.BatNbr;
                newAmmTran.OrigDocType = origAmmTran.DocType;
                newAmmTran.OrigLineNbr = origAmmTran.LineNbr;
            }

            var insertBySplits = newAmmTranSplits != null && newAmmTranSplits.Count > 0;
            var isLotSerialNbrSupplied = false;
            var newAmmTranCopy = (AMMTran)transactions.Cache.CreateCopy(newAmmTran);
            var isReturn = newAmmTranCopy.Qty.GetValueOrDefault() < 0;
            var qty = newAmmTran.Qty.GetValueOrDefault();
            //Insert split with zero qty to allow splits to build up the qty
			var origQty = newAmmTranCopy.Qty;
            newAmmTranCopy.Qty = 0m;
            newAmmTranCopy.BaseQty = 0m;
            newAmmTranCopy.LotSerialNbr = insertBySplits ? null : newAmmTranCopy.LotSerialNbr;

            newAmmTran = (AMMTran)transactions.Cache.CreateCopy(transactions.Insert(newAmmTranCopy));
            //We skip only if positive split entry as allocations will roll up qty.
            if (!insertBySplits || isReturn)
            {
                newAmmTran.Qty = qty;
                newAmmTran = transactions.Update(newAmmTran);
                // some times we loose the location value?
                if(newAmmTran.LocationID != newAmmTranCopy.LocationID)
                {
                    newAmmTran.LocationID = newAmmTranCopy.LocationID;
                    newAmmTran = transactions.Update(newAmmTran);
                }
            }

            if (insertBySplits)
            {
                foreach (var newAmmTranSplit in newAmmTranSplits)
                {
					newAmmTranSplit.ParentLotSerialNbr = newAmmTran.ParentLotSerialNbr;
                    isLotSerialNbrSupplied |= !string.IsNullOrWhiteSpace(newAmmTranSplit.LotSerialNbr);
                    InsertNewTransactionSplit(newAmmTranSplit);
                }

                newAmmTran = (AMMTran)transactions.Cache.CreateCopy(transactions.Current);
				//If tran qty is off because of rounding, reset it here
				if (newAmmTran.Qty != origQty)
				{					
					newAmmTran.Qty = origQty;
					newAmmTran = transactions.Update(newAmmTran);
				}
            }

            if (!isReturn || isLotSerialNbrSupplied)
            {
				// When lot/serial supplied we do not want the below return code filling in values as these values were already determined.
                return newAmmTran;
            }

            #region Handle Returns / ByProducts
            // ----------------------------------------------------------------------------------------------------
            //  Handle returns and adding in the lot/serial information including the correct unit cost to use here
            // ----------------------------------------------------------------------------------------------------
            try
            {
                decimal? tranReturningQty = -1 * newAmmTran.Qty.GetValueOrDefault();
                decimal? issuedQtyRT = 0m;      // Running total of qty issued (Value does not account for returned issued qty!!)
                decimal? returnedQtyRT = 0m;    // Running total of qty returned
                decimal? tranAmountRT = 0m;     // Running total of transaction amount (related to issuedQtyRT)
                decimal? curQty = 0m;           // Manage ammtran.qty
                decimal? curQtyLotSer = 0m;     //Current lot/serial tran qty during lot/serial lookup
                decimal? curQtySpecificCostLotSer = 0m;
                decimal? LotSerQtySpecCostRT = 0m;
                decimal? LotSerQtyRT = 0m;      //Running total for lot/serial lookup
                decimal? curAmount = 0m;        // Manage ammtran.tranamt
                decimal? curUnitCost = 0m;
                var SplitQtyReturned = new AMMTranSplit();
                var isBackflush = !string.IsNullOrWhiteSpace(newAmmTran.OrigBatNbr);

                InventoryItem inventoryItem = PXSelect<InventoryItem,
                    Where<InventoryItem.inventoryID, Equal<Required<InventoryItem.inventoryID>>>>.Select(
                    this, newAmmTran.InventoryID);

                if (inventoryItem != null)
                {
					// Non stock items do not have a lot serial class
                    INLotSerClass lotSerClass = PXSelect<INLotSerClass,
                        Where<INLotSerClass.lotSerClassID, Equal<Required<INLotSerClass.lotSerClassID>>>
                    >.Select(this, inventoryItem.LotSerClassID);

					if (newAmmTran.IsByproduct.GetValueOrDefault()
						&& isBackflush
						&& inventoryItem.StkItem == true
                        && lotSerClass?.LotSerTrack != INLotSerTrack.NotNumbered 
                        && lotSerClass?.LotSerIssueMethod != INLotSerIssueMethod.Sequential)
                    {
                        throw new PXException(Messages.ByProductBackflushLS, inventoryItem.InventoryCD.TrimIfNotNullEmpty());
                    }

                    if (!newAmmTran.IsByproduct.GetValueOrDefault())
                    {
                        //  Returns will use the most recent transactions working back in time/batch
                        //  This process will determine the cost and the lot/serial of each ammtran
                        foreach (AMMTran releasedTran in PXSelect<
                            AMMTran,
                            Where<AMMTran.docType, Equal<AMDocType.material>,
                                And<AMMTran.orderType, Equal<Required<AMMTran.orderType>>,
                                And<AMMTran.prodOrdID, Equal<Required<AMMTran.prodOrdID>>,
                                And<AMMTran.operationID, Equal<Required<AMMTran.operationID>>, 
                                And<AMMTran.released, Equal<boolTrue>,
                                And<AMMTran.inventoryID, Equal<Required<AMMTran.inventoryID>>,
                                And<IsNull<AMMTran.subItemID, int0>, Equal<Required<AMMTran.subItemID>>>>>>>>>, 
                            OrderBy<
                                Desc<AMMTran.tranDate, 
                                Desc<AMMTran.batNbr, 
                                Desc<AMMTran.lineNbr>>>>
                        >
                            .Select(this, newAmmTran.OrderType, newAmmTran.ProdOrdID, newAmmTran.OperationID, newAmmTran.InventoryID, newAmmTran.SubItemID.GetValueOrDefault()))
                        {
                            curQty = releasedTran.Qty.GetValueOrDefault() <= 0 ? releasedTran.Qty.GetValueOrDefault() * -1 : releasedTran.Qty.GetValueOrDefault();
                            curAmount = releasedTran.TranAmt.GetValueOrDefault() <= 0 ? releasedTran.TranAmt.GetValueOrDefault() * -1 : releasedTran.TranAmt.GetValueOrDefault();

                            if (curQty.GetValueOrDefault() != 0 && curAmount.GetValueOrDefault() != 0)
                            {
                                curUnitCost = curAmount / curQty;

                                if (releasedTran.TranType == AMTranType.Return)
                                {
                                    returnedQtyRT += curQty;
                                    curQty = 0m;
                                    curAmount = 0m;
                                }
                                else
                                {
                                    //the current issue transaction was returned (by trandate/batch desc order)
                                    //  Cannot count it because it was already returned.
                                    if (returnedQtyRT > 0)
                                    {
                                        returnedQtyRT -= curQty;

                                        //partial return, use the remaining qty as issue qty
                                        if (returnedQtyRT < 0)
                                        {
                                            curQty = Math.Abs(returnedQtyRT.GetValueOrDefault());
                                            curAmount = curUnitCost * curQty;
                                            returnedQtyRT = 0m;
                                        }
                                        else
                                        {
                                            curQty = 0m;
                                            curAmount = 0m;
                                        }
                                    }

                                    //Only part of the current transaction is required
                                    if (issuedQtyRT + curQty > tranReturningQty)
                                    {
                                        curQty = tranReturningQty - issuedQtyRT;
                                        curAmount = curUnitCost * curQty;
                                    }
                                }

                                //Loop through lot/serial and/or specific cost...
                                if (lotSerClass != null && lotSerClass.LotSerTrack != INLotSerTrack.NotNumbered && curQty > 0m)
                                {
                                    LotSerQtyRT = 0m;

                                    foreach (AMMTranSplit ammTranSplit in
                                        PXSelect<AMMTranSplit, Where<AMMTranSplit.docType, Equal<Required<AMMTranSplit.docType>>
                                            , And<AMMTranSplit.batNbr, Equal<Required<AMMTranSplit.batNbr>>
                                                , And<AMMTranSplit.lineNbr, Equal<Required<AMMTranSplit.lineNbr>>>>>>.Select(this, releasedTran.DocType, releasedTran.BatNbr, releasedTran.LineNbr))
                                    {
                                        //If null for some reason set to zero
                                        curQtyLotSer = ammTranSplit.Qty.GetValueOrDefault();

                                        //Handle referenced returned splits
                                        SplitQtyReturned = PXSelectGroupBy<AMMTranSplit, Where<AMMTranSplit.origSource, Equal<Common.moduleAM>
                                                , And<AMMTranSplit.origBatNbr, Equal<Required<AMMTranSplit.batNbr>>
                                                    , And<AMMTranSplit.origLineNbr, Equal<Required<AMMTranSplit.lineNbr>>
                                                        , And<AMMTranSplit.origSplitLineNbr, Equal<Required<AMMTranSplit.splitLineNbr>>>>>>,
                                            Aggregate<Sum<AMMTran.qty>>>.Select(this, ammTranSplit.BatNbr, ammTranSplit.LineNbr, ammTranSplit.SplitLineNbr);

                                        if (SplitQtyReturned != null)
                                        {
                                            if (SplitQtyReturned.Qty.GetValueOrDefault() != 0m)
                                            {
                                                curQtyLotSer -= SplitQtyReturned.Qty;
#if DEBUG
                                                AMDebug.TraceWriteMethodName($"!! Found a qty[{SplitQtyReturned.Qty}] for lot/serial[{ammTranSplit.LotSerialNbr}] was returned !!");
#endif
                                            }
                                        }

                                        if ((curQtyLotSer > 0m) && !string.IsNullOrEmpty(ammTranSplit.LotSerialNbr))
                                        {
                                            if (inventoryItem.ValMethod == INValMethod.Specific)
                                            {
                                                #region Returning Specific Cost
                                                //Get specific cost from loop below
                                                curAmount = 0m;

                                                LotSerQtySpecCostRT = 0m;

                                                //INTranCost when Specific cost item will have the LotSerialNbr field populated. 
                                                //  All other valmethod items (even if lot/serial) will not have LotSerialNbr data (null).
                                                foreach (INTranCost inTranCost in
                                                    PXSelect<INTranCost,
                                                        Where<INTranCost.tranType, Equal<Required<INTranCost.tranType>>
                                                            , And<INTranCost.refNbr, Equal<Required<INTranCost.refNbr>>
                                                                , And<INTranCost.lineNbr, Equal<Required<INTranCost.lineNbr>>
                                                                    , And<INTranCost.inventoryID, Equal<Required<INTranCost.inventoryID>>
                                                                        , And<INTranCost.lotSerialNbr, Equal<Required<INTranCost.lotSerialNbr>>
                                                                        >>>>>
                                                        , OrderBy<Asc<INTranCost.lotSerialNbr>>
                                                    >.Select(this, releasedTran.TranType, releasedTran.INBatNbr, releasedTran.INLineNbr, ammTranSplit.InventoryID, ammTranSplit.LotSerialNbr))
                                                {
                                                    //If null for some reason set to zero
                                                    curQtySpecificCostLotSer = inTranCost.Qty.GetValueOrDefault();

                                                    if ((curQtySpecificCostLotSer > 0m) && !string.IsNullOrEmpty(inTranCost.LotSerialNbr))
                                                    {
                                                        var newAMMTranSplit = new AMMTranSplit
                                                            {
                                                                TranType = newAmmTran.TranType,
                                                                BatNbr = newAmmTran.BatNbr,
                                                                LineNbr = newAmmTran.LineNbr,
                                                                InventoryID = newAmmTran.InventoryID,
                                                                SubItemID = newAmmTran.SubItemID,
                                                                UOM = newAmmTran.UOM,
                                                                SiteID = newAmmTran.SiteID,
                                                                LocationID = newAmmTran.LocationID
                                                            };

                                                        //This is not setting correctly anywhere else. So forcing this here
                                                        newAMMTranSplit.TranType = AMTranType.Return;
                                                        newAMMTranSplit.InvtMult = AMTranType.InvtMult(newAMMTranSplit.TranType);

                                                        curUnitCost = inTranCost.TranCost / curQtySpecificCostLotSer;

                                                        if (LotSerQtySpecCostRT + curQtySpecificCostLotSer > curQtyLotSer)
                                                        {   
                                                            //Get partial qty for this entry
                                                            curQtySpecificCostLotSer = (curQtyLotSer - LotSerQtySpecCostRT);
                                                            curAmount += curQtySpecificCostLotSer * curUnitCost;
#if DEBUG
                                                            AMDebug.TraceWriteMethodName(
                                                                string.Format("[Specific Cost][{4}][Returning Lot/Serial: {0}][*Partial* Qty: {1}][curAmount: {2}][RefNbr: {3}]"
                                                                    , inTranCost.LotSerialNbr, curQtySpecificCostLotSer, curAmount, inTranCost.RefNbr, this.batch.Current.BatNbr)
                                                            );
#endif
                                                        }
                                                        else
                                                        {   //Full qty

                                                            curAmount += inTranCost.TranCost;
#if DEBUG
                                                            AMDebug.TraceWriteMethodName(
                                                                string.Format("[Specific Cost][{4}][Returning Lot/Serial: {0}][Full Qty: {1}][curAmount: {2}][RefNbr: {3}]"
                                                                    , inTranCost.LotSerialNbr, curQtySpecificCostLotSer, curAmount, inTranCost.RefNbr, this.batch.Current.BatNbr)
                                                            );
#endif
                                                        }

                                                        newAMMTranSplit.Qty = curQtySpecificCostLotSer;
                                                        newAMMTranSplit.LotSerialNbr = inTranCost.LotSerialNbr;

                                                        //KEEP TRACK OF ORIGINAL BATCH INFO BEING RETURNED
                                                        newAMMTranSplit.OrigSource = Common.ModuleAM;
                                                        newAMMTranSplit.OrigBatNbr = ammTranSplit.BatNbr;
                                                        newAMMTranSplit.OrigLineNbr = ammTranSplit.LineNbr;
                                                        newAMMTranSplit.OrigSplitLineNbr = ammTranSplit.SplitLineNbr;

                                                        newAMMTranSplit = this.splits.Insert(newAMMTranSplit);

                                                        LotSerQtySpecCostRT += curQtySpecificCostLotSer;
                                                        if (LotSerQtySpecCostRT >= curQtyLotSer)
                                                        {
                                                            //done/stop loop - used up all the qty for the Manufacturing transaction
                                                            break;
                                                        }
                                                    }
                                                }
                                                #endregion
                                            }
                                            else
                                            {
                                                #region All other non specific cost - stock - lot or serial items

                                                var newAMMTranSplit = new AMMTranSplit
                                                {
                                                    TranType = newAmmTran.TranType,
                                                    BatNbr = newAmmTran.BatNbr,
                                                    LineNbr = newAmmTran.LineNbr,
                                                    InventoryID = newAmmTran.InventoryID,
                                                    SubItemID = newAmmTran.SubItemID,
                                                    UOM = newAmmTran.UOM,
                                                    SiteID = newAmmTran.SiteID,
                                                    LocationID = newAmmTran.LocationID
                                                };

                                                //This is not setting correctly anywhere else. So forcing this here
                                                newAMMTranSplit.TranType = AMTranType.Return;
                                                newAMMTranSplit.InvtMult = AMTranType.InvtMult(newAMMTranSplit.TranType);

                                                if (LotSerQtyRT + curQtyLotSer > curQty)
                                                {   
                                                    //Get partial qty for this entry
#if DEBUG
                                                    AMDebug.TraceWriteMethodName(
                                                        $"[{this.batch.Current.BatNbr}][ValMethod: {inventoryItem.ValMethod}][Returning Lot/Serial: {ammTranSplit.LotSerialNbr}][*Partial* Qty: {curQtyLotSer}]"
                                                    );
#endif
                                                    curQtyLotSer = curQty - LotSerQtyRT;
                                                }
#if DEBUG
                                                else
                                                {   //Full qty
                                                    AMDebug.TraceWriteMethodName(
                                                        $"[{this.batch.Current.BatNbr}][ValMethod: {inventoryItem.ValMethod}][Returning Lot/Serial: {ammTranSplit.LotSerialNbr}][Full Qty: {curQtyLotSer}]"
                                                    );
                                                }
#endif
                                                newAMMTranSplit.Qty = curQtyLotSer;
                                                newAMMTranSplit.LotSerialNbr = ammTranSplit.LotSerialNbr;

                                                //KEEP TRACK OF ORIGINAL BATCH INFO BEING RETURNED
                                                newAMMTranSplit.OrigSource = Common.ModuleAM;
                                                newAMMTranSplit.OrigBatNbr = ammTranSplit.BatNbr;
                                                newAMMTranSplit.OrigLineNbr = ammTranSplit.LineNbr;
                                                newAMMTranSplit.OrigSplitLineNbr = ammTranSplit.SplitLineNbr;

                                                newAMMTranSplit = this.splits.Insert(newAMMTranSplit);

                                                LotSerQtyRT += curQtyLotSer;
                                                if (LotSerQtyRT >= curQty)
                                                {
                                                    //done/stop loop - used up all the qty for the Manufacturing transaction
                                                    break;
                                                }

                                                #endregion
                                            }

                                        }
                                    }
                                }

                                issuedQtyRT += curQty;
                                tranAmountRT += curAmount;

                                if (issuedQtyRT >= tranReturningQty)
                                {
                                    //End loop on trans - found all the trans/qty required for returning
                                    break;
                                }
                            }
                        }

                        if (issuedQtyRT == tranReturningQty && issuedQtyRT.GetValueOrDefault() != 0)
                        {
                            newAmmTran.UnitCost = tranAmountRT / issuedQtyRT;
                        }

                        if (lotSerClass != null && (lotSerClass.LotSerTrack != INLotSerTrack.NotNumbered)
                            && (this.splits.Current.BatNbr == newAmmTran.BatNbr)
                            && (this.splits.Current.LineNbr == newAmmTran.LineNbr)
                            && (this.splits.Current.InventoryID == newAmmTran.InventoryID))
                        {
                            //Not lot number item - make sure the split is still setup correctly
                            //Make sure the tran type and invtmult are set correctly
                            this.splits.Current.TranType = AMTranType.Return;
                            this.splits.Current.InvtMult = AMTranType.InvtMult(AMTranType.Return);
                        }

                    }
                }
            }
            catch (Exception e)
            {
                if (IsImport)
                {
                    PXTrace.WriteError($"Error received during material import: {e.Message}");
                    throw;
                }

                PXTrace.WriteWarning(e);
#if DEBUG
                AMDebug.TraceWriteLine("----------------[ #### Exception in tran return lookup ####]----------------");
                AMDebug.TraceWriteMethodName(e.Source);
                AMDebug.TraceWriteMethodName(e.Message);
                AMDebug.TraceWriteLine("----------------[ #### Exception in tran return lookup ####]----------------");
#endif
            }

            //  UPDATE AMMTRAN
            //  Make sure unit cost is updated (Returns only)
            return this.transactions.Update(newAmmTran);

            //End of returns
            #endregion
        }

        protected virtual AMMTranSplit InsertNewTransactionSplit(AMMTranSplit tranSplit)
        {
            if (tranSplit == null)
            {
                return null;
            }

            if (transactions?.Current == null)
            {
                throw new PXArgumentException(nameof(transactions));
            }

            var newSplit = splits.Insert();
            newSplit.LocationID = tranSplit.LocationID;
            newSplit.LotSerialNbr = tranSplit.LotSerialNbr;
            newSplit.ExpireDate = tranSplit.ExpireDate;
            // Allocations are always in the base UOM (use base qty is correct)
            newSplit.Qty = tranSplit.BaseQty;
            newSplit.OrigSource = tranSplit.OrigSource;
            newSplit.OrigBatNbr = tranSplit.OrigBatNbr;
            newSplit.OrigLineNbr = tranSplit.OrigLineNbr;
            newSplit.OrigSplitLineNbr = tranSplit.OrigSplitLineNbr;
			newSplit.ParentLotSerialNbr = tranSplit.ParentLotSerialNbr;
            return splits.Update(newSplit);
        }

        #endregion

        #region AMBatchEntryBase members

        public override PXSelectBase<AMBatch> AMBatchDataMember => batch;
        public override PXSelectBase<AMMTran> AMMTranDataMember => transactions;
        public override PXSelectBase<AMMTran> LSSelectDataMember => LineSplittingExt.lsselect;
        public override PXSelectBase<AMMTranSplit> AMMTranSplitDataMember => splits;

		#endregion


	}
}
