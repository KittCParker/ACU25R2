using PX.Data;
using PX.Objects.GL;

namespace PX.Objects.AM.GraphExtensions
{
    public class JournalEntryAMExtension : PXGraphExtension<JournalEntry>
    {
        public static bool IsActive()
        {
            return PXAccess.FeatureInstalled<CS.FeaturesSet.manufacturing>();
        }

        /// <summary>
        /// Is the journal entry running as an internal manufacturing call/process
        /// </summary>
        protected bool IsInternalCall;

        /// <summary>
        /// Mark the journal entry as an internal Manufacturing call when true
        /// </summary>
        internal static void SetIsInternalCall(JournalEntry graph, bool isInternal)
        {
            var graphExt = graph?.GetExtension<JournalEntryAMExtension>();
            if (graphExt == null)
            {
                return;
            }

            graphExt.IsInternalCall = isInternal;
        }

        protected virtual bool IsManufacturingBatch(Batch batch)
        {
            return batch != null && batch.OrigModule == Common.ModuleAM;
        }

        /// Overrides <seealso cref="JournalEntry.Batch_RowSelected(PXCache, PXRowSelectedEventArgs)"/>
        [PXOverride]
        public void Batch_RowSelected(PXCache cache, PXRowSelectedEventArgs e,
            PXRowSelected base_Batch_RowSelected) // TODO: consider using a regular event handler
        {
            base_Batch_RowSelected(cache, e);

            var glBatch = (Batch)e.Row;

            var isMfg = IsManufacturingBatch(glBatch);
            if (isMfg)
            {
                Base.viewDocument.SetEnabled(true);
            }

            if (glBatch == null || IsInternalCall || glBatch.Released.GetValueOrDefault() || !isMfg)
            {
                return;
            }

            PXUIFieldAttribute.SetEnabled(cache, e.Row, false);

            //Keep the key fields enabled so the user can change to different batch numbers
            PXUIFieldAttribute.SetEnabled<Batch.module>(cache, e.Row, true);
            PXUIFieldAttribute.SetEnabled<Batch.batchNbr>(cache, e.Row, true);

            if (glBatch.Hold.GetValueOrDefault())
            {
                // Disable batch as the release should come from the Manufacturing Batch
                //  In some cases there are batches with no lines/zero cost and if no cost give the users the ability to delete
                cache.AllowDelete = glBatch.CuryCreditTotal.GetValueOrDefault() == 0 && glBatch.CuryDebitTotal.GetValueOrDefault() == 0;
                Base.GLTranModuleBatNbr.AllowInsert = false;
                Base.GLTranModuleBatNbr.AllowDelete = false;
            }
        }

        /// Overrides <seealso cref="JournalEntry.GLTran_RowSelected(PXCache, PXRowSelectedEventArgs)"/>
        [PXOverride]
        public void GLTran_RowSelected(PXCache cache, PXRowSelectedEventArgs e,
            PXRowSelected base_GLTran_RowSelected)
        {
            base_GLTran_RowSelected(cache, e);
            var batch = Base.BatchModule?.Current;
            var glTran = (GLTran)e.Row;
            if (glTran == null || IsInternalCall || batch == null || batch.Released == true)
            {
                return;
            }

            if (IsManufacturingBatch(batch) && !Base.GLTranModuleBatNbr.AllowInsert)
            {
                PXUIFieldAttribute.SetEnabled(Base.GLTranModuleBatNbr.Cache, glTran, false);
            }
        }
    }
}
