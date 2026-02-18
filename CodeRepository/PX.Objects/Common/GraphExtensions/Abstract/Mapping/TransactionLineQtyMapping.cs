using PX.Data;
using PX.Objects.Common.GraphExtensions.Abstract.DAC;
using System;

namespace PX.Objects.Common.GraphExtensions.Abstract.Mapping
{
	public class TransactionLineQtyMapping : IBqlMapping
	{
		/// <exclude />
		public Type Extension => typeof(TransactionLineQty);
		/// <exclude />
		protected Type _table;
		/// <exclude />
		public Type Table => _table;

		/// <summary>Creates the default mapping of the <see cref="TransactionLineQty" /> mapped cache extension to the specified table.</summary>
		/// <param name="table">A DAC.</param>
		public TransactionLineQtyMapping(Type table)
		{
			_table = table;
		}

		/// <exclude />
		public Type Qty = typeof(TransactionLineQty.qty);

		/// <exclude />
		public Type BaseQty = typeof(TransactionLineQty.baseQty);

		/// <exclude />
		public Type InventoryID = typeof(TransactionLineQty.inventoryID);
	}
}
