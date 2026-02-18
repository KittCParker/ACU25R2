using PX.Data;
using PX.Objects.IN.DAC;

namespace PX.Objects.IN.Attributes
{
	public class DBRankAttribute : PXDBIntAttribute
	{
		protected override void PrepareCommandImpl(string dbFieldName, PXCommandPreparingEventArgs e)
		{
			base.PrepareCommandImpl(dbFieldName, e);

			e.Expr = new Data.SQLTree.Column(nameof(InventorySearchIndex.Rank));
			e.ExcludeFromInsertUpdate();
		}
	}
}
