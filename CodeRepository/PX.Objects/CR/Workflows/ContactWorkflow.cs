using PX.Data;
using PX.Data.WorkflowAPI;
using PX.Objects.CR.ContactMaint_Extensions;
using static PX.Objects.CR.ContactMaint;

namespace PX.Objects.CR.Workflows
{
	public class ContactWorkflow : PXGraphExtension<ContactMaint>
	{
		public static bool IsActive() => false;

		#region Consts

		public static class CategoryNames
		{
			public const string RecordCreation = "RecordCreation";
			public const string Activities = "Activities";
			public const string Validation = "Validation";
		}

		#endregion

		public sealed override void Configure(PXScreenConfiguration configuration) =>
			Configure(configuration.GetScreenConfigurationContext<ContactMaint, Contact>());
		protected static void Configure(WorkflowContext<ContactMaint, Contact> config)
		{
			#region Conditions
			var conditions = new
			{
				IsContactActive
					= config.Conditions.FromBql<Contact.status.IsNotEqual<ContactStatus.active>>(),

			}.AutoNameConditions();
			#endregion

			#region categories

			var categoryRecordCreation = config.Categories.CreateNew(CategoryNames.RecordCreation,
				category => category.DisplayName("Record Creation"));
			var categoryActivities = config.Categories.CreateNew(CategoryNames.Activities,
				category => category.DisplayName("Activities"));
			var categoryValidation = config.Categories.CreateNew(CategoryNames.Validation,
				category => category.DisplayName("Validation"));

			#endregion

			var actionCreatePhoneCall = config.ActionDefinitions.CreateExisting(
				ContactMaint_ActivityDetailsExt_Actions.ActionNames.NewActivity_Phonecall_Workflow,
				a => a.WithCategory(categoryActivities));
			var actionCreateNote = config.ActionDefinitions.CreateExisting(
				ContactMaint_ActivityDetailsExt_Actions.ActionNames.NewActivity_Note_Workflow,
				a => a.WithCategory(categoryActivities));
			var actionCreateMail = config.ActionDefinitions.CreateExisting(
				ContactMaint_ActivityDetailsExt_Actions.ActionNames.NewMailActivity_Workflow,
				a => a.WithCategory(categoryActivities));
			var actionCreateTask = config.ActionDefinitions.CreateExisting(
				ContactMaint_ActivityDetailsExt_Actions.ActionNames.NewTask_Workflow,
				a => a.WithCategory(categoryActivities));

			config.AddScreenConfigurationFor(screen =>
			{
				return screen
					.WithActions(actions =>
					{
						actions.Add(g => g.addOpportunity, c => c.WithCategory(categoryRecordCreation));
						actions.Add<CreateAccountFromContactGraphExt>(g =>
										g.CreateBAccount, c => c
											.WithCategory(categoryRecordCreation));
						actions.Add(g => g.addCase, c => c.WithCategory(categoryRecordCreation));
						actions.Add<CreateLeadFromContactGraphExt>(g =>
										g.CreateLead, c => c
											.WithCategory(categoryRecordCreation)
											.IsDisabledWhen(conditions.IsContactActive));

						actions.Add(actionCreatePhoneCall);
						actions.Add(actionCreateNote);
						actions.Add(actionCreateMail);
						actions.Add(actionCreateTask);
						actions.AddNew("ShowProjects", a => a
								.DisplayName("Projects")
								.IsSidePanelScreen(sp => sp
									.NavigateToScreen("PM3010SP")
									.WithIcon("project")
									.WithAssignments(ass =>
									{
										ass.Add("PMProjectContact_contactID", e => e.SetFromField<Contact.contactID>());
									})));

					})
					.WithCategories(categories =>
					{
						categories.Add(categoryRecordCreation);
						categories.Add(categoryValidation);
						categories.Add(categoryActivities);
					})
					.WithFieldStates(fields => 
						fields.Add<Contact.resolution>(field =>
							field.SetComboValues(
								("AS", "Assign"),
								("CA", "Abandoned"),
								("CD", "Duplicate"),
								("CL", "Unable to contact"),
								("CU", "Unknown"),
								("EX", "External"),
								("IN", "In Process"),
								("OU", "Nurture"),
								("RJ", "Disqualified")
							)
						)
					);
			});

		}
	}
}
