using PX.Data;
using PX.Objects.CR.Extensions;

namespace PX.Objects.CR.LeadMaint_Extensions
{
	/// <exclude/>
	// Acuminator disable once PX1016 ExtensionDoesNotDeclareIsActiveMethod extension should be constantly active
	public class LeadMaint_MarketingListDetailsExt : MarketingListDetailsExt<LeadMaint, CRLead, CRLead.contactID>
	{
		#region Events

		[PXDBDefault(typeof(CRLead.contactID))]
		[PXDBInt(IsKey = true)]
		[PXUIField(DisplayName = "Name")]
		[PXSelector(typeof(Search<CRLead.contactID>),
			typeof(CRLead.fullName),
			typeof(CRLead.displayName),
			typeof(CRLead.eMail),
			typeof(CRLead.phone1),
			typeof(CRLead.bAccountID),
			typeof(CRLead.salutation),
			typeof(CRLead.contactType),
			typeof(CRLead.isActive),
			typeof(CRLead.memberName),
			DescriptionField = typeof(CRLead.memberName),
			Filterable = true,
			DirtyRead = true)]
		[PXParent(typeof(Select<CRLead, Where<CRLead.contactID, Equal<Current<CRMarketingListMember.contactID>>>>))]
		[PXMergeAttributes(Method = MergeMethod.Replace)]
		protected virtual void _(Events.CacheAttached<CRMarketingListMember.contactID> e) { }

		#endregion
	}
}
