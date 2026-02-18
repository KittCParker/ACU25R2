using PX.Data;
using PX.Data.BQL;
using PX.Objects.SO;
using PX.Objects.CS;

namespace PX.Objects.Localizations.CA
{
	/// <summary>
	/// A cache extension for printing of <see cref="SOTaxTran"/>. The extension provides a way to calculate the document total for printing with Canadian tax calculation.
	/// </summary>
	public sealed class SOTaxTranExt : PXCacheExtension<SOTaxTran>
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
		/// The tax total with Canadian tax calculations, which is used for printing.
		/// </summary>
		[PXDecimal(2)]
        [PXFormula(typeof(
            Add<SOTaxTran.curyTaxAmt, SOTaxTran.curyExpenseAmt>))]
        public decimal? CuryTotalTaxAmount
        {
            get;
            set;
        }

        #endregion
    }
}
