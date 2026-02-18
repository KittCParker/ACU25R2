using PX.Data;
using PX.Objects.CS;
using PX.Objects.AR;

namespace PX.Objects.CC.GraphExtensions
{ 
	public class CustomerClassMaintPayLink : PXGraphExtension<CustomerClassMaint>
	{
		public static bool IsActive()
		{
			return PXAccess.FeatureInstalled<FeaturesSet.acumaticaPayments>();
		}

		protected virtual void _(Events.RowSelected<CustomerClass> e)
		{
			var row = e.Row;
			var cache = e.Cache;
			if (row == null) return;

			var custClassExt = cache.GetExtension<CustomerClassPayLink>(row);
			var disableSync = custClassExt.DisablePayLink.GetValueOrDefault();

			PXUIFieldAttribute.SetEnabled<CustomerClassPayLink.allowOverrideDeliveryMethod>(cache, row, !disableSync);
			PXUIFieldAttribute.SetEnabled<CustomerClassPayLink.deliveryMethod>(cache, row, !disableSync);
			PXUIFieldAttribute.SetEnabled<CustomerClassPayLink.payLinkPaymentMethod>(cache, row, !disableSync);
		}
	}
}
