using System;
using PX.Common;
using PX.Data;
using PX.Data.BQL.Fluent;
using PX.Objects.CS;

namespace PX.Objects.CR.CREmailActivityMaint_Extensions
{
	[PXInternalUseOnly]
	public class CREmailActivityMaint_AiStudioExt : PXGraphExtension<CREmailActivityMaint>
	{
		public static bool IsActive()
		{
			return PXAccess.FeatureInstalled<FeaturesSet.aiStudio>();
		}


		[PXViewName("Reply To Message")]
		public SelectFrom<SMEmail>
			.Where<SMEmail.noteID.IsEqual<CRSMEmail.responseToNoteID.FromCurrent>>
			.View
			.ReadOnly
			ReplyToMessage;


		protected virtual void _(Events.FieldUpdated<CRSMEmail, CRSMEmail.clearedBody> e)
		{
			ReplyToMessage.Current = ReplyToMessage.SelectSingle();
			var origEmail = ReplyToMessage.Current;

			if (origEmail == null)
			{
				e.Row.Body = e.Row.ClearedBody;
			}
			else
			{
				e.Row.Body = Base.CreateReplyBody(origEmail.MailFrom, origEmail.MailTo, origEmail.MailCc, origEmail.Subject,
					origEmail.Body, (DateTime)origEmail.LastModifiedDateTime!, e.Row.ClearedBody);
			}
			e.Cache.RaiseFieldUpdated<CRSMEmail.body>(e.Row, e.Row.Body);
		}

		protected virtual void _(Events.FieldSelecting<CRSMEmail, CRSMEmail.clearedBody> e)
		{
			if (e.Row is null)
				return;

			e.ReturnValue = GetClearedBody(e.Row.Body);
		}


		protected virtual string GetClearedBody(string body)
		{
			if (body.IsNullOrEmpty())
				return null;

			// dirty for now. should be customizable? or somewhere in service I suppose
			const string separator = "<div class=\"wiki\"";

			var index = body.IndexOf(separator, StringComparison.OrdinalIgnoreCase);

			if (index < 0)
				return HtmlEntensions.ConvertHtmlToSimpleText(body);

			return HtmlEntensions.ConvertHtmlToSimpleText(body.Substring(0, index).Trim());
		}
	}
}
