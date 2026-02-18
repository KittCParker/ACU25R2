using PX.Data;

namespace PX.Objects.PR
{
	[PXHidden]
	public partial class PRCalculationEngine : PXGraph<PRCalculationEngine>
	{
		public struct UnionDedBenPackageKey
		{
			public UnionDedBenPackageKey(string unionID, int? deductCodeID, int? laborItemID)
			{
				this.UnionID = unionID;
				this.DeductCodeID = deductCodeID;
				this.LaborItemID = laborItemID;
			}

			public string UnionID;
			public int? DeductCodeID;
			public int? LaborItemID;
		}
	}
}
