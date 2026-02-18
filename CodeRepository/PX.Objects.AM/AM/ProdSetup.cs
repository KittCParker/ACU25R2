using PX.Data;
using System.Collections;
using PX.Objects.CS;
using PX.Objects.GL;
using PX.Objects.IN;
using PX.Data.BQL.Fluent;
using PX.Data.BQL;
using System.Linq;
using PX.Objects.AM.CacheExtensions;
using System.Collections.Generic;

namespace PX.Objects.AM
{
    public class ProdSetup : PXGraph<ProdSetup>
    {
        public PXSelect<AMPSetup> ProdSetupRecord;
        public PXSave<AMPSetup> Save;
        public PXCancel<AMPSetup> Cancel;
        public PXSelect<AMScanSetup, Where<AMScanSetup.branchID, Equal<Current<AccessInfo.branchID>>>> ScanSetup;

        protected virtual IEnumerable scanSetup()
        {
            AMScanSetup result = PXSelect<AMScanSetup, Where<AMScanSetup.branchID, Equal<Current<AccessInfo.branchID>>>>.Select(this);
            return new AMScanSetup[] { result ?? ScanSetup.Insert() };
        }

        public PXSelect<AMScanUserSetup, Where<AMScanUserSetup.isOverridden, Equal<False>>> ScanUserSetups;

		protected virtual void _(Events.RowUpdated<AMScanSetup> e)
        {
            if (e.Row == null)
            {
                return;
            }

            foreach (AMScanUserSetup userSetup in ScanUserSetups.Select())
            {
                userSetup.DefaultWarehouse = e.Row.DefaultWarehouse;
				userSetup.DefaultLotSerialNumber = e.Row.DefaultLotSerialNumber;
				userSetup.DefaultExpireDate = e.Row.DefaultExpireDate;
				ScanUserSetups.Update(userSetup);
            }
        }

        public override void Persist()
        {
            var prodSetup = ProdSetupRecord?.Current;
            if (prodSetup == null)
            {
                return;
            }

			var oldRow = (AMPSetup)ProdSetupRecord.Cache.GetOriginal(prodSetup);
			var isNewProcessEnabled = ProdSetupRecord.Cache.GetStatus(prodSetup) == PXEntryStatus.Updated && prodSetup.UseNewReleaseProcess.GetValueOrDefault()
				&& oldRow != null && oldRow.UseNewReleaseProcess.GetValueOrDefault() != prodSetup.UseNewReleaseProcess.GetValueOrDefault();
			if (isNewProcessEnabled)
			{
				UseNewReleaseProcessHasChanged();
			}
			var hasProcessChanged = (ProdSetupRecord.Cache.GetStatus(prodSetup) == PXEntryStatus.Inserted && prodSetup.UseNewReleaseProcess.GetValueOrDefault())
				|| (oldRow != null && oldRow.UseNewReleaseProcess.GetValueOrDefault() != prodSetup.UseNewReleaseProcess.GetValueOrDefault());

            var setupRowStatus = ProdSetupRecord.Cache.GetStatus(prodSetup);
            var oldSchdBlockSize = (int?)ProdSetupRecord.Cache.GetValueOriginal<AMPSetup.schdBlockSize>(prodSetup);
            var newBlockSize = prodSetup.SchdBlockSize;
            var blockSizeChanged = setupRowStatus == PXEntryStatus.Updated && newBlockSize != null && oldSchdBlockSize != null && newBlockSize != oldSchdBlockSize;

            if (blockSizeChanged)
            {
                //Postpone the change of block size until the SyncBlockSizeChange process completes (will setup table there)
                prodSetup.SchdBlockSize = oldSchdBlockSize;
                ProdSetupRecord.Update(prodSetup);
            }
            else if (setupRowStatus == PXEntryStatus.Inserted || setupRowStatus == PXEntryStatus.Updated)
            {
                var setup = (AMAPSMaintenanceSetup)PXSelect<AMAPSMaintenanceSetup>.Select(this);
                if (setup == null)
                {
                    Common.Cache.AddCacheView<AMAPSMaintenanceSetup>(this);
                    this.Caches<AMAPSMaintenanceSetup>().Insert();
                }
            }

            base.Persist();

			if (hasProcessChanged) { InitializePlannedOrdersForOverheads(prodSetup.UseNewReleaseProcess.GetValueOrDefault()); }

            if (blockSizeChanged)
            {
                PXLongOperation.StartOperation(this, () =>
                {
                    SyncBlockSizeChange(newBlockSize, oldSchdBlockSize.GetValueOrDefault());
                });
            }
        }

		/// <summary>
		/// Initialize orders which have no transactions and not canceled.
		/// </summary>
		/// <param name="initValue">Value to set for <see cref="AMProdItem.IsOnTimeOverhead"/></param>
		protected virtual void InitializePlannedOrdersForOverheads(bool initValue)
		{
			PXLongOperation.StartOperation(this, () =>
			{
				PXDatabase.Update<AMProdItem>(
					new PXDataFieldRestrict<AMProdItem.hasTransactions>(false),
					new PXDataFieldRestrict<AMProdItem.canceled>(false),
					new PXDataFieldAssign<AMProdItem.isOnTimeOverhead>(initValue)
					);
			});
		}

        protected static void SyncBlockSizeChange(int? newBlockSize, int? oldBlockSize)
        {
            if (newBlockSize == null || oldBlockSize == null)
            {
                return;
            }

            APSMaintenanceProcess.UpdateBlockSizeProcess(newBlockSize.GetValueOrDefault(), oldBlockSize.GetValueOrDefault());
        }

		protected virtual void _(Events.RowSelected<AMPSetup> e)
		{
			if (e.Row == null) { return; }

			PXUIFieldAttribute.SetRequired<AMPSetup.fixMfgCalendarID>(e.Cache, e.Row.FMLTime.GetValueOrDefault());
			PXUIFieldAttribute.SetRequired<AMPSetup.fMLTimeUnits>(e.Cache, false);
			PXUIFieldAttribute.SetEnabled<AMPSetup.useNewReleaseProcess>(e.Cache, e.Row, e.Cache.IsRowInserted(e.Row) || e.Row.UseNewReleaseProcess != true);
        }

        protected virtual void AMPSetup_SchdBlockSize_FieldUpdating(PXCache cache, PXFieldUpdatingEventArgs e)
        {
            var row = (AMPSetup) e.Row;
            if (row?.SchdBlockSize == null || IsImport || IsContractBasedAPI)
            {
                return;
            }

            var scheduleExists = (AMWCSchd)PXSelect<AMWCSchd>.SelectWindowed(this, 0, 1);

            if (scheduleExists == null)
            {
                return;
            }

            if (ProdSetupRecord.Ask(Messages.ChangingBlockSizeMsg, MessageButtons.YesNo) != WebDialogResult.Yes)
            {
                e.Cancel = true;
                e.NewValue = row.SchdBlockSize;
            }
        }

		protected virtual void _(Events.FieldUpdating<AMPSetup, AMPSetup.lockWorkflowEnabled> e)
		{
			if (e.Row == null && e.NewValue == null)
			{
				return;
			}
			if (PXSelect<AMProdItem, Where<AMProdItem.locked, Equal<True>,
					And<AMProdItem.closed, Equal<False>>>>.SelectWindowed(this, 0, 1).Any()
				&& (bool)e.NewValue == false)
			{				
				e.Cancel = true;
				throw new PXSetPropertyException(Messages.DisableLockProductionWorkflowExist, PXErrorLevel.Error);
			}
		}

		protected virtual void AMPSetup_FMLTime_FieldUpdated(PXCache cache, PXFieldUpdatedEventArgs e)
        {
            var productionSetup = (AMPSetup)e.Row;
            if (productionSetup == null)
            {
                return;
            }

            if (productionSetup.FMLTime.GetValueOrDefault() && productionSetup.FMLTimeUnits == null)
            {
                //Default days
                productionSetup.FMLTimeUnits = Attributes.TimeUnits.Days;
            }
        }

        protected virtual void AMPSetup_RowPersisting(PXCache sender, PXRowPersistingEventArgs e)
        {
            var productionSetup = (AMPSetup)e.Row;
            if (productionSetup == null)
            {
                return;
            }

            if (productionSetup.FixMfgCalendarID == null && (productionSetup.FMLTime ?? false))
            {
                sender.RaiseExceptionHandling<AMPSetup.fixMfgCalendarID>(productionSetup, productionSetup.FixMfgCalendarID, new PXSetPropertyException(Messages.MissingFixMfgCalendar, PXErrorLevel.Error));
            }
        }

        protected virtual void AMPSetup_CTPOrderType_FieldVerifying(PXCache sender, PXFieldVerifyingEventArgs e)
        {            
            if (e.NewValue == null)
                return;

            PXResult<AMOrderType, Numbering> result = (PXResult<AMOrderType, Numbering>)SelectFrom<AMOrderType>.InnerJoin<Numbering>.
                On<AMOrderType.prodNumberingID.IsEqual<Numbering.numberingID>>.
                Where<AMOrderType.orderType.IsEqual<@P.AsString.Fixed.ASCII>>.View.Select(this, e.NewValue).First();
            if(result != null && ((Numbering)result).UserNumbering == true)
            {
                throw new PXSetPropertyException(Messages.GetLocal(Messages.UnableToUpdateField,
                    PXUIFieldAttribute.GetDisplayName<AMPSetup.cTPOrderType>(ProdSetupRecord.Cache),
                    Messages.GetLocal(Messages.CTPOrderTypeCannotBeManual)));
            }
        }

		protected virtual void UseNewReleaseProcessHasChanged()
		{
			var cmd = new SelectFrom<AMBatch>
			  .LeftJoin<AMBatch2>
				.On<AMBatch.docType.IsEqual<AMBatch2.origDocType>
				  .And<AMBatch.batNbr.IsEqual<AMBatch2.origBatNbr>>>
			  .LeftJoin<INRegister>
				.On<AMBatch.docType.IsEqual<INRegisterExt.aMDocType>
				  .And<AMBatch.batNbr.IsEqual<INRegisterExt.aMBatNbr>>>
			  .LeftJoin<Batch>
				.On<AMBatch.docType.IsEqual<BatchExt.aMDocType>
				  .And<AMBatch.batNbr.IsEqual<BatchExt.aMBatNbr>>>
			  .Where<AMBatch.released.IsEqual<False>>
			  .View(this);

			using (new PXFieldScope(cmd.View,
			  typeof(AMBatch.docType),
			  typeof(AMBatch.batNbr),
			  typeof(AMBatch.released),
			  typeof(INRegister.docType),
			  typeof(INRegister.refNbr),
			  typeof(INRegister.released),
			  typeof(Batch.module),
			  typeof(Batch.batchNbr),
			  typeof(Batch.released)))
			{
				var hasLinkedBatch = false;
				var allBatches = new List<string>();
				var msgCount = 0;
				foreach (PXResult<AMBatch, AMBatch2, INRegister, Batch> result in cmd.Select())
				{
					msgCount++;
					var mfgBatch = result.GetItem<AMBatch>();
					var mfgChildBatch = result.GetItem<AMBatch2>();
					var childINBatch = result.GetItem<INRegister>();
					var childGLBatch = result.GetItem<Batch>();

					var childBatches = new List<string>();
					if (mfgChildBatch?.BatNbr != null)
					{
						var rMsg = mfgChildBatch.Released == true ? Messages.GetLocal(Messages.Released) : Messages.GetLocal(Messages.Unreleased);
						childBatches.Add($"{Attributes.AMDocType.GetDocTypeDesc(mfgChildBatch.DocType)} {mfgChildBatch.BatNbr} {rMsg}");
					}
					if (childINBatch?.RefNbr != null)
					{
						var rMsg = childINBatch.Released == true ? Messages.GetLocal(Messages.Released) : Messages.GetLocal(Messages.Unreleased);
						childBatches.Add($"{INDocType.ListAttribute.GetLocalizedLabel<INRegister.docType>(Caches[typeof(INRegister)], childINBatch)} {childINBatch.RefNbr} {rMsg}");
					}
					if (childGLBatch?.RefNbr != null)
					{
						var rMsg = childGLBatch.Released == true ? Messages.GetLocal(Messages.Released) : Messages.GetLocal(Messages.Unreleased);
						childBatches.Add($"{Messages.GetLocal(GL.Messages.JournalEntry)} {childGLBatch.Module} {childGLBatch.BatchNbr} {rMsg}");
					}
					var sb = new System.Text.StringBuilder($"{Attributes.AMDocType.GetDocTypeDesc(mfgBatch?.DocType)} {mfgBatch?.BatNbr}");
					if (childBatches.Count > 0)
					{
						sb.Append($" [{string.Join(", ", childBatches.ToArray())}]");
						hasLinkedBatch |= true;
					}

					if (msgCount <= 8)
					{
						PXTrace.WriteError(Messages.GetLocal(Messages.UnreleasedTransactionsExist, sb.ToString()));
					}
					allBatches.Add(sb.ToString());
				}

				if (allBatches.Count > 0 && hasLinkedBatch)
				{
					throw new PXException(Messages.UnreleasedTransactionsExist, string.Join("; ", allBatches.ToArray()));
				}
			}
		}
	}
}
