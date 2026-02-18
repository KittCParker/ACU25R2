using PX.Data;
using PX.Data.SQLTree;

namespace PX.Objects.CR
{
	public class PXDBCustomImageAttribute : PXDBImageAttribute
	{
		public override void CommandPreparing(PXCache sender, PXCommandPreparingEventArgs e)
		{
			base.CommandPreparing(sender, e);

			if (((e.Operation & PXDBOperation.Command) == PXDBOperation.Insert) ||
				((e.Operation & PXDBOperation.Command) == PXDBOperation.Update) ||
				((e.Operation & PXDBOperation.Command) == PXDBOperation.Delete))
			{
				e.ExcludeFromInsertUpdate();
				e.Expr = null;
			}
			else
			{
				e.Expr = SQLExpression.Null();
			}
		}
	}
}
