using PX.Data;
using PX.Data.BQL;
using PX.Data.BQL.Fluent;
using PX.Objects.CR;
using PX.Objects.CS;
using PX.Objects.CS.DAC;
using PX.Objects.GL;
using PX.Objects.GL.DAC;
using System;
using System.Linq;

namespace PX.Objects.PR
{
	/// <exclude/>
	public class PROrganizationMaintExt_TaxSettingByBranchesExtension : TaxSettingByBranchesExtension<OrganizationMaint>
	{
		public static bool IsActive() => IsExtensionActive();

		/// Overrides <seealso cref="PXGraph.PrePersist"/>
		[PXOverride]
		public bool PrePersist(
			Func<bool> base_PrePersist)
		{
			var organizationBAccount = Base.BAccount.Current;

			if (organizationBAccount != null)
			{
				if (!string.IsNullOrEmpty(organizationBAccount.TaxRegistrationID))
				{
					InsertTaxIDIfMissing(Base, TaxRegistration, organizationBAccount.TaxRegistrationID);
				}

				PXCache cache = Base.BAccount.Cache;
				var oldTaxRegistrationID = (string)cache.GetValueOriginal<OrganizationBAccount.taxRegistrationID>(organizationBAccount);

				if (!string.IsNullOrEmpty(oldTaxRegistrationID) && oldTaxRegistrationID != organizationBAccount.TaxRegistrationID)
				{
					RemoveTaxIDIfUnusedForOrganization(Base, TaxRegistration, TaxRegistrationAttribute, oldTaxRegistrationID, organizationBAccount.TaxRegistrationID);
				}
			}

			return base_PrePersist();
		}

		protected virtual void _(Events.RowPersisted<OrganizationBAccount> e)
		{
			OrganizationBAccount orgBAccount = e.Row;

			if (orgBAccount == null || e.TranStatus != PXTranStatus.Open || e.Operation != PXDBOperation.Insert)
			{
				return;
			}

			var taxCodeAttributeList = SelectFrom<PRTaxCodeAttribute>
				.Where<PRTaxCodeAttribute.settingLevel.IsEqual<SettingLevel.company>>.View.Select(Base).ToList();

			foreach (PRTaxCodeAttribute taxCodeAttribute in taxCodeAttributeList)
			{
				PREntityTaxCodeAttribute entityTaxCodeAttribute = new PREntityTaxCodeAttribute
				{
					TaxID = taxCodeAttribute.TaxID,
					SettingName = taxCodeAttribute.SettingName,
					EntityID = orgBAccount.BAccountID,
					EntityType = SettingLevel.Company,
					Value = taxCodeAttribute.Value
				};

				EntityTaxCodeAttribute.Insert(entityTaxCodeAttribute);
			}

			var companyTaxAttributeList = SelectFrom<PRCompanyTaxAttribute>
				.Where<PRCompanyTaxAttribute.settingLevel.IsEqual<SettingLevel.company>>.View.Select(Base).ToList();

			foreach (PRCompanyTaxAttribute companyTaxAttribute in companyTaxAttributeList)
			{
				PREntityCompanyTaxAttribute entityCompanyTaxAttribute = new PREntityCompanyTaxAttribute
				{
					SettingName = companyTaxAttribute.SettingName,
					EntityID = orgBAccount.BAccountID,
					EntityType = SettingLevel.Company,
					Value = companyTaxAttribute.Value
				};

				EntityCompanyTaxAttribute.Insert(entityCompanyTaxAttribute);
			}
		}

		protected virtual void _(Events.RowDeleted<OrganizationBAccount> e)
		{
			OrganizationBAccount orgBAccount = e.Row;

			if (orgBAccount == null)
				return;

			var entityTaxCodeAttributeList = SelectFrom<PREntityTaxCodeAttribute>
				.Where<PREntityTaxCodeAttribute.entityID.IsEqual<P.AsInt>>.View.Select(Base, orgBAccount.BAccountID).ToList();

			foreach (PREntityTaxCodeAttribute entityTaxCodeAttribute in entityTaxCodeAttributeList)
			{
				EntityTaxCodeAttribute.Delete(entityTaxCodeAttribute);
			}

			var entityCompanyTaxAttributeList = SelectFrom<PREntityCompanyTaxAttribute>
				.Where<PREntityCompanyTaxAttribute.entityID.IsEqual<P.AsInt>>.View.Select(Base, orgBAccount.BAccountID).ToList();

			foreach (PREntityCompanyTaxAttribute entityTaxCodeAttribute in entityCompanyTaxAttributeList)
			{
				EntityCompanyTaxAttribute.Delete(entityTaxCodeAttribute);
			}
		}

		protected virtual void _(Events.RowSelected<OrganizationBAccount> e)
		{
			if (e.Row == null)
			{
				return;
			}

			PXUIFieldAttribute.SetEnabled<OrganizationBAccount.registeredEntityForReporting>(e.Cache, e.Row, e.Row.TaxRegistrationID != null);
		}

		protected virtual void _(Events.FieldVerifying<OrganizationBAccount, OrganizationBAccount.taxRegistrationID> e)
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
				var organizationWithSameEINAsMain = SelectFrom<Organization>
							.InnerJoin<BAccount>.On<Organization.FK.BAccount>
						.Where<BAccount.taxRegistrationID.IsEqual<P.AsString>
							.And<BAccount.registeredEntityForReporting.IsEqual<True>>>.View.SelectWindowed(Base, 0, 1, newTaxRegID).TopFirst;

				var branchesWithSameEINAsMain = SelectFrom<Branch>
							.InnerJoin<Override.BAccount>.On<Branch.FK.BAccount>
						.Where<Override.BAccount.taxRegistrationID.IsEqual<P.AsString>
							.And<Override.BAccount.registeredEntityForReporting.IsEqual<True>>>.View.SelectWindowed(Base, 0, 1, newTaxRegID).TopFirst;

				if (organizationWithSameEINAsMain != null || branchesWithSameEINAsMain != null)
				{
					string entityName = organizationWithSameEINAsMain != null ? organizationWithSameEINAsMain.OrganizationName : branchesWithSameEINAsMain?.AcctName;

					e.NewValue = e.OldValue;
					e.Cancel = true;

					e.Cache.RaiseExceptionHandling<OrganizationBAccount.taxRegistrationID>(
						e.Row,
						e.OldValue,
						new PXSetPropertyException(e.Row, Messages.AnotherRegisteredEntityHasTheSameTaxRegID, PXErrorLevel.Error, entityName));
				}
			}
		}

		protected virtual void _(Events.FieldVerifying<OrganizationBAccount, OrganizationBAccount.registeredEntityForReporting> e)
		{
			if (e.Row == null || e.OldValue == e.NewValue)
			{
				return;
			}

			bool? checkboxState = (bool?)e.NewValue;

			if (checkboxState == true)
			{
				var organizationWithSameEINAsMain = SelectFrom<Organization>
							.InnerJoin<BAccount>.On<Organization.FK.BAccount>
						.Where<BAccount.taxRegistrationID.IsEqual<P.AsString>
							.And<BAccount.registeredEntityForReporting.IsEqual<True>>>.View.SelectWindowed(Base, 0, 1, e.Row.TaxRegistrationID).TopFirst;

				var branchesWithSameEINAsMain = SelectFrom<Branch>
						.InnerJoin<Override.BAccount>.On<Branch.FK.BAccount>
					.Where<Override.BAccount.taxRegistrationID.IsEqual<P.AsString>
						.And<Override.BAccount.registeredEntityForReporting.IsEqual<True>>>.View.SelectWindowed(Base, 0, 1, e.Row.TaxRegistrationID).TopFirst;

				if (organizationWithSameEINAsMain != null || branchesWithSameEINAsMain != null)
				{
					string entityName = organizationWithSameEINAsMain != null ? organizationWithSameEINAsMain.OrganizationName : branchesWithSameEINAsMain?.AcctName;

					e.NewValue = e.OldValue;
					e.Cancel = true;

					e.Cache.RaiseExceptionHandling<OrganizationBAccount.registeredEntityForReporting>(
						e.Row,
						e.OldValue,
						new PXSetPropertyException(e.Row, Messages.CannotSetAsRegisteredEntity, PXErrorLevel.Error, entityName));
				}
			}
		}
	}
}

