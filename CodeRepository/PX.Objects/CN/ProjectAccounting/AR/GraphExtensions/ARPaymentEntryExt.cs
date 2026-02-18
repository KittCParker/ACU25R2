using PX.Data;
using PX.Objects.AR;
using PX.Objects.CS;
using PX.Objects.PM;
using System;
using System.Collections;

namespace PX.Objects.CN.ProjectAccounting.AR.GraphExtensions
{
	public class ARPaymentEntryExt : PXGraphExtension<ARPaymentEntry>
	{
		public static bool IsActive()
		{
			return PXAccess.FeatureInstalled<FeaturesSet.construction>();
		}

		protected virtual void ARAdjust_RowPersisting(PXCache sender, PXRowPersistingEventArgs e)
		{
			ARAdjust adjustment = (ARAdjust)e.Row;

			PMProforma proforma = PXSelect<PMProforma, Where<PMProforma.aRInvoiceDocType, Equal<Required<ARAdjust.adjdDocType>>,
				And<PMProforma.aRInvoiceRefNbr, Equal<Required<ARAdjust.adjdRefNbr>>>>>.Select(Base, adjustment.AdjdDocType, adjustment.AdjdRefNbr);

			if (proforma != null && proforma.Corrected == true && proforma.Status != ProformaStatus.Closed)
			{
				if (Base.Document.Current.DocType == ARDocType.CreditMemo)
				{
					sender.RaiseExceptionHandling<ARAdjust.adjdRefNbr>(adjustment, adjustment.AdjdRefNbr, new PXSetPropertyException(PX.Objects.PM.Messages.CannotReverseInvoice, adjustment.AdjdRefNbr, proforma.RefNbr));
				}
			}
		}
			
	}
}
