using System;
using PX.Data;

namespace PX.Objects.IN.InventoryRelease.Utility
{
	public class PXAccumSelect<Table> : PXSelect<Table>
		where Table : class, IBqlTable, new()
	{
		public override Table Insert(Table item) => base.Insert(item) ?? base.Locate(item);

		public PXAccumSelect(PXGraph graph)
			: base(graph)
		{ }

		public PXAccumSelect(PXGraph graph, Delegate handler)
			: base(graph, handler)
		{ }
	}
}
