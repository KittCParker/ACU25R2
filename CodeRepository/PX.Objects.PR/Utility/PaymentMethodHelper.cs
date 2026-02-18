using PX.Data;
using PX.Objects.CA;

namespace PX.Objects.PR
{
	public class PaymentMethodHelper
	{
		public static string GetPayStubReportID(PXGraph graph, string paymentMethodID)
		{
			return GetCheckReportID(graph, paymentMethodID) == PayChecksReportParameters.DetailedReportID ?
				PayStubsReportParameters.DetailedReportID :
				PayStubsReportParameters.BaseReportID;
		}

		public static string GetPayStubDirectDepositReportID(PXGraph graph, string paymentMethodID)
		{
			return GetCheckReportID(graph, paymentMethodID) == PayChecksReportParameters.DetailedReportID ?
				PayStubsDirectDepositReportParameters.DetailedReportID :
				PayStubsDirectDepositReportParameters.BaseReportID;
		}

		private static string GetCheckReportID(PXGraph graph, string paymentMethodID)
		{
			PaymentMethod paymentMethod = PaymentMethod.PK.Find(graph, paymentMethodID);
			PRxPaymentMethod paymentMethodExt = paymentMethod?.GetExtension<PRxPaymentMethod>();
			return paymentMethodExt?.PRCheckReportID;
		}
	}
}
