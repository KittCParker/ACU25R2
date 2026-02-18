using PX.Data;
using PX.Objects.CS;
using PX.Objects.GL;
using PX.Objects.GL.DAC;

namespace PX.Objects.AR
{
	public class BranchMaintDunningLetter : PXGraphExtension<BranchMaint>
	{
		public static bool IsActive()
		{
			return PXAccess.FeatureInstalled<FeaturesSet.dunningLetter>();
		}

		public PXSetup<ARSetup> arSetup;

		[PXMergeAttributes(Method = MergeMethod.Merge)]
		[PXDBCalced(typeof(Branch.branchID), typeof(int))]
		protected virtual void _(Events.CacheAttached<BranchBAccountDunningLetter.branchBranchID> e) { }

		[PXMergeAttributes(Method = MergeMethod.Merge)]
		[PXFormula(typeof(Selector<BranchMaint.BranchBAccount.organizationID, Organization.dunningFeeBranchID>))]
		protected virtual void _(Events.CacheAttached<BranchBAccountDunningLetter.dunningFeeBranchID> e) { }

		[PXMergeAttributes(Method = MergeMethod.Merge)]
		[PXFormula(typeof(IIf<Where<BranchBAccountDunningLetter.dunningFeeBranchID, IsNotNull, And<BranchBAccountDunningLetter.branchBranchID, Equal<BranchBAccountDunningLetter.dunningFeeBranchID>>>, True, False>))]
		protected virtual void _(Events.CacheAttached<BranchBAccountDunningLetter.isDunningCompanyBranchID> e) { }

		protected virtual void _(Events.RowSelected<BranchMaint.BranchBAccount> e)
		{
			PXUIFieldAttribute.SetVisible<BranchBAccountDunningLetter.isDunningCompanyBranchID>(Base.CurrentBAccount.Cache, null, false);

			if (e.Row == null || Base.CurrentOrganizationView.Current == null) return;

			ARSetup arPrefs = arSetup.Select();
			var organization = Base.CurrentOrganizationView.Current;

			var consolidateForCompany = arPrefs?.PrepareDunningLetters == ARSetup.prepareDunningLetters.ConsolidatedForCompany;
			var singleCompany = organization.OrganizationType == OrganizationTypes.WithoutBranches;

			if (consolidateForCompany && !singleCompany)
			{
				PXUIFieldAttribute.SetVisible<BranchBAccountDunningLetter.isDunningCompanyBranchID>(Base.CurrentBAccount.Cache, e.Row, true);
			}
		}

		/// Overrides <seealso cref="BranchMaint.AfterPersist"/>
		[PXOverride] // TODO: use full overriding (include base method)
		public void AfterPersist() // TODO: rework to PostPersist
		{
			if (RunningFlagScope<OrganizationMaint>.IsRunning) return;

			Organization organization = Base.CurrentOrganizationView.Current;
			if (organization.OrganizationType == OrganizationTypes.WithoutBranches) return;

			BranchMaint.BranchBAccount baccount = Base.CurrentBAccount.Current;

			if (baccount == null)
			{
				if (organization.DunningFeeBranchID == null) return;
				var dunningBranch = (Branch)PXSelect<Branch,
						Where<Branch.branchID, Equal<Required<Branch.branchID>>>>
						.Select(Base, organization.DunningFeeBranchID);

				if (dunningBranch == null)
				{
					PXDatabase.Update(typeof(Organization),
						new PXDataFieldAssign(nameof(Organization.DunningFeeBranchID), PXDbType.Int, null),
						new PXDataFieldRestrict(nameof(Organization.organizationID), PXDbType.Int, organization.OrganizationID));
				}
			}
			else
			{
				var branchExt = Base.CurrentBAccount.Cache.GetExtension<BranchBAccountDunningLetter>(baccount);
				var branch = (Branch)PXSelect<Branch,
						Where<Branch.bAccountID, Equal<Required<Branch.bAccountID>>>>
						.Select(Base, baccount.BAccountID);

				if (branchExt.IsDunningCompanyBranchID == true && organization.DunningFeeBranchID != branch.BranchID)
				{
					PXDatabase.Update(typeof(Organization),
						new PXDataFieldAssign(nameof(Organization.DunningFeeBranchID), PXDbType.Int, branch.BranchID),
						new PXDataFieldRestrict(nameof(Organization.organizationID), PXDbType.Int, organization.OrganizationID));
					Base.CurrentOrganizationView.Cache.Clear();
					Base.SelectTimeStamp();
				}
				else if (branchExt.IsDunningCompanyBranchID != true && organization.DunningFeeBranchID == branch.BranchID)
				{
					PXDatabase.Update(typeof(Organization),
						new PXDataFieldAssign(nameof(Organization.DunningFeeBranchID), PXDbType.Int, null),
						new PXDataFieldRestrict(nameof(Organization.organizationID), PXDbType.Int, organization.OrganizationID));
					Base.CurrentOrganizationView.Cache.Clear();
					Base.SelectTimeStamp();
				}
			}
		}
	}
}
