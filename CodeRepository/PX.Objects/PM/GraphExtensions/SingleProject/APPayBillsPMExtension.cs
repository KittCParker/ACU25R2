#nullable enable

using System;
using System.Collections;
using System.Linq;

using PX.Data;
using PX.Objects.AP;
using PX.Objects.CS;

namespace PX.Objects.PM
{
	public class APPayBillsPMExtension : PXGraphExtension<APPayBills>
	{
		public static bool IsActive() => PXAccess.FeatureInstalled<FeaturesSet.projectAccounting>();

		/// Overrides <seealso cref="APPayBills.apdocumentlist"/>
		[PXOverride]
		public IEnumerable apdocumentlist(
			Func<IEnumerable> base_apdocumentlist)
		{
			foreach (var row in base_apdocumentlist())
			{
				var invoice = PXResult.Unwrap<APInvoice>(row);
				var transaction = PXResult.Unwrap<APTran>(row);

				if (invoice != null && transaction != null)
				{
					var paymentProjectID = transaction.ProjectID;

					if (invoice.PaymentsByLinesAllowed != true)
					{
						paymentProjectID = invoice.HasMultipleProjects == true
							? null
							: invoice.ProjectID;
					}

					var adjust = PXResult.Unwrap<APAdjust>(row);
					Base.APDocumentList.Cache.SetValue<APAdjustPMExtension.paymentProjectID>(adjust, paymentProjectID);
				}

				yield return row;
			}
		}

		protected virtual void _(Events.RowInserting<APAdjust> e)
		{
			var adjust = e.Row;
			if (adjust?.AdjdLineNbr != 0)
				return;

			var invoice = APInvoice.PK.Find(Base, adjust.AdjdDocType, adjust.AdjdRefNbr);
			if (invoice?.PaymentsByLinesAllowed != false)
				return;

			Base.APDocumentList.Cache.SetValue<APAdjustPMExtension.paymentProjectID>(adjust,
				invoice.HasMultipleProjects == true ? null : invoice.ProjectID);
		}

		protected virtual void _(Events.FieldUpdated<APAdjust, APAdjust.adjdLineNbr> e)
		{
			var adjust = e.Row;
			if (!(adjust?.AdjdLineNbr > 0))
				return;

			var transaction = PXSelectorAttribute.Select<APAdjust.adjdLineNbr>(e.Cache, adjust) as APTran;
			if (transaction == null)
				return;

			Base.APDocumentList.Cache.SetValue<APAdjustPMExtension.paymentProjectID>(adjust,
				transaction.ProjectID);
		}

		protected virtual PXFilterRow[]? RemoveFilterByProjectID(PXFilterRow[]? filters)
			=> filters != null
				? filters
					.Where(f => !string.Equals(f.DataField, nameof(APAdjustPMExtension.paymentProjectID), StringComparison.OrdinalIgnoreCase))
					.ToArray()
				: null;

		/// Overrides <seealso cref="APPayBills.SelectDocumentListFilters(PXFilterRow[])"/>
		[PXOverride]
		public PXFilterRow[]? SelectDocumentListFilters(PXFilterRow[]? filters,
			Func<PXFilterRow[]?, PXFilterRow[]?> base_SelectDocumentListFilters)
			=> RemoveFilterByProjectID(base_SelectDocumentListFilters(filters));
	}
}
