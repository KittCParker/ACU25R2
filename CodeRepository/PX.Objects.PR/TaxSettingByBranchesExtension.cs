using PX.Data;
using PX.Data.BQL;
using PX.Data.BQL.Fluent;
using PX.Objects.CR;
using PX.Objects.CS;
using PX.Objects.CS.DAC;
using PX.Objects.GL;
using PX.Objects.GL.DAC;
using System.Linq;
using static PX.Objects.CS.BranchMaint;

namespace PX.Objects.PR
{
	/// <exclude/>
	public abstract class TaxSettingByBranchesExtension<TGraph> : PXGraphExtension<TGraph>
		where TGraph : PXGraph
	{
		public SelectFrom<PREntityTaxCodeAttribute>.View EntityTaxCodeAttribute;

		public SelectFrom<PREntityCompanyTaxAttribute>.View EntityCompanyTaxAttribute;

		public SelectFrom<PRTaxRegistration>.View TaxRegistration;

		public SelectFrom<PRTaxRegistrationAttribute>.View TaxRegistrationAttribute;

		protected static bool IsExtensionActive() => PXAccess.FeatureInstalled<FeaturesSet.payrollModule>();

		protected virtual void InsertTaxIDIfMissing(PXGraph graph, PXSelectBase<PRTaxRegistration> taxRegistrationView, string taxRegistrationID)
		{
			var currentTaxIdentifier = SelectFrom<PRTaxRegistration>
					.Where<PRTaxRegistration.taxRegistrationID.IsEqual<P.AsString>>.View.Select(graph, taxRegistrationID).FirstOrDefault();

			if (currentTaxIdentifier == null)
			{
				var newRecord = new PRTaxRegistration
				{
					TaxRegistrationID = taxRegistrationID
				};

				taxRegistrationView.Insert(newRecord);
			}
		}

		protected virtual void RemoveTaxIDIfUnusedForBranch(PXGraph graph, PXSelectBase<PRTaxRegistration> taxRegistrationView, PXSelectBase<PRTaxRegistrationAttribute> taxRegistrationAttributeView,
			string oldTaxRegistrationID, string newTaxRegistrationID)
		{
			bool isUsedInBranch = SelectFrom<BranchBAccount>
				.Where<BranchBAccount.taxRegistrationID.IsEqual<P.AsString>>.View.Select(graph, oldTaxRegistrationID).Any();

			// Use ReadOnly to make sure that we get the record from the database
			bool isUsedInOrganization = SelectFrom<BAccountR>
				.InnerJoin<Organization>
					.On<BAccountR.bAccountID.IsEqual<Organization.bAccountID>>
				.Where<BAccountR.taxRegistrationID.IsEqual<P.AsString>
					.And<Organization.active.IsEqual<True>>>.View.ReadOnly.Select(graph, oldTaxRegistrationID).Any();

			if (!isUsedInBranch && !isUsedInOrganization)
			{
				RemoveTaxRegistration(graph, taxRegistrationView, taxRegistrationAttributeView, oldTaxRegistrationID, newTaxRegistrationID);
			}
		}

		protected virtual void RemoveTaxIDIfUnusedForOrganization(PXGraph graph, PXSelectBase<PRTaxRegistration> taxRegistrationView, PXSelectBase<PRTaxRegistrationAttribute> taxRegistrationAttributeView,
			string oldTaxRegistrationID, string newTaxRegistrationID)
		{
			// Use ReadOnly to make sure that we get the record from the database
			bool isUsedInBranch = SelectFrom<BAccountR>
				.InnerJoin<Branch>
					.On<BAccountR.bAccountID.IsEqual<Branch.bAccountID>>
				.Where<BAccountR.taxRegistrationID.IsEqual<P.AsString>>.View.ReadOnly.Select(graph, oldTaxRegistrationID).Any();

			bool isUsedInOrganization = SelectFrom<OrganizationBAccount>
				.Where<OrganizationBAccount.taxRegistrationID.IsEqual<P.AsString>>.View.Select(graph, oldTaxRegistrationID).Any();

			if (!isUsedInBranch && !isUsedInOrganization)
			{
				RemoveTaxRegistration(graph, taxRegistrationView, taxRegistrationAttributeView, oldTaxRegistrationID, newTaxRegistrationID);
			}
		}

		protected virtual void RemoveTaxRegistration(PXGraph graph, PXSelectBase<PRTaxRegistration> taxRegistrationView, PXSelectBase<PRTaxRegistrationAttribute> taxRegistrationAttributeView,
			string oldTaxRegistrationID, string newTaxRegistrationID)
		{
			PRTaxRegistration recordToDelete = SelectFrom<PRTaxRegistration>
					.Where<PRTaxRegistration.taxRegistrationID.IsEqual<P.AsString>>.View.ReadOnly.Select(graph, oldTaxRegistrationID).FirstOrDefault();

			if (recordToDelete != null)
			{
				ReassignOrRemoveTaxRegistrationAttributes(graph, taxRegistrationAttributeView, recordToDelete.TaxRegistrationID, newTaxRegistrationID);

				taxRegistrationView.Delete(recordToDelete);
			}
		}

		protected virtual void ReassignOrRemoveTaxRegistrationAttributes(PXGraph graph, PXSelectBase<PRTaxRegistrationAttribute> feinTaxAttribute, string oldTaxRegistrationID, string newTaxRegistrationID)
		{
			var oldTaxRegistrationRecords = SelectFrom<PRTaxRegistrationAttribute>
				.Where<PRTaxRegistrationAttribute.taxRegistrationID.IsEqual<P.AsString>>.View.ReadOnly.Select(graph, oldTaxRegistrationID).ToList();

			if (!oldTaxRegistrationRecords.Any()) return;

			if (newTaxRegistrationID == null)
			{
				foreach (PRTaxRegistrationAttribute taxRegistrationRecord in oldTaxRegistrationRecords)
				{
					feinTaxAttribute.Delete(taxRegistrationRecord);
				}
			}
			else
			{
				foreach (PRTaxRegistrationAttribute taxRegistrationRecord in oldTaxRegistrationRecords)
				{
					feinTaxAttribute.Delete(taxRegistrationRecord);

					bool newFeinRecordExist = SelectFrom<PRTaxRegistrationAttribute>
						.Where<PRTaxRegistrationAttribute.taxRegistrationID.IsEqual<P.AsString>
							.And<PRTaxRegistrationAttribute.taxID.IsEqual<P.AsInt>>
							.And<PRTaxRegistrationAttribute.settingName.IsEqual<P.AsString>>>.View.ReadOnly.Select(graph, newTaxRegistrationID,
								taxRegistrationRecord.TaxID, taxRegistrationRecord.SettingName).Any();

					if (!newFeinRecordExist)
					{
						var newRecord = PXCache<PRTaxRegistrationAttribute>.CreateCopy(taxRegistrationRecord);
						newRecord.TaxRegistrationID = newTaxRegistrationID;
						feinTaxAttribute.Insert(newRecord);
					}
				}
			}
		}

	}
}
