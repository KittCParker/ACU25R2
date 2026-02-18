using System;
using System.Collections;
using PX.Data;
using PX.Objects.CS;
using PX.Objects.EP;
using System.Collections.Generic;
using System.Net.Mail;
using PX.Objects.Common.Extensions;
using PX.SM;

namespace PX.Objects.CR
{
	public class EmailExtracted
	{
		public CRSMEmail Email { get; set; }

		public List<MailAddress> MailTo { get; set; }
		public List<MailAddress> MailCc { get; set; }
		public List<MailAddress> MailBcc { get; set; }

		public List<FileInfo> Attachments { get; set; }
		public List<Guid> AttachmentLinks { get; set; }
	}

	public interface IMassEmailingAction
	{
		/// <summary>
		/// Send Documents in One Email
		/// </summary>
		bool? AggregateEmails { get; set; }

		/// <summary>
		/// Combine into One File
		/// </summary>
		bool? AggregateAttachments { get; set; }

		/// <summary>
		/// Combined File Name
		/// </summary>
		string? AggregatedAttachmentFileName { get; set; }
	}

	public class MassEmailingActionParameters : IMassEmailingAction
	{
		public MassEmailingActionParameters() { }

		public MassEmailingActionParameters(PXAdapter adapter)
		{
			MassProcess = adapter.MassProcess;

			Arguments = adapter.Arguments;

			adapter.Arguments.TryGetTypedValue(nameof(AggregateEmails), out bool? aggregateEmails);
			AggregateEmails = aggregateEmails;

			adapter.Arguments.TryGetTypedValue(nameof(AggregateAttachments), out bool? aggregateAttachments);
			AggregateAttachments = aggregateAttachments;

			adapter.Arguments.TryGetTypedValue(nameof(AggregatedAttachmentFileName), out string aggregatedAttachmentFileName);
			AggregatedAttachmentFileName = aggregatedAttachmentFileName;
		}

		public bool MassProcess { get; set; }

		public Dictionary<string, object> Arguments { get; set; }

		public bool? AggregateEmails { get; set; }
		public bool? AggregateAttachments { get; set; }
		public string AggregatedAttachmentFileName { get; set; }
	}

	/// <summary>
	/// Represents an entity that provides the email address and display name
	/// to an <see cref="SMEmail">email</see> when the latter is opened on the form that contains this entity.
	/// <see cref="SMEmail.MailTo">SMEmail.MailTo</see> will be filled with the email address representation
	/// made by the <see cref="PXDBEmailAttribute.FormatAddressesWithSingleDisplayName"/> method
	/// on the basis of <see cref="Address"/> and <see cref="DisplayName"/>.
	/// </summary>
	public interface IEmailMessageTarget
	{
		/// <summary>
		/// Gets the display name of the entity.
		/// </summary>
		/// <value>
		/// The display name. Can be <see langword="null"/>.
		/// </value>
		string DisplayName { get; }

		/// <summary>
		/// Gets the email address of the entity.
		/// </summary>
		/// <value>
		/// The email address. If it is <see langword="null"/>,
		/// the <see cref="SMEmail.MailTo"/> property will not be defaulted.
		/// </value>
		string Address { get; }
	}

	/// <summary>
	/// Represents the graph extension that is used for Activities creation. Interface is used to
	/// get the type of the corresponding activities in the Activities grid. 
	/// </summary>
	public interface IActivityDetailsExt
	{
		PXView ActivitiesView { get; }

		int? DefaultEmailAccountID { get; set; }
		string DefaultActivityType { get; }
		string DefaultSubject { get; set; }
		void AdjustActivitiesView();
		void AttachEvents();
		IList<Type> GetAllActivityTypes();
		IEnumerable newMailActivity(PXAdapter adapter);
		void CreateNewActivityAndRedirect(int classID, string activityType);
		PXGraph CreateNewActivity(int classID, string activityType);
		void CreatePrimaryActivity(PXGraph targetGraph, int classID, string activityType);
		void CreateTimeActivity(PXGraph targetGraph, int classID, string activityType);
		void InitializeActivity(CRActivity row);
		Guid? GetRefNoteID();
		void InitializeEmail(CRSMEmail row);
		string GetMailReply(CRSMEmail message, string currentMailReply);
		string GetMailTo(CRSMEmail message);
		string GetMailCc(CRSMEmail message, Guid? refNoteId);
		string GetSubject(CRSMEmail message);
		string GetBody();
		void SendNotification(string sourceType, string notifications, int? branchID, IDictionary<string, string> parameters, bool massProcess = false, IList<Guid?> attachments = null);
		NotificationGenerator CreateNotificationProvider(string sourceType, IList<string> notificationCDs, int? branchID, IDictionary<string, string> parameters, IList<Guid?> attachments = null);
		string GetPrimaryRecipientFromContext(NotificationUtility utility, string type, object row, NotificationSource source);
		Type GetActivityType();
	}
}
