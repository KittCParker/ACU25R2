using PX.Data;
using PX.Objects.AP;
using PX.Objects.CS;
using PX.Objects.IN;
using PX.Objects.PO.GraphExtensions.APReleaseProcessExt;
using System;
using System.Collections.Generic;

namespace PX.Objects.PM.GraphExtensions
{
	public class TaxExpenseAllocationExt : PXGraphExtension<PX.Objects.PO.GraphExtensions.APReleaseProcessExt.TaxExpenseAllocationExt, UpdatePOOnRelease, APReleaseProcess.MultiCurrency, APReleaseProcess> // TODO: no need to bring the whole extension chain of the TaxExpenseAllocationExt class here, the class itself and APReleaseProcess is enough
	{
		public static bool IsActive()
		{
			return PXAccess.FeatureInstalled<FeaturesSet.projectAccounting>();
		}

		/// Overrides <seealso cref="PO.GraphExtensions.APReleaseProcessExt.TaxExpenseAllocationExt.CalculateTaxExpenseAllocation(APRegister, List{INRegister})"/>
		[PXOverride]
		public void CalculateTaxExpenseAllocation(APRegister apdoc, List<INRegister> inDocs,
			Action<APRegister, List<INRegister>> base_CalculateTaxExpenseAllocation)
		{
			using (new SkipDefaultingFromLocationScope())
			{
				base_CalculateTaxExpenseAllocation(apdoc, inDocs);
			}
		}
	}
}
