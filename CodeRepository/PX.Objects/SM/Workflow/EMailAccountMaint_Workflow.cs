using PX.Data;
using PX.Data.WorkflowAPI;
using PX.Mail.OAuth.Extensions.Graphs;
using PX.Objects.Common;
using PX.SM;
using PX.SM.Email;

namespace PX.Objects.SM
{
	public class EMailAccountMaint_Workflow : PXGraphExtension<EMailAccountMaint>
	{
		// only workflow
		public static bool IsActive() => false;

		public sealed override void Configure(PXScreenConfiguration configuration) =>
			Configure(configuration.GetScreenConfigurationContext<EMailAccountMaint, EMailAccount>());
		protected static void Configure(WorkflowContext<EMailAccountMaint, EMailAccount> context)
		{
			var authenticationCategory = CommonActionCategories.Get(context).Authentication;

			context.AddScreenConfigurationFor(screen =>
			{
				return screen
					.WithActions(actions =>
					{
						actions.AddNew("EmailSummarySidePanel", a => a
							.DisplayName("Summary")
							.IsSidePanelScreen(sp =>
								sp
									.NavigateToScreen("SM2040DB")
									.WithIcon("pie_chart")
									.WithAssignments(fields =>
									{
										fields.Add("EmailAccount", f => f.SetFromField<EMailAccount.emailAccountID>());
									})
							));

						actions.AddNew("EmailTrackingSidePanel", a => a
							.DisplayName("Account Emails")
							.IsSidePanelScreen(sp =>
								sp
									.NavigateToScreen("SM2040SP")
									.WithIcon("email_outline")
									.WithAssignments(fields =>
									{
										fields.Add("EMailAccount_emailAccountID", f => f.SetFromField<EMailAccount.emailAccountID>());
									})
							));

						actions.AddNew("EmailLogSidePanel", a => a
							.DisplayName("Email Log")
							.IsSidePanelScreen(sp =>
								sp
									.NavigateToScreen("SM4041SP")
									.WithIcon("receipt")
									.WithAssignments(fields =>
									{
										fields.Add("EmailLog_emailAccountID", f => f.SetFromField<EMailAccount.emailAccountID>());
									})
							));

						actions.Add(graph => graph.SendAll,
						            c => c.WithCategory(PredefinedCategory.Actions)
						                  .MassProcessingScreen<EmailSendReceiveMaint>());

						actions.Add(graph => graph.ReceiveAll,
						            c => c.WithCategory(PredefinedCategory.Actions)
						                  .MassProcessingScreen<EmailSendReceiveMaint>());

						actions.Add(graph => graph.SendReceiveAll,
						            c => c.WithCategory(PredefinedCategory.Actions)
						                  .MassProcessingScreen<EmailSendReceiveMaint>());

						actions.Add<EMailAccountMaint_CheckEmailAccountGraphExt>(
							graph => graph.CheckEmailAccount,
							c => c.WithCategory(PredefinedCategory.Actions)
							      .WithDisplayOnToolbar(DisplayOnToolBar.Always));

						actions.Add<EMailAccountMaint_MailingOAuthExt>(
							graph => graph.EmailAccountSignIn,
							c => c.WithCategory(authenticationCategory)
							      .WithDisplayOnToolbar(DisplayOnToolBar.Always));

						actions.Add<EMailAccountMaint_MailingOAuthExt>(
							graph => graph.EmailAccountSignOut,
							c => c.WithCategory(authenticationCategory));


					})
					.WithCategories(categories =>
					{
						categories.Add(authenticationCategory);
					});
			});
		}
	}
}
