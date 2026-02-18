using System;
using PX.Data;

namespace PX.Objects.AM.Attributes
{
    [PXDynamicButton(new string[] { PasteLineCommand, ResetOrderCommand },
        new string[] { AM.Messages.PasteLine, AM.Messages.ResetLines },
        TranslationKeyType = typeof(AM.Messages))]
    public class AMOrderedMatlSelect<Primary, Table, Where, OrderBy> : PXOrderedSelectBase<Primary, Table>
        where Primary : class, IBqlTable, new()
        where Table : class, IBqlTable, ISortOrder, new()
        where Where : IBqlWhere, new()
        where OrderBy : IBqlOrderBy, new()
    {
        public AMOrderedMatlSelect(PXGraph graph)
        {
            _Graph = graph;
            Initialize();

            View = new PXView(graph, false, new Select<Table, Where, OrderBy>());
        }
        public AMOrderedMatlSelect(PXGraph graph, Delegate handler)
        {
            _Graph = graph;
            Initialize();

            View = new PXView(graph, false, new Select<Table, Where, OrderBy>(), handler);
        }

        public override void Initialize()
        {
            base.Initialize();
            // Replacing "Reset Order" to "Reset Lines" ...
            _Graph.Actions[ResetOrderCommand].SetCaption(Messages.GetLocal(Messages.ResetLines));
            RenumberTailOnDelete = false;
        }

        public override void RenumberTail() { }

		protected override void OnRowInserted(PXCache sender, PXRowInsertedEventArgs e)
		{
			if (e.Row != null)
			{
				Table focus = GetFocus();
				if (focus != null)
				{
					InsertAboveFocus((Table)e.Row, focus);
				}

				ISortOrder row = (ISortOrder)e.Row;
				if (row.SortOrder == null)
				{
					row.SortOrder = GetNextSortOrder();
				}
			}
		}

		protected virtual int GetNextSortOrder()
		{
			int lastSortOrder = 0;
			foreach (Table item in Select())
			{
				if (Cache.GetStatus(item) != PXEntryStatus.Deleted)
				{
					lastSortOrder = Math.Max(lastSortOrder, item.SortOrder.GetValueOrDefault());
				}
			}

			return lastSortOrder + 1;
		}
	}
}
