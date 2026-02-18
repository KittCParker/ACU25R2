using System;
using System.Collections.Generic;
using System.Linq;
using PX.Data;
using PX.Objects.AP;
using PX.Objects.AR;
using PX.Objects.EP;
using PX.Objects.IN;

namespace PX.Objects.PM
{
	public sealed class PMOptionsProviderForFormulaEditorAttribute : PXFormulaEditor.OptionsProviderAttribute
	{
		private static readonly string[] DefaultParameters =
		{
			"Rate",
			"Price"
		};

		private static readonly Type[] DefaultTypes =
		{
			typeof(PMAccountGroup),
			typeof(PMBudget),
			typeof(PMProject),
			typeof(PMTask),
			typeof(PMTran),
			typeof(Customer),
			typeof(EPEmployee),
			typeof(InventoryItem),
			typeof(Vendor),
			typeof(AccessInfo)
		};

		private readonly string[] _parameters;
		private readonly Type[] _types;

		public PMOptionsProviderForFormulaEditorAttribute()
		{
			_parameters = DefaultParameters;
			_types = DefaultTypes;
		}

		public PMOptionsProviderForFormulaEditorAttribute(string[] parameters, params Type[] types)
		{
			_parameters = parameters ?? Array.Empty<string>();
			_types = types ?? Array.Empty<Type>();
		}

		public override void ChangeOptionsSet(PXGraph graph, ISet<FormulaOption> options)
		{
			if (graph == null) return;
			if (options == null) return;

			string objectsRoot = PXLocalizer.Localize(Common.Messages.Objects);
			string paramsRoot = PXLocalizer.Localize(Common.Messages.Parameters);

			var dedup = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

			foreach (string p in _parameters.Where(s => !string.IsNullOrWhiteSpace(s)))
			{
				string value = $"@{p}";
				if (dedup.Add(value))
					options.Add(new FormulaOption { Category = paramsRoot, Value = value });
			}

			foreach (Type dac in _types.Where(t => t != null))
			{
				try
				{
                    graph.EnsureCachePersistence(dac);
                    PXCache cache = graph.Caches[dac];
					if (cache == null) continue;

					string category = $"{objectsRoot}/{dac.Name}";

					foreach (string field in cache.Fields)
					{
						string value = $"[{dac.Name}.{field}]";
						if (dedup.Add(value))
							options.Add(new FormulaOption { Category = category, Value = value });
					}
				}
				catch (Exception ex)
				{
					PXTrace.WriteError(ex.ToString());
				}
			}
		}
	}
}
