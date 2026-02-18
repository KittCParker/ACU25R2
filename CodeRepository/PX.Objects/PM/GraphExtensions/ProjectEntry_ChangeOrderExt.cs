using PX.Common;
using PX.Data;
using PX.Data.BQL;
using PX.Data.BQL.Fluent;
using PX.Data.WorkflowAPI;
using PX.Objects.CS;
using System;
using PX.Objects.PM.Project.Overview;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using static PX.Objects.PM.DataViewHelper;

namespace PX.Objects.PM
{
	/// <summary>
	/// This class implements graph extension to use change order extension
	/// </summary>
	public class ProjectEntry_ChangeOrderExt : ChangeOrderExt<ProjectEntry, PMProject>
	{
		public static new bool IsActive()
		{
			return PXAccess.FeatureInstalled<FeaturesSet.changeOrder>();
		}

		public override PXSelectBase<PMChangeOrder> ChangeOrder => ChangeOrders;

		public override PMChangeOrder CurrentChangeOrder => ChangeOrders.Current;

		[PXFilterable]
		[PXCopyPasteHiddenView]
		[PXViewName(Messages.ChangeOrder)]
		public PXSelect<PMChangeOrder, Where<PMChangeOrder.projectID, Equal<Current<PMProject.contractID>>>> ChangeOrders;

		public PXAction<PMProject> createChangeOrder;
		[PXUIField(DisplayName = "Create Change Order", MapEnableRights = PXCacheRights.Select, MapViewRights = PXCacheRights.Select)]
		[PXButton]
		protected virtual IEnumerable CreateChangeOrder(PXAdapter adapter)
		{
			if (Base.Project.Current != null)
			{
				ChangeOrderEntry target = PXGraph.CreateInstance<ChangeOrderEntry>();
				target.Document.Insert();
				target.Document.SetValueExt<PMChangeOrder.projectID>(target.Document.Current, Base.Project.Current.ContractID);

				throw new PXRedirectRequiredException(target, false, Messages.ChangeOrder) { Mode = PXBaseRedirectException.WindowMode.New };
			}
			return adapter.Get();
		}

		protected virtual void _(Events.RowSelected<PMProject> e)
		{
			var changeOrderEnabled = ChangeOrderEnabled();
			var changeOrderVisible = ChangeOrderVisible();

			createChangeOrder.SetVisible(changeOrderVisible);
			createChangeOrder.SetEnabled(changeOrderEnabled);
		}

		public override bool ChangeOrderEnabled()
		{
			if (Base.Project.Current != null)
			{
				return Base.Project.Current.ChangeOrderWorkflow == true;
			}

			return ChangeOrderFeatureEnabled();
		}

		/// Overrides <seealso cref="ProjectEntry.ValidateProjectClosure(int?)"/>
		[PXOverride]
		public List<string> ValidateProjectClosure(int? projectID,
			Func<int?, List<string>> base_ValidateProjectClosure)
		{
			var errors = base_ValidateProjectClosure(projectID);

			var unreleasedChangeOrders = SelectFrom<PMChangeOrder>
				.Where<PMChangeOrder.projectID.IsEqual<P.AsInt>
					.And<PMChangeOrder.released.IsEqual<False>>>
				.View.ReadOnly.Select(Base, projectID).FirstTableItems;
			errors.AddRange(unreleasedChangeOrders.Select(x =>
				PXMessages.LocalizeFormatNoPrefix(Messages.CannotCloseProjectUnreleasedChangeOrder, x.RefNbr)));

			return errors;
		}
	}

	public class ProjectOverview_ChangeOrderExt : ProjectOverviewExtension
	{
		public static new bool IsActive()
		{
			return PXAccess.FeatureInstalled<FeaturesSet.changeOrder>();
		}
		public override void Initialize()
		{
			base.Initialize();
			// Acuminator disable once PX1085 DatabaseQueriesInPXGraphInitialization [Justification]
			createChangeOrder.SetVisible(!Base.IsUserNumberingOn(Base.Setup.Current?.ChangeOrderNumbering));
		}

		[PXFilterable]
		[PXCopyPasteHiddenView]
		[PXViewName(Messages.ChangeOrder)]
		public SelectFrom<PMChangeOrder>
			.Where<PMChangeOrder.projectID.IsEqual<PMProject.contractID.FromCurrent>>.View ChangeOrders;

		public virtual IEnumerable changeOrders()
		{
			PXDelegateResult result = new PXDelegateResult
			{
				IsResultFiltered = false,
				IsResultTruncated = false,
				IsResultSorted = false
			};

			var data = SelectFrom<PMChangeOrder>
				.Where<PMChangeOrder.projectID.IsEqual<PMProject.contractID.FromCurrent>>.View.Select(Base);

			if (!data.Any_())
				return result;

			var total = new PMChangeOrder();

			result.Add(total);

			foreach (PMChangeOrder item in data)
			{
				result.Add(item);

				total.RevenueTotal = total.RevenueTotal.GetValueOrDefault() + item.RevenueTotal.GetValueOrDefault();
				total.CostTotal = total.CostTotal.GetValueOrDefault() + item.CostTotal.GetValueOrDefault();
				total.CommitmentTotal = total.CommitmentTotal.GetValueOrDefault() + item.CommitmentTotal.GetValueOrDefault();
			}

			return result;
		}

		protected virtual void _(Events.RowSelected<PMChangeOrder> e)
		{
			e.Cache.AllowInsert = false;
			e.Cache.AllowUpdate = false;
			e.Cache.AllowDelete = false;
		}

		protected virtual void _(Events.RowSelected<PMProject> e)
		{
			createChangeOrder.SetEnabled(!Base.IsNewProject() && !Base.ProjectIsInactive());
		}

		public PXAction<PMProject> openChangeOrders;
		[PXUIField(DisplayName = "", MapEnableRights = PXCacheRights.Select, MapViewRights = PXCacheRights.Select)]
		[PXButton(DisplayOnMainToolbar = false)]
		public IEnumerable OpenChangeOrders(PXAdapter adapter)
		{
			ProjectAccountingService.NavigateToGenericIquiry(
				GenericInquiryScreens.ChangeOrders,
				DataViewFilter.Create<PMProject, PMProject.contractCD>(PXCondition.EQ, Base.Project.Current?.ContractCD));

			return adapter.Get();
		}

		public PXAction<PMProject> createChangeOrder;
		[PXUIField(DisplayName = "Create Change Order", MapEnableRights = PXCacheRights.Select, MapViewRights = PXCacheRights.Select)]
		[PXButton]
		protected virtual IEnumerable CreateChangeOrder(PXAdapter adapter)
		{
			ChangeOrderEntry graph = PXGraph.CreateInstance<ChangeOrderEntry>();
			graph.Document.Insert();
			graph.Document.SetValueExt<PMChangeOrder.projectID>(graph.Document.Current, Base.Project.Current?.ContractID);

			ProjectAccountingService.NavigateToScreen(graph);

			return adapter.Get();
		}
	}

	/// <summary>
	/// Extensions that used to configure Workflow for <see cref="ProjectEntry"/> and <see cref="PMProject"/>.
	/// </summary>
	public class ProjectEntry_ChangeOrderExt_Workflow : PXGraphExtension<ProjectEntry_Workflow, ProjectEntry>
	{
		public static bool IsActive()
		{
			return PXAccess.FeatureInstalled<FeaturesSet.changeOrder>();
		}

		public sealed override void Configure(PXScreenConfiguration config) =>
			Configure(config.GetScreenConfigurationContext<ProjectEntry, PMProject>());

		protected static void Configure(WorkflowContext<ProjectEntry, PMProject> context)
		{
			context.UpdateScreenConfigurationFor(screen =>
				screen
					.UpdateDefaultFlow(flow => flow
						.WithFlowStates(fss =>
						{
							fss.Update<ProjectStatus.planned>(flowState =>
							{
								return flowState
									.WithActions(actions =>
									{
										actions.Add<ProjectEntry_ChangeOrderExt>(g => g.createChangeOrder);
									});
							});
							fss.Update<ProjectStatus.active>(flowState =>
							{
								return flowState
									.WithActions(actions =>
									{
										actions.Add<ProjectEntry_ChangeOrderExt>(g => g.createChangeOrder);
									});
							});
							fss.Update<ProjectStatus.pendingApproval>(flowState =>
							{
								return flowState
									.WithActions(actions =>
									{
										actions.Add<ProjectEntry_ChangeOrderExt>(g => g.createChangeOrder);
									});
							});
						}))
					.WithActions(actions =>
					{
						actions.Add<ProjectEntry_ChangeOrderExt>(g => g.createChangeOrder,
							c => c.InFolder(context.Categories.Get(ToolbarCategory.ActionCategoryNames.ChangeManagement)));
					}));
		}
	}
}
