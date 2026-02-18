using PX.Data;
using PX.Objects.AR;
using System;

namespace PX.Objects.CC.Common
{
	[Obsolete(Objects.Common.Messages.ClassIsObsolete)]
	public sealed class UnappliedBalanceWarningDisplay : IPXCustomInfo
	{
		private readonly decimal? _appliedAmount;
		private readonly string _docType;
		private readonly string _docNbr;
		private readonly decimal? _curyDocBal;
		private readonly string _paymentCurrency;
		private readonly string _docCurrency;

		/// <summary>
		/// Warning in case of unpaid document balance is less than amount to be applied
		/// </summary>
		/// <param name="appliedAmount">Amount to be applied</param>
		/// <param name="docType">Type of document (key)</param>
		/// <param name="docNbr">Number of document (key)</param>
		/// <param name="unpaidBalance">Amount of unpaid balance</param>
		/// <param name="paymentCurrency">Currency of payment</param>
		/// <param name="docCurrency">Currency of document</param>
		public UnappliedBalanceWarningDisplay(decimal? appliedAmount, string docType, string docNbr, decimal? unpaidBalance, string paymentCurrency, string docCurrency)
		{
			_appliedAmount = appliedAmount;
			_docType = docType;
			_docNbr = docNbr;
			_curyDocBal = unpaidBalance;
			_paymentCurrency = paymentCurrency;
			_docCurrency = docCurrency;
		}
		public void Complete(PXLongRunStatus status, PXGraph graph)
		{
			if (status == PXLongRunStatus.Completed && graph is ARPaymentEntry)
			{
				((ARPaymentEntry)graph).RowSelected.AddHandler<ARPayment>((sender, e) =>
				{
					ARPayment payment = e.Row as ARPayment;
					if (payment != null)
					{
						sender.RaiseExceptionHandling<ARPayment.curyUnappliedBal>(payment, payment.CuryUnappliedBal,
							new PXSetPropertyException(AR.Messages.UnableToApplyDelta, PXErrorLevel.Warning, _appliedAmount, _docType, _docNbr, _curyDocBal, _paymentCurrency, _docCurrency));
					}
				});
			}
		}
	}
}
