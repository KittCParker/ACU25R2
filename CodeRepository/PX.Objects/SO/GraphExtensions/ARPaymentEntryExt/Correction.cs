using System;
using PX.Data;
using PX.Objects.AR;
using PX.Objects.CM.Extensions;

namespace PX.Objects.SO.GraphExtensions.ARPaymentEntryExt
{
	public class Correction : ARAdjustCorrectionExtension<ARPaymentEntry>
	{
		public delegate void CreatePaymentDelegate(ARInvoice ardoc, CurrencyInfo info, DateTime? paymentDate, string aFinPeriod, bool overrideDesc);
		/// Overrides <seealso cref="ARPaymentEntry.CreatePayment(ARInvoice, CurrencyInfo, DateTime?, string, bool)"/>
		[PXOverride]
		public void CreatePayment(ARInvoice ardoc, CurrencyInfo info, DateTime? paymentDate, string aFinPeriod, bool overrideDesc,
			CreatePaymentDelegate base_CreatePayment) // TODO: use generic delegate instead (Action<...> or Func<...>)
		{
			if (ardoc.IsUnderCorrection == true)
			{
				throw new PXException(Messages.CantCreateApplicationToInvoiceUnderCorrection, ardoc.RefNbr);
			}

			base_CreatePayment(ardoc, info, paymentDate, aFinPeriod, overrideDesc);
		}

		/// Overrides <seealso cref="ARPaymentEntry.ReverseApplicationProc(ARAdjust, ARPayment)"/>
		[PXOverride]
		public void ReverseApplicationProc(ARAdjust application, ARPayment payment,
			Action<ARAdjust, ARPayment> base_ReverseApplicationProc)
		{
			if (payment?.IsCancellation == true)
			{
				throw new PXException(Messages.CantReverseCancellationApplication, application.AdjgRefNbr, application.AdjdRefNbr);
			}

			base_ReverseApplicationProc(application, payment);
		}
	}
}
