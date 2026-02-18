using PX.Data;
using PX.Data.BQL;
using PX.Objects.AR;
using PX.Objects.CS;

namespace PX.Objects.Localizations.CA
{
	/// <summary>
	/// A cache extension for printing of <see cref="ARTaxTran"/>. The extension provides a way to calculate the document total for printing with Canadian tax calculation.
	/// </summary>
	public sealed class ARTaxTranExt : PXCacheExtension<ARTaxTran>
    {
        #region IsActive

        public static bool IsActive()
        {
            return PXAccess.FeatureInstalled<FeaturesSet.canadianLocalization>();
        }

        #endregion

        #region CuryTotalTaxAmount

        public abstract class curyTotalTaxAmount : BqlDecimal.Field<curyTotalTaxAmount>
        {
        }

		/// <summary>
		/// The tax total for printing that is calculated with Canadian taxes.
		/// </summary>
		[PXDecimal(2)]
        [PXFormula(typeof(
            Add<ARTaxTran.curyTaxAmt, ARTaxTran.curyExpenseAmt>))]
        public decimal? CuryTotalTaxAmount
        {
            get;
            set;
        }

        #endregion

    }
}
