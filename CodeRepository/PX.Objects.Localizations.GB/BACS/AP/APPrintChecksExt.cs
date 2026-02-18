using System;
using System.Collections.Generic;
using PX.Data;
using PX.Objects.AP;
using PX.Objects.CA;
using PX.Objects.CS;

namespace PX.Objects.Localizations.GB.BACS.AP
{
	/// <summary>
	/// The graph extension that adds a check when creating a batch from the processing form for the BACS Lloyds payment method.
	/// </summary>
	public class APPrintChecksExt : PXGraphExtension<APPrintChecks>
	{
		#region IsActive
		public static bool IsActive()
		{
			return PXAccess.FeatureInstalled<FeaturesSet.uKLocalization>();
		}
		#endregion

		/// Overrides <seealso cref="APPrintChecks.PrintPayments(List{APPayment}, PrintChecksFilter, PaymentMethod)"/>
		[PXOverride]
		public void PrintPayments(List<APPayment> list, PrintChecksFilter filter, PaymentMethod paymentMethod,
			Action<List<APPayment>, PrintChecksFilter, PaymentMethod> base_PrintPayments)
		{
			if (paymentMethod.DirectDepositFileFormat == LloydsDirectDepositType.Code)
			{
				DateTime? paymentDate = null;
				foreach (var payment in list)
				{
					if (paymentDate == null)
					{
						paymentDate = payment.DocDate;
					}
					else
					{
						if (paymentDate != payment.DocDate)
						{
							string fieldName =
								PXUIFieldAttribute.GetDisplayName<APPayment.docDate>(Base.APPaymentList.Cache);
							throw new PXException(Messages.BACSLloyds.DifferentBatchPaymentDates, fieldName);
						}
					}
				}
			}

			base_PrintPayments(list, filter, paymentMethod);
		}
	}
}
