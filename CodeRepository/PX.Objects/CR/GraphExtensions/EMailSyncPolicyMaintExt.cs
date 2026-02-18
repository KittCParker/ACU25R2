using PX.Data;
using PX.SM;
using PX.Data.BQL;
using PX.Data.BQL.Fluent;

namespace PX.Objects.CR.GraphExtensions
{
	// Acuminator disable once PX1016 ExtensionDoesNotDeclareIsActiveMethod extension should be constantly active
	public class EMailSyncPolicyMaintExt : PXGraphExtension<EMailSyncPolicyMaint>
	{
		protected virtual void _(Events.RowSelected<EMailSyncPolicy> e, PXRowSelected baseHandler)
		{
			baseHandler(e.Cache, e.Args);

			if (!(e.Args.Row is EMailSyncPolicy row))
			{
				return;
			}

			EMailSyncAccount syncAccountWithSynchronizedContacts =
				SelectFrom<EMailSyncAccount>
					.InnerJoin<EMailSyncServer>
						.On<EMailSyncAccount.serverID.IsEqual<EMailSyncServer.accountID>>
					.Where<Brackets<EMailSyncAccount.contactsExportDate.IsNotNull
							.Or<EMailSyncAccount.contactsImportDate.IsNotNull>>
						.And<Brackets<EMailSyncAccount.policyName.IsEqual<EMailSyncPolicy.policyName.FromCurrent>
							.Or<EMailSyncServer.defaultPolicyName.IsEqual<EMailSyncPolicy.policyName.FromCurrent>>>>>
					.View.SelectSingleBound(Base, new[] { row });

			PXUIFieldAttribute.SetEnabled<EMailSyncPolicy.contactsFilter>(e.Cache, row, (row.ContactsSync ?? false) && syncAccountWithSynchronizedContacts is null);
		}
	}
}