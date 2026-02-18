using System.Linq;
using PX.Data;

namespace PX.Objects.IN.AffectedAvailability
{
	public class DocumentStatus
	{
		public class ListAttribute : PXStringListAttribute
		{
			public static readonly (string, string)[] ValuesToLabels =
				SO.SOOrderStatus.ListAttribute.ValuesToLabels.Select(p => (EntityType.SOOrder + p.Item1, p.Item2))
				.Union(SO.SOShipmentStatus.ListAttribute.ValuesToLabels.Select(p => (EntityType.SOShipment + p.Item1, p.Item2)))
				.Union(INDocStatus.ListAttribute.ValuesToLabels.Select(p => (EntityType.INRegister + p.Item1, p.Item2)))
				.ToArray();

			public ListAttribute() : base(ValuesToLabels) { }
		}
	}
}
