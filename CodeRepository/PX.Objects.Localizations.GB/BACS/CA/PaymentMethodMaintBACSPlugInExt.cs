using PX.Data;
using PX.Objects.CA;
using System.Collections.Generic;
using System.Linq;
using PX.Objects.Common;
using SelectorType = PX.ACHPlugInBase.SelectorType;
using PX.Common;
using PX.Objects.Localizations.GB.BACS.CA;
using PX.Objects.CS;
using PX.Objects.Localizations.GB;

namespace PX.Objects.Localizations.CA
{
	public class PaymentMethodMaintBACSPlugInExt : PXGraphExtension<PaymentMethodMaint>
	{
		public static bool IsActive() => PXAccess.FeatureInstalled<FeaturesSet.uKLocalization>();

		private bool IsBACSHSBCPlugIn() => Base.PaymentMethod.Current.APBatchExportPlugInTypeName == typeof(PX.BACSHSBCPlugIn.BACSHSBCPlugIn).FullName;

		private bool IsBACSLloydsPlugIn() => Base.PaymentMethod.Current.APBatchExportPlugInTypeName == typeof(PX.BACSLloydsPlugIn.BACSLloydsPlugIn).FullName;

		[PXMergeAttributes]
		[PXRemoveBaseAttribute(typeof(ACHExportMethod.ListAttribute))]
		[BACSExportMethod.List]
		public virtual void _(Events.CacheAttached<PaymentMethod.aPBatchExportMethod> e) { }

		public virtual void _(Events.RowSelected<PaymentMethod> e)
		{
			PXUIFieldAttribute.SetVisible<PlugInFilter.showAllSettings>(Base.plugInFilter.Cache, Base.plugInFilter.Current, !IsBACSHSBCPlugIn() && !IsBACSLloydsPlugIn());
		}

		public delegate Dictionary<string, string> GetPlugInSettingsDelegate();

		/// Overrides <seealso cref="PaymentMethodMaint.GetPlugInSettings"/>
		[PXOverride]
		public Dictionary<string, string> GetPlugInSettings(
			GetPlugInSettingsDelegate base_GetPlugInSettings) // TODO: use generic delegate instead
		{

			var result = base_GetPlugInSettings();

			if (IsBACSHSBCPlugIn())
			{
				result.AddRange(BACSHSBCPlugInSettingsMapping.Settings);
			}

			if(IsBACSLloydsPlugIn())
			{
				result.AddRange(BACSLloydsPlugInSettingsMapping.Settings);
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

			if (IsBACSHSBCPlugIn())
			{
				result.AddRange(BACSHSBCPlugInSettingsMapping.SelectorTypes);
			}

			if (IsBACSLloydsPlugIn())
			{
				result.AddRange(BACSLloydsPlugInSettingsMapping.SelectorTypes);
			}

			return result;
		}

		/// Overrides <seealso cref="PaymentMethodMaint.UpdatePlugInSettings(PaymentMethod)"/>
		[PXOverride] // TODO: use full overriding (include base method)
		public void UpdatePlugInSettings(PaymentMethod pm)
		{
			var isPluginSelected = pm.APBatchExportMethod == ACHExportMethod.PlugIn;
			if (isPluginSelected && !Base.aCHPlugInParameters.Any() && (pm?.DirectDepositFileFormat ?? string.Empty)
																	.IsIn(HSBCDirectDepositType.Code, LloydsDirectDepositType.Code))
			{
				if (string.IsNullOrEmpty(pm.APBatchExportPlugInTypeName))
				{
					var copy = (PaymentMethod)Base.PaymentMethod.Cache.CreateCopy(pm);
					copy.APBatchExportPlugInTypeName = GetAPBatchExportPlugInTypeName(pm.DirectDepositFileFormat);
					Base.PaymentMethod.Update(copy);
				}

				if (!(IsBACSHSBCPlugIn() || IsBACSLloydsPlugIn()) || !(pm?.DirectDepositFileFormat == HSBCDirectDepositType.Code
									|| pm?.DirectDepositFileFormat == LloydsDirectDepositType.Code))
				{
					return;
				}

				if (!Base.IsCopyPasteContext)
				{
					bool settingsExists = CheckIfBACSSettingsExists();
					if (!settingsExists)
					{
						AppendDefaultSettings(pm.DirectDepositFileFormat);
						AppendDefaultPlugInParameters(pm.DirectDepositFileFormat);
					}
					else
					{
						if (CheckAcumaticaExportScenariosMapping(pm.DirectDepositFileFormat))
						{
							UpdateDetailsAccordingToPlugIn();
							AppendDefaultPlugInParameters(pm.DirectDepositFileFormat, useExportScenarioMapping: true);
						}
						else
						{
							AppendDefaultPlugInParameters(pm.DirectDepositFileFormat);
						}
					}
				}
			}
		}

		private string GetAPBatchExportPlugInTypeName(string directDepositFileFormat)
		{
			switch (directDepositFileFormat)
			{
				case HSBCDirectDepositType.Code:
					return typeof(BACSHSBCPlugIn.BACSHSBCPlugIn).FullName;
				case LloydsDirectDepositType.Code:
					return typeof(BACSLloydsPlugIn.BACSLloydsPlugIn).FullName;
			}

			throw new PXException(PX.Objects.CA.Messages.DirectDepositFileFormatIsNotSupported);
		}


		private void AppendDefaultPlugInParameters(string directDepositFileFormat, bool useExportScenarioMapping = false)
		{
			switch (directDepositFileFormat)
			{
				case HSBCDirectDepositType.Code:
					Base.AppendDefaultPlugInParameters(PX.BACSHSBCPlugIn.DefaultPaymentMethodDetailsHelper.DictionaryOfInt(), useExportScenarioMapping: useExportScenarioMapping);
					return;
				case LloydsDirectDepositType.Code:
					Base.AppendDefaultPlugInParameters(PX.BACSLloydsPlugIn.DefaultPaymentMethodDetailsHelper.DictionaryOfInt(), useExportScenarioMapping: useExportScenarioMapping);
					return;
			}

			throw new PXException(PX.Objects.CA.Messages.DirectDepositFileFormatIsNotSupported);
			
		}

		private bool CheckIfBACSSettingsExists() => Base.DetailsForCashAccount.Any() || Base.DetailsForVendor.Any();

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
