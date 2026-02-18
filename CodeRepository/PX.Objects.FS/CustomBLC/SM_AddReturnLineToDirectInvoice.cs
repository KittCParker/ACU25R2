using PX.Data;
using PX.Data.BQL;
using PX.Data.BQL.Fluent;
using PX.Objects.AR;
using PX.Objects.CS;
using PX.Objects.FS.DAC;
using PX.Objects.SO;
using PX.Objects.SO.DAC.Projections;
using PX.Objects.SO.GraphExtensions.SOInvoiceEntryExt;
using System;
using System.Collections;
using System.Linq;

namespace PX.Objects.FS
{
	public class SM_AddReturnLineToDirectInvoice : PXGraphExtension<AddReturnLineToDirectInvoice, SOInvoiceEntry>
	{
		public static bool IsActive()
		{
			return PXAccess.FeatureInstalled<FeaturesSet.serviceManagementModule>();
		}

		public override void Initialize()
		{
			base.Initialize();

			Base1.arTranList.WhereAnd<Where<NotExists<
				SelectFrom<ARTran>
				.Where<ARTranForDirectInvoice.tranType.IsEqual<ARTran.tranType>
					.And<ARTranForDirectInvoice.refNbr.IsEqual<ARTran.refNbr>
					.And<Brackets<FSxARTran.appointmentRefNbr.IsNotNull
						.Or<FSxARTran.serviceOrderRefNbr.IsNotNull>
						.Or<FSxARTran.serviceContractRefNbr.IsNotNull>>>>>>>>();
		}

		/// Overrides <seealso cref="AddReturnLineToDirectInvoice.AddARTran(PXAdapter)"/>
		[PXOverride]
		public IEnumerable AddARTran(PXAdapter adapter,
			Func<PXAdapter, IEnumerable> base_AddARTran)
		{
			if (PXAccess.FeatureInstalled<FeaturesSet.advancedSOInvoices>())
			{
				return base_AddARTran(adapter);
			}

			foreach (ARTranForDirectInvoice origTran in Base1.arTranList.Cache.Updated)
			{
				if (origTran.Selected != true) continue;

				var item = IN.InventoryItem.PK.Find(Base, origTran.InventoryID);

				if (item != null && item.StkItem == true)
				{
					throw new PXException(TX.Error.LineWithStockItemCannotBeAddedBecauseAdvancedSOInvoicesFeatureIsDisabled);
				}
			}

			return base_AddARTran(adapter);
		}
	}
}
