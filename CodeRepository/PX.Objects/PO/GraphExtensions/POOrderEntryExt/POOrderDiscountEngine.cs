using PX.Data;
using PX.Objects.Common.Discount;
using PX.Objects.CS;
using System;
using static PX.Objects.Common.Discount.DiscountEngine;

namespace PX.Objects.PO.GraphExtension.POOrderEntryExt
{
	public class POOrderDiscountEngine : PXGraphExtension<DiscountEngine<POLine, POOrderDiscountDetail>>
	{
		public static bool IsActive()
		{
			return !PXAccess.FeatureInstalled<FeaturesSet.vendorDiscounts>();
		}

		#region Overrides

		/// Overrides <seealso cref="DiscountEngine{TLine, TDiscountDetail}.CalculateDocumentDiscountRate(PXCache, PXSelectBase{TLine}, TLine, PXSelectBase{TDiscountDetail}, DiscountCalculationOptions, bool)"/>
		[PXOverride]
		public void CalculateDocumentDiscountRate(
			PXCache cache,
			PXSelectBase<POLine> documentDetails,
			POLine currentLine,
			PXSelectBase<POOrderDiscountDetail> discountDetails,
			DiscountCalculationOptions discountCalculationOptions,
			bool forceFormulaCalculation,
			Action<PXCache, PXSelectBase<POLine>, POLine, PXSelectBase<POOrderDiscountDetail>, DiscountCalculationOptions, bool> base_CalculateDocumentDiscountRate)
		{
			if (Base.IsDocumentDiscountRateCalculationNeeded(cache, currentLine, discountDetails))
			{
				base_CalculateDocumentDiscountRate(cache, documentDetails, currentLine, discountDetails, discountCalculationOptions, forceFormulaCalculation);
			}
		}

		#endregion
	}
}
