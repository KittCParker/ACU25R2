using PX.Data;

namespace PX.Objects.IN.InventoryRelease.Utility
{
	public class PXNoEventsCache<TNode> : PXCache<TNode>
		where TNode : class, IBqlTable, new()
	{
		public PXNoEventsCache(PXGraph graph)
			: base(graph.Caches[typeof(TNode)].Graph)
		{
			_EventsRowAttr.RowSelecting = null;
			_EventsRowAttr.RowSelected = null;
			_EventsRowAttr.RowInserting = null;
			_EventsRowAttr.RowInserted = null;
			_EventsRowAttr.RowUpdating = null;
			_EventsRowAttr.RowUpdated = null;
			_EventsRowAttr.RowDeleting = null;
			_EventsRowAttr.RowDeleted = null;
			_EventsRowAttr.RowPersisting = null;
			_EventsRowAttr.RowPersisted = null;
		}
	}
}
