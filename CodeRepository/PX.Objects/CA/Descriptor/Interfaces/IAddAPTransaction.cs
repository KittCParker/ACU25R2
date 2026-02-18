using PX.Objects.AP;
using PX.Objects.CM;
using System.Collections.Generic;

namespace PX.Objects.CA
{
	public interface IAddAPTransaction
	{
		APPayment InitializeAPPayment(APPaymentEntry graph, ICADocSource parameters, CurrencyInfo aCuryInfo, IList<ICADocAdjust> aAdjustments, bool aOnHold);
		void InitializeCurrencyInfo(APPaymentEntry graph, ICADocSource parameters, CurrencyInfo aCuryInfo, APPayment doc);
		APAdjust InitializeAPAdjustment(APPaymentEntry graph, ICADocAdjust adjustment);
	}
}
