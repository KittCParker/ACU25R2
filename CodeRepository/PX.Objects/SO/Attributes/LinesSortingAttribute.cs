using PX.Data;
using System;

namespace PX.Objects.SO
{
	public abstract class LinesSortingAttribute: PXEventSubscriberAttribute, IPXRowDeletedSubscriber
	{
		protected Type ParentType { get; }

		protected LinesSortingAttribute(Type parentType)
		{
			ParentType = parentType;
		}

		protected abstract bool AllowSorting(object parent);

		public virtual void RowDeleted(PXCache linesCache, PXRowDeletedEventArgs e)
		{
			var parent = PXParentAttribute.SelectParent(linesCache, e.Row, ParentType);

			if (!AllowSorting(parent))
				linesCache.SetValue(e.Row, FieldName, null);//disable sorting inside the PXOrderedSelectBase{Primary, Table}.RowDeleted
		}

		public static bool AllowSorting<TParent>(PXCache linesCache, TParent parent)
			where TParent: IBqlTable
		{
			if (parent == null)
				return false;

			foreach (var attr in linesCache.GetAttributesOfType<LinesSortingAttribute>(null, null))
				if(attr.ParentType == typeof(TParent))
					return attr.AllowSorting(parent);

			return false;
		}
	}

	public class SOInvoiceLinesSortingAttribute : LinesSortingAttribute
	{
		public SOInvoiceLinesSortingAttribute() : base(typeof(SOInvoice)) { }

		protected override bool AllowSorting(object parent)
		{
			var invoice = (SOInvoice)parent;
			return invoice?.SOOrderType != null && invoice?.SOOrderNbr != null;
		}
	}
}
