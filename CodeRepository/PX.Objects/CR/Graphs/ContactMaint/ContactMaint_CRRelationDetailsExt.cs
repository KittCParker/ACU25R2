using PX.Data;
using PX.Objects.CR.Extensions;

namespace PX.Objects.CR.ContactMaint_Extensions
{
	/// <inheritdoc/>
	// Acuminator disable once PX1016 ExtensionDoesNotDeclareIsActiveMethod extension should be constantly active
	public class ContactMaint_CRRelationDetailsExt : CRRelationDetailsExt<ContactMaint, Contact, Contact.noteID>
	{
		#region Events

		[PXDBChildIdentity(typeof(Contact.contactID))]
		[PXMergeAttributes(Method = MergeMethod.Merge)]
		protected virtual void _(Events.CacheAttached<CRRelation.contactID> e) { }

		protected virtual void _(Events.RowSelected<Contact> e)
		{
			if (e.Row == null)
				return;

			var isNotInserted = e.Cache.GetStatus(e.Row) != PXEntryStatus.Inserted;

			Relations.Cache.AllowInsert = e.Row.ContactType == ContactTypesAttribute.Person && isNotInserted;
			Relations.Cache.AllowDelete = e.Row.ContactType == ContactTypesAttribute.Person;
		}

		#endregion
	}
}
