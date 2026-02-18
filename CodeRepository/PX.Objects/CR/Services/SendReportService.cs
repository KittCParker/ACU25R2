using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using PX.Common;
using PX.Data;
using PX.Data.EP;
using PX.Data.Reports;
using PX.Data.Reports.Services;
using PX.Objects.EP;
using PX.Reports.Mail;
using PX.SM;
using PX.Web.UI;

namespace PX.Objects.CR.Services
{
	internal class SendReportService : ISendReportService
	{
		public void SendEmail(GroupMessage message, IList<FileInfo> files)
		{
			SendEmailParams emailParams = new(message);
			emailParams.Attachments.AddRange(files);
			SendEmail(emailParams);
		}

		public void SendEmail(SendEmailParams sendEmailParams)
		{
			SendEmail(sendEmailParams, null);
		}

		public void SendEmail(SendEmailParams sendEmailParams, object handler)
		{
			var graph = PXGraph.CreateInstance<CREmailActivityMaint>();
			var cache = graph.Message.Cache;
			var activityCache = cache;
			var activityIsDirtyOld = activityCache.IsDirty;
			var newEmail = cache.NonDirtyInsert<CRSMEmail>(null);
			var owner = EmployeeMaint.GetCurrentOwnerID(graph);

			newEmail.MailTo = sendEmailParams.To;
			newEmail.MailCc = sendEmailParams.Cc;
			newEmail.MailBcc = sendEmailParams.Bcc;
			newEmail.Subject = sendEmailParams.Subject;

			newEmail.MPStatus = ActivityStatusListAttribute.Draft;
			activityCache.IsDirty = activityIsDirtyOld;
			cache.Current = newEmail;

			var sourceType = sendEmailParams.Source.With(s => s.GetType());
			var sourceCache = sourceType.With(type => graph.Caches[type]);
			Guid? refNoteId = sourceCache.With(c =>
				PXNoteAttribute.GetNoteID(c, sendEmailParams.Source, EntityHelper.GetNoteField(sourceType)));
			newEmail.RefNoteID = refNoteId;
			if (newEmail.RefNoteID != null)
				newEmail.RefNoteIDType = sourceType.FullName;

			var parentSourceType = sendEmailParams.ParentSource.With(s => s.GetType());
			var parentSourceCache = parentSourceType.With(type =>
				Activator.CreateInstance(BqlCommand.Compose(typeof(PXCache<>), type), graph) as PXCache);

			EntityHelper helper = new(graph);

			if (parentSourceCache != null)
			{
				var parentSource = helper.GetEntityRow(parentSourceCache.GetItemType(),
					 helper.GetEntityRowKeys(parentSourceCache.GetItemType(), sendEmailParams.ParentSource));

				var fieldName = EntityHelper.GetIDField(graph.Caches[parentSourceType]);
				int? bAccountId = (int?)graph.Caches[parentSourceType].GetValue(parentSource, fieldName);

				newEmail.BAccountID = bAccountId;
			}

			newEmail.Type = null;
			newEmail.IsIncome = false;
			newEmail.OwnerID = owner;
			newEmail.Subject = newEmail.Subject;

			if (!string.IsNullOrEmpty(sendEmailParams.TemplateID))
			{
				FillEmailWithTemplate(sendEmailParams, graph, newEmail);
			}
			else
			{
				var newBody = sendEmailParams.Body;

				if (!IsHtml(newBody))
				{
					newBody = Tools.ConvertSimpleTextToHtml(newBody);
				}

				var html = new StringBuilder();
				html.AppendLine("<html><body>");
				html.Append(Tools.RemoveHeader(newBody));
				html.Append("<br/>");
				html.Append(Tools.RemoveHeader(newEmail.Body));
				html.Append("</body></html>");

				newEmail.Body = html.ToString();
			}

			newEmail.MailFrom = CREmailActivityMaint.FillMailFrom(graph, newEmail);
			newEmail.MailReply = CREmailActivityMaint.FillMailReply(graph, newEmail);
			newEmail.Body = PXRichTextConverter.NormalizeHtml(newEmail.Body);

			if (sendEmailParams.Attachments.Count > 0)
			{
				AttachFiles(newEmail, cache, sendEmailParams.Attachments);
			}

			(handler as Action<CRSMEmail>)?.Invoke(newEmail);
			graph.Caches[newEmail.GetType()].RaiseRowSelected(newEmail);

			throw new PXPopupRedirectException(graph, graph.GetType().Name, Reload: true);
		}

		private void FillEmailWithTemplate(SendEmailParams sendEmailParams, CREmailActivityMaint graph, CRSMEmail newEmail)
		{
			TemplateNotificationGenerator generator =
				TemplateNotificationGenerator.Create(sendEmailParams.Source,
					sendEmailParams.TemplateID);
			var template = generator.ParseNotification();

			if (string.IsNullOrEmpty(newEmail.Body))
			{
				newEmail.Body = template.Body;
			}
			else
			{
				newEmail.Body = HtmlEntensions.MergeHtmls(template.Body, newEmail.Body);
			}

			if (string.IsNullOrEmpty(newEmail.Subject))
			{
				newEmail.Subject = template.Subject;
			}

			if (string.IsNullOrEmpty(newEmail.MailTo))
			{
				newEmail.MailTo = template.To;
			}

			if (string.IsNullOrEmpty(newEmail.MailCc))
			{
				newEmail.MailCc = template.Cc;
			}

			if (string.IsNullOrEmpty(newEmail.MailBcc))
			{
				newEmail.MailBcc = template.Bcc;
			}

			newEmail.MailAccountID = template.MailAccountId ?? MailAccountManager.DefaultMailAccountID;
			newEmail.MessageId = "<" + Guid.NewGuid() + "_acumatica" + CREmailActivityMaint.GetMessageIDAppendix(graph, newEmail) + ">";
			var activityCache = graph.Message.Cache;

			if (template.AttachmentsID == null)
			{
				return;
			}

			HashSet<Guid> attachmentLinks = new();

			foreach (NoteDoc doc in PXSelect<NoteDoc, Where<NoteDoc.noteID, Equal<Required<NoteDoc.noteID>>>>
				         .Select(graph, template.AttachmentsID))
			{
				if (doc.FileID != null)
				{
					attachmentLinks.Add(doc.FileID.Value);
				}
			}

			PXNoteAttribute.SetFileNotes(activityCache, newEmail, attachmentLinks.ToArray());
		}

		private static bool IsHtml(string text)
		{
			if (!string.IsNullOrEmpty(text))
			{
				var htmlIndex = text.IndexOf("<html", StringComparison.CurrentCultureIgnoreCase);
				var bodyIndex = text.IndexOf("<body", StringComparison.CurrentCultureIgnoreCase);
				return htmlIndex > -1 && bodyIndex > -1 && bodyIndex > htmlIndex;
			}
			return false;
		}

		internal static void AttachFiles(CRSMEmail newEmail, PXCache cache, IEnumerable<FileInfo> files)
		{
			var uploadFile = PXGraph.CreateInstance<UploadFileMaintenance>();
			HashSet<Guid> filesID = new();
			uploadFile.IgnoreFileRestrictions = true;

			foreach (FileInfo file in files)
			{
				var separator = file.FullName.IndexOf('\\') > -1 ? string.Empty : "\\";
				file.FullName = $"[{newEmail.ImcUID}] {separator}{file.FullName}";
				uploadFile.SaveFile(file, FileExistsAction.CreateVersion);
				var uid = file.UID.Value;
				filesID.Add(uid);
			}

			cache.SetValueExt(newEmail, "NoteFiles", filesID.ToArray());
		}
	}
}
