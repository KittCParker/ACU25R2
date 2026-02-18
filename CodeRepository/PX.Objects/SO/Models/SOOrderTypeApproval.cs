using PX.Data;
using System.Collections.Generic;
using System.Linq;

namespace PX.Objects.SO
{
	public class SOOrderTypeApproval : IPrefetchable
	{
		public static string[] GetOrderTypes() => PXDatabase.GetSlot<SOOrderTypeApproval>(nameof(SOOrderTypeApproval), typeof(SOSetupApproval))._orderTypes;

		private string[] _orderTypes;

		void IPrefetchable.Prefetch()
		{
			var orderTypes = new HashSet<string>();
			foreach (PXDataRecord rec in PXDatabase.SelectMulti(typeof(SOSetupApproval),
					new PXDataField<SOSetupApproval.orderType>(),
					new PXDataFieldValue<SOSetupApproval.isActive>(true)))
			{
				var orderType = rec.GetString(0);
				if (!string.IsNullOrEmpty(orderType))
					orderTypes.Add(orderType);
			}
			_orderTypes = orderTypes.ToArray();
		}
	}
}
