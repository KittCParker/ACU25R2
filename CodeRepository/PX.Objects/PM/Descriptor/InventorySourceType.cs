using PX.Data;
using PX.Data.BQL;
using PX.Objects.CS;
using System.Collections.Generic;

namespace PX.Objects.PM
{
	public class InventorySourceType
	{
		public const string FreeStock = "F";
		public const string ProjectStock = "P";
		public const string SpecialStock = "S";

		public class freeStock : BqlString.Constant<freeStock> { public freeStock() : base(FreeStock) { } }
		public class projectStock : BqlString.Constant<projectStock> { public projectStock() : base(ProjectStock) { } }
		public class specialStock : BqlString.Constant<specialStock> { public specialStock() : base(SpecialStock) { } }

		public class ListAttribute : PXStringListAttribute
		{
			public bool AllowSpecialOrders { get; set; } = false;

			public ListAttribute(bool allowSpecialOrders = false)
			{
				AllowSpecialOrders = allowSpecialOrders;
			}

			public override void CacheAttached(PXCache sender)
			{
				base.CacheAttached(sender);

				SetValues(sender, null);
			}

			public virtual int SetValues(PXCache cache, object row)
			{
				var values = new List<(string Value, string Label)>()
				{
					(FreeStock, Messages.FreeStock)
				};

				if (PXAccess.FeatureInstalled<FeaturesSet.projectAccounting>())
					values.Add((ProjectStock, Messages.ProjectStock));

				if (PXAccess.FeatureInstalled<FeaturesSet.specialOrders>() && AllowSpecialOrders)
					values.Add((SpecialStock, Messages.SpecialStock));

				SetList(cache, row, FieldName, values.ToArray());

				return values.Count;
			}
		}
	}
}
