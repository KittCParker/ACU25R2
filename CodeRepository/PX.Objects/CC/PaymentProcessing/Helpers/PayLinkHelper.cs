namespace PX.Objects.CC.PaymentProcessing.Helpers
{
	public static class PayLinkHelper
	{
		public static bool PayLinkWasProcessed(CCPayLink payLink)
		{
			return payLink.LinkStatus == PayLinkStatus.Closed;
		}

		public static bool PayLinkCreated(CCPayLink payLink)
		{
			return payLink.LinkStatus != PayLinkStatus.None;
		}

		public static bool PayLinkOpen(CCPayLink payLink)
		{
			return payLink.LinkStatus == PayLinkStatus.Open;
		}
	}
}
