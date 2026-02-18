using PX.Data;
using PX.Objects.CS;
using PX.SM;
using System;

namespace PX.Objects.AP.PaymentProcessor.DAC
{
	/// <summary>
	/// Users DAC extension for Payment Processor
	/// </summary>
	public sealed class UsersEPPExt : PXCacheExtension<Users>
	{
		public static bool IsActive()
		{
			return true;
		}

		public abstract class isUserUpdated : PX.Data.BQL.BqlBool.Field<isUserUpdated> { }

		/// <summary>
		/// Is user updated
		/// </summary>
		[PXBool()]
		[PXDefault(false, PersistingCheck = PXPersistingCheck.Nothing)]
		public Boolean? IsUserUpdated { get; set; }

		public abstract class isUserDisable : PX.Data.BQL.BqlBool.Field<isUserDisable> { }

		/// <summary>
		/// Is user disabled
		/// </summary>
		[PXBool()]
		[PXDefault(false, PersistingCheck = PXPersistingCheck.Nothing)]
		public Boolean? IsUserDisable { get; set; }
	}
}
