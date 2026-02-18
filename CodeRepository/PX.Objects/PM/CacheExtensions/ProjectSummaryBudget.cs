using PX.Common;
using PX.Data;
using PX.Objects.CM.Extensions;

namespace PX.Objects.PM
{
	public sealed class ProjectSummaryBudget : PXCacheExtension<PMBudget>
	{
		public static bool IsActive()
		{
			return PXContext.GetScreenID()?.Replace(".", string.Empty) == "PMGI0025";
		}

		public abstract class restrictedCoAmount : PX.Data.BQL.BqlDecimal.Field<restrictedCoAmount> { }

		#region RestrictedCoAmount
		[PXBaseCury]
		[PXUIField(DisplayName = "Budgeted CO Amount", Enabled = false, FieldClass = PMChangeOrder.FieldClass)]
		[PXDBCalced(typeof(Switch<Case<Where<PMBudget.type, Equal<GL.AccountType.income>>, PMBudget.changeOrderAmount>, Zero>), typeof(decimal))]
		public decimal? RestrictedCoAmount
		{
			get;
			set;
		}
		#endregion
	}
}
