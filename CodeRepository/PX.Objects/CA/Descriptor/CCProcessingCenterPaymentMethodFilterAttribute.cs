using PX.Data;
using PX.Objects.AR.CCPaymentProcessing.Common;
using PX.Objects.AR.CCPaymentProcessing.Helpers;
using System;
using System.Collections;

namespace PX.Objects.CA.Descriptor
{
	class CCProcessingCenterPaymentMethodFilterAttribute : PXCustomSelectorAttribute
	{
		Type search;
		public CCProcessingCenterPaymentMethodFilterAttribute(Type type) : base(typeof(CCProcessingCenter.processingCenterID), typeof(CCProcessingCenter.processingCenterID))
		{
			search = type;
		}

		public IEnumerable GetRecords()
		{
			var paymentMethod = ((PaymentMethod)_Graph.Caches<PaymentMethod>().Current).PaymentType;
			BqlCommand command = BqlCommand.CreateInstance(search);
			PXView view = new PXView(_Graph, false, command);

			foreach (var procCenterObj in view.SelectMulti())
			{
				var procCenter = PXResult.Unwrap<CCProcessingCenter>(procCenterObj);
				if (paymentMethod != PaymentMethodType.EFT)
				{
					yield return procCenter;
				}
				else if (CCProcessingFeatureHelper.IsFeatureSupported(procCenter, CCProcessingFeature.EFTSupport, false))
				{ 
					yield return procCenter;
				}
			}
		}
	}
}
