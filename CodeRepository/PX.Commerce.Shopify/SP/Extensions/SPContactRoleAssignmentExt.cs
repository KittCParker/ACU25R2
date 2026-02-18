using PX.Commerce.Core;
using PX.Commerce.Objects;
using PX.Data;
using PX.Data.BQL.Fluent;
using PX.Objects.CR;
using System.Linq;

namespace PX.Commerce.Shopify
{
	/// <summary>
	/// Graph Extension of the Contact Maint graph to add support for company roles.
	/// </summary>
	public class SPContactRoleAssignmentExt : PXGraphExtension<ContactMaint>
	{
		/// <summary>
		/// Returns <see langword="true"/> if the Shopify connector feature is enabled.
		/// </summary>
		/// <returns>returns <see langword="true"/> if the Shopify connector feature is enabled</returns>
		public static bool IsActive()
		{
			return CommerceFeaturesHelper.ShopifyConnector && CommerceFeaturesHelper.CommerceB2B;
		}

		public SelectFrom<BCRoleAssignment>
			.Where<BCRoleAssignment.bAccountID.IsEqual<Contact.bAccountID.FromCurrent>.And<BCRoleAssignment.contactID.IsEqual<Contact.contactID.FromCurrent>>>
			.View RoleAssignments;

		public virtual void _(Events.RowPersisting<Contact> e)
		{
			var list = RoleAssignments.Select().Select(x => x.GetItem<BCRoleAssignment>())?.ToList();
			bool? hasMultipleItems = list?.GroupBy(x => x.LocationID).Where(x => x.Count() > 1).Any();
			if (hasMultipleItems == true)
			{
				throw new PXException(BCObjectsMessages.DuplicateRoleAssignmentForLocation);
			}
		}
	}
}
