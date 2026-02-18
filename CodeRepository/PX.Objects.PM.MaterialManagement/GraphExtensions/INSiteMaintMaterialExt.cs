using PX.Data;
using PX.Objects.IN;

namespace PX.Objects.PM
{
    public class INSiteMaintMaterialExt : PXGraphExtension<INSiteMaint>
    {
        public static bool IsActive()
        {
            return PXAccess.FeatureInstalled<CS.FeaturesSet.materialManagement>();
        }

        [PXMergeAttributes(Method = MergeMethod.Append)]
        [PXRestrictor(typeof(Where<PMProject.accountingMode, Equal<ProjectAccountingModes.linked>>), PM.Messages.InvalidProject_AccountingMode, typeof(PMProject.contractCD))]
        protected virtual void _(Events.CacheAttached<INLocation.projectID> e) { }
    }
}
