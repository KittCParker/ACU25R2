using PX.Data;
using PX.Data.WorkflowAPI;
using PX.Objects.CR;
using PX.Objects.CM.Extensions;
using System.Collections;
using PX.Objects.CS;

namespace PX.Objects.CA
{
	using State = CADocStatus;
	using static CARecon;
	using static BoundedTo<CAReconEntry, CARecon>;
	using static PX.Objects.CA.CARecon;

	// Acuminator disable once PX1016 ExtensionDoesNotDeclareIsActiveMethod extension should be constantly active
	public class CAReconEntry_ApprovalWorkflow : PXGraphExtension<CAReconEntry_Workflow, CAReconEntry>
	{
		private class SetupApproval : IPrefetchable
		{
			private bool RequestApproval;

			void IPrefetchable.Prefetch()
			{
				using (PXDataRecord CASetup = PXDatabase.SelectSingle<CASetupApproval>(new PXDataField<CASetupApproval.isActive>()))
				{
					if (CASetup != null)
						RequestApproval = (bool)CASetup.GetBoolean(0);
				}
			}
			private static SetupApproval Slot => PXDatabase
				.GetSlot<SetupApproval>(typeof(SetupApproval).FullName, typeof(CASetupApproval));
			public static bool IsRequestApproval =>
				PXAccess.FeatureInstalled<CS.FeaturesSet.approvalWorkflow>() &&
				Slot.RequestApproval;
		}

		private static bool ApprovalIsActive => PXAccess.FeatureInstalled<CS.FeaturesSet.approvalWorkflow>();


		[PXWorkflowDependsOnType(typeof(CA.CASetupApproval))]
		public sealed override void Configure(PXScreenConfiguration config) =>
			Configure(config.GetScreenConfigurationContext<CAReconEntry, CARecon>());

		public class Conditions : Condition.Pack
		{
			public Condition IsNotOnHoldAndIsApproved => GetOrCreate(c => c.FromBql<
				hold.IsEqual<False>
				.And<approved.IsEqual<True>>
			>());

			public Condition IsNotOnHoldAndIsNotApproved => GetOrCreate(c => c.FromBql<
				hold.IsEqual<False>
				.And<approved.IsEqual<False>>
				.And<excludeFromApproval.IsEqual<False>>
			>());

			public Condition IsRejected => GetOrCreate(c => c.FromBql<
				rejected.IsEqual<True>
					 >());
			public Condition IsApproved => GetOrCreate(c => c.FromBql<
				approved.IsEqual<True>
			>());

			public Condition IsNotApproved => GetOrCreate(c => c.FromBql<
				approved.IsEqual<False>
				.And<rejected.IsEqual<False>>
			>());

			public Condition ReconDiffIsZero => GetOrCreate(c => c.FromBql<
				curyDiffBalance.IsEqual<decimal0>
			>());

			public Condition IsApprovalDisabled => GetOrCreate(c =>
				SetupApproval.IsRequestApproval
				? c.FromBql<True.IsEqual<False>>()
				: c.FromBql<status.IsNotIn<State.pending, State.rejected>>());
		}
		protected static void Configure(WorkflowContext<CAReconEntry, CARecon> context)
		{
			var approvalCategory = context.Categories.Get(CAReconEntry_Workflow.CategoryID.Approval);
			var conditions = context.Conditions.GetPack<Conditions>();

			var approve = context.ActionDefinitions
				.CreateExisting<CAReconEntry_ApprovalWorkflow>(g => g.approve, a => a
				.InFolder(approvalCategory, g => g.releaseFromHold)
				.IsHiddenWhen(conditions.IsApprovalDisabled)
				.WithFieldAssignments(fa => fa.Add<approved>(e => e.SetFromValue(true))));

			var reject = context.ActionDefinitions
				.CreateExisting<CAReconEntry_ApprovalWorkflow>(g => g.reject, a => a
				.InFolder(approvalCategory, approve)
				.IsHiddenWhen(conditions.IsApprovalDisabled)
				.WithFieldAssignments(fa => fa.Add<rejected>(e => e.SetFromValue(true))));

			var reassign = context.ActionDefinitions
				.CreateExisting(nameof(CAReconEntry.Approval.ReassignApproval), a => a
					.PlaceAfter(reject)
					.IsHiddenWhen(conditions.IsApprovalDisabled));

			Workflow.ConfiguratorFlow InjectApprovalWorkflow(Workflow.ConfiguratorFlow flow)
			{
				const string initialState = "_";

				return flow
					.WithFlowStates(states =>
					{
						states.Add<State.pending>(flowState =>
						{
							return flowState
								.WithActions(actions =>
								{
									actions.Add(approve, a => a.IsDuplicatedInToolbar());
									actions.Add(reject, a => a.IsDuplicatedInToolbar());
									actions.Add(reassign);
									actions.Add(g => g.putOnHold);
									actions.Add(g => g.printReconciliationReport);
								});
						});
						states.Add<State.rejected>(flowState =>
						{
							return flowState
								.WithActions(actions =>
								{
									actions.Add(g => g.putOnHold, a => a.IsDuplicatedInToolbar());
									actions.Add(g => g.printReconciliationReport);
								})
								.WithFieldStates(fields =>
								{
									fields.AddAllFields<CARecon>(table => table.IsDisabled());
									fields.AddTable<CAReconEntry.CATranExt>(table => table.IsDisabled());
								});
						});
					})
					.WithTransitions(transitions =>
					{
						transitions.UpdateGroupFrom(initialState, ts =>
						{
							ts.Add(t => t
								.To<State.pending>()
								.IsTriggeredOn(g => g.initializeState)
								.When(conditions.IsNotOnHoldAndIsNotApproved)
								);
							ts.Update(t => t
								.To<State.balanced>()
								.IsTriggeredOn(g => g.initializeState), t => t
								.When(conditions.IsNotOnHoldAndIsApproved));
						});

						transitions.UpdateGroupFrom<State.hold>(ts =>
						{
							ts.Update(
								t => t
								.To<State.balanced>()
								.IsTriggeredOn(g => g.releaseFromHold), t => t
								.When(conditions.IsApproved));
							ts.Add(t => t
								.To<State.pending>()
								.IsTriggeredOn(g => g.releaseFromHold)
								.When(conditions.IsNotApproved && conditions.ReconDiffIsZero));
							ts.Add(t => t
								.To<State.rejected>()
								.IsTriggeredOn(g => g.releaseFromHold)
								.When(conditions.IsRejected));
							ts.Update(
								t => t
								.To<State.balanced>()
								.IsTriggeredOn(g => g.OnUpdateStatus), t => t
								.When(conditions.IsApproved));
							ts.Add(t => t
								.To<State.pending>()
								.IsTriggeredOn(g => g.OnUpdateStatus)
								.When(conditions.IsNotApproved && conditions.ReconDiffIsZero));
							ts.Add(t => t
								.To<State.rejected>()
								.IsTriggeredOn(g => g.OnUpdateStatus)
								.DoesNotPersist()
								.When(conditions.IsRejected));
						});


						transitions.AddGroupFrom<State.pending>(ts =>
						{
							ts.Add(t => t
								.To<State.balanced>()
								.IsTriggeredOn(approve)
								.When(conditions.IsApproved));
							ts.Add(t => t
								.To<State.rejected>()
								.IsTriggeredOn(reject)
								.When(conditions.IsRejected));
							ts.Add(t => t
								.To<State.hold>()
								.IsTriggeredOn(g => g.putOnHold)
								.DoesNotPersist());
						});

						transitions.AddGroupFrom<State.rejected>(ts =>
						{
							ts.Add(t => t
								.To<State.hold>()
								.IsTriggeredOn(g => g.putOnHold)
								.DoesNotPersist());
						});
					});
			}

			context.UpdateScreenConfigurationFor(screen =>
			{
				return screen
					.UpdateDefaultFlow(InjectApprovalWorkflow)
					.WithActions(actions =>
					{
						actions.Add(approve);
						actions.Add(reject);
						actions.Add(reassign);
						actions.Update(
							g => g.putOnHold,
							a => a.WithFieldAssignments(fas =>
							{
								fas.Add<approved>(f => f.SetFromValue(false));
								fas.Add<rejected>(f => f.SetFromValue(false));
							}));
					});
			});
		}

		public PXAction<CARecon> approve;
		[PXButton(CommitChanges = true), PXUIField(DisplayName = "Approve", MapEnableRights = PXCacheRights.Select, MapViewRights = PXCacheRights.Select)]
		protected virtual IEnumerable Approve(PXAdapter adapter) => adapter.Get();

		public PXAction<CARecon> reject;
		[PXButton(CommitChanges = true), PXUIField(DisplayName = "Reject", MapEnableRights = PXCacheRights.Select, MapViewRights = PXCacheRights.Select)]
		protected virtual IEnumerable Reject(PXAdapter adapter) => adapter.Get();

		public PXAction<CARecon> reassignApproval;
		[PXButton(CommitChanges = true), PXUIField(DisplayName = "Reassign", MapEnableRights = PXCacheRights.Select, MapViewRights = PXCacheRights.Select)]
		protected virtual IEnumerable ReassignApproval(PXAdapter adapter) => Base.Approval.ReassignApproval(adapter);

		#region EPApproval Cahce Attached
		[PXDefault(typeof(CARecon.reconDate), PersistingCheck = PXPersistingCheck.Nothing)]
		[PXMergeAttributes(Method = MergeMethod.Merge)]
		protected virtual void EPApproval_DocDate_CacheAttached(PXCache sender)
		{
		}

		[PXDefault(typeof(Search<CREmployee.defContactID, Where<CREmployee.bAccountID.IsEqual<CARecon.employeeID.FromCurrent>>>), PersistingCheck = PXPersistingCheck.Nothing)]
		[PXMergeAttributes(Method = MergeMethod.Merge)]
		protected virtual void EPApproval_DocumentOwnerID_CacheAttached(PXCache sender)
		{
		}

		[PXDefault(typeof(CARecon.reconNbr), PersistingCheck = PXPersistingCheck.Nothing)]
		[PXMergeAttributes(Method = MergeMethod.Merge)]
		protected virtual void EPApproval_Descr_CacheAttached(PXCache sender)
		{
		}

		[CurrencyInfo(typeof(CARecon.curyInfoID))]
		[PXMergeAttributes(Method = MergeMethod.Merge)]
		protected virtual void EPApproval_CuryInfoID_CacheAttached(PXCache sender)
		{
		}

		[PXDefault(typeof(CARecon.curyBalance), PersistingCheck = PXPersistingCheck.Nothing)]
		[PXMergeAttributes(Method = MergeMethod.Merge)]
		protected virtual void EPApproval_CuryTotalAmount_CacheAttached(PXCache sender)
		{
		}

		[PXDefault(typeof(CARecon.curyBalance), PersistingCheck = PXPersistingCheck.Nothing)]
		[PXMergeAttributes(Method = MergeMethod.Merge)]
		protected virtual void EPApproval_TotalAmount_CacheAttached(PXCache sender)
		{
		}
		protected virtual void EPApproval_Details_FieldDefaulting(PXCache sender, PXFieldDefaultingEventArgs e)
		{
			if (Base.CAReconRecords.Current != null)
			{
				var carecon = Base.CAReconRecords.Current;
				var reconciledDebits = CM.PXCurrencyAttribute.RoundCury(Base.CAReconRecords.Cache, carecon, carecon.CuryReconciledDebits ?? 0m);
				var reconciledCredits = CM.PXCurrencyAttribute.RoundCury(Base.CAReconRecords.Cache, carecon, carecon.CuryReconciledCredits ?? 0m);
				e.NewValue = BuildEPApprovalDetailsString(Base.cashaccount.Current, reconciledDebits, reconciledCredits);
			}
		}

		private static string BuildEPApprovalDetailsString(CashAccount cashAccount, decimal reconciledDebits, decimal reconciledCredits)
			=> $"{cashAccount.CashAccountCD} - {cashAccount.Descr} (Reconciled Receipts: {reconciledDebits} , Reconciled Disb.: {reconciledCredits})";
		#endregion
	}
}
