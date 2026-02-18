using System.Collections.Generic;
using PX.Objects.AP;

namespace PX.Objects.CA
{
	public static class AddendaAliases
	{
		public static readonly Dictionary<string, string> Direct =
			new Dictionary<string, string> {
				{ nameof(APPayment), ACHPlugInBase.Messages.Payment },
				{ nameof(APAdjust), ACHPlugInBase.Messages.Adjustment },
				{ nameof(APInvoice), ACHPlugInBase.Messages.Bill },
				{ nameof(CashAccountPaymentMethodDetail), ACHPlugInBase.Messages.RemittanceSettings },
				{ nameof(VendorPaymentMethodDetail), ACHPlugInBase.Messages.APSettings },
			};

		public static readonly Dictionary<string, string> Reverse =
			new Dictionary<string, string> {
				{ ACHPlugInBase.Messages.Payment, nameof(APPayment) },
				{ ACHPlugInBase.Messages.Adjustment, nameof(APAdjust) },
				{ ACHPlugInBase.Messages.Bill, nameof(APInvoice) },
				{ ACHPlugInBase.Messages.RemittanceSettings, nameof(CashAccountPaymentMethodDetail) },
				{ ACHPlugInBase.Messages.APSettings, nameof(VendorPaymentMethodDetail) },
			};
	}
}
