using PX.Data;
using PX.Data.WorkflowAPI;
using System.Collections;

namespace PX.Objects.PM
{
	using static BoundedTo<ProjectWipAdjustmentEntry, PMWipAdjustment>;

	public partial class ProjectWipAdjustmentEntry_ApprovalWorkflow : PXGraphExtension<ProjectWipAdjustmentEntry_Workflow, ProjectWipAdjustmentEntry>
	{
		private class ProjectWipAdjustmentSetupApproval : IPrefetchable
		{
			public static bool IsActive => PXDatabase.GetSlot<ProjectWipAdjustmentSetupApproval>(nameof(ProjectWipAdjustmentSetupApproval), typeof(PMSetup)).RequestApproval;

			private bool RequestApproval;

			void IPrefetchable.Prefetch()
			{
				using (PXDataRecord setup = PXDatabase.SelectSingle<PMSetup>(new PXDataField<PMSetup.wipAdjustmentApprovalMapID>()))
				{
					if (setup != null)
						RequestApproval = setup.GetInt32(0).HasValue;
				}
			}
		}

		protected static bool ApprovalIsActive() => PXAccess.FeatureInstalled<CS.FeaturesSet.approvalWorkflow>() && ProjectWipAdjustmentSetupApproval.IsActive;

		[PXWorkflowDependsOnType(typeof(PMSetup))]
		public sealed override void Configure(PXScreenConfiguration config) =>
			Configure(config.GetScreenConfigurationContext<ProjectWipAdjustmentEntry, PMWipAdjustment>());

		public class Conditions : Condition.Pack
		{
			public Condition IsApproved => GetOrCreate(b => b.FromBql<
				PMWipAdjustment.approved.IsEqual<True>
			>());

			public Condition IsRejected => GetOrCreate(b => b.FromBql<
				PMWipAdjustment.rejected.IsEqual<True>
			>());

			public Condition IsNotApproved => GetOrCreate(b => b.FromBql<
				PMWipAdjustment.approved.IsEqual<False>
			>());

			public Condition IsNotRejected => GetOrCreate(b => b.FromBql<
				PMWipAdjustment.rejected.IsNotEqual<True>
			>());

			public Condition IsApprovalDisabled => GetOrCreate(b =>
				ApprovalIsActive()
					? b.FromBql<True.IsEqual<False>>()
					: b.FromBql<PMWipAdjustment.status.IsNotIn<ProjectWipAdjustmentStatus.pendingApproval,
						ProjectWipAdjustmentStatus.rejected>>()
			);
		}
		protected static void Configure(WorkflowContext<ProjectWipAdjustmentEntry, PMWipAdjustment> context)
		{
			var conditions = context.Conditions.GetPack<Conditions>();

			var approvalCategory = context.Categories.CreateNew(
				ToolbarCategory.ActionCategoryNames.Approval,
				category => category.DisplayName(ToolbarCategory.ActionCategory.Approval));

			var approve = context.ActionDefinitions
				.CreateExisting<ProjectWipAdjustmentEntry_ApprovalWorkflow>(g => g.approve, a => a
					.WithCategory(approvalCategory, g => g.removeHold)
					.PlaceAfter(g => g.removeHold)
					.IsHiddenWhen(conditions.IsApprovalDisabled)
					.WithFieldAssignments(fa => fa.Add<PMWipAdjustment.approved>(e => e.SetFromValue(true))));

			var reject = context.ActionDefinitions
				.CreateExisting<ProjectWipAdjustmentEntry_ApprovalWorkflow>(g => g.reject, a => a
					.WithCategory(approvalCategory, approve)
					.PlaceAfter(approve)
					.IsHiddenWhen(conditions.IsApprovalDisabled)
					.WithFieldAssignments(fa => fa.Add<PMWipAdjustment.rejected>(e => e.SetFromValue(true))));

			var reassign = context.ActionDefinitions
				.CreateExisting(nameof(ProjectWipAdjustmentEntry.Approval.ReassignApproval), a => a
					.WithCategory(approvalCategory)
					.PlaceAfter(reject)
					.IsHiddenWhen(conditions.IsApprovalDisabled));

			context.UpdateScreenConfigurationFor(screen =>
				screen
					.UpdateDefaultFlow(flow => flow
						.WithFlowStates(fss =>
						{
							fss.Add<ProjectWipAdjustmentStatus.pendingApproval>(flowState =>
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
							fss.Add<ProjectWipAdjustmentStatus.rejected>(flowState =>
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
							transitions.UpdateGroupFrom<ProjectWipAdjustmentStatus.onHold>(ts =>
							{
								ts.Update(t => t
									.To<ProjectWipAdjustmentStatus.open>()
									.IsTriggeredOn(g => g.removeHold), t => t
									.When(conditions.IsApproved));
								ts.Add(t => t
									.To<ProjectWipAdjustmentStatus.rejected>()
									.IsTriggeredOn(g => g.removeHold)
									.When(conditions.IsRejected));
								ts.Add(t => t
									.To<ProjectWipAdjustmentStatus.pendingApproval>()
									.IsTriggeredOn(g => g.removeHold)
									.When(conditions.IsNotRejected)
									.When(conditions.IsNotApproved));
							});
							transitions.AddGroupFrom<ProjectWipAdjustmentStatus.pendingApproval>(ts =>
							{
								ts.Add(t => t
									.To<ProjectWipAdjustmentStatus.open>()
									.IsTriggeredOn(approve)
									.When(conditions.IsApproved));
								ts.Add(t => t
									.To<ProjectWipAdjustmentStatus.rejected>()
									.IsTriggeredOn(reject)
									.When(conditions.IsRejected));
								ts.Add(t => t
									.To<ProjectWipAdjustmentStatus.onHold>()
									.IsTriggeredOn(g => g.hold));
							});
							transitions.AddGroupFrom<ProjectWipAdjustmentStatus.rejected>(ts =>
							{
								ts.Add(t => t
									.To<ProjectWipAdjustmentStatus.onHold>()
									.IsTriggeredOn(g => g.hold));
							});
						}))
					.WithActions(actions =>
					{
						actions.Add(approve);
						actions.Add(reject);
						actions.Add(reassign);
						actions.Update(
							g => g.hold,
							a => a.WithFieldAssignments(fa =>
							{
								fa.Add<PMWipAdjustment.approved>(f => f.SetFromValue(false));
								fa.Add<PMWipAdjustment.rejected>(f => f.SetFromValue(false));
							}));
					})
					.WithCategories(categories =>
					{
						categories.Add(approvalCategory);
						categories.Update(ToolbarCategory.ActionCategoryNames.Approval, category => category.PlaceAfter(context.Categories.Get(ToolbarCategory.ActionCategoryNames.Processing)));
					}));
		}

		public PXAction<PMWipAdjustment> approve;
		[PXButton(CommitChanges = true), PXUIField(DisplayName = "Approve")]
		protected virtual IEnumerable Approve(PXAdapter adapter) => adapter.Get();

		public PXAction<PMWipAdjustment> reject;
		[PXButton(CommitChanges = true), PXUIField(DisplayName = "Reject")]
		protected virtual IEnumerable Reject(PXAdapter adapter) => adapter.Get();

		public PXAction<PMWipAdjustment> reassignApproval;
		[PXButton(CommitChanges = true), PXUIField(DisplayName = "Reassign", MapEnableRights = PXCacheRights.Select, MapViewRights = PXCacheRights.Select)]
		protected virtual IEnumerable ReassignApproval(PXAdapter adapter) => Base.Approval.ReassignApproval(adapter);
	}
}
