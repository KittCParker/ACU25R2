using System.Collections.Generic;

using PX.Common;
using PX.Data;
using PX.Objects.AP.PaymentProcessor.DAC;
using PX.PaymentProcessor.Data;

namespace PX.Objects.AP.PaymentProcessor.Common
{
	public static class PaymentProcessorSessionHelper
	{
		public const string SessionKey = "PaymentProcessorUserSessionStore";

    	public static void SetUserSessionStore(APExternalPaymentProcessor processor)
		{
			var sessionStore = PXContext.Session[SessionKey] as UserSessionStore?;
			if (sessionStore == null)
			{
				sessionStore = new UserSessionStore();
			}
			processor.UserSessionStore = sessionStore;
		}

		public static void SaveUserSessionStore(UserSessionStore store)
		{
			if (PXLongOperation.IsLongOperationContext())
			{
				PXLongOperation.SetCustomInfo(new PaymentProcessorSessionUpdater(store));
			}
			else
			{
				SaveUserSessionStoreInSession(store);
			}
		}

		public static void SaveUserSessionStoreInSession(UserSessionStore sessionStore)
		{
			PXContext.Session.SetValueType(SessionKey, sessionStore);
		}

		public static UserSessionStore AddOrUpdateUserSessionIdInStore(UserSessionStore store, string extOrganizationId, string userSessionId)
		{
			if (store.UserSessionIdForOrganization == null)
			{
				store.UserSessionIdForOrganization = new Dictionary<string, string>();
			}

			var sessionDict = store.UserSessionIdForOrganization;

			if (sessionDict.ContainsKey(extOrganizationId))
			{
				sessionDict[extOrganizationId] = userSessionId;
			}
			else
			{
				sessionDict.Add(extOrganizationId, userSessionId);
			}

			return store;
		}
	}
}
