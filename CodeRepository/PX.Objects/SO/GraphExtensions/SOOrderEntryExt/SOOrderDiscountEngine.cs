using System;
using PX.Data;
using PX.Objects.Common.Discount;
using PX.Objects.Common.Discount.Mappers;
using PX.Objects.CS;
using static PX.Objects.Common.Discount.DiscountEngine;

namespace PX.Objects.SO.GraphExtensions.SOOrderEntryExt
{
	public class SOOrderDiscountEngine : PXGraphExtension<DiscountEngine<SOLine, SOOrderDiscountDetail>>
	{
		public static bool IsActive()
		{
			return PXAccess.FeatureInstalled<FeaturesSet.distributionModule>();
		}

		#region Overrides

		/// Overrides <seealso cref="DiscountEngine{TLine, TDiscountDetail}.CalculateDocumentDiscountRate(PXCache, PXSelectBase{TLine}, TLine, PXSelectBase{TDiscountDetail}, DiscountCalculationOptions, bool)"/>
		[PXOverride]
		public void CalculateDocumentDiscountRate(
			PXCache cache,
			PXSelectBase<SOLine> documentDetails,
			SOLine currentLine,
			PXSelectBase<SOOrderDiscountDetail> discountDetails,
			DiscountCalculationOptions discountCalculationOptions,
			bool forceFormulaCalculation,
			Action<PXCache, PXSelectBase<SOLine>, SOLine, PXSelectBase<SOOrderDiscountDetail>, DiscountCalculationOptions, bool> base_CalculateDocumentDiscountRate)
		{
			if (PXAccess.FeatureInstalled<FeaturesSet.customerDiscounts>()
				|| Base.IsDocumentDiscountRateCalculationNeeded(cache, currentLine, discountDetails))
			{
				base_CalculateDocumentDiscountRate(cache, documentDetails, currentLine, discountDetails, discountCalculationOptions, forceFormulaCalculation);
			}
		}

		/// Overrides <seealso cref="DiscountEngine{SOLine, SOOrderDiscountDetail}.UpdateDocumentDiscountRate(AmountLineFields, decimal?)"/>
		[PXOverride]
		public bool UpdateDocumentDiscountRate(AmountLineFields aLine, decimal? discountRate,
			Func<AmountLineFields, decimal?, bool> base_UpdateDocumentDiscountRate)
		{
			var updated = base_UpdateDocumentDiscountRate(aLine, discountRate);

			if(updated && aLine.Cache.Current != aLine.MappedLine)
			{
				var marginImpl = aLine.Cache.Graph.FindImplementation<Margin>();
				if (marginImpl != null)
					marginImpl.RequestRefreshLines();
			}
			return updated;
		}

		/// Overrides <seealso cref="DiscountEngine{SOLine, SOOrderDiscountDetail}.UpdateGroupDiscountRate(AmountLineFields, decimal?)"/>
		[PXOverride]
		public bool UpdateGroupDiscountRate(AmountLineFields aLine, decimal? discountRate,
			Func<AmountLineFields, decimal?, bool> base_UpdateGroupDiscountRate)
		{
			var updated = base_UpdateGroupDiscountRate(aLine, discountRate);

			if (updated && aLine.Cache.Current != aLine.MappedLine)
			{
				var marginImpl = aLine.Cache.Graph.FindImplementation<Margin>();
				if (marginImpl != null)
					marginImpl.RequestRefreshLines();
			}
			return updated;
		}

		#endregion
	}
}
