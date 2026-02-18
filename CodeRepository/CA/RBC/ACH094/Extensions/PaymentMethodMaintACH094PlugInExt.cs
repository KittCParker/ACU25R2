using PX.Data;
using PX.RBCACH094PlugIn;
using PX.Objects.CA;
using System.Collections.Generic;
using System.Linq;
using PX.Objects.Common;
using SelectorType = PX.ACHPlugInBase.SelectorType;
using PX.Common;
using PX.Objects.Localizations.CA.RBC.ACH094.DirectDepositTypes;
using PX.Objects.Localizations.CA.RBC.ACH094.SettingsMapping;

namespace PX.Objects.Localizations.CA.RBC.ACH094.Extensions
{
	public class PaymentMethodMaintACH094PlugInExt : PXGraphExtension<PaymentMethodMaint>
	{
		public static bool IsActive() => PXAccess.FeatureInstalled<Objects.CS.FeaturesSet.canadianLocalization>();

		private bool IsRBCACHPlugIn() => Base.PaymentMethod.Current.APBatchExportPlugInTypeName == typeof(RBCACH094PlugIn.RBCACH094PlugIn).FullName;

		[PXMergeAttributes]
		[PXRemoveBaseAttribute(typeof(ACHExportMethod.ListAttribute))]
		[EFTExportMethod.List]
		public virtual void _(Events.CacheAttached<PaymentMethod.aPBatchExportMethod> e) { }

		protected virtual void _(Events.RowPersisting<PaymentMethodAccount> e)
		{
			if (e.Operation != PXDBOperation.Insert && e.Operation != PXDBOperation.Update)
			{
				return;
			}

			if (e.Row?.CashAccountID == null)
			{
				return;
			}

			if (PaymentMethodAccountHelper.CheckIfErrorExists<PaymentMethodAccount.cashAccountID>(e.Cache, e.Row, PXErrorLevel.RowError))
			{
				return;
			}

			CashAccount cashAccount = CashAccount.PK.Find(Base, e.Row.CashAccountID);
			if (cashAccount?.CuryID != "USD" && IsRBCACHPlugIn())
			{
				if (e.Cache.RaiseExceptionHandling<PaymentMethodAccount.cashAccountID>(e.Row, e.Row.CashAccountID,
					new PXSetPropertyException<PaymentMethodAccount.cashAccountID>(Messages.CA.CashAccountNominatedInUSDShouldBeSelected, PXErrorLevel.RowError)))
				{
					throw new PXRowPersistingException(typeof(PaymentMethodAccount.cashAccountID).Name, e.Row.CashAccountID, Messages.CA.CashAccountNominatedInUSDShouldBeSelected);
				}
			}
		}

		protected virtual void _(Events.RowUpdated<PaymentMethodAccount> e)
		{
			if (e.Row?.CashAccountID == null)
			{
				return;
			}


			if (PaymentMethodAccountHelper.CheckIfErrorExists<PaymentMethodAccount.cashAccountID>(e.Cache, e.Row, PXErrorLevel.RowError))
			{
				return;
			}

			CashAccount cashAccount = CashAccount.PK.Find(Base, e.Row.CashAccountID);
			if (cashAccount?.CuryID != RBCDefaults.USD && IsRBCACHPlugIn())
			{
				e.Cache.RaiseExceptionHandling<PaymentMethodAccount.cashAccountID>(e.Row, e.Row.CashAccountID,
					new PXSetPropertyException<PaymentMethodAccount.cashAccountID>(Messages.CA.CashAccountNominatedInUSDShouldBeSelected, PXErrorLevel.RowError));
			}
		}

		public delegate Dictionary<string, string> GetPlugInSettingsDelegate();

		/// Overrides <seealso cref="PaymentMethodMaint.GetPlugInSettings"/>
		[PXOverride]
		public Dictionary<string, string> GetPlugInSettings(
			GetPlugInSettingsDelegate base_GetPlugInSettings) // TODO: use generic delegate instead
		{

			var result = base_GetPlugInSettings();

			if (IsRBCACHPlugIn())
			{
				result.AddRange(ACH094PlugInSettingsMapping.Settings);
			}

			return result;
		}

		public delegate Dictionary<SelectorType?, string> GetPlugInSelectorTypesDelegate();

		/// Overrides <seealso cref="PaymentMethodMaint.GetPlugInSelectorTypes"/>
		[PXOverride]
		public Dictionary<SelectorType?, string> GetPlugInSelectorTypes(
			GetPlugInSelectorTypesDelegate base_GetPlugInSelectorTypes) // TODO: use generic delegate instead
		{
			var result = base_GetPlugInSelectorTypes();

			if (IsRBCACHPlugIn())
			{
				result.AddRange(ACH094PlugInSettingsMapping.SelectorTypes);
			}

			return result;
		}

		/// Overrides <see cref="PaymentMethodMaint.UpdatePlugInSettings(PaymentMethod)"/>
		[PXOverride] // TODO: use full overriding (include base method)
		public void UpdatePlugInSettings(PaymentMethod pm)
		{
			var isPluginSelected = pm.APBatchExportMethod == ACHExportMethod.PlugIn;
			if (isPluginSelected && !Base.aCHPlugInParameters.Any() && pm?.DirectDepositFileFormat == ACH094DirectDepositType.Code)
			{
				if (string.IsNullOrEmpty(pm.APBatchExportPlugInTypeName))
				{
					var copy = (PaymentMethod)Base.PaymentMethod.Cache.CreateCopy(pm);
					copy.APBatchExportPlugInTypeName = typeof(RBCACH094PlugIn.RBCACH094PlugIn).FullName;
					Base.PaymentMethod.Update(copy);
				}

				if (!IsRBCACHPlugIn() || pm?.DirectDepositFileFormat != ACH094DirectDepositType.Code)
				{
					return;
				}

				if (!Base.IsCopyPasteContext)
				{
					bool settingsExists = CheckIfEFTSettingsExists();
					if (!settingsExists)
					{
						AppendDefaultSettings(pm.DirectDepositFileFormat);
						AppendDefaultPlugInParameters();
					}
					else
					{
						if (CheckAcumaticaExportScenariosMapping(pm.DirectDepositFileFormat))
						{
							UpdateDetailsAccordingToPlugIn();
							AppendDefaultPlugInParameters(useExportScenarioMapping: true);
						}
						else
						{
							AppendDefaultPlugInParameters();
						}
					}
				}
			}
		}

		private void AppendDefaultPlugInParameters(bool useExportScenarioMapping = false) => Base.AppendDefaultPlugInParameters(DefaultPaymentMethodDetailsHelper.Dictionary.ToIntKey(), useExportScenarioMapping: useExportScenarioMapping);

		private bool CheckIfEFTSettingsExists() => Base.DetailsForCashAccount.Any() || Base.DetailsForVendor.Any();

		private bool CheckAcumaticaExportScenariosMapping(string directDepositFileFormat)
		{
			var defaultDetails = Base.DirectDepositService?.GetDefaults(directDepositFileFormat);
			var remSettings = defaultDetails.Where(m => m.UseFor == PaymentMethodDetailUsage.UseForCashAccount).ToDictionary(m => m.DetailID, m => m.Descr);
			var vendorSettings = defaultDetails.Where(m => m.UseFor == PaymentMethodDetailUsage.UseForVendor).ToDictionary(m => m.DetailID, m => m.Descr);

			try
			{
				foreach (PaymentMethodDetail detail in Base.DetailsForCashAccount.Select())
				{
					var id = detail.DetailID.Trim();
					if (remSettings[id] != detail.Descr.Trim())
					{
						return false;
					}
				}

				foreach (PaymentMethodDetail detail in Base.DetailsForVendor.Select())
				{
					var id = detail.DetailID.Trim();
					if (vendorSettings[id] != detail.Descr.Trim())
					{
						return false;
					}
				}
			}
			catch
			{
				return false;
			}

			return true;
		}

		private void AppendDefaultSettings(string directDepositFileFormat)
		{
			var details = Base.DirectDepositService?.GetDefaults(directDepositFileFormat);
			if (details != null)
			{
				foreach (var det in details)
				{
					Base.Details.Cache.Insert(det);
				}
			}
		}

		private void UpdateDetailsAccordingToPlugIn()
		{

		}
	}
}
