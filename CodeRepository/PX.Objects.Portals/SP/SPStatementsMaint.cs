using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using PX.Data;
using PX.Data.BQL.Fluent;
using PX.Objects.AR;
using PX.Objects.CS;
using PX.Objects.Portals.SP.DAC;
using PX.Objects.Portals.SP.Extensions;
using static PX.Data.PXUIFieldAttribute;

namespace PX.Objects.Portals
{
#nullable disable
	public class SPStatementsMaint : PXGraph<SPStatementsMaint>
	{
	}

	public class SPStatementsMaintExt : SPBaseExt<SPStatementsMaint, SPARStatement>
	{
		public static bool IsActive()
		{
			return PXAccess.FeatureInstalled<FeaturesSet.modernPortalModule>();
		}

		[PXCopyPasteHiddenView]
		public SelectFrom<SPARStatement>
			.Where<SPARStatement.statementCustomerID.IsEqual<AccessInfo.bAccountID.FromCurrent>>
			.AggregateTo<
				GroupBy<SPARStatement.statementCustomerID>,
				GroupBy<SPARStatement.statementDate>,
				GroupBy<SPARStatement.statementCycleId>,
				GroupBy<SPARStatement.branchID>,
				GroupBy<SPARStatement.curyID>,
				GroupBy<SPARStatement.branchCD>,
				Sum<SPARStatement.curyEndBalance>,
				Sum<SPARStatement.endBalance>>
			.OrderBy<SPARStatement.statementDate.Desc>
			.View.ReadOnly Statements;

		public virtual IEnumerable statements()
		{
			var delegateResult = new PXDelegateResult() { IsResultFiltered = true, IsResultTruncated = true, IsResultSorted = true };

			var view = new PXView(Base, true, Statements.View.BqlSelect);
			(int startRow, int totalRows) = (PXView.StartRow, 0);
			var statements = view.Select(PXView.Currents, PXView.Parameters, PXView.Searches,
					PXView.SortColumns, PXView.Descendings, PXView.Filters, ref startRow, PXView.MaximumRows, ref totalRows);
			foreach (SPARStatement statement in statements)
			{
				var dateText = string.Format("{0:d}", statement.StatementDate);
				statement.StatementDateText = dateText;

				delegateResult.Add(statement);
			}
			Customer customer = Customer.PK.Find(Base, Base.Accessinfo.BAccountID);
			var showCury = customer?.PrintCuryStatements ?? false;
			SetVisible<SPARStatement.endBalance>(Statements.Cache, null, !showCury);
			SetVisible<SPARStatement.curyEndBalance>(Statements.Cache, null, showCury);

			return delegateResult;
		}

		#region Action
		public PXAction<SPARStatement> ViewDetails;
		[PXUIField(DisplayName = "Statement Details", MapEnableRights = PXCacheRights.Select, MapViewRights = PXCacheRights.Select, Visible = false)]
		[PXButton]
		public virtual IEnumerable viewDetails(PXAdapter adapter)
		{
			Statements.Current = Statements.Current ?? Statements.SelectSingle(); // Temp kludge waiting for a fix of AC-329760

			var parameters = new Dictionary<string, string>();

			Customer customer = SelectFrom<Customer>
				.Where<Customer.bAccountID.IsEqual<SPARStatement.statementCustomerID.FromCurrent>>
				.View.ReadOnly.SelectSingleBound(Base, null, null);

			parameters[ARStatementReportParams.Parameters.CustomerID] = customer.AcctCD;
			parameters[ARStatementReportParams.Parameters.BranchID] = Statements.Current.BranchCD;
			parameters[ARStatementReportParams.Parameters.StatementCycleID] = Statements.Current.StatementCycleId;
			parameters[ARStatementReportParams.Parameters.StatementDate] = Statements.Current.StatementDate?.ToString("d", CultureInfo.InvariantCulture);

			var reportId = ARStatementReportParams.ReportIDForCustomer(Base, customer, Statements.Current.BranchID);

			throw new PXReportRequiredException(parameters, reportId, "Statement");
		}

		#endregion

		#region CacheAttached
		#endregion
	}

#nullable restore
}
