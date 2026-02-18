using PX.Data.BQL.Fluent;
using PX.Data;
using PX.Objects.CS;
using PX.Objects.IN;
using PX.Objects.GL;
using System.Collections.Generic;

namespace PX.Objects.Common.GraphExtensions.Abstract
{
	public abstract class WarnIfNonZeroCostLayerExists<TField, TGraph> : PreventEditOf<TField>.On<TGraph>
		where TField : class, IBqlField
		where TGraph : PXGraph
	{
		protected virtual bool FilterBySiteID => false;

		protected override void OnPreventEdit(GetEditPreventingReasonArgs e)
		{
			if (e.Row == null) e.Cancel = true;
		}

		protected override string GetEditPreventingReasonImpl(GetEditPreventingReasonArgs e)
		{
			if (e.Cancel) return null;

			if (!AccountIDChanged(e, out var originalAccountID, out var newAccountID)) return null;

			var inventoryID = (int?)e.Cache.GetValue(e.Row, nameof(INCostStatus.inventoryID));
			var parameters = new List<object>() { inventoryID, originalAccountID };
			BqlCommand query = new
				SelectFrom<INCostStatus>.
					Where<INCostStatus.inventoryID.IsEqual<INCostStatus.inventoryID.AsOptional>.
						And<INCostStatus.qtyOnHand.IsNotEqual<decimal0>>.
						And<INCostStatus.accountID.IsEqual<INCostStatus.accountID.AsOptional>>>();
			if (FilterBySiteID)
			{
				var siteID = (int?)e.Cache.GetValue(e.Row, nameof(INCostStatus.siteID));
				query = query.WhereAnd<Where<INCostStatus.siteID.IsEqual<INCostStatus.siteID.AsOptional>>>();
				parameters.Add(siteID);
			}

			INCostStatus nonZeroCostStatus = query
					.SelectSingleReadonly<INCostStatus>(e.Graph, parameters.ToArray());

			if (nonZeroCostStatus == null) return null;

			ShowError(e, originalAccountID, newAccountID, inventoryID);
			return null;
		}



		protected virtual bool AccountIDChanged(GetEditPreventingReasonArgs e, out int? originalAccountID, out int? newAccountID)
		{
			originalAccountID = (int?)e.Cache.GetValueOriginal<TField>(e.Row);
			newAccountID = (int?)e.NewValue;
			return originalAccountID != newAccountID;
		}

		protected void ShowError(GetEditPreventingReasonArgs e, int? originalAccountID, int? newAccountID, int? inventoryID)
		{
			var account = Account.PK.Find(e.Graph, originalAccountID);
			var item = InventoryItem.PK.Find(e.Graph, inventoryID);
			e.Cache.RaiseExceptionHandling<TField>(e.Row, newAccountID,
								new PXSetPropertyException((IBqlTable) e.Row, IN.Messages.NonZeroBalanceOnTheInventoryAccount, PXErrorLevel.Warning, account.AccountCD, item.InventoryCD));
		}
	}
}
