using System;

using PX.Data;
using PX.Objects.CA;

namespace PX.Objects.AR.CCPaymentProcessing.Repositories
{
	public class PaymentMethodDataReader : IPaymentMethodDataReader
	{
		private PXGraph graph;
		private string paymentMethodID;

		public PaymentMethodDataReader(PXGraph graph, string paymentMethodID)
		{
			this.graph = graph ?? throw new ArgumentNullException(nameof(graph));
			this.paymentMethodID = paymentMethodID;

			if (string.IsNullOrEmpty(paymentMethodID))
			{
				throw new ArgumentNullException(nameof(paymentMethodID));
			}
		}

		public PaymentMethod GetPaymentMethod()
		{
			return PaymentMethod.PK.Find(this.graph, this.paymentMethodID);
		}
	}
}
