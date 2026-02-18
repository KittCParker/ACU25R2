using PX.Data;
using PX.Data.BQL;
using PX.Objects.Common.GraphExtensions.Abstract.DAC;
using PX.Objects.Common.GraphExtensions.Abstract.Mapping;
using System;

namespace PX.Objects.Common.GraphExtensions.Abstract
{
	public abstract class TransactionZeroBaseQtyValidationExtension<TGraph, TDocument, TDocumentHoldField> : PXGraphExtension<TGraph>
		where TGraph : PXGraph
		where TDocument: class, IBqlTable, new()
		where TDocumentHoldField : BqlBool.Field<TDocumentHoldField>
	{
		[PXHidden]
		public PXSelectExtension<TransactionLineQty> Transactions;

		protected abstract TransactionLineQtyMapping GetTranLineMapping();

		public virtual bool PreventSaveOnHold => false;

		#region Event Handlers
		/// Overrides <seealso cref="PXGraph.Persist()"/>
		[PXOverride]
		public virtual void Persist( // TODO: override PrePersist instead
			Action base_Persist)
		{ // TODO: consider making this method non-virtual (do you actually expect C# overriding of it?)
			var hold = (bool?)Base.Caches<TDocument>().GetValue<TDocumentHoldField>(Base.Caches<TDocument>().Current);

			// you can't save a document in Balanced status when Base Qty is 0 for at least one Details line
			if (hold != true || PreventSaveOnHold)
			{
				foreach (TransactionLineQty tran in Transactions.Select())
				{
					if (tran.Qty != decimal.Zero && tran.BaseQty == decimal.Zero)
					{
						var item = IN.InventoryItem.PK.Find(Base, tran.InventoryID);
						var fieldName = typeof(TransactionLineQty.qty).Name;

						Transactions.Cache.MarkUpdated(tran);
						if (Transactions.Cache.RaiseExceptionHandling(fieldName, tran, tran.Qty,
							new PXSetPropertyException(item, Messages.CannotSaveLineWithZeroBaseQty, PXErrorLevel.Error, item.BaseUnit)))
						{
							throw new PXRowPersistingException(fieldName, tran.Qty, Messages.CannotSaveLineWithZeroBaseQty, item.BaseUnit);
						}
					}
				}
			}
			
			base_Persist();
		}
		#endregion
	}
}
