using PX.Data;
using PX.Objects.IN.GraphExtensions;
using System;

namespace PX.Objects.IN.Attributes
{
	public class DBCombinedSearchStringAttribute : PXDBCalcedAttribute
	{
		public DBCombinedSearchStringAttribute(Type operand) : base(operand, typeof(string)) { }

		public override void CommandPreparing(PXCache sender, PXCommandPreparingEventArgs e)
		{
			base.CommandPreparing(sender, e);

			if (!InventoryFullTextSearchSelectScope.IsActive)
				e.Expr = new Data.SQLTree.SQLConst(null);

			e.ExcludeFromInsertUpdate();
		}
	}
}
