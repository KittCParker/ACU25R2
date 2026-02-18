using PX.Common;
using PX.Data;
using System.Collections;

namespace PX.Objects.CR.GraphExtensions
{
	public abstract class CRDuplicateBAccountIdentifier<TGraph, TMain> : PXGraphExtension<TGraph>
		where TGraph : PXGraph, new()
		where TMain : class, IBqlTable, new()
	{
		[PXCancelButton]
		[PXUIField(DisplayName = ActionsMessages.Cancel, MapEnableRights = PXCacheRights.Select)]
		protected virtual IEnumerable cancel(PXAdapter a)
		{
			foreach (object e in new PXCancel<TMain>(Base, "Cancel").Press(a))
			{
				BAccount acct = PXResult.Unwrap<BAccount>(e);
				if (acct != null)
				{
					if (Base.Caches[typeof(BAccount)].GetStatus(acct) == PXEntryStatus.Inserted)
					{
						string duplicateTypes = "";
						foreach (BAccountItself bAccount in PXSelectReadonly<BAccountItself, Where<BAccountItself.acctCD, Equal<Required<BAccountItself.acctCD>>,
							And<BAccountItself.bAccountID, NotEqual<Required<BAccountItself.bAccountID>>>>>.Select(Base, acct.AcctCD, acct.BAccountID))
							duplicateTypes += bAccount.Type + ", ";
						if (!duplicateTypes.IsNullOrEmpty())
						{
							duplicateTypes = duplicateTypes.Trim(new char[] { ',', ' ' });
							Base.Caches[typeof(BAccount)].RaiseExceptionHandling<BAccount.acctCD>(acct, null, new PXSetPropertyException(EP.Messages.BAccountExists, acct.AcctCD, duplicateTypes));
						}
					}
				}
				yield return e;
			}
		}
	}
}
