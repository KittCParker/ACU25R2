#nullable enable

using System;
using System.Collections;
using System.Linq;

using PX.Data;
using PX.Objects.AP;
using PX.Objects.CS;

namespace PX.Objects.PM
{
	public class APPaymentEntryPMExtension : PXGraphExtension<APPaymentEntry>
	{
		public static bool IsActive() => PXAccess.FeatureInstalled<FeaturesSet.projectAccounting>();

		/// Overrides <seealso cref="APPaymentEntry.adjustments"/>
		[PXOverride]
		public IEnumerable adjustments(
			Func<IEnumerable> base_adjustments)
		{
			foreach (var row in base_adjustments())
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
					Base.Adjustments.Cache.SetValue<APAdjustPMExtension.paymentProjectID>(adjust, paymentProjectID);
				}

				yield return row;
			}
		}

		/// Overrides <seealso cref="APPaymentEntry.appost"/>
		[PXOverride]
		public IEnumerable appost(
			Func<IEnumerable> base_appost)
		{
			foreach (var row in base_appost())
			{
				var invoice = PXResult.Unwrap<AP.Standalone.APRegister>(row);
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

					var tranPost = PXResult.Unwrap<APTranPostBal>(row);
					Base.APPost.Cache.SetValue<APTranPostBalPMExtension.paymentProjectID>(tranPost, paymentProjectID);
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

			Base.Adjustments.Cache.SetValue<APAdjustPMExtension.paymentProjectID>(adjust,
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

			Base.Adjustments.Cache.SetValue<APAdjustPMExtension.paymentProjectID>(adjust,
				transaction.ProjectID);
		}

		protected virtual PXFilterRow[]? RemoveFilterByProjectID(PXFilterRow[]? filters)
			=> filters != null
				? filters
					.Where(f => !string.Equals(f.DataField, nameof(APAdjustPMExtension.paymentProjectID), StringComparison.OrdinalIgnoreCase))
					.ToArray()
				: null;

		/// Overrides <seealso cref="APPaymentEntry.SelectAdjustmentsFilters(PXFilterRow[])"/>
		[PXOverride]
		public PXFilterRow[]? SelectAdjustmentsFilters(PXFilterRow[]? filters,
			Func<PXFilterRow[]?, PXFilterRow[]?> base_SelectAdjustmentsFilters)
			=> RemoveFilterByProjectID(base_SelectAdjustmentsFilters(filters));

		/// Overrides <seealso cref="APPaymentEntry.SelectAPPostFilters(PXFilterRow[])"/>
		[PXOverride]
		public PXFilterRow[]? SelectAPPostFilters(PXFilterRow[]? filters,
			Func<PXFilterRow[]?, PXFilterRow[]?> base_SelectAPPostFilters)
			=> RemoveFilterByProjectID(base_SelectAPPostFilters(filters));
	}
}
