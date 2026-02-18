using PX.Data;
using PX.Objects.CS;
using PX.Objects.TX;
using PX.Objects.CS.DAC;
using PX.Objects.GL.DAC;
using PX.Data.BQL.Fluent;
using PX.Objects.PR;
using System;

namespace PX.Objects.Localizations.CA
{
	public class OrganizationMaintExt : PXGraphExtension<OrganizationMaint>
    {
        #region IsActive

        public static bool IsActive()
        {
            return PXAccess.FeatureInstalled<FeaturesSet.canadianLocalization>() || PXAccess.FeatureInstalled<FeaturesSet.payrollCAN>();
        }

		#endregion

		#region Constants
		private const string CanadaCountryID = "CA";
		#endregion

		#region Views

		public SelectFrom<CanadianOrganizationSettings>.
			LeftJoin<Organization>.On<CanadianOrganizationSettings.organizationID.IsEqual<Organization.organizationID>>.
			Where<CanadianOrganizationSettings.organizationID.IsEqual<Organization.organizationID.FromCurrent>>.View
			T5018Settings;
		#endregion

		#region Event Handlers		
		protected virtual void TaxRegistration_TaxID_FieldVerifying(PXCache sender, PXFieldVerifyingEventArgs e)
        {
            TaxRegistration row = e.Row as TaxRegistration;
            if (row == null)
            {
                return;
            }

            string taxID = e.NewValue as string;
            if (string.IsNullOrWhiteSpace(taxID))
            {
                throw new PXSetPropertyException<TaxRegistration.taxID>(Messages.Common.CannotBeEmpty);
            }

            // Do not use PXSelectorAttribute.Select, there's currently an issue on Acumatica's side
            // (https://jira.acumatica.com/browse/AC-57782) and the data of an extension field is
            // accessible only to the first user session that reads it.
            //
            // Technically, no problem is caused here, but used PXSelect<> anyway to be consistent throughout
            // the project.
            //
            //Tax tax = PXSelectorAttribute.Select<TaxRegistration.taxID>(sender, row, taxID) as Tax;

            Tax tax = PXSelect<Tax,
                Where<Tax.taxID,
                    Equal<Required<Tax.taxID>>>>
                .Select(sender.Graph, taxID);

            if (tax == null)
            {
                throw new PXSetPropertyException<TaxRegistration.taxID>(Messages.Common.CannotBeFound, taxID);
            }

        }

		protected virtual void _(Events.FieldDefaulting<CanadianOrganizationSettings.t5018ReportingYear> e) => e.NewValue = CanadianOrganizationSettings.t5018ReportingYear.FiscalYear;

		protected void _(Events.FieldUpdated<CanadianOrganizationSettings.t5018ReportingYear> e)
		{
			if (e.NewValue != e.OldValue)
			{
				if (SelectFrom<T5018MasterTable>.Where<T5018MasterTable.organizationID.IsEqual<OrganizationBAccount.organizationID.FromCurrent>>.View.SelectMultiBound(this.Base, null, null).Count == 0)
					T5018Settings.Ask(Messages.T5018Messages.TaxYear, MessageButtons.OK);
				else
				{
					T5018Settings.Ask(Messages.T5018Messages.TaxYearImmutable, MessageButtons.OK);
					e.Cache.SetValue<CanadianOrganizationSettings.t5018ReportingYear>(e.Row, e.OldValue);
				}
			}			
		}

		protected void _(Events.FieldUpdated<Organization.organizationLocalizationCode> e)
		{
			if (LocalizationServiceExtensions.LocalizationEnabled<FeaturesSet.canadianLocalization>(((string)e.NewValue)?.Trim()))
			{
				var org = e.Row as Organization;
				if (CanadianOrganizationSettings.PK.Find(Base, org.OrganizationID) == null)
				{
					T5018Settings.Cache.Clear();
					T5018Settings.Cache.Insert(new CanadianOrganizationSettings()
					{
						OrganizationID = org.OrganizationID
					});
					T5018Settings.Cache.Normalize();
				}
			}
		}

		protected virtual void _(Events.RowSelected<Organization> e)
		{
			if (e.Row != null && e.Cache.Current == e.Row)
			{
				PXCache TaxReportingAccount = Base.Caches[typeof(PRTaxReportingAccount)];
				T5018Settings.AllowSelect = LocalizationServiceExtensions.LocalizationEnabled<FeaturesSet.canadianLocalization>(e.Row.OrganizationLocalizationCode?.Trim());
				TaxReportingAccount.AllowSelect = true;

				bool T5018Flags = PXAccess.FeatureInstalled<FeaturesSet.canadianLocalization>() && LocalizationServiceExtensions.LocalizationEnabled<FeaturesSet.canadianLocalization>(e.Row.OrganizationLocalizationCode?.Trim());
				bool CanPayrollFlags = PXAccess.FeatureInstalled<FeaturesSet.payrollCAN>() && !e.Row.FileTaxesByBranches.Value;

				ShowHideField<CanadianOrganizationSettings.transmitterNumber>(T5018Settings.Cache, T5018Flags);
				ShowHideField<CanadianOrganizationSettings.programNumber>(T5018Settings.Cache, T5018Flags);
				ShowHideField<CanadianOrganizationSettings.t5018ReportingYear>(T5018Settings.Cache, T5018Flags);

				ShowHideField<PRTaxReportingAccount.craPayrollAccountNumber>(TaxReportingAccount, CanPayrollFlags || (T5018Flags && !e.Row.FileTaxesByBranches.Value));
				ShowHideField<PRTaxReportingAccount.t4ContactID>(TaxReportingAccount, CanPayrollFlags);
				ShowHideField<PRTaxReportingAccount.rl1IdentificationNumber>(TaxReportingAccount, CanPayrollFlags);
				ShowHideField<PRTaxReportingAccount.rl1FileNumber>(TaxReportingAccount, CanPayrollFlags);
				ShowHideField<PRTaxReportingAccount.rl1QuebecEnterpriseNumber>(TaxReportingAccount, CanPayrollFlags);
				ShowHideField<PRTaxReportingAccount.rl1QuebecTransmitterNumber>(TaxReportingAccount, CanPayrollFlags);
			}
		}

		private void ShowHideField<T>(PXCache cache, bool status) where T : PX.Data.IBqlField
		{
			PXUIFieldAttribute.SetVisible<T>(cache, null, status);
			PXUIFieldAttribute.SetEnabled<T>(cache, null, status);
		}
		#endregion
	}

}
