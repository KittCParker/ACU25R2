using PX.Data;
using PX.Objects.CS;
using PX.Objects.EP;
using PX.Data.WorkflowAPI;
using System.Collections.Generic;
using PX.Objects.Common.Extensions;

namespace PX.Objects.PM.GraphExtensions
{
	public class EmployeeMaintExt : PXGraphExtension<EmployeeMaint>
	{
		public static bool IsActive()
		{
			return PXAccess.FeatureInstalled<FeaturesSet.projectAccounting>();
		}

		protected virtual void _(Events.RowSelected<EPEmployee> e)
		{
			ValidateEmployee(e.Cache, e.Row);
		}

		protected virtual void _(Events.RowUpdated<EPEmployee> e)
		{
			ValidateEmployee(e.Cache, e.Row);
		}

		protected virtual void _(Events.RowDeleting<EPEmployee> e)
		{
			if (e.Row != null)
			{
				var select = new PXSelectReadonly<PMProjectContact,
					Where<PMProjectContact.contactID, Equal<Required<PMProjectContact.contactID>>>>(Base);

				var reference = select.SelectWindowed(0, 10, e.Row.DefContactID);

				List<string> list = new List<string>();
				foreach (PMProjectContact contact in select.SelectWindowed(0, 10, e.Row.DefContactID))
				{
					PMProject project = PMProject.PK.Find(Base, contact.ProjectID);
					if (project != null)
					{
						list.Add(project.ContractCD.Trim());
					}
				}

				if (list.Count > 0)
				{
					throw new PXSetPropertyException<EPEmployee.bAccountID>(Messages.EmployeeCanNotBeDeletedBecauseUsedInProjects, list.JoinIntoStringForMessage());
				}
			}
		}

		protected virtual void ValidateEmployee(PXCache cache, EPEmployee employee)
		{
			if (employee == null)
				return;

			bool isCuryRateTypeRequired = employee.AllowOverrideCury == true;

			PXDefaultAttribute.SetPersistingCheck<EPEmployee.curyRateTypeID>(cache, employee, isCuryRateTypeRequired ? PXPersistingCheck.NullOrBlank : PXPersistingCheck.Nothing);
		}

		#region Workflow based Side Panels
		public sealed override void Configure(PXScreenConfiguration config) =>
			Configure(config.GetScreenConfigurationContext<EmployeeMaint, EPEmployee>());

		protected static void Configure(WorkflowContext<EmployeeMaint, EPEmployee> context)
		{
			context.AddScreenConfigurationFor(screen =>
				screen
					.WithActions(actions =>
					{
						actions.AddNew("ShowProjects", a => a
							.DisplayName("Projects")
							.IsSidePanelScreen(sp => sp
								.NavigateToScreen("PM3010SP")
								.WithIcon("project")
								.WithAssignments(ass =>
								{
									ass.Add("PMProjectContact_contactID", e => e.SetFromField<EPEmployee.defContactID>());
								})));
					})
					);
		}
		#endregion
	}
}
