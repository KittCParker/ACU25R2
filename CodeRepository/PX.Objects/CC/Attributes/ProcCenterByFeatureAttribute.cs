using PX.Data;
using PX.Objects.AR.CCPaymentProcessing.Helpers;
using PX.Objects.CA;
using System;
using System.Collections;

namespace PX.Objects.CC
{
	/// <summary>
	/// Retrive list of Processing Centers by Feature
	/// </summary>
	public class ProcCenterByFeatureAttribute : PXCustomSelectorAttribute
	{
		AR.CCPaymentProcessing.Common.CCProcessingFeature[] _featureList;

		public ProcCenterByFeatureAttribute(Type type, AR.CCPaymentProcessing.Common.CCProcessingFeature[] featureList) : base(type)
		{
			_featureList = featureList;
		}

		protected virtual IEnumerable GetRecords()
		{
			foreach (CCProcessingCenter processingCenter in PXSelect<CCProcessingCenter>.Select(_Graph))
			{
				foreach (AR.CCPaymentProcessing.Common.CCProcessingFeature feature in _featureList)
				{
					if (CCProcessingFeatureHelper.IsFeatureSupported(processingCenter, feature))
					{
						yield return processingCenter;
					}
				}
			}
		}
	}
}
