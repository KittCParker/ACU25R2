using System.Linq;
using PX.Data;
using PX.Objects.CR;
using PX.Objects.CS;
using PX.Objects.EP;
using System;
using PX.Data.BQL.Fluent;
using System.Collections;
using PX.Api.Outlook.Services;
using PX.Common;

namespace PX.SM
{
	public class MyProfileMaint : SMAccessPersonalMaint
	{
		[InjectDependency]
		private IAdvancedAuthenticationRestrictor AdvancedAuthenticationRestrictor { get; set; }

		[InjectDependency]
		private IOutlookOidcProviderFactory OutlookOidcProviderFactory { get; set; }

		[InjectDependency]
		private IOutlookManifestDownloader OutlookManifestDownloader { get; set; }

		private bool _needRefresh = false;

		#region Selects

		public PXSelect<Contact, Where<Contact.userID, Equal<Optional<Users.pKID>>>> Contact;

		[PXHidden]
		public PXSelect<EPEmployee, Where<EPEmployee.userID, Equal<Current<AccessInfo.userID>>>> Employee;

		public PXSelectJoin<EMailSyncAccount,
			InnerJoin<BAccount,
				On<BAccount.bAccountID, Equal<EMailSyncAccount.employeeID>>,
			InnerJoin<Contact,
				On<Contact.contactID, Equal<BAccount.defContactID>,
				And<Contact.userID, Equal<Optional<Users.pKID>>>>>>> SyncAccount;

		public PXSelect<EMailAccount,
			Where<EMailAccount.emailAccountID, Equal<Optional<EMailSyncAccount.emailAccountID>>>> EMailAccountsNew;

		public PXFilter<CustomerManagementFeature> CustomerModule;

		public SelectFrom<NotificationSetupUserOverride>.Where<NotificationSetupUserOverride.userID.IsEqual<Users.pKID.FromCurrent>>.View Notifications;

		#endregion

		#region Event Handlers
		[PXDBString(50)]
		[PXUIField(DisplayName = "Phone", Visibility = PXUIVisibility.SelectorVisible)]
		[PhoneValidation]
		protected virtual void Users_Phone_CacheAttached(PXCache sender) {}

		[PXRemoveBaseAttribute(typeof(PXSelectorAttribute))]
		protected virtual void _(Events.CacheAttached<Users.username> e) {}

		protected override void UserPreferences_RowSelected(PXCache sender, PXRowSelectedEventArgs e)
		{
			base.UserPreferences_RowSelected(sender, e);
			ResetTimeZone.SetVisible(true);
		}

		protected virtual void UserPreferences_RowPersisted(PXCache sender, PXRowPersistedEventArgs e)
		{
			if (e.TranStatus == PXTranStatus.Completed &&
			    string.Equals(UserProfile.Current.Username, PXAccess.GetUserName()))
			{
				// do not throw an exception here to prevent breaking of the event-handling chain
				_needRefresh = true;
			}
		}

		protected virtual void _(Events.FieldDefaulting<CustomerManagementFeature, CustomerManagementFeature.isOutlookOidcEnabled> e)
		{
			e.NewValue = e.Row is { IsOutlookIntegrationInstalled: true, IsOpenIDConnectInstalled: true }
				&& OutlookOidcProviderFactory.TryGetCurrentProvider() != null;
		}

		protected virtual void _(Events.RowSelected<Users> e)
		{
			SetOutlookActionsUI();
		}

		#endregion

		#region Public Methods

		public override void Persist()
		{
			base.Persist();

			if (_needRefresh)
			{
				throw new PXRefreshException();
			}
		}

		public override string GetUserTimeZoneId(string username)
		{
			var result = base.GetUserTimeZoneId(username);
			if (string.IsNullOrEmpty(result))
			{
				var set = PXSelectJoin<CSCalendar,
					InnerJoin<EPEmployee, On<EPEmployee.calendarID, Equal<CSCalendar.calendarID>>,
						InnerJoin<Users, On<Users.pKID, Equal<EPEmployee.userID>>>>,
					Where<Users.username, Equal<Required<Users.username>>>>.
					Select(this, username);
				if (set != null && set.Count > 0) result = ((CSCalendar)set[0][typeof(CSCalendar)]).TimeZone;
			}
			return result;
		}

		protected override string GetDefaultUserTimeZoneId(string username)
		{
			CSCalendar calendar = PXSelectJoin<CSCalendar,
				InnerJoin<EPEmployee, On<EPEmployee.calendarID, Equal<CSCalendar.calendarID>>,
					InnerJoin<Users, On<Users.pKID, Equal<EPEmployee.userID>>>>,
				Where<Users.username, Equal<Required<Users.username>>>>.
				Select(this, username);

			if (calendar != null && !string.IsNullOrEmpty(calendar.TimeZone))
				return calendar.TimeZone;

			return base.GetDefaultUserTimeZoneId(username);
		}

		[PXUIField(DisplayName = "Change Email", MapEnableRights = PXCacheRights.Update, MapViewRights = PXCacheRights.Update)]
		[PXButton]
		public override void changeEmail()
		{
			base.changeEmail();
			foreach (Contact copy in Contact.Select(UserProfile.Current.PKID)
				       .RowCast<Contact>()
				       .Select(contact => (Contact) Contact.Cache.CreateCopy(contact)))
			{
				copy.EMail = UserProfile.Current.Email;
				Contact.Update(copy);
			}

			foreach (EMailSyncAccount syncAccount in SyncAccount.Select(UserProfile.Current.PKID)
					   .RowCast<EMailSyncAccount>()
					   .Select(account => (EMailSyncAccount)SyncAccount.Cache.CreateCopy(account)))
			{
				syncAccount.Address = UserProfile.Current.Email;

				syncAccount.ContactsExportDate = null;
				syncAccount.ContactsImportDate = null;
				syncAccount.EmailsExportDate = null;
				syncAccount.EmailsImportDate = null;
				syncAccount.TasksExportDate = null;
				syncAccount.TasksImportDate = null;
				syncAccount.EventsExportDate = null;
				syncAccount.EventsImportDate = null;

				EMailAccount mailAccount = EMailAccountsNew.Select(syncAccount.EmailAccountID);
				mailAccount.Address = syncAccount.Address;

				EMailAccountsNew.Update(mailAccount);

				SyncAccount.Update(syncAccount);
			}

			Actions.PressSave();
		}

		public virtual void SetOutlookActionsUI()
		{
			var outlookEnabled = PXAccess.FeatureInstalled<FeaturesSet.outlookIntegration>();
			var outlook365Enabled = outlookEnabled
				&& PXAccess.FeatureInstalled<FeaturesSet.openIDConnect>()
				&& OutlookOidcProviderFactory.TryGetCurrentProvider() is not null;
			DownloadLegacyOnPremiseManifest.SetVisible(outlookEnabled);
			DownloadModernOnPremiseManifest.SetVisible(outlookEnabled);
			DownloadLegacy365Manifest.SetVisible(outlook365Enabled);
			DownloadModern365Manifest.SetVisible(outlook365Enabled);
			base.ManifestHelp.SetVisible(false);
		}

		/// <summary>
		/// Determines whether the new UI is enabled for Outlook AddIn.
		/// </summary>
		/// <returns><see langword="true"/> if the new UI is enabled; otherwise, <see langword="false"/>.</returns>
		public virtual bool IsNewUIScreenEnabled()
		{
			PreferencesGeneral generalPref =
				SelectFrom<PreferencesGeneral>
					.View
					.SelectSingleBound(this, null, null);
			return PXUIType.NewUIScreen.Equals(generalPref.OutlookAddInUI, StringComparison.OrdinalIgnoreCase);
		}

		#endregion

		#region EPEmployeeDelegateExtension

		/// <exclude/>
		// Acuminator disable once PX1016 ExtensionDoesNotDeclareIsActiveMethod extension should be constantly active
		public class MyProfileMaint_EPEmployeeDelegateExtension : PX.Objects.Extension.EPEmployeeDelegateExtension<MyProfileMaint>
		{
			public static bool IsActive() => IsExtensionActive();

			#region Override

			public override void Initialize()
			{
				base.Initialize();

				Delegates.Join<InnerJoin<EPEmployee,
					On<EPEmployee.bAccountID, Equal<EPWingman.employeeID>>>>();

				Delegates.WhereNew<Where2<Where<
					EPEmployee.userID.IsEqual<AccessInfo.userID.FromCurrent>>,
					And2<Where<EPWingman.delegationOf, NotEqual<EPDelegationOf.approvals>,
						Or<FeatureInstalled<FeaturesSet.approvalWorkflow>>>,
					And2<Where<EPWingman.delegationOf, NotEqual<EPDelegationOf.expenses>,
						Or<FeatureInstalled<FeaturesSet.expenseManagement>>>,
					And<Where<EPWingman.delegationOf, NotEqual<EPDelegationOf.timeEntries>,
						Or2<FeatureInstalled<FeaturesSet.financialAdvanced>,
						Or<FeatureInstalled<FeaturesSet.timeReportingModule>>>>>>>>>();
			}

			#endregion

			#region Events

			#region CachAttach

			[PXMergeAttributes(Method = MergeMethod.Merge)]
			[PXDBDefault(typeof(Search<EPEmployee.bAccountID, Where<EPEmployee.userID, Equal<Current<AccessInfo.userID>>>>))]
			protected virtual void _(Events.CacheAttached<EPWingman.employeeID> e) { }

			[PXMergeAttributes(Method = MergeMethod.Append)]
			[PXRestrictor(typeof(Where<EPEmployee.userID, NotEqual<Current<AccessInfo.userID>>>), null)]
			protected virtual void _(Events.CacheAttached<EPWingman.wingmanID> e) { }

			#endregion

			protected virtual void _(Events.RowSelected<Users> e)
			{
				if (e.Row == null)
					return;

				// Acuminator disable once PX1049 DatabaseQueriesInRowSelected [query cache is used]
				Delegates.Cache.AllowSelect = Base.Employee.Select().ToList().Any();
			}

			#endregion
		}

		#endregion

		#region Actions

		public PXAction<Users> DownloadLegacyOnPremiseManifest;
		[PXButton(DisplayOnMainToolbar = false)]
		[PXUIField(DisplayName = "Get Outlook Add-In Manifest for Exchange Server On-Premises")]
		protected virtual IEnumerable downloadLegacyOnPremiseManifest(PXAdapter adapter)
		{
			if (IsNewUIScreenEnabled())
			{
				return downloadModernOnPremiseManifest(adapter);
			}
			else
			{
				return DownloadOutlookManifest(adapter, "OutlookAddinManifest.xml");
			}
		}

		public PXAction<Users> DownloadLegacy365Manifest;
		[PXButton(DisplayOnMainToolbar = false)]
		[PXUIField(DisplayName = "Get Outlook Add-In Manifest for Microsoft 365")]
		protected virtual IEnumerable downloadLegacy365Manifest(PXAdapter adapter)
		{
			if (IsNewUIScreenEnabled())
			{
				return downloadModern365Manifest(adapter);
			}
			else
			{

				return DownloadOutlookManifest(adapter, "OutlookAddinManifestMicrosoft365.xml");
			}
		}

		public PXAction<Users> DownloadModernOnPremiseManifest;
		[PXButton(DisplayOnMainToolbar = false)]
		[PXUIField(DisplayName = "Get Outlook Add-In Manifest for Exchange Server On-Premises")]
		protected virtual IEnumerable downloadModernOnPremiseManifest(PXAdapter adapter)
		{
			return DownloadOutlookManifest(adapter, "OutlookAddinManifestModernUI.xml");
		}

		public PXAction<Users> DownloadModern365Manifest;
		[PXButton(DisplayOnMainToolbar = false)]
		[PXUIField(DisplayName = "Get Outlook Add-In Manifest for Microsoft 365")]
		protected virtual IEnumerable downloadModern365Manifest(PXAdapter adapter)
		{
			return DownloadOutlookManifest(adapter, "OutlookAddinManifestMicrosoft365ModernUI.xml");
		}

		protected virtual IEnumerable DownloadOutlookManifest(PXAdapter adapter, string manifestName)
		{
			var pathname = PXUrl.SiteUrlWithPath();
			if (!pathname.EndsWith("/"))
			{
				pathname += "/";
			}
			var url = new Uri(pathname);
			var downloader = OutlookManifestDownloader;

			downloader.DownloadManifest(url, manifestName);
			return adapter.Get();
		}

		#endregion
	}

	[PXHidden]
	public class CustomerManagementFeature : PXBqlTable, IBqlTable
	{
		public abstract class isInstalled : PX.Data.BQL.BqlBool.Field<isInstalled> { }
		[PXBool]
		public virtual bool? IsInstalled => PXAccess.FeatureInstalled<PX.Objects.CS.FeaturesSet.customerModule>();

		public abstract class isOutlookIntegrationInstalled : PX.Data.BQL.BqlBool.Field<isOutlookIntegrationInstalled> { }
		[PXBool]
		public virtual bool? IsOutlookIntegrationInstalled => PXAccess.FeatureInstalled<PX.Objects.CS.FeaturesSet.outlookIntegration>();

		public abstract class isOpenIDConnectInstalled : PX.Data.BQL.BqlBool.Field<isOpenIDConnectInstalled> { }
		[PXBool]
		public virtual bool? IsOpenIDConnectInstalled => PXAccess.FeatureInstalled<FeaturesSet.openIDConnect>();

		public abstract class isOutlookOidcEnabled : PX.Data.BQL.BqlBool.Field<isOutlookOidcEnabled> { }
		[PXBool]
		public virtual bool? IsOutlookOidcEnabled { get; set; }

		[PXString]
		public virtual string OutlookAddInManifestOnPremises => "Get Outlook Add-In Manifest for Exchange Server On-Premises";

		[PXString]
		public virtual string OutlookAddIn365Manifest => "Get Outlook Add-In Manifest for Microsoft 365";
	}
}
