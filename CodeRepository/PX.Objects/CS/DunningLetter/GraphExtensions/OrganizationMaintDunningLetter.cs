using System;
using PX.Data;
using PX.Objects.CS;
using PX.Objects.GL;
using PX.Objects.GL.DAC;

namespace PX.Objects.AR
{
	public class OrganizationMaintDunningLetter : PXGraphExtension<OrganizationMaint>
	{
		public static bool IsActive()
		{
			return PXAccess.FeatureInstalled<FeaturesSet.dunningLetter>();
		}

		public PXSetup<ARSetup> arSetup;

		/// Overrides <seealso cref="OrganizationMaint.Init"/>
		[PXOverride]
		public void Init(
			Action base_Init)
		{
			base_Init();

			ARSetup arPrefs = arSetup.Select();

			var consolidateForCompany = arPrefs?.PrepareDunningLetters == ARSetup.prepareDunningLetters.ConsolidatedForCompany;
			PXUIFieldAttribute.SetReadOnly<BranchDunningLetter.isDunningCompanyBranchID>(Base.BranchesView.Cache, null, !consolidateForCompany);
			PXUIFieldAttribute.SetVisible<BranchDunningLetter.isDunningCompanyBranchID>(Base.BranchesView.Cache, null, consolidateForCompany);
			PXUIFieldAttribute.SetVisibility<BranchDunningLetter.isDunningCompanyBranchID>(Base.BranchesView.Cache, null, consolidateForCompany ? PXUIVisibility.Visible : PXUIVisibility.Invisible);
		}

		[PXMergeAttributes(Method = MergeMethod.Merge)]
		[PXFormula(typeof(Selector<Branch.organizationID, Organization.dunningFeeBranchID>))]
		protected virtual void _(Events.CacheAttached<BranchDunningLetter.dunningCompanyBranchID> e) { }

		[PXMergeAttributes(Method = MergeMethod.Merge)]
		[PXFormula(typeof(BranchDunningLetter.dunningCompanyBranchID.IsNotNull.And<Branch.branchID.IsEqual<BranchDunningLetter.dunningCompanyBranchID>>))]
		protected virtual void _(Events.CacheAttached<BranchDunningLetter.isDunningCompanyBranchID> e) { }

		protected virtual void _(Events.FieldUpdated<BranchDunningLetter.isDunningCompanyBranchID> e)
		{
			if (e.Row == null) return;

			Base.OrganizationView.Current.DunningFeeBranchID = ((bool?)e.NewValue == true) ? ((Branch)e.Row).BranchID : null;
			Base.OrganizationView.Cache.MarkUpdated(Base.OrganizationView.Current);

			foreach (Branch b in Base.BranchesView.Select())
			{
				if (b.BranchID != Base.OrganizationView.Current.DunningFeeBranchID)
				{
					Base.BranchesView.Cache.SetValue<BranchDunningLetter.isDunningCompanyBranchID>(b, false);
				}
			}

			Base.BranchesView.View.RequestRefresh();
		}

		/// Overrides <seealso cref="OrganizationMaint.Persist()"/>
		[PXOverride]
		public void Persist(
			Action base_Persist)
		{
			Organization organization = Base.OrganizationView.Select();
			Organization origOrganization = (Organization)Base.OrganizationView.Cache.GetOriginal(organization);

			using (new RunningFlagScope<OrganizationMaint>())
			{
				base_Persist();
			}

			if (organization != null && organization.DunningFeeBranchID != origOrganization.DunningFeeBranchID)
			{
				Base.BranchesView.Cache.Clear();
			}
		}
	}
}
