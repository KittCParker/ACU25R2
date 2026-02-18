using System;
using PX.Data;
using PX.Data.EP;
using PX.Objects.EP;
using PX.Objects.CR;
using PX.Objects.CR.Extensions;
using PX.SM;

namespace PX.Objects.SM
{
	public class AccessExt : PXGraphExtension<Access>
	{
		[InjectDependency]
		private IMailSendProvider MailSendProvider { get; set; }

		/// Overrides <seealso cref="Access.SendUserNotification(int?, Notification)"/>
		[PXOverride]
		public void SendUserNotification(int? accountId, Notification notification,
			Action<int?, Notification> base_SendUserNotification)
		{
			if (accountId == null || notification == null)
				return;

			var graph = Base.CloneGraphState();
			graph.UserList.Current = Base.UserList.Current;
			Base.LongOperationManager.StartOperation(Base, ct =>
			{
				var gen = TemplateNotificationGenerator.Create(graph, graph.UserList.Current, notification);
				gen.MailAccountId = accountId;
				gen.To            = graph.UserList.Current.Email;
				gen.LinkToEntity  = true;
				gen.Body          = gen.Body.Replace("((UserList.Password))", graph.UserList.Current.Password);
				gen.Body          = gen.Body.Replace("((UserList.RecoveryLink))", graph.UserList.Current.RecoveryLink);
				PX.Common.PXContext.SetScreenID("CR306015");

				ct.ThrowIfCancellationRequested();
				var activities = gen.Send();
				var provider = graph.GetExtension<AccessExt>().MailSendProvider;
				foreach (SMEmail email in gen.CastToSMEmail(activities))
				{
					ct.ThrowIfCancellationRequested();
					provider.SendMessage(email);
				}
			});

		}
	}
}
