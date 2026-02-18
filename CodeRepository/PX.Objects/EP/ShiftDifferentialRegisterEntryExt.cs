using PX.Data;
using PX.Objects.CS;
using PX.Objects.PM;
using System;

namespace PX.Objects.EP
{
	public class ShiftDifferentialRegisterEntryExt : PXGraphExtension<RegisterEntry>
	{
		public static bool IsActive()
		{
			return PXAccess.FeatureInstalled<FeaturesSet.shiftDifferential>();
		}

		/// Overrides <seealso cref="RegisterEntry.CreateTransaction(RegisterEntry.CreatePMTran)"/>
		[PXOverride]
		public PMTran CreateTransaction(RegisterEntry.CreatePMTran createPMTran,
			Func<RegisterEntry.CreatePMTran, PMTran> base_CreateTransaction)
		{
			PMTran tran = base_CreateTransaction(createPMTran);
			Base.Transactions.Cache.SetValue<ShiftDifferentialPMTranExt.shiftID>(tran, createPMTran.TimeActivity.ShiftID);
			return Base.Transactions.Update(tran);
		}
	}
}
