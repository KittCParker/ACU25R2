using PX.Data;
using PX.Objects.Common.Extensions;

namespace PX.Objects.TX
{
	[PXHidden()]
	public class VoidTaxReportProcess : PXGraph<VoidTaxReportProcess>
	{
		public PXSelect<TaxHistory,
						Where<TaxHistory.vendorID, Equal<Required<TaxHistory.vendorID>>,
							And<TaxHistory.branchID, Equal<Required<TaxHistory.branchID>>,
							And<TaxHistory.accountID, Equal<Required<TaxHistory.accountID>>,
							And<TaxHistory.subID, Equal<Required<TaxHistory.subID>>,
							And<TaxHistory.taxID, Equal<Required<TaxHistory.taxID>>,
							And<TaxHistory.taxPeriodID, Equal<Required<TaxHistory.taxPeriodID>>,
							And<TaxHistory.lineNbr, Equal<Required<TaxHistory.lineNbr>>,
							And<TaxHistory.revisionID, Equal<Required<TaxHistory.revisionID>>>>>>>>>>>
						TaxHistory_Current;

		public PXSelect<TaxPeriod,
					Where<TaxPeriod.organizationID, Equal<Required<TaxPeriod.organizationID>>,
							And<TaxPeriod.vendorID, Equal<Required<TaxPeriod.vendorID>>,
							And<TaxPeriod.taxPeriodID, Equal<Required<TaxPeriod.taxPeriodID>>>>>>
					TaxPeriod_Current;

		public virtual void VoidReportProc(TaxPeriodFilter taxPeriod)
		{
			using (new PXConnectionScope())
			using (PXTransactionScope ts = new PXTransactionScope())
			{
				int?[] _branches = ReportTax.GetBranchesForProcessing(this, taxPeriod.OrganizationID, taxPeriod.BranchID, taxPeriod.VendorID, taxPeriod.TaxPeriodID);

				using (new PXReadBranchRestrictedScope(taxPeriod.OrganizationID.SingleToArray(), _branches, requireAccessForAllSpecified: true))
				{
					PXUpdateJoin<
						Set<TaxAdjustment.taxPeriod, Null>,
							TaxAdjustment,
							InnerJoin<TaxTran,
								   On<TaxAdjustment.docType, Equal<TaxTran.tranType>,
								  And<TaxAdjustment.refNbr, Equal<TaxTran.refNbr>>>>,
							Where<TaxAdjustment.vendorID, Equal<Required<TaxAdjustment.vendorID>>,
							  And<TaxAdjustment.taxPeriod, Equal<Required<TaxAdjustment.taxPeriod>>,
							  And<TaxTran.revisionID, Equal<Required<TaxTran.revisionID>>,
							  And<TaxAdjustment.released, Equal<True>,
							  And<TaxTran.voided, Equal<False>>>>>>>
					.Update(this, taxPeriod.VendorID, taxPeriod.TaxPeriodID, taxPeriod.RevisionId);

					PXUpdate<
						Set<TaxTran.taxPeriodID, Null,
							Set<TaxTran.revisionID, Null>>,
						TaxTran,
						Where<TaxTran.vendorID, Equal<Required<TaxTran.vendorID>>,
							And<TaxTran.taxPeriodID, Equal<Required<TaxTran.taxPeriodID>>,
							And<TaxTran.revisionID, Equal<Required<TaxTran.revisionID>>,
							And<TaxTran.released, Equal<True>,
							And<TaxTran.voided, Equal<False>>>>>>>
						.Update(this, taxPeriod.VendorID, taxPeriod.TaxPeriodID, taxPeriod.RevisionId);

					foreach (TaxHistory history in PXSelect<TaxHistory,
						Where<TaxHistory.vendorID, Equal<Required<TaxHistory.vendorID>>,
							And<TaxHistory.taxPeriodID, Equal<Required<TaxHistory.taxPeriodID>>,
								And<TaxHistory.revisionID, Equal<Required<TaxHistory.revisionID>>>>>>
						.Select(this, taxPeriod.VendorID, taxPeriod.TaxPeriodID, taxPeriod.RevisionId))
					{
						TaxHistory_Current.Cache.Delete(history);
					}
				}

				TaxHistory_Current.Cache.Persist(PXDBOperation.Delete);
				TaxHistory_Current.Cache.Persisted(false);
				bool needUpdatePeriodState;

				using (new PXReadBranchRestrictedScope(taxPeriod.OrganizationID.SingleToArray(), _branches, requireAccessForAllSpecified: true))
				{
					TaxHistory history = PXSelect<TaxHistory,
						Where<TaxHistory.vendorID, Equal<Required<TaxHistory.vendorID>>,
							And<TaxHistory.taxPeriodID, Equal<Required<TaxHistory.taxPeriodID>>,
							And<TaxHistory.revisionID, Equal<Required<TaxHistory.revisionID>>>>>>
						.SelectWindowed(this, 0, 1, taxPeriod.VendorID, taxPeriod.TaxPeriodID, taxPeriod.RevisionId);
					needUpdatePeriodState = history == null;
				}

				if (needUpdatePeriodState)
				{
					foreach (TaxPeriod res in TaxPeriod_Current.Select(taxPeriod.OrganizationID, taxPeriod.VendorID, taxPeriod.TaxPeriodID))
					{
						if (res.Status != TaxPeriodStatus.Prepared)
						{
							throw new PXException();
						}
						res.Status = taxPeriod.RevisionId > 1 ? TaxPeriodStatus.Closed : TaxPeriodStatus.Open;
						TaxPeriod_Current.Cache.Update(res);
					}

					TaxPeriod_Current.Cache.Persist(PXDBOperation.Update);

					TaxPeriod_Current.Cache.Persisted(false);
					bool yearHasNoProcessedTransactions;
					using (new PXReadBranchRestrictedScope(taxPeriod.OrganizationID.SingleToArray(), _branches, requireAccessForAllSpecified: true))
					{
						TaxPeriod anyProcessedTransactions = PXSelectReadonly2<
							TaxPeriod,
									InnerJoin<TaxHistory,
								On<TaxPeriod.organizationID, Equal<Required<TaxPeriod.organizationID>>,
								And<TaxPeriod.vendorID, Equal<TaxHistory.vendorID>,
								And<TaxPeriod.taxPeriodID, Equal<TaxHistory.taxPeriodID>>>>>,
									Where<TaxPeriod.vendorID, Equal<Required<TaxPeriod.vendorID>>,
								And<TaxPeriod.taxYear, Equal<Required<TaxPeriod.taxYear>>>>>
							.Select(this,
									taxPeriod.OrganizationID,
									taxPeriod.VendorID,
									taxPeriod.TaxPeriodID.Substring(0, 4));

						yearHasNoProcessedTransactions = anyProcessedTransactions == null;
					}

					if (yearHasNoProcessedTransactions)
					{
						PXDatabase.Delete<TaxPeriod>(
							new PXDataFieldRestrict<TaxPeriod.organizationID>(taxPeriod.OrganizationID),
							new PXDataFieldRestrict<TaxPeriod.vendorID>(taxPeriod.VendorID),
							new PXDataFieldRestrict<TaxPeriod.taxYear>(taxPeriod.TaxPeriodID.Substring(0, 4)));
					}
				}

				ts.Complete(this);
			}
		}
	}
}
