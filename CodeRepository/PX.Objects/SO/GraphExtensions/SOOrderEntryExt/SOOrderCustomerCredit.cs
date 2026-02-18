using PX.Common;
using PX.Data;
using PX.Objects.AR;
using System;
using System.Collections;

namespace PX.Objects.SO.GraphExtensions.SOOrderEntryExt
{
	public class SOOrderCustomerCredit : SOOrderCustomerCreditExtension<SOOrderEntry>
	{
		protected override ARSetup GetARSetup()
			=> Base.arsetup.Current;

		/// Overrides <seealso cref="SOOrderEntry.ReleaseFromCreditHold(PXAdapter)"/>
		[PXOverride]
		public IEnumerable ReleaseFromCreditHold(PXAdapter adapter,
			Func<PXAdapter, IEnumerable> base_ReleaseFromCreditHold)
		{
			adapter.Get<SOOrder>().ForEach(order =>
			{
				if (Customer.PK.Find(Base, order.CustomerID)?.Status == CustomerStatus.CreditHold)
					throw new PXException(AR.Messages.CustomerIsOnCreditHold);
			});

			return base_ReleaseFromCreditHold(adapter);
		}
	}
}
