using PX.Data;
using PX.Objects.CR;
using PX.SM;

namespace PX.Objects.Portals
{
	#region SPContactSelectorAttribute
	#endregion

	#region ContactRolesCSVAttribute
	public class ContactRolesCSVAttribute : PXEventSubscriberAttribute, IPXFieldSelectingSubscriber
	{
		private string seperator;
		public ContactRolesCSVAttribute(string seperator = ", ")
			: base()
		{
			this.seperator = seperator;
		}


		public void FieldSelecting(PXCache sender, PXFieldSelectingEventArgs e)
		{
			if (e.Row == null)
			{
				return;
			}

			var contact = e.Row as Contact;

			string rolesCSV = string.Empty;

			var roles = PXSelectJoin<UsersInRoles,
				InnerJoin<Users, On<Users.username, Equal<UsersInRoles.username>>,
				InnerJoin<Contact, On<Contact.userID, Equal<Users.pKID>>>>,
				Where<UsersInRoles.applicationName, Equal<Users.applicationName>,
					And<Contact.contactID, Equal<Required<Contact.contactID>>>>>.Select(sender.Graph, contact.ContactID);
			foreach (UsersInRoles row in roles)
			{
				rolesCSV = rolesCSV + row.Rolename + seperator;
			}
			rolesCSV = rolesCSV.TrimEnd(seperator.ToCharArray());

			e.ReturnValue = rolesCSV;
		}
	}
	#endregion

}
