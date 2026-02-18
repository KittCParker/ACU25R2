using System.Collections.Generic;
using PX.Data;
using PX.Objects.CS;

namespace PX.Objects.IN
{
	public class CostLayerType
	{
		public const string Normal = "N";
		public const string Project = "P";
		public const string Special = "S";
		public const string Production = "R";

		public class normal : Data.BQL.BqlString.Constant<normal>
		{
			public normal() : base(Normal) {; }
		}
		public class project : Data.BQL.BqlString.Constant<project>
		{
			public project() : base(Project) {; }
		}
		public class special : Data.BQL.BqlString.Constant<special>
		{
			public special() : base(Special) {; }
		}

		public class production : Data.BQL.BqlString.Constant<production>
		{
			public production() : base(Production) {; }
		}

		public class ListAttribute : PXStringListAttribute
		{
			public bool AllowSpecialOrders { get; set; } = true;
			public bool AllowProjects { get; set; } = true;
			public bool AllowProductionOrders { get; set; } = true;

			public override void CacheAttached(PXCache sender)
			{
				base.CacheAttached(sender);

				SetValues(sender, null);
			}

			public virtual int SetValues(PXCache cache, object row)
			{
				var values = new List<(string Value, string Label)>() { (Normal, Messages.Normal) };

				if (PXAccess.FeatureInstalled<FeaturesSet.specialOrders>() && AllowSpecialOrders)
					values.Add((Special, Messages.Special));

				if (PXAccess.FeatureInstalled<FeaturesSet.materialManagement>() && AllowProjects)
					values.Add((Project, Messages.Project));

				if (false/* PXAccess.FeatureInstalled<FeaturesSet.productionOrdersInventorySpecific>() */ && AllowProductionOrders)
					values.Add((Production, Messages.ProductionOrder));

				SetList(cache, row, FieldName, values.ToArray());

				return values.Count;
			}
		}
	}
}
