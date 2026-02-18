using PX.Data;
using PX.Objects.AM.Attributes;

namespace PX.Objects.AM
{
    public class BOMSetup : PXGraph<BOMSetup>
    {
        public PXSave<AMBSetup> Save;
        public PXCancel<AMBSetup> Cancel;

        public PXSelect<AMBSetup> AMBSetupRecord;

        public PXSelect<AMECRSetupApproval> ECRSetupApproval;
        public PXSelect<AMECOSetupApproval> ECOSetupApproval;

        protected virtual void AMBSetup_ECRRequestApproval_FieldUpdated(PXCache sender, PXFieldUpdatedEventArgs e)
        {
            // Same Logic used on SOSetupMaint (19R1) - but using FieldUpdated
            PXCache cache = this.Caches[typeof(AMECRSetupApproval)];
            PXResultset<AMECRSetupApproval> setups = PXSelect<AMECRSetupApproval>.Select(sender.Graph, null);
            foreach (AMECRSetupApproval setup in setups)
            {
                setup.IsActive = ((AMBSetup)e.Row)?.ECRRequestApproval ?? false;
                cache.Update(setup);
            }
        }

        protected virtual void AMBSetup_ECORequestApproval_FieldUpdated(PXCache sender, PXFieldUpdatedEventArgs e)
        {
            // Same Logic used on SOSetupMaint (19R1) - but using FieldUpdated
            PXCache cache = this.Caches[typeof(AMECOSetupApproval)];
            PXResultset<AMECOSetupApproval> setups = PXSelect<AMECOSetupApproval>.Select(sender.Graph, null);
            foreach (AMECOSetupApproval setup in setups)
            {
                setup.IsActive = ((AMBSetup)e.Row)?.ECORequestApproval ?? false;
                cache.Update(setup);
            }
        }

		protected virtual void _(Events.RowSelected<AMBSetup> e)
        {
			bool isECCEnabled = PXAccess.FeatureInstalled<CS.FeaturesSet.manufacturingECC>();

			PXUIFieldAttribute.SetVisible<AMBSetup.eCRRequestApproval>(e.Cache, null, isECCEnabled);
			PXUIFieldAttribute.SetVisible<AMBSetup.eCORequestApproval>(e.Cache, null, isECCEnabled);			

			ECRSetupApproval.AllowSelect = isECCEnabled;
			ECOSetupApproval.AllowSelect = isECCEnabled;
        }

		[PXMergeAttributes(Method = MergeMethod.Append)]
		[PXRemoveBaseAttribute(typeof(PXDBIntAttribute))]
		[OperationDBTime]
		protected virtual void _(Events.CacheAttached<AMBSetup.defaultQueueTime> e) { }

		[PXMergeAttributes(Method = MergeMethod.Append)]
		[PXRemoveBaseAttribute(typeof(PXDBIntAttribute))]
		[OperationDBTime]
		protected virtual void _(Events.CacheAttached<AMBSetup.defaultFinishTime> e) { }

		[PXMergeAttributes(Method = MergeMethod.Append)]
		[PXRemoveBaseAttribute(typeof(PXDBIntAttribute))]
		[OperationDBTime]
		protected virtual void _(Events.CacheAttached<AMBSetup.defaultMoveTime> e) { }
	}
}
