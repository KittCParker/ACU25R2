using System;
using System.Collections.Generic;
using PX.Objects.AM.Attributes;
using PX.Data;
using PX.Objects.GL;

namespace PX.Objects.AM
{
    /// <summary>
    /// Manufacturing batch release graph
    /// </summary>
    public class AMDocumentRelease : PXGraph<AMDocumentRelease>
    {
        public PXCancel<AMBatch> Cancel;
        [PXFilterable]
        public PXProcessingJoin<AMBatch,
			InnerJoin<Branch, On<AMBatch.branchID, Equal<Branch.branchID>>>,
			Where<AMBatch.released, Equal<False>, And<AMBatch.hold, Equal<False>,
				And<AMBatch.origBatNbr, IsNull,
				And<Branch.baseCuryID, Equal<Current<AccessInfo.baseCuryID>>>>>>> AMDocumentList;

        public AMDocumentRelease()
        {
            AMDocumentList.SetProcessDelegate(
            delegate(List<AMBatch> list)
            {
                ReleaseDoc(list, true);
            });
        }

		public static bool UseNewReleaseProcess()
		{
			var useNewProcess = false;
			using (PXDataRecord record = PXDatabase.SelectSingle<AMPSetup>(
				new PXDataField<AMPSetup.useNewReleaseProcess>()))
			{
				useNewProcess = record?.GetBoolean(0) ?? false;
			}
			return useNewProcess;
		}

        public static void ReleaseDoc(List<AMBatch> list)
        {
            ReleaseDoc(list, false);
        }

        public static void ReleaseDoc(List<AMBatch> list, bool isMassProcess)
        {
            var failed = false;
			var useNewProcess = UseNewReleaseProcess();
			var rg1 = new Lazy<AMReleaseProcess>(() => PXGraph.CreateInstance<AMReleaseProcess>());
			var rg2 = new Lazy<AMReleaseProcess2>(() => PXGraph.CreateInstance<AMReleaseProcess2>());

			for (var i = 0; i < list.Count; i++)
            {
                var doc = list[i];
                try
                {
					if (useNewProcess)
					{
						PXTrace.WriteInformation($"Releasing document {doc?.DocType}:{doc?.BatNbr} with new release process.");
						rg2.Value.Clear();
						rg2.Value.IsNewReleaseProcess = true;
						rg2.Value.ReleaseDocProc(doc);
					}
					else
					{
						rg1.Value.Clear();
						rg2.Value.IsNewReleaseProcess = false;
						rg1.Value.ReleaseDocProc(doc);
					}

                    if (isMassProcess)
                    {
                        PXProcessing<AMBatch>.SetInfo(i, PX.Data.ActionsMessages.RecordProcessed);
                    }
                }
                catch (Exception e)
                {
                    if (isMassProcess)
                    {
                        PXTraceHelper.WriteInformation($"Unable to release {AMDocType.GetDocTypeDesc(doc.DocType)} batch {doc.BatNbr}: {e.Message}");
                        PXProcessing<AMBatch>.SetError(i, e);
                        failed = true;
                    }
                    else if (list.Count == 1)
                    {
                        throw new PXOperationCompletedSingleErrorException(e);
                    }
                    else
                    {
                        PXTraceHelper.PxTraceException(e);

                        failed = true;
                    }
                }
            }

            if (failed)
            {
                throw new PXOperationCompletedException(PX.Data.ErrorMessages.SeveralItemsFailed);
            }
        }
    }
}
