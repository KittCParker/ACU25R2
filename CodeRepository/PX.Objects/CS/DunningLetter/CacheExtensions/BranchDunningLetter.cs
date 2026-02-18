using PX.Data;
using PX.Objects.CS;
using PX.Objects.GL;

namespace PX.Objects.AR
{
	public sealed class BranchDunningLetter : PXCacheExtension<Branch>
	{
		public static bool IsActive()
		{
			return PXAccess.FeatureInstalled<FeaturesSet.dunningLetter>();
		}

		#region DunningCompanyBranchID
		public abstract class dunningCompanyBranchID : PX.Data.BQL.BqlInt.Field<dunningCompanyBranchID> { }
		/// <summary>
		/// Is the Branch is used for Dunning Letter as a source for DL when consolidating by Company
		/// </summary>
		[PXInt]
		public int? DunningCompanyBranchID { get; set; }
		#endregion

		#region IsDunningCompanyBranchID
		public abstract class isDunningCompanyBranchID : PX.Data.BQL.BqlBool.Field<isDunningCompanyBranchID> { }
		/// <summary>
		/// Is the Branch is used for Dunning Letter as a source for DL when consolidating by Company
		/// </summary>
		[PXBool]
		[PXUIField(DisplayName = "Dunning Letter Branch", FieldClass = "DunningLetter")]
		public bool? IsDunningCompanyBranchID { get; set; }
		#endregion

	}
}
