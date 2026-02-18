using PX.Data;
using PX.Objects.CS;

namespace PX.Objects.AR
{
	public sealed class BranchBAccountDunningLetter : PXCacheExtension<BranchMaint.BranchBAccount>
	{
		public static bool IsActive()
		{
			return PXAccess.FeatureInstalled<FeaturesSet.dunningLetter>();
		}

		#region BranchBranchID
		public abstract class branchBranchID : PX.Data.BQL.BqlInt.Field<branchBranchID> { }
		[PXInt]
		public int? BranchBranchID { get; set; }
		#endregion

		#region DunningFeeBranchID
		public abstract class dunningFeeBranchID : PX.Data.BQL.BqlInt.Field<dunningFeeBranchID> { }
		[PXInt]
		public int? DunningFeeBranchID { get; set; }
		#endregion

		#region IsDunningCompanyBranchID
		public abstract class isDunningCompanyBranchID : PX.Data.BQL.BqlBool.Field<isDunningCompanyBranchID> { }
		[PXBool]
		[PXUIField(DisplayName = "Dunning Letter Branch")]
		public bool? IsDunningCompanyBranchID { get; set; }
		#endregion
	}
}
