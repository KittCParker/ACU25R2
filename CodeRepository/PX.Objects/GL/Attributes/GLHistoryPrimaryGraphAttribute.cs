using System;
using System.Collections.Generic;
using PX.Data;

namespace PX.Objects.GL
{
	public class GLHistoryPrimaryGraphAttribute : PXPrimaryGraphAttribute
	{
		private static readonly Type[] _possibleGraphTypes = { typeof(AccountByPeriodEnq), typeof(GLBudgetEntry) };

		public GLHistoryPrimaryGraphAttribute()
			: base(typeof(AccountByPeriodEnq))
		{
			Filter = typeof(AccountByPeriodFilter);
		}

		public override Type GetGraphType(PXCache cache, ref object row, bool checkRights, Type preferedType)
		{
			int? ledgerID = (int?)cache.GetValue<GLHistoryByPeriod.ledgerID>(row);

			if (ledgerID != null)
			{
				Ledger ledger = Ledger.PK.Find(cache.Graph, ledgerID);					
				if (ledger?.BalanceType == LedgerBalanceType.Budget)
				{
					Filter = typeof(BudgetFilter);
					return typeof(GLBudgetEntry);
				}
			}			
			return base.GetGraphType(cache, ref row, checkRights, preferedType);
		}

		public override IEnumerable<Type> GetAllGraphTypes() => _possibleGraphTypes;
	}
}
