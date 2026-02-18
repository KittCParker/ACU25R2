using PX.Data;
using PX.Data.WorkflowAPI;
using PX.Objects.CR;
using PX.Objects.CR.CRCaseMaint_Extensions;
using PX.Objects.CR.Extensions;
using PX.Objects.CR.Workflows;

namespace SP.Objects.CR
{
	// Acuminator disable once PX1016 ExtensionDoesNotDeclareIsActiveMethod extension should be constantly active
	public class CaseWorkflowExt : PXGraphExtension<CaseWorkflow, CRCaseMaint>
	{
		public override void Configure(PXScreenConfiguration configuration)
		{
			var context = configuration.GetScreenConfigurationContext<CRCaseMaint, CRCase>();

			context.UpdateScreenConfigurationFor(screen =>
			{
				return screen
					.WithActions(actions =>
					{
						HideAction(actions, nameof(CRCaseMaint.Open));
						HideAction(actions, nameof(CRCaseMaint.TakeCase));
						HideAction(actions, nameof(CRCaseMaint.Close));
						HideAction(actions, nameof(CRCaseMaint.PendingCustomer));
						HideAction(actions, nameof(CRCaseMaint.Release));
						HideAction(actions, nameof(CRCaseMaint.ViewInvoice));
						HideAction(actions, nameof(CRCaseMaint.Assign));

						HideAction(actions, CRCaseMaint_ActivityDetailsExt_Actions.ActionNames.NewMailActivity_Workflow);
						HideAction(actions, CRCaseMaint_ActivityDetailsExt_Actions.ActionNames.NewActivity_Workitem_Workflow);
						HideAction(actions, CRCaseMaint_ActivityDetailsExt_Actions.ActionNames.NewActivity_Note_Workflow);
						HideAction(actions, CRCaseMaint_ActivityDetailsExt_Actions.ActionNames.NewTask_Workflow);
						HideAction(actions, CRCaseMaint_ActivityDetailsExt_Actions.ActionNames.NewActivity_Phonecall_Workflow);

						HideAction(actions, nameof(CRCaseMaint_CRCreateReturnOrder.CreateReturnOrder));
					});
			});
		}

		private static void HideAction(BoundedTo<CRCaseMaint, CRCase>.ActionDefinition.ContainerAdjusterActions actions, string actionName)
		{
			actions.Update(actionName, action => action.IsHiddenAlways());
		}
	}
}
