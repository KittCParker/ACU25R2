#nullable enable

using PX.Data;
using PX.Data.BQL;
using PX.Objects.AP;
using PX.Objects.CS;

namespace PX.Objects.PM
{
	/// <summary>
	/// An extension that is used to provide data for the table on the Application History tab of the Checks and Payments (AP302000) form.
	/// </summary>
	public sealed class APTranPostBalPMExtension : PXCacheExtension<APTranPostBal>
	{
		public static bool IsActive() => PXAccess.FeatureInstalled<FeaturesSet.projectAccounting>();

		/// <summary>
		/// A project that is displayed in a line of the table on the Application History tab of the Checks and Payments (AP302000) form.
		/// </summary>
		[PXInt]
		[PXUIField(DisplayName = "Project", Enabled = false)]
		[PXSelector(typeof(PMProject.contractID), SubstituteKey = typeof(PMProject.contractCD))]
		public int? PaymentProjectID { get; set; }
		public abstract class paymentProjectID : BqlInt.Field<paymentProjectID> {}
	}
}
