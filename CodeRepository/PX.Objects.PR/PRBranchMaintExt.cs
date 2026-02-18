using PX.Data;
using PX.Data.BQL;
using PX.Data.BQL.Fluent;
using PX.Objects.CR;
using PX.Objects.CS;
using PX.Objects.GL;
using PX.Objects.GL.DAC;
using System;
using System.Linq;
using static PX.Objects.CS.BranchMaint;

namespace PX.Objects.PR
{
	/// <exclude/>
	public class PRBranchMaintExt_TaxSettingByBranchesExtension : TaxSettingByBranchesExtension<BranchMaint>
	{
		public static bool IsActive() => IsExtensionActive();

		/// Overrides <seealso cref="PXGraph.PrePersist"/>
		[PXOverride]
		public bool PrePersist(
			Func<bool> base_PrePersist)
		{
			var branchBAccount = Base.BAccount.Current;

			if (branchBAccount != null)
			{
				if (!string.IsNullOrEmpty(branchBAccount.TaxRegistrationID))
				{
					InsertTaxIDIfMissing(Base, TaxRegistration, branchBAccount.TaxRegistrationID);
				}

				PXCache cache = Base.BAccount.Cache;
				var oldTaxRegistrationID = (string)cache.GetValueOriginal<BranchBAccount.taxRegistrationID>(branchBAccount);

				if (!string.IsNullOrEmpty(oldTaxRegistrationID) && oldTaxRegistrationID != branchBAccount.TaxRegistrationID)
				{
					RemoveTaxIDIfUnusedForBranch(Base, TaxRegistration, TaxRegistrationAttribute, oldTaxRegistrationID, branchBAccount.TaxRegistrationID);
				}
			}

			return base_PrePersist();
		}

		protected virtual void _(Events.RowPersisted<BranchBAccount> e)
		{
			var branchBAccount = e.Row;

			if (branchBAccount == null || e.TranStatus != PXTranStatus.Open || e.Operation != PXDBOperation.Insert)
			{
				return;
			}

			var taxCodeAttributeList = SelectFrom<PRTaxCodeAttribute>
				.Where<PRTaxCodeAttribute.settingLevel.IsEqual<SettingLevel.branch>>.View.Select(Base).ToList();

			foreach (PRTaxCodeAttribute taxCodeAttribute in taxCodeAttributeList)
			{
				PREntityTaxCodeAttribute entityTaxCodeAttribute = new PREntityTaxCodeAttribute
				{
					TaxID = taxCodeAttribute.TaxID,
					SettingName = taxCodeAttribute.SettingName,
					EntityID = branchBAccount.BAccountID,
					EntityType = SettingLevel.Branch,
					Value = taxCodeAttribute.Value
				};

				EntityTaxCodeAttribute.Insert(entityTaxCodeAttribute);
			}

			var companyTaxAttributeList = SelectFrom<PRCompanyTaxAttribute>
				.Where<PRCompanyTaxAttribute.settingLevel.IsEqual<SettingLevel.branch>>.View.Select(Base).ToList();

			foreach (PRCompanyTaxAttribute companyTaxAttribute in companyTaxAttributeList)
			{
				PREntityCompanyTaxAttribute entityCompanyTaxAttribute = new PREntityCompanyTaxAttribute
				{
					SettingName = companyTaxAttribute.SettingName,
					EntityID = branchBAccount.BAccountID,
					EntityType = SettingLevel.Branch,
					Value = companyTaxAttribute.Value
				};

				EntityCompanyTaxAttribute.Insert(entityCompanyTaxAttribute);
			}
		}

		protected virtual void _(Events.RowDeleted<BranchBAccount> e)
		{
			var branchBAccount = e.Row;

			if (branchBAccount == null)
				return;

			var entityTaxCodeAttributeList = SelectFrom<PREntityTaxCodeAttribute>
				.Where<PREntityTaxCodeAttribute.entityID.IsEqual<P.AsInt>>.View.Select(Base, branchBAccount.BAccountID).ToList();

			foreach (PREntityTaxCodeAttribute entityTaxCodeAttribute in entityTaxCodeAttributeList)
			{
				EntityTaxCodeAttribute.Delete(entityTaxCodeAttribute);
			}

			var entityCompanyTaxAttributeList = SelectFrom<PREntityCompanyTaxAttribute>
				.Where<PREntityCompanyTaxAttribute.entityID.IsEqual<P.AsInt>>.View.Select(Base, branchBAccount.BAccountID).ToList();

			foreach (PREntityCompanyTaxAttribute entityTaxCodeAttribute in entityCompanyTaxAttributeList)
			{
				EntityCompanyTaxAttribute.Delete(entityTaxCodeAttribute);
			}
		}

		protected virtual void _(Events.RowSelected<BranchBAccount> e)
		{
			if (e.Row == null)
			{
				return;
			}

			PXUIFieldAttribute.SetEnabled<BranchBAccount.registeredEntityForReporting>(e.Cache, e.Row, e.Row.TaxRegistrationID != null);
		}

		protected virtual void _(Events.FieldVerifying<BranchBAccount, BranchBAccount.taxRegistrationID> e)
		{
			if (e.Row == null || e.OldValue == e.NewValue || e.Row.RegisteredEntityForReporting == false)
			{
				return;
			}

			if (e.Row.RegisteredEntityForReporting == true && e.NewValue == null)
			{
				e.NewValue = e.OldValue;
				e.Cancel = true;

				return;
			}

			string newTaxRegID = (string)e.NewValue;

			if (newTaxRegID != null)
			{
				var branchesWithSameEINAsMain = SelectFrom<Branch>
							.InnerJoin<BAccount>.On<Branch.FK.BAccount>
						.Where<BAccount.taxRegistrationID.IsEqual<P.AsString>
							.And<BAccount.registeredEntityForReporting.IsEqual<True>>>.View.SelectWindowed(Base, 0, 1, newTaxRegID).TopFirst;

				var organizationWithSameEINAsMain = SelectFrom<Organization>
							.InnerJoin<Override.BAccount>.On<Organization.FK.BAccount>
						.Where<Override.BAccount.taxRegistrationID.IsEqual<P.AsString>
							.And<Override.BAccount.registeredEntityForReporting.IsEqual<True>>>.View.SelectWindowed(Base, 0, 1, newTaxRegID).TopFirst;

				if (branchesWithSameEINAsMain != null || organizationWithSameEINAsMain != null)
				{
					string entityName = branchesWithSameEINAsMain != null ? branchesWithSameEINAsMain.AcctName : organizationWithSameEINAsMain?.OrganizationName;

					e.NewValue = e.OldValue;
					e.Cancel = true;

					e.Cache.RaiseExceptionHandling<BranchBAccount.taxRegistrationID>(
						e.Row,
						e.OldValue,
						new PXSetPropertyException(e.Row, Messages.AnotherRegisteredEntityHasTheSameTaxRegID, PXErrorLevel.Error, entityName));
				}
			}
		}

		protected virtual void _(Events.FieldVerifying<BranchBAccount, BranchBAccount.registeredEntityForReporting> e)
		{
			if (e.Row == null || e.OldValue == e.NewValue)
			{
				return;
			}

			bool? checkboxState = (bool?)e.NewValue;

			if (checkboxState == true)
			{
				var branchesWithSameEINAsMain = SelectFrom<Branch>
							.InnerJoin<BAccount>.On<Branch.FK.BAccount>
						.Where<BAccount.taxRegistrationID.IsEqual<P.AsString>
							.And<BAccount.registeredEntityForReporting.IsEqual<True>>>.View.SelectWindowed(Base, 0, 1, e.Row.TaxRegistrationID).TopFirst;

				var organizationWithSameEINAsMain = SelectFrom<Organization>
							.InnerJoin<Override.BAccount>.On<Organization.FK.BAccount>
						.Where<Override.BAccount.taxRegistrationID.IsEqual<P.AsString>
							.And<Override.BAccount.registeredEntityForReporting.IsEqual<True>>>.View.SelectWindowed(Base, 0, 1, e.Row.TaxRegistrationID).TopFirst;

				if (branchesWithSameEINAsMain != null || organizationWithSameEINAsMain != null)
				{
					string entityName = branchesWithSameEINAsMain != null ? branchesWithSameEINAsMain.AcctName : organizationWithSameEINAsMain?.OrganizationName;

					e.NewValue = e.OldValue;
					e.Cancel = true;

					e.Cache.RaiseExceptionHandling<BranchBAccount.registeredEntityForReporting>(
						e.Row,
						e.OldValue,
						new PXSetPropertyException(e.Row, Messages.CannotSetAsRegisteredEntity, PXErrorLevel.Error, entityName));
				}
			}
		}
	}
}
