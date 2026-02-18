using System;
using System.Collections.Generic;

using PX.Data;
using PX.Objects.AP;
using PX.Objects.CS;
using PX.Objects.PO;

namespace PX.Objects.PM.TaxZoneExtension
{
	public class APInvoiceEntryExt : PXGraphExtension<APInvoiceEntry>
	{
		public static bool IsActive() => PXAccess.FeatureInstalled<FeaturesSet.projectAccounting>()
			&& new ProjectSettingsManager().CalculateProjectSpecificTaxes;

		[PXMergeAttributes(Method = MergeMethod.Append)]
		[PXFormula(typeof(Default<APInvoice.projectID>))]
		protected virtual void _(Events.CacheAttached<APInvoice.taxZoneID> _) {}

		/// Overrides <seealso cref="APInvoiceEntry.GetDefaultTaxZone(APInvoice)"/>
		[PXOverride]
		public string GetDefaultTaxZone(APInvoice row,
			Func<APInvoice, string> base_GetDefaultTaxZone)
		{
			if (row.Status == APDocStatus.UnderReclassification)
				return row.TaxZoneID;

			var project = PMProject.PK.Find(Base, row?.ProjectID);
			return !string.IsNullOrEmpty(project?.CostTaxZoneID)
				? project.CostTaxZoneID
				: base_GetDefaultTaxZone(row);
		}

		/// Overrides <seealso cref="APInvoiceEntry.InvoicePOOrder(POOrder, bool, bool)"/>
		[PXOverride]
		public void InvoicePOOrder(POOrder order, bool createNew, bool keepOrderTaxes,
			Action<POOrder, bool, bool> base_InvoicePOOrder)
		{
			base_InvoicePOOrder(order, createNew, keepOrderTaxes);

			if (!createNew && Base.Document.Current != null)
			{
				Base.Document.Cache.SetDefaultExt<APInvoice.taxZoneID>(Base.Document.Current);
			}
		}

		/// Overrides <seealso cref="APInvoiceEntry.ProcessPOOrderLines(IEnumerable{IAPTranSource}, HashSet{APTran}, bool)"/>
		[PXOverride]
		public void ProcessPOOrderLines(IEnumerable<IAPTranSource> orderlines, HashSet<APTran> duplicates, bool keepOrderTaxes,
			Action<IEnumerable<IAPTranSource>, HashSet<APTran>, bool> base_ProcessPOOrderLines)
		{
			base_ProcessPOOrderLines(orderlines, duplicates, keepOrderTaxes);

			if (!keepOrderTaxes && Base.Document.Current != null)
			{
				Base.Document.Cache.SetDefaultExt<APInvoice.taxZoneID>(Base.Document.Current);
			}
		}
	}
}
