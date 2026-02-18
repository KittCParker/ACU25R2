using PX.Common;
using PX.Common.Mail;
using PX.Data;
using PX.Objects.CR;
using PX.Objects.PM;
using PX.SM;

namespace PX.Objects.EP
{
	public class DefaultEmailProcessor : BasicEmailProcessor
	{
		protected override bool Process(Package package)
		{
			EMailAccount account = package.Account;
			CRSMEmail message = package.Message;
			if (message.RefNoteID != null) return false;
			if (message.Ticket == null) return false;

			var graph = package.Graph;
			if (message.StartDate == null)
				message.StartDate = PXTimeZoneInfo.Now;

			//Evaludate sender only if standart email processing
			if(account.EmailAccountType == EmailAccountTypesAttribute.Standard)
				message.OwnerID = GetKnownSender(graph, message);

			var parentMessage = GetParentOriginalEmail(graph, (int)message.Ticket);
			if (parentMessage == null) return false;

			message.ResponseToNoteID = parentMessage.EmailNoteID;
			message.ParentNoteID = parentMessage.ParentNoteID;
			message.RefNoteID = parentMessage.RefNoteID;
			message.BAccountID = parentMessage.BAccountID;
			message.ContactID = parentMessage.ContactID;
			message.DocumentNoteID = parentMessage.DocumentNoteID;

			CreateProjectTimeActivityForIncomingMessageIfNeeded(message, parentMessage);

			message.IsPrivate = parentMessage.IsPrivate;

			if (message.OwnerID == null && account.EmailAccountType == EmailAccountTypesAttribute.Standard)
			{
				try
				{
					message.WorkgroupID = parentMessage.WorkgroupID;
					graph.Caches[typeof(CRSMEmail)].SetValueExt<CRSMEmail.ownerID>(message, parentMessage.OwnerID);
				}
				catch (PXSetPropertyException)
				{
					message.OwnerID = null;
				}				
			}
			return true;
		}

		private void CreateProjectTimeActivityForIncomingMessageIfNeeded(CRSMEmail incomingMessage, CRPMSMEmail parentMessage)
		{
			// don't insert time activity for project x
			if (parentMessage.ProjectID == null || parentMessage.ProjectID == NonProject.ID)
				return;

			CREmailActivityMaint timeActivityMaint = PXGraph.CreateInstance<CREmailActivityMaint>();

			PMTimeActivity newTimeActivity = timeActivityMaint.TAct.Cache.CreateInstance() as PMTimeActivity;

			// Linking to existing CRActivity
			newTimeActivity.RefNoteID = incomingMessage.NoteID;
			newTimeActivity = timeActivityMaint.TAct.Insert(newTimeActivity);

			// Setting track time with events
			timeActivityMaint.TAct.Cache.SetValueExt<PMTimeActivity.trackTime>(newTimeActivity, true);
			timeActivityMaint.TAct.Update(newTimeActivity);

			// Setting required properties
			newTimeActivity.Summary = incomingMessage.Subject;
			newTimeActivity.IsBillable = false;
			timeActivityMaint.TAct.Update(newTimeActivity);

			// Setting project key
			newTimeActivity.ProjectID = parentMessage.ProjectID;
			newTimeActivity.ProjectTaskID = parentMessage.ProjectTaskID;
			newTimeActivity.CostCodeID = parentMessage.CostCodeID ?? CostCodeAttribute.DefaultCostCode;
			timeActivityMaint.TAct.Update(newTimeActivity);

			timeActivityMaint.Save.Press();
		}

		private int? GetKnownSender(PXGraph graph, CRSMEmail message)
		{
			var @from = Mailbox.Parse(message.MailFrom).With(_ => _.Address).With(_ => _.Trim());

			PXSelect<Contact,
				Where2<
					Where<
						Contact.eMail, Equal<Required<Contact.eMail>>,
						And<Contact.contactType, Equal<ContactTypesAttribute.employee>>>,
					And<Contact.userID, IsNotNull>>>
				.Clear(graph);

				var contactByEmail = (Contact)PXSelect<Contact,
					Where2<
						Where<
							Contact.eMail, Equal<Required<Contact.eMail>>,
							And<Contact.contactType, Equal<ContactTypesAttribute.employee>>>,
						And<Contact.userID, IsNotNull>>>
				.Select(graph, @from);

			if (contactByEmail != null) return contactByEmail.ContactID;

			return null;
		}

		/// <summary>
		/// Find email by <see cref="CRPMSMEmail.id"/> and return <see cref="CRPMSMEmail"/> in response to which this email was created.
		/// </summary>
		/// <param name="graph"></param>
		/// <param name="id"><see cref="CRPMSMEmail.id"/></param>
		/// <returns></returns>
		public static CRPMSMEmail GetParentOriginalEmail(PXGraph graph, int id)
		{
			PXSelectReadonly<CRPMSMEmail,
				Where<CRPMSMEmail.id, Equal<Required<CRPMSMEmail.id>>>>.
				Clear(graph);

			var res = (CRPMSMEmail)PXSelectReadonly<CRPMSMEmail,
				Where<CRPMSMEmail.id, Equal<Required<CRPMSMEmail.id>>>>.
				Select(graph, id);

			while (res != null && res.ClassID == CRActivityClass.EmailRouting)
			{
				if (res.ResponseToNoteID == null) res = null;
				else
					res = (CRPMSMEmail)PXSelectReadonly<CRPMSMEmail,
							Where<CRPMSMEmail.emailNoteID, Equal<Required<CRPMSMEmail.emailNoteID>>>>.
							Select(graph, res.ResponseToNoteID);
			}
			return res;
		}
	}
}
