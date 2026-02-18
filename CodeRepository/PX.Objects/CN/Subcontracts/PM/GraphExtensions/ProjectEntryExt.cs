using System;
using System.Collections;
using PX.Data;
using PX.Objects.CN.Common.Extensions;
using PX.Objects.CN.Subcontracts.SC.Graphs;
using PX.Objects.CS;
using PX.Objects.PM;
using PX.Objects.PO;
using static PX.Objects.AR.MinGrossProfitValidator;
using Messages = PX.Objects.CN.Subcontracts.PM.Descriptor.Messages;

namespace PX.Objects.CN.Subcontracts.PM.GraphExtensions
{
    public class ProjectEntryExt : PXGraphExtension<ProjectEntry>
    {
	    public static bool IsActive()
	    {
		    return PXAccess.FeatureInstalled<FeaturesSet.construction>();
	    }

		public override void Initialize()
        {
            AddSubcontractType();
        }

        /// Overrides <seealso cref="ProjectEntry.ViewPurchaseOrder(PXAdapter)"/>
        [PXOverride]
        public IEnumerable ViewPurchaseOrder(PXAdapter adapter,
            Func<PXAdapter, IEnumerable> base_ViewPurchaseOrder)
        {
            var commitment = Base.PurchaseOrders.Current;
            if (commitment.OrderType == POOrderType.RegularSubcontract)
            {
                RedirectToSubcontractEntry(commitment);
            }
            return base_ViewPurchaseOrder(adapter);
        }

		public virtual bool CreateSubcontractVisible()
		{
			return Base.CostCommitmentTrackingEnabled()
				&& !Base.IsUserNumberingOn(PO.Descriptor.Messages.PoSetup.SubcontractNumberingName);
		}

		protected virtual void _(Events.RowSelected<PMProject> e)
		{
			createSubcontract.SetVisible(CreateSubcontractVisible());
			createSubcontract.SetEnabled(CreateSubcontractVisible() && ProjectEntry.IsProjectEditable(e.Row));
		}

		private static void RedirectToSubcontractEntry(POOrder commitment)
        {
            var graph = PXGraph.CreateInstance<SubcontractEntry>();
            graph.Document.Current = commitment;
			ProjectAccountingService.NavigateToScreen(graph, Messages.Subcontract);
        }

        private void AddSubcontractType()
        {
            var allowedValues = POOrderType.RegularSubcontract.CreateArray();
            var allowedLabels = Messages.Subcontract.CreateArray();
            PXStringListAttribute.AppendList<POOrder.orderType>(Base.PurchaseOrders.Cache, null, allowedValues,
                allowedLabels);
        }

        public PXAction<PMProject> createSubcontract;
        [PXUIField(DisplayName = Messages.CreateSubcontract, MapEnableRights = PXCacheRights.Select, MapViewRights = PXCacheRights.Select)]
        [PXButton]
        public virtual IEnumerable CreateSubcontract(PXAdapter adapter)
        {
	        return Base.CreatePOOrderBase<SubcontractEntry>(adapter, Messages.CreateSubcontract);
        }
	}
}
