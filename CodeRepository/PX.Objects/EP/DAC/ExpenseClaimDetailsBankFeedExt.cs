using PX.Data;
using PX.Objects.CS;

namespace PX.Objects.EP.DAC
{
	public sealed class ExpenseClaimDetailsBankFeedExt : PXCacheExtension<EPExpenseClaimDetails>
	{
		public static bool IsActive()
		{
			return PXAccess.FeatureInstalled<FeaturesSet.bankFeedIntegration>();
		}

		#region Category
		public abstract class category : PX.Data.BQL.BqlString.Field<category> { }
		[PXDBString(100, IsUnicode = true)]
		[PXUIField(DisplayName = "Category")]
		public string Category { get; set; }
		#endregion

		#region BankTranStatus
		public abstract class bankTranStatus : PX.Data.BQL.BqlString.Field<bankTranStatus> { }
		[PXDBString]
		[EPBankTranStatus.List]
		[PXUIField(DisplayName = "Bank Transaction Status", Enabled = false)]
		public string BankTranStatus { get; set; }
		#endregion
	}
}
