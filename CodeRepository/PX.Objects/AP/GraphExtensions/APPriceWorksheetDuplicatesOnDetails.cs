using System;
using System.Collections.Generic;
using PX.Objects.Common.GraphExtensions;
using PX.Data;

namespace PX.Objects.AP
{
	// Acuminator disable once PX1016 ExtensionDoesNotDeclareIsActiveMethod extension should be constantly active
	public class APPriceWorksheetDuplicatesOnDetails: ForbidDuplicateDetailsExtension<APPriceWorksheetMaint, APPriceWorksheet, APPriceWorksheetDetail>
	{
		protected override IEnumerable<Type> GetDetailUniqueFields()
		{
			yield return typeof(APPriceWorksheetDetail.refNbr);
			yield return typeof(APPriceWorksheetDetail.vendorID);
			yield return typeof(APPriceWorksheetDetail.inventoryID);
			yield return typeof(APPriceWorksheetDetail.siteID);
			yield return typeof(APPriceWorksheetDetail.subItemID);
			yield return typeof(APPriceWorksheetDetail.uOM);
			yield return typeof(APPriceWorksheetDetail.curyID);
			yield return typeof(APPriceWorksheetDetail.breakQty);
		}

		/// Overrides <seealso cref="APPriceWorksheetMaint.CheckForDuplicateDetails"/>
		[PXOverride]
		public void CheckForDuplicateDetails(
			Action base_CheckForDuplicateDetails)
		{
			base_CheckForDuplicateDetails();

			CheckForDuplicates();
		}

		protected override void RaiseDuplicateError(APPriceWorksheetDetail duplicate)
		{
			DetailsCache.RaiseExceptionHandling<APPriceWorksheetDetail.vendorID>(
					duplicate,
					duplicate.VendorID,
					new PXSetPropertyException(
						Messages.DuplicateVendorPrice,
						PXErrorLevel.RowError,
						typeof(APPriceWorksheetDetail.vendorID).Name));
		}
	}
}
