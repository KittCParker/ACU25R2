using PX.Data;
using PX.Objects.CR.Extensions;

namespace PX.Objects.CR.BusinessAccountMaint_Extensions
{
	/// <inheritdoc/>
	// Acuminator disable once PX1016 ExtensionDoesNotDeclareIsActiveMethod extension should be constantly active
	public class BusinessAccountMaint_CRRelationDetailsExt : CRRelationDetailsExt<BusinessAccountMaint, BAccount, BAccount.noteID>
	{
		#region Events

		[PXDBChildIdentity(typeof(BAccount.bAccountID))]
		[PXMergeAttributes(Method = MergeMethod.Merge)]
		protected virtual void _(Events.CacheAttached<CRRelation.entityID> e) { }

		protected virtual void _(Events.RowSelected<BAccount> e)
		{
			if (e.Row == null)
				return;

			var isNotInserted = e.Cache.GetStatus(e.Row) != PXEntryStatus.Inserted;

			Relations.Cache.AllowInsert = isNotInserted;
		}

		#endregion
	}
}
