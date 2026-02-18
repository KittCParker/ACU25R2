using PX.ACHPlugInBase;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Web.Compilation;

namespace PX.Objects.CA
{
	public static class PaymentMethodMaintHelper
	{
		public static bool IsACHPlugIn(this PaymentMethodMaint graph) => graph.PaymentMethod.Current?.APBatchExportPlugInTypeName == ACHPlugInTypeAttribute.USACHPlugInType;
		public static IEnumerable<IACHPlugInParameter> GetParametersOfSelectedPlugIn(this PaymentMethodMaint graph)
		{
			var plugIn = graph.PaymentMethod.Current?.APBatchExportPlugInTypeName;

			if (string.IsNullOrEmpty(plugIn))
			{
				return Enumerable.Empty<ACHPlugInParameter>();
			}

			Type plugInType = PXBuildManager.GetType(plugIn, true);
			var plugInInstance = Activator.CreateInstance(plugInType) as PX.ACHPlugInBase.IACHPlugIn;

			return plugInInstance.GetACHPlugInParameters();
		}
		public static HashSet<string> GetRemittenceDetailsID(this PaymentMethodMaint graph)
		{
			var detailsID = new HashSet<string>();

			foreach (PaymentMethodDetail detail in graph.DetailsForCashAccount.Select())
			{
				var id = detail.DetailID.Trim();
				detailsID.Add(id);
			}

			return detailsID;
		}

		public static HashSet<string> GetVendorDetailsID(this PaymentMethodMaint graph, bool selectRemittanceOnly = false)
		{
			var detailsID = new HashSet<string>();

			foreach (PaymentMethodDetail detail in graph.DetailsForVendor.Select())
			{
				var id = detail.DetailID.Trim();
				detailsID.Add(id);
			}

			return detailsID;
		}

		public static void AppendDefaultPlugInParameters(this PaymentMethodMaint graph, Dictionary<int, string> mapping, bool useExportScenarioMapping = false)
		{
			var rsIDs = graph.GetRemittenceDetailsID();
			var viIDs = graph.GetVendorDetailsID();

			var existingParameters = graph.PlugInParameters
				.Select()
				.FirstTableItems
				.ToDictionary(x => x.ParameterID.ToUpper(), x => x as IACHPlugInParameter);

			foreach (var sourceParameter in graph.GetParametersOfSelectedPlugIn())
			{
				bool parameterExists = existingParameters.TryGetValue(sourceParameter.ParameterID.ToUpper(), out IACHPlugInParameter existingParameter);

				string value = GetParameterValue(mapping, useExportScenarioMapping, rsIDs, viIDs, sourceParameter);

				var parameter = CreateOrCopyParameter(sourceParameter, existingParameter, value);

				if (parameterExists)
				{
					graph.aCHPlugInParameters.Update(parameter);
				}
				else
				{
					graph.aCHPlugInParameters.Insert(parameter);
				}
			}
		}

		private static ACHPlugInParameter CreateOrCopyParameter(IACHPlugInParameter sourceParameter, IACHPlugInParameter targetParameter, string parameterValue)
		{
			if (targetParameter == null)
			{
				targetParameter = new ACHPlugInParameter();
			}
			targetParameter.ParameterID = sourceParameter.ParameterID.ToUpper();
			targetParameter.ParameterCode = sourceParameter.ParameterCode;
			targetParameter.Description = sourceParameter.Description;
			targetParameter.Order = sourceParameter.Order;
			targetParameter.Required = sourceParameter.Required;
			targetParameter.Type = sourceParameter.Type;
			targetParameter.UsedIn = sourceParameter.UsedIn;
			targetParameter.Visible = sourceParameter.Visible;
			targetParameter.IsGroupHeader = sourceParameter.IsGroupHeader;
			targetParameter.IsAvailableInShortForm = sourceParameter.IsAvailableInShortForm;
			targetParameter.DataElementSize = sourceParameter.DataElementSize;
			targetParameter.IsFormula = sourceParameter.IsFormula;
			targetParameter.Value = parameterValue;

			return targetParameter as ACHPlugInParameter;
		}

		private static string GetParameterValue(Dictionary<int, string> mapping, bool useExportScenarioMapping, HashSet<string> rsIDs, HashSet<string> viIDs, IACHPlugInParameter param)
		{
			var detailIDs = param.Type == (int)SelectorType.RemittancePaymentMethodDetail ? rsIDs : new HashSet<string>();
			detailIDs = param.Type == (int)SelectorType.VendorPaymentMethodDetail ? viIDs : detailIDs;

			if (param.DetailMapping.HasValue &&
				mapping.TryGetValue(param.DetailMapping.Value, out var mappingID)
				&& detailIDs.Contains(mappingID))
			{
				if (useExportScenarioMapping)
				{
					if (param.ExportScenarioMapping.HasValue &&
					mapping.TryGetValue(param.ExportScenarioMapping.Value, out var scenarioMappingID)
					&& detailIDs.Contains(scenarioMappingID))
					{
						return scenarioMappingID;
					}
					else
					{
						return mappingID;
					}
				}
				else
				{
					return mappingID;
				}
			}
			else
			{
				return param.Value;
			}
		}
	}
}
