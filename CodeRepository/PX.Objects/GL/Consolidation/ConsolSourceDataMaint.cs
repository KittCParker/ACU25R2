using System;
using System.Collections.Generic;
using System.Linq;
using PX.Data;
using System.Collections;
using PX.Objects.CS;
using PX.Objects.GL.ConsolidationImport;
using PX.Objects.GL.DAC;

namespace PX.Objects.GL.Consolidation
{
	

	[PX.Objects.GL.TableAndChartDashboardType]
	public class ConsolSourceDataMaint : PXGraph<ConsolSourceDataMaint>
	{
		[Serializable]
		[PXHidden]
		public class ConsolRecordsFilter : PXBqlTable, IBqlTable
		{
			#region LedgerCD
			public abstract class ledgerCD : PX.Data.BQL.BqlString.Field<ledgerCD> { }
			[PXString]
			[PXSelector(typeof(Ledger.ledgerCD), DescriptionField = typeof(Ledger.descr))]
			[PXUIField(DisplayName = "Ledger", Visibility = PXUIVisibility.SelectorVisible)]
			public virtual string LedgerCD { get; set; }
			#endregion
			#region BranchCD
			public abstract class branchCD : PX.Data.BQL.BqlString.Field<branchCD> { }
			[PXString]
			[PXUIField(DisplayName = "Branch", Visibility = PXUIVisibility.SelectorVisible)]
			public virtual string BranchCD { get; set; }
			#endregion
		}

		public PXFilter<ConsolRecordsFilter> Filter;
		public PXCancel<ConsolRecordsFilter> Cancel;

		public PXSelectOrderBy<GLConsolData,
			OrderBy<Asc<GLConsolData.finPeriodID>>> ConsolRecords;

		protected PXSelect<Segment,
			Where<Segment.dimensionID, Equal<SubAccountAttribute.dimensionName>>> SubaccountSegmentsView;

		public PXSetup<GLSetup> GLSetup;

		protected virtual IExportSubaccountMapper CreateExportSubaccountMapper()
		{
			if (PXAccess.FeatureInstalled<FeaturesSet.subAccount>())
			{
				var segments = SubaccountSegmentsView.Select().RowCast<Segment>().ToArray();

				var subaccountSegmentValuesView = new PXSelect<SegmentValue,
					Where<SegmentValue.dimensionID, Equal<SubAccountAttribute.dimensionName>>>(this);

				var segmentValues = subaccountSegmentValuesView.Select().RowCast<SegmentValue>();

				return new ExportSubaccountMapper(segments, segmentValues);
			}
			else
			{
				return new SubOffExportSubaccountMapper();
			}
		}

		protected virtual IEnumerable consolRecords()
		{
			if (string.IsNullOrEmpty(Filter.Current.LedgerCD))
			{
				return new List<GLConsolData>();
			}

			Ledger ledger = PXSelect<Ledger,
				Where<Ledger.consolAllowed, Equal<True>,
				And<Ledger.ledgerCD, Equal<Required<Ledger.ledgerCD>>>>>.Select(this, Filter.Current.LedgerCD);

			if (ledger == null)
			{
				throw new PXException(Messages.CantFindConsolidationLedger, Filter.Current.LedgerCD);
			}

			int? orgOrBranchID = null;
			Organization org = OrganizationMaint.FindOrganizationByCD(this, Filter.Current.BranchCD);
			if (org != null)
			{
				if (org.OrganizationType == OrganizationTypes.WithoutBranches)
				{
					org = null; // use BranchCD = OrganizationCD in this particular case
				}
				else orgOrBranchID = org.OrganizationID;
			}
			if (orgOrBranchID == null)
			{
				Branch branch = BranchMaint.FindBranchByCD(this, Filter.Current.BranchCD);

				if (!string.IsNullOrEmpty(Filter.Current.BranchCD) && branch == null)
				{
					throw new PXException(Messages.CantFindConsolidationBranch, Filter.Current.BranchCD);
				}
				orgOrBranchID = branch?.BranchID;
				if (branch != null && ledger.BalanceType != LedgerBalanceType.Report)
				{
					Organization organization = OrganizationMaint.FindOrganizationByID(this, branch.OrganizationID);

					if (organization.OrganizationType == OrganizationTypes.WithBranchesNotBalancing)
					{
						throw new PXException(Messages.BranchCannotBeConsolidated, Filter.Current.BranchCD);
					}
				}
			}

			var exportSubaccountMapper = CreateExportSubaccountMapper();

			var noSegmentsToExport = false;
			if (PXAccess.FeatureInstalled<FeaturesSet.subAccount>())
			{
				noSegmentsToExport = SubaccountSegmentsView.Select()
					.RowCast<Segment>()
					.All(segment => segment.ConsolNumChar <= 0);
			}

			ConsolRecords.Cache.Clear();

			PXSelectBase<GLHistory> cmd = new PXSelectJoin<GLHistory,
				LeftJoin<Account, On<Account.accountID, Equal<GLHistory.accountID>>,
				LeftJoin<Sub, On<Sub.subID, Equal<GLHistory.subID>>>>,
				Where<GLHistory.ledgerID, Equal<Required<GLHistory.ledgerID>>,
				And<GLHistory.accountID, NotEqual<Current<GLSetup.ytdNetIncAccountID>>>>,
				OrderBy<Asc<GLHistory.finPeriodID, Asc<Account.accountCD, Asc<Sub.subCD>>>>>(this);

			if (orgOrBranchID != null)
			{
				if (org != null)
				{
					cmd.Join<LeftJoin<Branch, On<Branch.branchID, Equal<GLHistory.branchID>>>>();
					cmd.WhereAnd<Where<Branch.organizationID, Equal<Required<Branch.organizationID>>>>();
				}
				else
				{
					cmd.WhereAnd<Where<GLHistory.branchID, Equal<Required<GLHistory.branchID>>>>();
				}
			}

			foreach (PXResult<GLHistory, Account, Sub> result in cmd.Select(ledger.LedgerID, orgOrBranchID))
			{
				GLHistory history = result;
				Account account = result;
				Sub sub = result;

				string accountCD = account.GLConsolAccountCD;
				string subCD = exportSubaccountMapper.GetMappedSubaccountCD(sub);

				if (accountCD != null && accountCD.TrimEnd() != ""
					&& (subCD != null && subCD.TrimEnd() != "" || noSegmentsToExport))
				{
					GLConsolData consolData = new GLConsolData();
					consolData.MappedValue = subCD;
					consolData.AccountCD = accountCD;
					consolData.FinPeriodID = history.FinPeriodID;
					consolData = ConsolRecords.Locate(consolData);
					if (consolData != null)
					{
						consolData.ConsolAmtDebit += history.TranPtdDebit;
						consolData.ConsolAmtCredit += history.TranPtdCredit;
					}
					else
					{
						consolData = new GLConsolData();
						consolData.MappedValue = subCD;
						consolData.MappedValueLength = subCD.Length;
						consolData.AccountCD = accountCD;
						consolData.FinPeriodID = history.FinPeriodID;
						consolData.ConsolAmtDebit = history.TranPtdDebit;
						consolData.ConsolAmtCredit = history.TranPtdCredit;
						ConsolRecords.Insert(consolData);
					}
				}
			}

			return ConsolRecords.Cache.Inserted;
		}

		public ConsolSourceDataMaint()
		{
			GLSetup setup = GLSetup.Current;

			ConsolRecords.Cache.AllowDelete = false;
			ConsolRecords.Cache.AllowInsert = false;
			ConsolRecords.Cache.AllowUpdate = false;

			SubaccountSegmentsView =
				new PXSelect<Segment, Where<Segment.dimensionID, Equal<SubAccountAttribute.dimensionName>>>(this);
		}
	}
}
