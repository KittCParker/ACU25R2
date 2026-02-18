using PX.Common;
using PX.Data;
using PX.Objects.CS;
using PX.Objects.IN;
using PX.Objects.IN.DAC;

namespace PX.Objects.SO.GraphExtensions.SOOrderEntryExt
{
	[PXProtectedAccess(typeof(SOOrderLineSplittingExtension))]
	public abstract class UseLotSerialSpecificDetailsExt : PXGraphExtension<SOOrderLineSplittingExtension, SOOrderEntry>
	{
		public static bool IsActive() => PXAccess.FeatureInstalled<FeaturesSet.lotSerialAttributes>();

		protected virtual void _(Events.RowPersisting<SOOrder> e)
		{
			if (e.Row.Hold == true || e.Row.Cancelled == true || e.Row.Behavior.IsIn(SOBehavior.QT, SOBehavior.BL))
			{
				return;
			}

			foreach (SOLine line in Base.Transactions.Select())
			{
				if (Base.Transactions.Cache.GetStatus(line) != PXEntryStatus.Notchanged)
				{
					continue;
				}
				ValidateLineLotSerials(Base.Transactions.Cache, line);
			}
		}

		protected virtual void _(Events.RowPersisting<SOLine> e)
		{
			if ((e.Operation & PXDBOperation.Command) == PXDBOperation.Delete)
			{
				return;
			}
			ValidateLineLotSerials(e.Cache, e.Row);
		}

		protected virtual void SOLine_LotSerialNbr_FieldUpdated(PXCache sender, PXFieldUpdatedEventArgs e)
		{
			SOLine row = (SOLine)e.Row;
			if (row == null) return;

			if (row.LotSerialNbr != null)
			{
				INLotSerClass lotSerialClass = ReadInventoryItem(row.InventoryID);

				if (lotSerialClass?.UseLotSerSpecificDetails == true)
				{
					sender.SetDefaultExt<SOLine.curyUnitPrice>(row);

					INItemLotSerialAttributesHeader lotSerialDetail = INItemLotSerialAttributesHeader.PK.Find(sender.Graph, row.InventoryID, row.LotSerialNbr);

					if (lotSerialDetail != null)
						sender.SetValueExt<SOLine.tranDesc>(row, lotSerialDetail.Descr);
				}
			}
		}

		/// Overrides <seealso cref="IN.GraphExtensions.LineSplittingExtension{TGraph, TPrimary, TLine, TSplit}.ForceLineSingleLotSerialPopulation(int?)" />
		[PXOverride] // TODO: use full overriding (include base method)
		public bool ForceLineSingleLotSerialPopulation(int? inventoryID)
		{
			INLotSerClass lotSerClass = ReadInventoryItem(inventoryID);
			return lotSerClass?.UseLotSerSpecificDetails ?? false;
		}

		/// <summary>
		/// Checks validity of lot/serial numbers specified in the line and its splits for items with enabled Specify Lot/Serial Price and Description in lot/serial class. Raises exception handling if necessary.
		/// </summary>
		private void ValidateLineLotSerials(PXCache cache, SOLine line)
		{
			if (line.Behavior.IsIn(SOBehavior.QT, SOBehavior.BL))
			{
				return;
			}

			if (!string.IsNullOrEmpty(line.LotSerialNbr))
			{
				return;
			}
			var (item, lotSerClass) = ReadInventoryItem(line.InventoryID);
			if (lotSerClass?.UseLotSerSpecificDetails != true)
			{
				return;
			}

			bool isHoldStatus = Base.Document.Current?.Hold == true || Base.Document.Current?.Cancelled == true;

			string lotSerNumber = null;

			/* It should not be possible to add such item to a sales order without lot or serial number.
			 * In the On Hold status, it should be possible to save the document with such item without lot/serial number. It should be possible to cancel such order.
			 * It should not be possible to specify multiple lot/serial numbers in a single line for an item with selected Specify Lot/Serial Price and Description checkbox on the Lot/Serial Classes form,
			 * that is, it should not be possible to have multiple splits with different lot/serial numbers, the system should check that there is a single lot/serial number in splits.
			 */
			foreach (SOLineSplit split in Base.splits.View.SelectMultiBound(new object[] { line }))
			{
				if (string.IsNullOrWhiteSpace(split.LotSerialNbr))
				{
					if (isHoldStatus)
					{
						continue;
					}
					else
					{
						RaiseLineLotSerialException(cache, line, Messages.SOLineEmptyLotSerNumbersError, item.InventoryCD);
					}
				}

				lotSerNumber ??= split.LotSerialNbr;
				if (lotSerNumber != split.LotSerialNbr)
				{
					RaiseLineLotSerialException(cache, line, Messages.SOLineMultipleLotSerNumbersError, item.InventoryCD);
				}
			}

			if (string.IsNullOrWhiteSpace(lotSerNumber) && !isHoldStatus)
			{
				RaiseLineLotSerialException(cache, line, Messages.SOLineEmptyLotSerNumbersError, item.InventoryCD);
			}

			// If Auto Create Issue = True for the line with the item that has pricing based on lot / serial number, the error should appear on attempt to save the order.
			if (line.AutoCreateIssueLine == true && !isHoldStatus)
			{
				RaiseLineLotSerialException(cache, line, Messages.SOLineLotSerNumbersAutoCreateIssueError, item.InventoryCD);
			}
		}

		/// Uses <seealso cref="IN.GraphExtensions.LineSplittingExtension{TGraph, TPrimary, TLine, TSplit}.ReadInventoryItem(int?)"/>
		[PXProtectedAccess]
		protected abstract PXResult<InventoryItem, INLotSerClass> ReadInventoryItem(int? inventoryID);

		private static void RaiseLineLotSerialException(PXCache cache, SOLine line, string message, string inventoryCD)
		{
			inventoryCD = inventoryCD.TrimEnd();
			if (cache.RaiseExceptionHandling<SOLine.lotSerialNbr>(line, null, new PXSetPropertyException<SOLine.lotSerialNbr>(message, inventoryCD)))
			{
				throw new PXRowPersistingException(typeof(SOLine.lotSerialNbr).Name, null, message, inventoryCD);
			}
		}
	}
}
