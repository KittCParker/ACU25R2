using PX.Data;
using PX.Data.WorkflowAPI;
using System.Collections;

namespace PX.Objects.PM
{
	using static BoundedTo<ProjectCostProjectionByDateEntry, PMCostProjectionByDate>;

	public partial class ProjectCostProjectionByDateEntry_ApprovalWorkflow : PXGraphExtension<ProjectCostProjectionByDateEntry_Workflow, ProjectCostProjectionByDateEntry>
	{
		private class ProjectCostProjectionByDateSetupApproval : IPrefetchable
		{
			public static bool IsActive => PXDatabase.GetSlot<ProjectCostProjectionByDateSetupApproval>(nameof(ProjectCostProjectionByDateSetupApproval), typeof(PMSetup)).RequestApproval;

			private bool RequestApproval;

			void IPrefetchable.Prefetch()
			{
				using (PXDataRecord setup = PXDatabase.SelectSingle<PMSetup>(new PXDataField<PMSetup.costProjectionByDateApprovalMapID>()))
				{
					if (setup != null)
						RequestApproval = setup.GetInt32(0).HasValue;
				}
			}
		}

		protected static bool ApprovalIsActive() => PXAccess.FeatureInstalled<CS.FeaturesSet.approvalWorkflow>() && ProjectCostProjectionByDateSetupApproval.IsActive;

		[PXWorkflowDependsOnType(typeof(PMSetup))]
		public sealed override void Configure(PXScreenConfiguration config) =>
			Configure(config.GetScreenConfigurationContext<ProjectCostProjectionByDateEntry, PMCostProjectionByDate>());

		public class Conditions : Condition.Pack
		{
			public Condition IsApproved => GetOrCreate(b => b.FromBql<
				PMCostProjectionByDate.approved.IsEqual<True>
			>());

			public Condition IsRejected => GetOrCreate(b => b.FromBql<
				PMCostProjectionByDate.rejected.IsEqual<True>
			>());

			public Condition IsNotApproved => GetOrCreate(b => b.FromBql<
				PMCostProjectionByDate.approved.IsEqual<False>
			>());

			public Condition IsNotRejected => GetOrCreate(b => b.FromBql<
				PMCostProjectionByDate.rejected.IsNotEqual<True>
			>());

			public Condition IsApprovalDisabled => GetOrCreate(b =>
				ApprovalIsActive()
					? b.FromBql<True.IsEqual<False>>()
					: b.FromBql<PMCostProjectionByDate.status.IsNotIn<ProjectCostProjectionByDateStatus.pendingApproval,
						ProjectCostProjectionByDateStatus.rejected>>()
			);
		}
		protected static void Configure(WorkflowContext<ProjectCostProjectionByDateEntry, PMCostProjectionByDate> context)
		{
			var conditions = context.Conditions.GetPack<Conditions>();

			var approvalCategory = context.Categories.CreateNew(
				ToolbarCategory.ActionCategoryNames.Approval,
				category => category.DisplayName(ToolbarCategory.ActionCategory.Approval));

			var approve = context.ActionDefinitions
				.CreateExisting<ProjectCostProjectionByDateEntry_ApprovalWorkflow>(g => g.approve, a => a
					.WithCategory(approvalCategory, g => g.removeHold)
					.PlaceAfter(g => g.removeHold)
					.IsHiddenWhen(conditions.IsApprovalDisabled)
					.WithFieldAssignments(fa => fa.Add<PMCostProjectionByDate.approved>(e => e.SetFromValue(true))));

			var reject = context.ActionDefinitions
				.CreateExisting<ProjectCostProjectionByDateEntry_ApprovalWorkflow>(g => g.reject, a => a
					.WithCategory(approvalCategory, approve)
					.PlaceAfter(approve)
					.IsHiddenWhen(conditions.IsApprovalDisabled)
					.WithFieldAssignments(fa => fa.Add<PMCostProjectionByDate.rejected>(e => e.SetFromValue(true))));

			var reassign = context.ActionDefinitions
				.CreateExisting(nameof(ProjectCostProjectionByDateEntry.Approval.ReassignApproval), a => a
					.WithCategory(approvalCategory)
					.PlaceAfter(reject)
					.IsHiddenWhen(conditions.IsApprovalDisabled));

			context.UpdateScreenConfigurationFor(screen =>
				screen
					.UpdateDefaultFlow(flow => flow
						.WithFlowStates(fss =>
						{
							fss.Add<ProjectCostProjectionByDateStatus.pendingApproval>(flowState =>
							{
								return flowState
									.WithActions(actions =>
									{
										actions.Add(approve, c => c.IsDuplicatedInToolbar());
										actions.Add(reject, c => c.IsDuplicatedInToolbar());
										actions.Add(reassign);
										actions.Add(g => g.hold);
									});
							});
							fss.Add<ProjectCostProjectionByDateStatus.rejected>(flowState =>
							{
								return flowState
									.WithActions(actions =>
									{
										actions.Add(g => g.hold, c => c.IsDuplicatedInToolbar());
									});
							});
						})
						.WithTransitions(transitions =>
						{
							transitions.UpdateGroupFrom<ProjectCostProjectionByDateStatus.onHold>(ts =>
							{
								ts.Update(t => t
									.To<ProjectCostProjectionByDateStatus.open>()
									.IsTriggeredOn(g => g.removeHold), t => t
									.When(conditions.IsApproved));
								ts.Add(t => t
									.To<ProjectCostProjectionByDateStatus.rejected>()
									.IsTriggeredOn(g => g.removeHold)
									.When(conditions.IsRejected));
								ts.Add(t => t
									.To<ProjectCostProjectionByDateStatus.pendingApproval>()
									.IsTriggeredOn(g => g.removeHold)
									.When(conditions.IsNotRejected)
									.When(conditions.IsNotApproved));
							});
							transitions.AddGroupFrom<ProjectCostProjectionByDateStatus.pendingApproval>(ts =>
							{
								ts.Add(t => t
									.To<ProjectCostProjectionByDateStatus.open>()
									.IsTriggeredOn(approve)
									.When(conditions.IsApproved));
								ts.Add(t => t
									.To<ProjectCostProjectionByDateStatus.rejected>()
									.IsTriggeredOn(reject)
									.When(conditions.IsRejected));
								ts.Add(t => t
									.To<ProjectCostProjectionByDateStatus.onHold>()
									.IsTriggeredOn(g => g.hold)
									.WithFieldAssignments(fa =>
									{
										fa.Add<PMCostProjectionByDate.approved>(f => f.SetFromValue(false));
										fa.Add<PMCostProjectionByDate.rejected>(f => f.SetFromValue(false));
										fa.Add<PMCostProjectionByDate.hold>(f => f.SetFromValue(true));
									}));
							});
							transitions.AddGroupFrom<ProjectCostProjectionByDateStatus.rejected>(ts =>
							{
								ts.Add(t => t
									.To<ProjectCostProjectionByDateStatus.onHold>()
									.IsTriggeredOn(g => g.hold)
									.WithFieldAssignments(fa =>
									{
										fa.Add<PMCostProjectionByDate.approved>(f => f.SetFromValue(false));
										fa.Add<PMCostProjectionByDate.rejected>(f => f.SetFromValue(false));
										fa.Add<PMCostProjectionByDate.hold>(f => f.SetFromValue(true));
									}));
							});
						}))
					.WithActions(actions =>
					{
						actions.Add(approve);
						actions.Add(reject);
						actions.Add(reassign);
					})
					.WithCategories(categories =>
					{
						categories.Add(approvalCategory);
						categories.Update(ToolbarCategory.ActionCategoryNames.Approval, category => category.PlaceAfter(context.Categories.Get(ToolbarCategory.ActionCategoryNames.Processing)));
					}));
		}

		public PXAction<PMCostProjectionByDate> approve;
		[PXButton(CommitChanges = true), PXUIField(DisplayName = "Approve", MapEnableRights = PXCacheRights.Select, MapViewRights = PXCacheRights.Select)]
		protected virtual IEnumerable Approve(PXAdapter adapter) => adapter.Get();

		public PXAction<PMCostProjectionByDate> reject;
		[PXButton(CommitChanges = true), PXUIField(DisplayName = "Reject", MapEnableRights = PXCacheRights.Select, MapViewRights = PXCacheRights.Select)]
		protected virtual IEnumerable Reject(PXAdapter adapter) => adapter.Get();

		public PXAction<PMCostProjectionByDate> reassignApproval;
		[PXButton(CommitChanges = true), PXUIField(DisplayName = "Reassign", MapEnableRights = PXCacheRights.Select, MapViewRights = PXCacheRights.Select)]
		protected virtual IEnumerable ReassignApproval(PXAdapter adapter) => Base.Approval.ReassignApproval(adapter);
	}
}
