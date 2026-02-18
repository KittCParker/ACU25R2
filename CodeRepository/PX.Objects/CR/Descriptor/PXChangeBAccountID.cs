using PX.Api;
using PX.Common;
using PX.Data;
using System;

namespace PX.Objects.CR
{
	public class PXChangeBAccountID<Table, Field> : PXChangeID<Table, Field>
	where Table : class, IBqlTable, new()
	where Field : class, IBqlField
	{
		protected new string DuplicatedKeyMessage = EP.Messages.BAccountExists;
		public PXChangeBAccountID(PXGraph graph, string name) : base(graph, name)
		{
		}

		public PXChangeBAccountID(PXGraph graph, Delegate handler) : base(graph, handler)
		{
		}

		protected override void FieldVerifying(PXCache sender, PXFieldVerifyingEventArgs e)
		{
			string duplicateTypes = "";
			var acctCD = e.NewValue.ToString().Trim();
			BAccount bAcc = BAccount.UK.Find(sender.Graph, acctCD);
			if (bAcc is not null)
			{
				string type;
				BAccountType.BAccountTypes.TryGetValue(bAcc.Type, out type);
				duplicateTypes += type + ", ";

				if (!duplicateTypes.IsNullOrEmpty())
				{
					if (bAcc.IsBranch is true && bAcc.Type is not BAccountType.BranchType)
					{
						duplicateTypes += Messages.BranchType;
					}
					duplicateTypes = duplicateTypes.Replace(" &", ",");
					duplicateTypes = duplicateTypes.Trim(new char[] { ',', ' ' });

					// Acuminator disable once PX1050 HardcodedStringInLocalizationMethod [throwing the already localized message]
					// Acuminator disable once PX1051 NonLocalizableString [throwing the already localized message]
					throw new PXSetPropertyException(DuplicatedKeyMessage, acctCD, duplicateTypes);
				}
			}
			object val = e.NewValue;
			sender.Graph.Caches[typeof(Table)].RaiseFieldVerifying<Field>(null, ref val);
			e.NewValue = val;
			PXUIFieldAttribute.SetError<ChangeIDParam.cD>(sender, e.Row, null);
		}
	}
}
