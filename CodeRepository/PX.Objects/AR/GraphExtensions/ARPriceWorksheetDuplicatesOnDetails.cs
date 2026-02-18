using PX.Data;
using PX.Objects.Common.GraphExtensions;
using System;
using System.Collections.Generic;

namespace PX.Objects.AR
{
	// Acuminator disable once PX1016 ExtensionDoesNotDeclareIsActiveMethod extension should be constantly active
	public class ARPriceWorksheetDuplicatesOnDetails : ForbidDuplicateDetailsExtension<ARPriceWorksheetMaint, ARPriceWorksheet, ARPriceWorksheetDetail>
	{
		protected override IEnumerable<Type> GetDetailUniqueFields()
		{
			yield return typeof(ARPriceWorksheetDetail.refNbr);
			yield return typeof(ARPriceWorksheetDetail.priceType);
			yield return typeof(ARPriceWorksheetDetail.customerID);
			yield return typeof(ARPriceWorksheetDetail.custPriceClassID);
			yield return typeof(ARPriceWorksheetDetail.inventoryID);
			yield return typeof(ARPriceWorksheetDetail.siteID);
			yield return typeof(ARPriceWorksheetDetail.subItemID);
			yield return typeof(ARPriceWorksheetDetail.uOM);
			yield return typeof(ARPriceWorksheetDetail.curyID);
			yield return typeof(ARPriceWorksheetDetail.breakQty);
		}

		protected override ARPriceWorksheetDetail[] LoadDetails(ARPriceWorksheet document)
		{
			ARPriceWorksheetDetail[] arPriceWorksheetDetailArray = base.LoadDetails(document);
			Array.ForEach(arPriceWorksheetDetailArray, item => item.PriceType = item.PriceType.ToUpper());
			return arPriceWorksheetDetailArray;
		}

		/// Overrides <seealso cref="ARPriceWorksheetMaint.CheckForDuplicateDetails"/>
		[PXOverride]
		public void CheckForDuplicateDetails(
			Action base_CheckForDuplicateDetails)
		{
			base_CheckForDuplicateDetails();

			CheckForDuplicates();
		}

		protected override void RaiseDuplicateError(ARPriceWorksheetDetail duplicate)
		{
			DetailsCache.RaiseExceptionHandling<ARPriceWorksheetDetail.priceCode>(
				duplicate,
				duplicate.PriceCode,
				new PXSetPropertyException(
					Messages.DuplicateSalesPriceWS,
					PXErrorLevel.RowError,
					typeof(ARPriceWorksheetDetail.priceCode).Name));
		}
	}
}
