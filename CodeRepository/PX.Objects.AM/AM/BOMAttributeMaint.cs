using PX.Data;
using PX.Objects.CS;

namespace PX.Objects.AM
{
	/// <summary>
	/// BOM Attribute Maintenance graph
	/// Main graph for managing BOM Attributes
	/// </summary>
	public class BOMAttributeMaint : BOMInquiryGraph<BOMAttributeMaint>
	{
		//Primary view "Documents" comes from PXRevisionablegraph

		[PXImport(typeof(AMBomItem))]
		public PXSelect<AMBomAttribute,
					Where<AMBomAttribute.bOMID, Equal<Current<AMBomItem.bOMID>>,
						And<AMBomAttribute.revisionID, Equal<Current<AMBomItem.revisionID>>>>> BomAttributes;

		public BOMAttributeMaint()
		{
			Documents.Cache.AllowDelete =
				Documents.Cache.AllowInsert = false;
			Delete.SetVisible(false);
			Insert.SetVisible(false);
		}

		protected override void _(Events.RowSelected<AMBomItem> e)
		{
			base._(e);

			var onHold = e.Row?.Hold == true;
			BomAttributes.AllowDelete =
				BomAttributes.AllowUpdate =
					BomAttributes.AllowInsert = onHold;
		}

		protected virtual void _(Events.FieldUpdated<AMBomAttribute, AMBomAttribute.attributeID> e)
		{
			if (e.Row == null)
			{
				return;
			}

			var item = (CSAttribute)PXSelectorAttribute.Select<AMBomAttribute.attributeID>(e.Cache, e.Row);
			if (item == null)
			{
				return;
			}

			if (string.IsNullOrWhiteSpace(e.Row.Label))
			{
				e.Cache.SetValueExt<AMBomAttribute.label>(e.Row, item.AttributeID);
			}
			if (string.IsNullOrWhiteSpace(e.Row.Descr))
			{
				e.Cache.SetValueExt<AMBomAttribute.descr>(e.Row, item.Description);
			}
		}
	}
}
