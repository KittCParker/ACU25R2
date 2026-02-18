using PX.Data;
using PX.SM;
using PX.Objects.CR;
using System;
using PX.Data.BQL;
using PX.Data.BQL.Fluent;

namespace PX.Objects.EP
{
	public class ConversationEmailProcessor : BasicEmailProcessor
	{
		protected override bool Process(Package package)
		{
			CRSMEmail activity = package.Message;
			EMailAccount account = package.Account;
			PXGraph graph = package.Graph;

		    if (activity.Ticket != null
				|| activity.ResponseToNoteID != null
		        || account.EmailAccountType != EmailAccountTypesAttribute.Exchange
		        || !(account.IncomingProcessing ?? false))
		    {
		        return false;
		    }

			if (String.IsNullOrEmpty(activity.MessageId) || String.IsNullOrEmpty(activity.MessageReference)) return false;

			foreach (String id in activity.MessageReference.Split(new string[] { "> <", ">,<" }, StringSplitOptions.RemoveEmptyEntries))
			{
				string refId = id;
				if (refId.IndexOf('<') != 0) refId = refId.Insert(0, "<");
				if (refId.LastIndexOf('>') != refId.Length - 1) refId = refId.Insert(refId.Length, ">");

				CRSMEmail parent = SelectFrom<CRSMEmail>.Where<CRSMEmail.messageId.IsEqual<@P.AsString>>.View.SelectSingleBound(graph, null, refId);
				if (parent != null)
				{
					activity.Ticket = parent.ID;
					return true;
				}
			}

			return false;
		}
	}
}
