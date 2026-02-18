using System;
using PX.Data;
using PX.Objects.AR;
using PX.Objects.CR.Extensions.CRCreateActions;

namespace PX.Objects.CR.Extensions
{
	/// <summary>
	/// Represents the Contacts grid
	/// </summary>
	public abstract class BusinessAccountContactDetailsExt<TGraph, TCreateContactExt, TMaster, FBAccountIDField, FBAccountAcctNameField>
		: ContactDetailsExt<TGraph, TCreateContactExt, TMaster, Contact.bAccountID, FBAccountIDField>
		where TGraph : PXGraph, new()
		where TCreateContactExt : CRCreateContactActionBase<TGraph, TMaster>	//no usages, just need to be deaclared in the graph
		where TMaster : BAccount, IBqlTable, new()
		where FBAccountIDField : class, IBqlField
		where FBAccountAcctNameField : class, IBqlField
	{
		#region Events

		public virtual void _(Events.FieldUpdated<TMaster, FBAccountAcctNameField> e)
		{
			foreach (Contact contact in this.Contacts.Select())
			{
				contact.FullName = (string)e.NewValue;
				Base.Caches[typeof(Contact)].Update(contact);
			}
		}

		/// Overrides <seealso cref="PXGraph.Persist()"/>
		[PXOverride]
		public virtual void Persist( // TODO: override PerformPersist instead
			Action base_Persist)
		{ // TODO: consider making this method non-virtual (do you actually expect C# overriding of it?)
			using (PXTransactionScope ts = new PXTransactionScope())
			{
				// Acuminator disable once PX1008 LongOperationDelegateSynchronousExecution executed only from UI for avoid freezing UI
				InactivateActiveContacts();

				base_Persist();

				ts.Complete();
			}
		}

		#endregion

		#region Methods

		public virtual void InactivateActiveContacts()
		{
			var masterCache = Base.Caches[typeof(TMaster)];
			TMaster acct = masterCache.Current as TMaster;

			if (acct != null
				&& acct.Status == CustomerStatus.Inactive
				&& !CustomerStatus.Inactive.Equals(masterCache.GetValueOriginal<BAccount.status>(acct)))
			{
				InactivateActiveContacts(Base);
			}
		}

		public virtual void InactivateActiveContacts(PXGraph baseGraph)
		{
			ContactMaint graph = PXGraph.CreateInstance<ContactMaint>();

			foreach (Contact contact in baseGraph
						.FindImplementation<BusinessAccountContactDetailsExt<TGraph, TCreateContactExt, TMaster, FBAccountIDField, FBAccountAcctNameField>>()
						.Contacts
						.Select())
			{
				if (contact.Status == ContactStatus.Inactive)
					continue;

				contact.Status = ContactStatus.Inactive;
				graph.ContactCurrent.Cache.Update(contact);
			}

			if (graph.IsDirty)
			{
				graph.Save.Press();
				baseGraph.SelectTimeStamp();
			}
		}

		#endregion
	}

	/// <summary>
	/// Represents the Contacts grid
	/// </summary>
	public abstract class ContactDetailsExt<TGraph, TCreateContactExt, TMaster, FContactField, FMasterField> : PXGraphExtension<TGraph>
		where TGraph : PXGraph, new()
		where TCreateContactExt : CRCreateContactActionBase<TGraph, TMaster>	//no usages, just need to be deaclared in the graph
		where TMaster : class, IBqlTable, new()
		where FContactField : class, IBqlField
		where FMasterField : class, IBqlField
	{
		#region Views

		[PXViewName(Messages.Contacts)]
		[PXFilterable]
		public PXSelectJoin<
				Contact,
			LeftJoin<Address,
				On<Address.addressID, Equal<Contact.defAddressID>>>,
			Where<
				FContactField, Equal<Current<FMasterField>>,
				And<Contact.contactType, Equal<ContactTypesAttribute.person>>>>
			Contacts;

		#endregion

		#region Actions
		public PXAction<TMaster> RefreshContact;
		[PXUIField(Visible = false, MapEnableRights = PXCacheRights.Select, MapViewRights = PXCacheRights.Select)]
		[PXButton]
		public virtual void refreshContact()
		{
			Base.SelectTimeStamp();
			Base.Caches<Contact>().ClearQueryCache();
		}

		public PXAction<TMaster> ViewContact;
		[PXUIField(DisplayName = Messages.ViewContact, Visible = false, MapEnableRights = PXCacheRights.Select, MapViewRights = PXCacheRights.Select)]
		[PXButton(PopupCommand = "RefreshContact")]
		public virtual void viewContact()
		{
			if (this.Contacts.Current == null)
				return;

			if (Base.Caches[typeof(TMaster)].GetStatus(Base.Caches[typeof(TMaster)].Current) == PXEntryStatus.Inserted)
				return;

			Contact current = this.Contacts.Current;

			ContactMaint graph = PXGraph.CreateInstance<ContactMaint>();

			graph.Contact.Current = current;

			PXRedirectHelper.TryRedirect(graph, PXRedirectHelper.WindowMode.NewWindow);
		}

		#endregion
	}
}
