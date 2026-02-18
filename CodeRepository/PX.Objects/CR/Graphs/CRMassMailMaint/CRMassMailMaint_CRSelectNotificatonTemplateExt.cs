using PX.Common;
using PX.Data;
using PX.SM;
using static PX.Objects.CR.Extensions.NotificationFilter.insertTemplateText;

namespace PX.Objects.CR.Extensions
{
	// Acuminator disable once PX1016 ExtensionDoesNotDeclareIsActiveMethod extension should be constantly active
	public class CRMassMailMaint_CRSelectNotificatonTemplateExt : CRSelectNotificatonTemplateExt<CRMassMailMaint, CRMassMail>
	{
		#region Events

		protected virtual void _(Events.RowSelected<CRMassMail> e)
		{
			if (e.Row == null)
				return;

			var isEnabled = e.Row.Status != CRMassMailStatusesAttribute.Send;
			var isNotInserted = e.Cache.GetStatus(e.Row) != PXEntryStatus.Inserted;

			LoadEmailSource.SetEnabled(isEnabled && isNotInserted);
		}

		[PXDefault(AfterEmailBody)]
		[PXMergeAttributes(Method = MergeMethod.Merge)]
		protected virtual void _(Events.CacheAttached<NotificationFilter.insertTemplateText> e) { }

		#endregion

		#region Methods

		public override void MapData(Notification notification)
		{
			if (NotificationInfo.Current.InsertTemplateText == ReplacingEmailBody)
			{
				Base.MassMails.Current.MailTo = notification.NTo;
				Base.MassMails.Current.MailCc = notification.NCc;
				Base.MassMails.Current.MailBcc = notification.NBcc;
				Base.MassMails.Current.MailContent = notification.Body;
				Base.MassMails.Current.MailSubject = notification.Subject;
			}
			else
			{
				Base.MassMails.Current.MailTo += $" {notification.NTo}";
				Base.MassMails.Current.MailCc += $" {notification.NCc}";
				Base.MassMails.Current.MailBcc += $" {notification.NBcc}";
				Base.MassMails.Current.MailSubject += $" {notification.Subject}";
				if(NotificationInfo.Current.InsertTemplateText == AfterEmailBody)
					Base.MassMails.Current.MailContent = HtmlEntensions.MergeHtmls(Base.MassMails.Current.MailContent, notification.Body);
				else
					Base.MassMails.Current.MailContent = HtmlEntensions.MergeHtmls(notification.Body, Base.MassMails.Current.MailContent);
			}
		}

		#endregion
	}
}
