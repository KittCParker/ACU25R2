using PX.Common;
using PX.Data;
using PX.Data.BQL;
using PX.Data.BQL.Fluent;
using PX.Objects.IN.DAC.Projections;
using System.Linq;

namespace PX.Objects.IN.Attributes
{
	[PXInternalUseOnly]
	public class InventoryItemWithLotSerialAttributesAttribute : PXEventSubscriberAttribute
	{
		public override void CacheAttached(PXCache sender)
		{
			base.CacheAttached(sender);

			sender.Graph.RowSelecting.AddHandler<InventoryItemLotSerialAttributes>(RowSelecting);
		}

		public virtual void RowSelecting(Events.RowSelecting<InventoryItemLotSerialAttributes> e)
		{
			// Acuminator disable once PX1042 DatabaseQueriesInRowSelecting It should be allowed Starting with Acumatica ERP 2023 R1
			var attributes = SelectFrom<INItemLotSerialAttribute>
				.Where<INItemLotSerialAttribute.inventoryID.IsEqual<@P.AsInt>>
				.View.ReadOnly
				.Select(e.Cache.Graph, e.Row.InventoryID)
				.RowCast<INItemLotSerialAttribute>()
				.ToList();

			e.Row.AttributeIdentifiers = attributes.Select(r => r.AttributeID).ToArray();
			e.Row.AttributeRequired = attributes.Select(r => r.Required == true).ToArray();
			e.Row.AttributeIsActive = attributes.Select(r => r.IsActive == true).ToArray();
			e.Row.AttributeSortOrder = attributes.Select(r => r.SortOrder ?? 0).ToArray();
		}
	}
}
