using PX.Data;
using PX.Data.BQL.Fluent;
using PX.SM;

namespace PX.Objects.CR.EMailAccountMaint_Extensions
{
	// Acuminator disable once PX1016 ExtensionDoesNotDeclareIsActiveMethod extension should be constantly active
	public class EMailAccountMaint_ReferentialIntegrity : PXGraphExtension<PX.SM.EMailAccountMaint>
	{
		#region Views

		[PXHidden]
		[PXCopyPasteHiddenView]
		public SelectFrom<CRContactClass>.View ContactClass;

		[PXHidden]
		[PXCopyPasteHiddenView]
		public SelectFrom<CRCaseClass>.View CaseClass;

		[PXHidden]
		[PXCopyPasteHiddenView]
		public SelectFrom<CRCustomerClass>.View CustomerClass;

		[PXHidden]
		[PXCopyPasteHiddenView]
		public SelectFrom<CRLeadClass>.View LeadClass;

		[PXHidden]
		[PXCopyPasteHiddenView]
		public SelectFrom<CROpportunityClass>.View OpportunityClass;

		[PXHidden]
		[PXCopyPasteHiddenView]
		public SelectFrom<UserPreferences>
			.Where<UserPreferences.defaultEMailAccountID.IsEqual<EMailAccount.emailAccountID.FromCurrent>>
			.View UserPreference;

		#endregion

		#region Events

		protected virtual void _(Events.RowDeleted<EMailAccount> e)
		{
			if (e.Row == null)
				return;

			PreferencesEmail preferences = Base.Preferences.SelectSingle();

			if (preferences != null && e.Row.EmailAccountID == preferences.DefaultEMailAccountID)
			{
				preferences.DefaultEMailAccountID = null;
				Base.Preferences.Update(preferences);
			}

			foreach (UserPreferences userPreferences in this.UserPreference.Select())
			{
				userPreferences.DefaultEMailAccountID = null;
				this.UserPreference.Update(userPreferences);
			}
		}

		#endregion
	}
}
