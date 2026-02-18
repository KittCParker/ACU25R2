using PX.Data;
using PX.Data.WorkflowAPI;
using PX.Objects.AM.Attributes;
using System.Collections;

namespace PX.Objects.AM
{
    using static BoundedTo<ECOMaint, AMECOItem>;
    using static AMECOItem;
    using State = AMECRStatus;
    using This = ECOMaint_ApprovalWorkflow;
    using static PX.Objects.AM.ECRMaint_ApprovalWorkflow;

    public class ECOMaint_ApprovalWorkflow : PXGraphExtension<ECOMaint_Workflow, ECOMaint>
    {
        public static bool IsActive() => true;

        public const string ApproveActionName = "Approve";
        public const string RejectActionName = "Reject";

        private static bool ApprovalIsActive => PXAccess.FeatureInstalled<CS.FeaturesSet.approvalWorkflow>() && AMBSetupDefinition.ECOActive;


        [PXWorkflowDependsOnType(typeof(AMECOSetupApproval))]
        public sealed override void Configure(PXScreenConfiguration config)
        {
            if (ApprovalIsActive)
                Configure(config.GetScreenConfigurationContext<ECOMaint, AMECOItem>());
            else
                HideApproveAndRejectActions(config.GetScreenConfigurationContext<ECOMaint, AMECOItem>());
        }

        protected static void HideApproveAndRejectActions(WorkflowContext<ECOMaint, AMECOItem> context)
        {
            var approvalCategory = context.Categories.Get(categoryName: ECOMaint_Workflow.ActionCategory.Approval);
            var approve = context.ActionDefinitions
                .CreateNew(ApproveActionName, a => a
                .WithCategory(approvalCategory)
                .PlaceAfter(g => g.hold)
                .IsHiddenAlways());
            var reject = context.ActionDefinitions
                .CreateNew(RejectActionName, a => a
                    .WithCategory(approvalCategory)
                .PlaceAfter(approve)
                .IsHiddenAlways());
            var reassign = context.ActionDefinitions
                .CreateExisting(nameof(ECOMaint.Approval.ReassignApproval), a => a
                .WithCategory(approvalCategory)
                .PlaceAfter(reject)
                .IsHiddenAlways());

            context.UpdateScreenConfigurationFor(screen =>
            {
                return screen
                    .WithActions(actions =>
                    {
                        actions.Add(approve);
                        actions.Add(reject);
                        actions.Add(reassign);
                    });
            });
        }

        protected static void Configure(WorkflowContext<ECOMaint, AMECOItem> context)
        {
            var _Definition = AMBSetupDefinition.GetSlot();

            #region Conditions
            Condition Bql<T>() where T : IBqlUnary, new() => context.Conditions.FromBql<T>();
            Condition Existing(string name) => (Condition)context.Conditions.Get(name);
            var conditions = new
            {
                IsPendingApproval
                    = Bql<hold.IsEqual<False>.And<approved.IsEqual<False>>>(),
                IsNotApprovedOrCompleted
                    = Bql<approved.IsEqual<False>.Or<status.IsEqual<AMECRStatus.completed>>>(),
                IsNotOnHold
                    = Bql<hold.IsEqual<False>>(),
                IsApproved
                    = Existing("IsApproved"),
                IsOnHold
                    = Existing("IsOnHold"),
                IsApprovalRequired
                    = _Definition.ECORequestApproval == true
                        ? Bql<True.IsEqual<True>>()
                        : Bql<True.IsEqual<False>>(),
            }.AutoNameConditions();
            #endregion
            var approvalCategory = context.Categories.Get(categoryName: ECOMaint_Workflow.ActionCategory.Approval);
            var approve = context.ActionDefinitions
                .CreateNew(ApproveActionName, a => a
                    .WithCategory(approvalCategory)
                .PlaceAfter(g => g.hold)
                .WithFieldAssignments(fas =>
                {
                    fas.Add<approved>(true);
                }));
            var reject = context.ActionDefinitions
                .CreateNew(RejectActionName, a => a
                    .WithCategory(approvalCategory)
                .PlaceAfter(approve)
                .WithFieldAssignments(fas =>
                {
                    fas.Add<hold>(true);
                }));
            var reassign = context.ActionDefinitions
                .CreateExisting(nameof(ECOMaint.Approval.ReassignApproval), a => a
                    .WithCategory(approvalCategory)
                .PlaceAfter(reject));

            context.UpdateScreenConfigurationFor(screen =>
            {
                return screen
                    .UpdateDefaultFlow(flow => flow
                        .WithFlowStates(fss =>
                        {
                            fss.Add<State.pendingApproval>(flowState =>
                            {
                                return flowState
                                    .WithActions(actions =>
                                    {
                                        actions.Add(approve, a => a.IsDuplicatedInToolbar());
                                        actions.Add(reject, a => a.IsDuplicatedInToolbar());
                                        actions.Add(reassign);
                                    });
                            });
                        })
                        .WithTransitions(transitions =>
                        {
                            transitions.UpdateGroupFrom<State.hold>(ts =>
                            {
                                ts.Remove(t => t.To<State.approved>().IsTriggeredOn(g => g.submit));
                                ts.Add(t => t
                                    .To<State.pendingApproval>()
                                    .IsTriggeredOn(g => g.submit).When(conditions.IsApprovalRequired));
                            });
                            transitions.AddGroupFrom<State.pendingApproval>(ts =>
                            {
                                ts.Add(t => t
                                    .To<State.approved>()
                                    .IsTriggeredOn(approve)
                                    .When(conditions.IsApproved));
                                ts.Add(t => t
                                    .To<State.hold>()
                                    .IsTriggeredOn(reject)
                                    .When(conditions.IsOnHold));
                            });
                        }))
                    .WithActions(actions =>
                    {
                        actions.Add(approve);
                        actions.Add(reject);
                        actions.Add(reassign);
                    });
            });
        }

        public PXAction<AMECOItem> reassignApproval;
        [PXButton(CommitChanges = true), PXUIField(DisplayName = "Reassign", MapEnableRights = PXCacheRights.Select, MapViewRights = PXCacheRights.Select)]
        protected virtual IEnumerable ReassignApproval(PXAdapter adapter) => Base.Approval.ReassignApproval(adapter);
    }
}
