using PX.Data;
using PX.Data.BQL.Fluent;
using PX.Objects.CN.Subcontracts.SC.Graphs;
using PX.Objects.PO;
using System;
using System.Collections;
using static PX.Objects.PM.DataViewHelper;

namespace PX.Objects.PM.Project.Overview
{
	/// <summary>
	/// The 'Subcontracts and Purchases' section on the PM301500 screen.
	/// </summary>
	public class ProjectPurchasesExt : ProjectOverviewExtension
	{
		public static bool IsActive()
		{
			return PXAccess.FeatureInstalled<CS.FeaturesSet.construction>();
		}

		public PXSetup<POSetup> POSetup;

		[PXFilterable]
		public SelectFrom<POOrder>.InnerJoin<ProjectPOLine>
				.On<ProjectPOLine.orderNbr.IsEqual<POOrder.orderNbr>.And<ProjectPOLine.orderType.IsEqual<POOrder.orderType>>>
				.Where<ProjectPOLine.projectID.IsEqual<PMProject.contractID.FromCurrent>.And<POOrder.orderType.IsNotEqual<POOrderType.regularSubcontract>>>
				.OrderBy<POOrder.createdDateTime.Desc>.View PurchaseOrders;

		[PXFilterable]
		public SelectFrom<POOrder>.InnerJoin<ProjectPOLine>
				.On<ProjectPOLine.orderNbr.IsEqual<POOrder.orderNbr>.And<ProjectPOLine.orderType.IsEqual<POOrder.orderType>>>
				.Where<ProjectPOLine.projectID.IsEqual<PMProject.contractID.FromCurrent>.And<POOrder.orderType.IsEqual<POOrderType.regularSubcontract>>>
				.OrderBy<POOrder.createdDateTime.Desc>.View Subcontracts;

		public PXAction<PMProject> openPurchaseOrders;
		[PXUIField(DisplayName = "", MapEnableRights = PXCacheRights.Select, MapViewRights = PXCacheRights.Select)]
		[PXButton(DisplayOnMainToolbar = false)]
		public virtual IEnumerable OpenPurchaseOrders(PXAdapter adapter)
		{
			ProjectAccountingService.NavigateToGenericIquiry(
				GenericInquiryScreens.PurchaseOrders,
				DataViewFilter.Create<POOrder, POOrder.projectID>(PXCondition.EQ, Base.Project.Current.ContractCD));

			return adapter.Get();
		}

		public PXAction<PMProject> openSubcontracts;
		[PXUIField(DisplayName = "", MapEnableRights = PXCacheRights.Select, MapViewRights = PXCacheRights.Select)]
		[PXButton(DisplayOnMainToolbar = false)]
		public virtual IEnumerable OpenSubcontracts(PXAdapter adapter)
		{
			ProjectAccountingService.NavigateToGenericIquiry(
				GenericInquiryScreens.Subcontracts,
				DataViewFilter.Create<POOrder, POOrder.projectID>(PXCondition.EQ, Base.Project.Current.ContractCD));

			return adapter.Get();
		}

		public PXAction<PMProject> createPurchaseOrder;
		[PXUIField(DisplayName = PM.Messages.CreatePurchaseOrder, MapEnableRights = PXCacheRights.Select, MapViewRights = PXCacheRights.Select)]
		[PXButton(DisplayOnMainToolbar = false)]
		public virtual IEnumerable CreatePurchaseOrder(PXAdapter adapter)
		{
			return CreatePOOrderBase<POOrderEntry>(adapter);
		}

		public PXAction<PMProject> createSubcontract;
		[PXUIField(DisplayName = CN.Subcontracts.PM.Descriptor.Messages.CreateSubcontract, MapEnableRights = PXCacheRights.Select, MapViewRights = PXCacheRights.Select)]
		[PXButton(DisplayOnMainToolbar = false)]
		public virtual IEnumerable CreateSubcontract(PXAdapter adapter)
		{
			return CreatePOOrderBase<SubcontractEntry>(adapter);
		}

		public PXAction<PMProject> createDropShipOrder;
		[PXUIField(DisplayName = PM.Messages.CreateDropShipOrder, MapEnableRights = PXCacheRights.Select, MapViewRights = PXCacheRights.Select)]
		[PXButton(DisplayOnMainToolbar = false)]
		public virtual IEnumerable CreateDropShipOrder(PXAdapter adapter)
		{
			return CreatePOOrderBase<POOrderEntry>(adapter, (graph, order) => graph.Document.Cache.SetValueExt<POOrder.orderType>(order, POOrderType.ProjectDropShip));
		}

		public virtual IEnumerable CreatePOOrderBase<TGraph>(PXAdapter adapter, Action<TGraph, POOrder> initializing = null)
			where TGraph : POOrderEntry, new()
		{
			var graph = PXGraph.CreateInstance<TGraph>();
			var order = graph.Document.Insert();

			if (initializing != null)
				initializing.Invoke(graph, order);

			graph.Document.Cache.SetValueExt<POOrder.projectID>(order, Base.Project.Current.ContractID);

			ProjectAccountingService.NavigateToScreen(graph);
			return adapter.Get();
		}

		protected virtual void _(Events.RowSelected<PMProject> e)
		{
			var isNewProject = Base.IsNewProject();

			// Acuminator disable once PX1049 DatabaseQueriesInRowSelected [Justification]
			createSubcontract.SetVisible(!isNewProject && Base.CostCommitmentTrackingEnabled() && !Base.IsUserNumberingOn(CN.Subcontracts.PO.Descriptor.Messages.PoSetup.SubcontractNumberingName));

			// Acuminator disable once PX1049 DatabaseQueriesInRowSelected [Justification]
			var createPOVisible = !isNewProject && Base.CostCommitmentTrackingEnabled() && !Base.IsUserNumberingOn(POSetup.Current?.RegularPONumberingID);

			createPurchaseOrder.SetVisible(createPOVisible);
			createDropShipOrder.SetVisible(createPOVisible);
		}

		protected virtual void _(Events.RowSelected<POOrder> e)
		{
			e.Cache.AllowInsert = false;
			e.Cache.AllowUpdate = false;
			e.Cache.AllowDelete = false;
		}
	}
}
