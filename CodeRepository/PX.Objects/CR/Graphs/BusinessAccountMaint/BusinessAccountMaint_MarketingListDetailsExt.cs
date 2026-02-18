using PX.Data;
using PX.Objects.CR.Extensions;

namespace PX.Objects.CR.BusinessAccountMaint_Extensions
{
	/// <exclude/>
	// Acuminator disable once PX1016 ExtensionDoesNotDeclareIsActiveMethod extension should be constantly active
	public class BusinessAccountMaint_MarketingListDetailsExt : MarketingListDetailsExt<BusinessAccountMaint, BAccount, BAccount.defContactID>
	{
		#region Events

		[PXDBInt(IsKey = true)]
		[PXDBDefault(typeof(BAccount.defContactID), DefaultForUpdate = false)]
		[PXUIField(DisplayName = "Name")]
		[PXMergeAttributes(Method = MergeMethod.Replace)]
		protected virtual void _(Events.CacheAttached<CRMarketingListMember.contactID> e) { }

		#endregion
	}
}
