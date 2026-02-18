using PX.Data;
using PX.Data.SQLTree;
using System;

namespace PX.Objects.AM.Attributes
{
	public class OperationIDSelectorAttribute : PXSelectorAttribute
	{
		private readonly Type[] _additionalPKFields;

		public OperationIDSelectorAttribute(Type type, Type[] additionalPKFields) : base(type)
		{
			_additionalPKFields = additionalPKFields;
		}

		public override void SubstituteKeyCommandPreparing(PXCache sender, PXCommandPreparingEventArgs e)
		{
			base.SubstituteKeyCommandPreparing(sender, e);
			var subQuery = (SubQuery)e.Expr;
			if (subQuery != null)
			{
				var query = subQuery.Query();
				for (int i = 0; _additionalPKFields.Length > i; i++)
				{
					var lftExpr = Column.SQLColumn(_additionalPKFields[i]);
					lftExpr.Table().Alias = _Type.Name + "Ext";
					query.AndWhere(SQLExpression.EQ(lftExpr, Column.SQLColumn(sender.GetBqlField(lftExpr.Name))));
				}
				e.Expr = new SubQuery(query);
			}
		}
	}
}
