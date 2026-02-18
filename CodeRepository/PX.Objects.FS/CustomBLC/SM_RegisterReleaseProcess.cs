using PX.Data;
using PX.Objects.CS;
using PX.Objects.PM;

namespace PX.Objects.FS
{
    public class SM_RegisterReleaseProcess : PXGraphExtension<RegisterReleaseProcess>
    {
        public static bool IsActive()
        {
            return PXAccess.FeatureInstalled<FeaturesSet.serviceManagementModule>();
        }

        #region Overrides
        public delegate PMRegister OnBeforeReleaseDelegate(PMRegister doc);

        /// Overrides <seealso cref="RegisterReleaseProcess.OnBeforeRelease(PMRegister)"/>
        [PXOverride]
        public PMRegister OnBeforeRelease(PMRegister doc,
            OnBeforeReleaseDelegate base_OnBeforeRelease) // TODO: use generic delegate instead (Action<...> or Func<...>)
        {
            ValidatePostBatchStatus(PXDBOperation.Update, ID.Batch_PostTo.PM, doc.Module, doc.RefNbr);

            return base_OnBeforeRelease(doc);
        }
        #endregion

        #region Validations
        public virtual void ValidatePostBatchStatus(PXDBOperation dbOperation, string postTo, string createdDocType, string createdRefNbr)
        {
            DocGenerationHelper.ValidatePostBatchStatus<PMRegister>(Base, dbOperation, postTo, createdDocType, createdRefNbr);
        }
        #endregion
    }
}
