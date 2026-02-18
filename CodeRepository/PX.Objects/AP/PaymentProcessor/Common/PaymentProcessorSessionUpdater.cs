using PX.Data;
using PX.PaymentProcessor.Data;

namespace PX.Objects.AP.PaymentProcessor.Common
{
	public class PaymentProcessorSessionUpdater : IPXCustomInfo
	{
		private UserSessionStore sessionStore;
		public PaymentProcessorSessionUpdater(UserSessionStore sessionStore)
		{
			this.sessionStore = sessionStore;
		}

		public void Complete(PXLongRunStatus status, PXGraph graph)
		{
			PaymentProcessorSessionHelper.SaveUserSessionStoreInSession(sessionStore);
		}
	}
}
