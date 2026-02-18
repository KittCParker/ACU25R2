#nullable enable

using System;
using System.Collections;

using PX.Common;
using PX.Data;
using PX.Objects.AP;
using PX.Objects.PO;

using APQuickCheck = PX.Objects.AP.Standalone.APQuickCheck;
using SOLineType = PX.Objects.SO.SOLineType;

namespace PX.Objects.PM
{
	public class APInvoiceEntrySingleProject : SingleProjectExtension<
		APInvoiceEntry,
		APInvoice,
		APInvoice.projectID,
		APInvoice.hasMultipleProjects,
		APRegisterSingleProject,
		APTran,
		APTran.projectID>
	{
		public static bool IsActive() => IsExtensionEnabled();

		protected override PXSelectBase<APInvoice> Document => Base.Document;
		protected override PXSelectBase<APTran> Details => Base.Transactions;

		protected override bool IsDetailLineIgnored(APTran? detail) => detail?.LineType == SOLineType.Discount;

		/// Overrides <seealso cref="APInvoiceEntry.Release(PXAdapter)"/>
		[PXOverride]
		public IEnumerable Release(PXAdapter adapter,
			Func<PXAdapter, IEnumerable> base_Release)
		{
			var invoice = Document.Current;
			if (invoice?.PaymentsByLinesAllowed == true && invoice.CuryDiscTot != 0)
				throw new PXException(NoPrefixMessages.CanNotEnablePayByLine);

			return base_Release(adapter);
		}

		protected virtual void _(Events.FieldVerifying<APInvoice, APInvoice.paymentsByLinesAllowed> e)
		{
			var invoice = e.Row;
			if (e.NewValue as bool? != true || invoice == null || invoice.CuryDiscTot == 0)
				return;

			e.Cancel = true;
			e.NewValue = false;
			Base.Document.Cache.RaiseExceptionHandling<APInvoice.paymentsByLinesAllowed>(
				invoice,
				e.NewValue,
				new PXSetPropertyException<APInvoice.paymentsByLinesAllowed>(NoPrefixMessages.CanNotEnablePayByLine));
		}

		protected virtual void _(Events.RowUpdated<APInvoice> e)
		{
			var oldInvoice = e.OldRow;
			var newInvoice = e.Row;
			if (oldInvoice == null || newInvoice == null
				|| oldInvoice.CuryDiscTot == newInvoice.CuryDiscTot
				|| newInvoice.PaymentsByLinesAllowed != true
				|| newInvoice.CuryDiscTot == 0
				|| !IsFromUI(externalCall: true))
				return;

			Base.Document.Cache.RaiseExceptionHandling<APInvoice.paymentsByLinesAllowed>(
				newInvoice,
				newInvoice.PaymentsByLinesAllowed,
				new PXSetPropertyException<APInvoice.paymentsByLinesAllowed>(NoPrefixMessages.CanNotEnablePayByLine));
		}
	}

	public class APQuickCheckEntrySingleProject : SingleProjectExtension<
		APQuickCheckEntry,
		APQuickCheck,
		APQuickCheck.projectID,
		APQuickCheck.hasMultipleProjects,
		APRegisterSingleProject,
		APTran,
		APTran.projectID>
	{
		public static bool IsActive() => IsExtensionEnabled();

		protected override PXSelectBase<APQuickCheck> Document => Base.Document;
		protected override PXSelectBase<APTran> Details => Base.Transactions;

		protected override bool IsDetailLineIgnored(APTran? detail) => detail?.LineType == SOLineType.Discount;
	}

	public class POOrderEntrySingleProject : SingleProjectExtension<
		POOrderEntry,
		POOrder,
		POOrder.projectID,
		POOrder.hasMultipleProjects,
		POOrderSingleProject,
		POLine,
		POLine.projectID>
	{
		public static bool IsActive() => IsExtensionEnabled();

		protected override PXSelectBase<POOrder> Document => Base.Document;
		protected override PXSelectBase<POLine> Details => Base.Transactions;

		protected override bool IsSingleProjectOnlyMode
			=> Base.Document.Current?.OrderType == POOrderType.ProjectDropShip;
	}

	/// <summary>
	/// Common properties for document with project in header.
	/// </summary>
	[PXInternalUseOnly]
	public interface IProjectHeader
	{
		/// <summary>
		/// ID of project which is linked to document or non-project.
		/// </summary>
		int? ProjectID { get; set; }
		/// <summary>
		/// Flag which shows whether the document contains lines for different projects.
		/// </summary>
		bool? HasMultipleProjects { get; set; }
	}

	/// <summary>
	/// Common properties for detail line which is linked to project.
	/// </summary>
	[PXInternalUseOnly]
	public interface IProjectLine
	{
		/// <summary>
		/// ID of project which is linked to the detail line.
		/// </summary>
		int? ProjectID { get; set; }
		/// <summary>
		/// ID of the project task linked to line. Task belongs to <see cref="ProjectID" />.
		/// </summary>
		int? TaskID { get; set; }
		/// <summary>
		/// ID of cost code which is linked to the detail line.
		/// </summary>
		int? CostCodeID { get; set; }
	}

	/// <summary>
	/// Common properties which denote taxes for the document with project in header.
	/// </summary>
	[PXInternalUseOnly]
	public interface IProjectTaxes
	{
		/// <summary>
		/// ID of tax zone to which document belongs.
		/// </summary>
		string TaxZoneID { get; set; }
	}
}
