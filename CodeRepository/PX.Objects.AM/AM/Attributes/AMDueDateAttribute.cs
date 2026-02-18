using System;
using PX.Common;
using PX.Data;
using PX.Data.BQL;
using PX.Data.BQL.Fluent;
using PX.Objects.CR;

namespace PX.Objects.AM.Attributes
{
	/// <summary>
	/// Date attribute for the Production Due Date field.
	/// This will handle logging production events when value changes for the due date field.
	/// </summary>
	[PXDBDate]
	[PXUIField(DisplayName = "Due Date", Enabled = false)]
    public sealed class AMDueDateAttribute : PXEntityAttribute, IPXRowUpdatedSubscriber
    {
		private Type _OrderTypeField;
		private Type _ProdOrdIDField;
		private AMProdEvnt _event = null;

		public AMDueDateAttribute(Type orderType, Type prodOrdID)
		{
			_OrderTypeField = orderType;
			_ProdOrdIDField = prodOrdID;
		}

		public void RowUpdated(PXCache sender, PXRowUpdatedEventArgs e)
		{
			var rowType = e.Row.GetType();
			if(rowType.IsNotIn(typeof(AMProdItem), typeof(AMProdItemRelated))) return;

			var row = e.Row;
			var origRow = sender.GetOriginal(row);
			if(row == null || origRow == null || sender.GetStatus(row).IsIn(PXEntryStatus.InsertedDeleted, PXEntryStatus.Deleted, PXEntryStatus.Inserted)) return;

			var dueDate = (DateTime?)sender.GetValue(row, FieldName);
			var origDueDate = (DateTime?)sender.GetValue(origRow, FieldName);
			if(dueDate == origDueDate || dueDate?.Date == origDueDate?.Date) return;

			var orderType = (string)sender.GetValue(row, _OrderTypeField.Name);
			var prodOrdID = (string)sender.GetValue(row, _ProdOrdIDField.Name);
			string formattedDateVal = dueDate == null? "Null": Common.Dates.ToCultureShortDateString(sender.Graph, dueDate);

			Common.Cache.AddCacheView<AMProdEvnt>(sender.Graph);
			PXCache cache = sender.Graph.Caches[typeof(AMProdEvnt)];

			var maxEvent = (AMProdEvnt)SelectFrom<AMProdEvnt>.
                Where<AMProdEvnt.orderType.IsEqual<@P.AsString.Fixed.ASCII>.
                    And<AMProdEvnt.prodOrdID.IsEqual<@AMP.AsUnicodeString>>>.
                OrderBy<AMProdEvnt.lineNbr.Desc>.
                View.SelectWindowed(sender.Graph, 0, 1, orderType, prodOrdID);
			if(_event != null)
			{
				int? lineNbr = _event.LineNbr;
				cache.Remove(_event);
				_event = null;

				if(maxEvent?.LineNbr < lineNbr)
				{
					if(rowType == typeof(AMProdItem))
					{
						var prodItem = (AMProdItem) row;
						sender.SetValue<AMProdItem.lineCntrEvnt>(prodItem, maxEvent.LineNbr);
					}

					if(rowType == typeof(AMProdItemRelated))
					{
						var prodItemRelated = (AMProdItemRelated) row;
						sender.SetValue<AMProdItemRelated.lineCntrEvnt>(prodItemRelated, maxEvent.LineNbr);
					}
				}
			}

			if(origDueDate == null)
			{
				_event = ProductionEventHelper.InsertInformationEvent(sender.Graph, Messages.GetLocal(Messages.ProductionDueDateAssigned, formattedDateVal), prodOrdID, orderType, false);
			}
			else
			{
				string formattedDateOldVal = Common.Dates.ToCultureShortDateString(sender.Graph, origDueDate);
				_event = ProductionEventHelper.InsertInformationEvent(sender.Graph, Messages.GetLocal(Messages.ProductionDueDateUpdated, formattedDateOldVal, formattedDateVal), prodOrdID, orderType, false);
			}

			if(rowType == typeof(AMProdItem))
			{
				var prodItem = (AMProdItem) row;
				if(_event?.LineNbr > prodItem?.LineCntrEvnt) sender.SetValue<AMProdItem.lineCntrEvnt>(prodItem, _event?.LineNbr);
			}

			if(rowType == typeof(AMProdItemRelated))
			{
				var prodItemRelated = (AMProdItemRelated) row;
				if(_event?.LineNbr > prodItemRelated?.LineCntrEvnt) sender.SetValue<AMProdItemRelated.lineCntrEvnt>(prodItemRelated, _event?.LineNbr);
			}
		}
	}
}
