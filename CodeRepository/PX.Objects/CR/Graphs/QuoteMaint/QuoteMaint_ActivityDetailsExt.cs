using PX.Common;
using PX.Data;
using PX.Data.BQL;
using PX.Data.BQL.Fluent;
using PX.Objects.CR.Extensions;
using System;

namespace PX.Objects.CR.QuoteMaint_Extensions
{
	// Acuminator disable once PX1016 ExtensionDoesNotDeclareIsActiveMethod extension should be constantly active
	public class QuoteMaint_ActivityDetailsExt_Actions : ActivityDetailsExt_Actions<QuoteMaint_ActivityDetailsExt, QuoteMaint, CRQuote, CRQuote.noteID> { }

	// Acuminator disable once PX1016 ExtensionDoesNotDeclareIsActiveMethod extension should be constantly active
	public class QuoteMaint_ActivityDetailsExt : ActivityDetailsExt<QuoteMaint, CRQuote, CRQuote.noteID>
	{
		public override Type GetBAccountIDCommand() => typeof(CRQuote.bAccountID);
		public override Type GetContactIDCommand() => typeof(CRQuote.contactID);

		public override Type GetEmailMessageTarget() => typeof(Select<CRContact, Where<CRContact.contactID, Equal<Current<CRQuote.opportunityContactID>>>>);

		public override string GetCustomMailTo()
		{
			var current = Base.Quote.Current;
			if (current == null)
				return null;

			var contact = current.OpportunityContactID.With(_ => CRContact.PK.Find(Base, _.Value));

			return
				!string.IsNullOrWhiteSpace(contact?.Email)
					? PXDBEmailAttribute.FormatAddressesWithSingleDisplayName(contact.Email, contact.DisplayName)
					: null;
		}

		protected virtual void _(Events.RowPersisted<CRQuote> e)
		{
			if (e.Row == null) return;

			if (e.TranStatus == PXTranStatus.Open
				&& e.Operation == PXDBOperation.Delete
				&& e.Row.NoteID is Guid noteId)
			{
				foreach (CRActivity activity in
							SelectFrom<CRActivity>
								.Where<CRActivity.refNoteID.IsEqual<@P.AsGuid>>
							.View
							.Select(Base, new object[] { noteId }))
				{
					activity.RefNoteIDType = null;
					activity.RefNoteID = null;
					Base.Caches[typeof(CRActivity)].Update(activity);
				}

				// Acuminator disable once PX1043 SavingChangesInEventHandlers [Changes can be saved inside the open transaction]
				Base.Caches[typeof(CRActivity)].Persist(PXDBOperation.Update);
			}
		}
	}
}
