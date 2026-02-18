using System;
using PX.Data;
using System.Collections.Generic;
using System.Linq;
using System.Collections;
using PX.Objects.CA;

namespace PX.Objects.TX
{
	public class ECMPluginSelectorAttribute : PXCustomSelectorAttribute 
	{
		private static Type[] _interfaces = { typeof(TaxProvider.IExemptionCertificateProvider) };

		[PXHidden]
		public class ECMPlugin : PXBqlTable, IBqlTable
		{
			#region TaxPluginID
			public abstract class taxPluginID : PX.Data.BQL.BqlString.Field<taxPluginID> { }
			[PXDBString(15, IsUnicode = true, IsKey = true)]
			[PXUIField(DisplayName = "Provider ID ")]
			public virtual string TaxPluginID { get; set; }
			#endregion

			#region Description
			public abstract class description : PX.Data.BQL.BqlString.Field<description> { }
			[PXDBString(255, IsUnicode = true)]
			[PXUIField(DisplayName = "Description")]
			public virtual String Description { get; set; }
			#endregion
		}

		public ECMPluginSelectorAttribute()
			: base(typeof(ECMPlugin.taxPluginID), typeof(ECMPlugin.description))
		{
			DescriptionField = typeof(ECMPlugin.description);
		}

		protected IEnumerable GetRecords()
		{
			PXProviderTypeSelectorAttribute.ProviderRec[] eCMPlugins = PXProviderTypeSelectorAttribute.GetProviderRecs(_interfaces).ToArray();

			var taxPlugins = PXSelect<TaxPlugin>.Select(_Graph);
			List<ECMPlugin> list = new List<ECMPlugin>();

			if (taxPlugins.Count > 0)
			{
				foreach (TaxPlugin row in taxPlugins)
				{
					PXProviderTypeSelectorAttribute.ProviderRec provider = eCMPlugins?.
							FirstOrDefault(plugin => plugin.TypeName.Trim() == row.PluginTypeName.Trim());
					if (provider != null)
						list.Add(new ECMPlugin { TaxPluginID = row.TaxPluginID, Description = row.Description });
				}
			}
			foreach (ECMPlugin plugin in list)
				yield return plugin;
		}
	}
}
