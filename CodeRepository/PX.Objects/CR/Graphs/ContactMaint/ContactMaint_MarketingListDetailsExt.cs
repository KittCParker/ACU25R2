using PX.Data;
using PX.Objects.CR.Extensions;

namespace PX.Objects.CR.ContactMaint_Extensions
{
	/// <exclude/>
	// Acuminator disable once PX1016 ExtensionDoesNotDeclareIsActiveMethod extension should be constantly active
	public class ContactMaint_MarketingListDetailsExt : MarketingListDetailsExt<ContactMaint, Contact, Contact.contactID>
	{
		#region Events

		[PXDBDefault(typeof(Contact.contactID))]
		[PXMergeAttributes(Method = MergeMethod.Merge)]
		protected virtual void _(Events.CacheAttached<CRMarketingListMember.contactID> e) { }

		protected virtual void _(Events.RowSelected<CRMarketingListMember> e)
		{
			CRMarketingListMember row = e.Row as CRMarketingListMember;

			if (row == null)
				return;

			CRMarketingList _CRMarketingList = PXSelect<CRMarketingList, Where<CRMarketingList.marketingListID,
				Equal<Required<CRMarketingList.marketingListID>>>>.Select(Base, row.MarketingListID);

			if (_CRMarketingList != null)
			{
				PXUIFieldAttribute.SetEnabled<CRMarketingList.marketingListID>(e.Cache, row, _CRMarketingList.Type == CRMarketingList.type.Static);
			}
		}

		#endregion
	}
}
