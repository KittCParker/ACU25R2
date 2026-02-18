using PX.Data;
using PX.Objects.CS;
using System;

namespace PX.Objects.AP.PaymentProcessor.DAC
{
	/// <summary>
	/// EPEmployee DAC extension for Payment Processor
	/// </summary>
	public sealed class EPEmployeeEPPExt : PXCacheExtension<EP.EPEmployee>
	{
		public static bool IsActive()
		{
			return PXAccess.FeatureInstalled<FeaturesSet.paymentProcessor>();
		}

		public abstract class isEmployeeUpdated : PX.Data.BQL.BqlBool.Field<isEmployeeUpdated> { }

		/// <summary>
		/// Is employee updated
		/// </summary>
		[PXBool()]
		[PXDefault(false, PersistingCheck = PXPersistingCheck.Nothing)]
		public Boolean? IsEmployeeUpdated { get; set; }
	}
}
