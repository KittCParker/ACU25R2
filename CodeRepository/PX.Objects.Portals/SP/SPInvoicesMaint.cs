using System;
using System.Collections;
using System.Collections.Generic;
using PX.Data;
using PX.Data.BQL.Fluent;
using PX.Objects.CM;
using PX.Objects.AR;
using PX.Objects.CS;
using PX.Objects.Portals.SP.DAC;
using PX.Objects.Portals.SP.Extensions;
using static PX.Objects.AR.ARDocumentEnq;

namespace PX.Objects.Portals
{
	public class SPInvoicesMaint : SPBalanceOverviewMaint
	{
		protected override BqlCommand AdjustBqlCommand(Type queryType, BqlCommand sel, bool summarize,
			Type aggregate, ref List<Type> restrictedFields)
		{
			if ( summarize != true)
			{
				sel = sel.WhereAnd<
					Where<ARDocumentResult.docType.IsEqual<ARDocType.invoice>>>();
				if(Filter.Current.ShowAllDocs != true)
					sel = sel.WhereAnd<
						Where<ARDocumentResult.curyDocBal.IsGreater<decimal0>>>();
				aggregate = null;
			}
			queryType = typeof(ARDocumentResult);
			return base.AdjustBqlCommand(queryType, sel, summarize, aggregate, ref restrictedFields);
		}
	}

	[PXProtectedAccess]
	public abstract class SPInvoicesMaintExt : SPBaseExt<SPInvoicesMaint, SPDocumentsFilter>
	{
		#region Selects
		[PXFilterable]
		public SelectFrom<ARDocumentResult>
			.InnerJoin<Customer>.On<Customer.bAccountID.IsEqual<ARDocumentResult.customerID>>
			.OrderBy<ARDocumentResult.docDate.Desc>
			.View AllInvoices;

		protected virtual IEnumerable allInvoices()
		{
			Base.SetBaseFilter(false);
			// Acuminator disable once PX1087 StackOverflowExceptionInBaseViewDelegateInvocation [Justification]
			var result = Base.Documents.SelectWithViewContext();
			PXView.StartRow = 0;
			return result;
		}

		[PXFilterable]
		public SelectFrom<ARDocumentResult>
			.InnerJoin<Customer>.On<Customer.bAccountID.IsEqual<ARDocumentResult.customerID>>
			.OrderBy<ARDocumentResult.docDate.Desc>
			.View OpenInvoices;

		protected virtual IEnumerable openInvoices()
		{
			Base.SetBaseFilter(true);
			// Acuminator disable once PX1087 StackOverflowExceptionInBaseViewDelegateInvocation [Justification]

			var result = Base.Documents.SelectWithViewContext();
			PXView.StartRow = 0;

			return result;
		}
		
		public delegate BqlCommand adjustBqlCommand(Type queryType, BqlCommand sel, bool summarize,
			Type aggregate, ref List<Type> restrictedFields);
		
		#endregion
		#region Events
		private const int _negativeInt = -1;
		protected void _(Events.RowSelected<SPDocumentsTotal> e)
		{
			PXUIFieldAttribute.SetVisible<SPDocumentsTotal.unappliedPayment>(Base.DocumentTotal.Cache, e.Row, e.Row.UnappliedPayment > 0);
		}
		public void _(Events.FieldSelecting<ARDocumentResult, ARDocumentResult.curyOrigDocAmtWithRetainageTotal> e)
		{
			ARDocumentResult row = e.Row;
			if (row?.RefNbr == null)
			{
				return;
			}

			if (row.CuryOrigDocAmtWithRetainageTotal < 0)
			{
				e.ReturnValue = row.CuryOrigDocAmtWithRetainageTotal * _negativeInt;
			}
		}

		public void _(Events.FieldSelecting<ARDocumentResult, ARDocumentResult.origDocAmt> e)
		{
			ARDocumentResult row = e.Row;
			if (row?.RefNbr == null)
			{
				return;
			}

			if (row.OrigDocAmt < 0)
			{
				e.ReturnValue = row.OrigDocAmt * _negativeInt;
			}
		}

		public void _(Events.FieldSelecting<ARDocumentResult, ARDocumentResult.docBal> e)
		{
			ARDocumentResult row = e.Row;
			if (row?.RefNbr == null)
			{
				return;
			}

			if (row.DocBal < 0)
			{
				e.ReturnValue = row.DocBal * _negativeInt;
			}
		}
		#endregion

		#region Filtering
		/// Uses <seealso cref="ARDocumentEnq.SelectDetails(bool)"/>
		[PXProtectedAccess]
		protected abstract PXDelegateResult SelectDetails(bool summarize = false);
		#endregion

	}
}
