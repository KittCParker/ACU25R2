using PX.Data;
using PX.Objects.IN.DAC;
using PX.Objects.IN.GraphExtensions;

namespace PX.Objects.IN.Attributes
{
	public class DBRankTopAttribute : PXDBIntAttribute
	{
		protected override void PrepareCommandImpl(string dbFieldName, PXCommandPreparingEventArgs e)
		{
			base.PrepareCommandImpl(dbFieldName, e);

			if (!InventoryFullTextSearchSelectScope.IsActive)
				e.Expr = new Data.SQLTree.SQLConst(null);

			e.ExcludeFromInsertUpdate();
		}
	}

}
