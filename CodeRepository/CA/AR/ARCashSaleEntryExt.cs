using PX.CCProcessingUtility;
using PX.Data;
using PX.Objects.AR;
using PX.Objects.CC.GraphExtensions;
using PX.Objects.CS;
using PX.Objects.IN;

namespace PX.Objects.Localizations.CA
{
	/// <summary>
	/// Localization extension for ARCashSaleEntry.
	/// </summary>
	public class ARCashSaleEntryExt : PXGraphExtension<ARCashSaleEntryLevel3, ARCashSaleEntry>
	{
		#region IsActive

		/// <summary>
		/// This extension is only available for Canadian Localization.
		/// </summary>
		public static bool IsActive()
		{
			return PXAccess.FeatureInstalled<FeaturesSet.canadianLocalization>();
		}

		#endregion

		/// <summary>
		/// Retrieving L3 Code by UoM name.
		/// </summary>
		/// <param name="uomName">Unit of Measure name.</param>
		/// <returns>Level 3 Code.</returns>
		/// Overrides <seealso cref="ARCashSaleEntryLevel3.GetL3Code(string)"/>
		[PXOverride] // TODO: use full overriding (include base method)
		public string GetL3Code(string uomName)
		{
			return UnitOfMeasure.PK.Find(Base, uomName)?.L3Code ?? UnitOfMeasureL3Codes.DefaultL3Code;
		}
	}
}
