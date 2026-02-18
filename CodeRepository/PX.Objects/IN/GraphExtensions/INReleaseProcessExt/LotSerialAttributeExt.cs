using System;
using System.Collections.Generic;
using System.Linq;
using PX.Common;
using PX.Data;
using PX.Data.BQL.Fluent;
using PX.DbServices;
using PX.Objects.CS;
using PX.Objects.IN.DAC;
using PX.Objects.IN.InventoryRelease;
using PX.Objects.IN.InventoryRelease.Accumulators.QtyAllocated;

namespace PX.Objects.IN.GraphExtensions.INReleaseProcessExt
{
	public class LotSerialAttributeExt : LotSerialGraphExtBase<INReleaseProcess>
	{
		public static bool IsActive() => PXAccess.FeatureInstalled<FeaturesSet.lotSerialAttributes>();

		public PXSelect<ItemLotSerialAttributesHeader> itemLotSerialAttributesHeader;
		public PXSelect<INItemLotSerialAttributesHeader> inItemLotSerialAttributesHeader;

		public PXSelect<INRegisterItemLotSerialAttributesHeader> inRegisterItemLotSerialAttributesHeader;

		/// Overrides <seealso cref="INReleaseProcess.AccumulatedItemLotSerial(INTranSplit, INLotSerClass)"/>
		[PXOverride]
		public ItemLotSerial AccumulatedItemLotSerial(INTranSplit split, INLotSerClass lsclass,
			Func<INTranSplit, INLotSerClass, ItemLotSerial> base_AccumulatedItemLotSerial)
		{
			ItemLotSerialAttributesHeader attributeHeader = new ItemLotSerialAttributesHeader();
			attributeHeader.InventoryID = split.InventoryID;
			attributeHeader.LotSerialNbr = split.LotSerialNbr;
			itemLotSerialAttributesHeader.Insert(attributeHeader);

			return base_AccumulatedItemLotSerial(split, lsclass);
		}

		/// Overrides <seealso cref="INReleaseProcess.PersistLotSerialAttributes(INRegister)"/>
		[PXOverride]
		public void PersistLotSerialAttributes(INRegister doc,
			Action<INRegister> base_PersistLotSerialAttributes)
		{
			base_PersistLotSerialAttributes(doc);

			if (doc.DocType.IsNotIn(INDocType.Receipt,INDocType.Manufacturing) && doc.IsCorrection != true || doc.TransferNbr != null)
				return;

			var processed = new HashSet<(int? inventoryID, string lotSerialNbr)>();

			var attributeValuesView = new SelectFrom<INTranSplit>
					.InnerJoin<INTran>
						.On<INTranSplit.FK.Tran>
					.LeftJoin<INRegisterItemLotSerialAttributesHeader>
						.On<INTranSplit.FK.RegisterItemLotSerialAttributesHeader>
					.LeftJoin<INItemLotSerialAttributesHeader>
						.On<INTranSplit.FK.ItemLotSerialAttributesHeader>
					.Where<INTranSplit.FK.Register.SameAsCurrent
						.And<INTranSplit.lotSerialNbr.IsNotNull>
						.And<INTranSplit.lotSerialNbr.IsNotEqual<StringEmpty>>>
					.View.ReadOnly(Base);

			using (new PXFieldScope(attributeValuesView.View, typeof(INTran.tranDesc),
				typeof(INTranSplit.inventoryID), typeof(INTranSplit.lotSerialNbr), typeof(INTranSplit.tranType),
				typeof(INRegisterItemLotSerialAttributesHeader), typeof(INItemLotSerialAttributesHeader)))
			{
				foreach (PXResult<INTranSplit, INTran, INRegisterItemLotSerialAttributesHeader, INItemLotSerialAttributesHeader> attributesHeaders
					in attributeValuesView.View.SelectMultiBound(new object[] { doc }))
				{
					INTranSplit split = attributesHeaders;
					INTran tran = attributesHeaders;

					if (split.TranType.IsNotIn(INTranType.Receipt,INTranType.Adjustment))
						continue;

					if (!processed.Add((split.InventoryID, split.LotSerialNbr?.ToUpper())))
						continue;

					INRegisterItemLotSerialAttributesHeader documentAttributesHeader = attributesHeaders;
					INItemLotSerialAttributesHeader itemAttributesHeader = attributesHeaders;

					if (itemAttributesHeader.InventoryID == null)
					{
						throw new PXInvalidOperationException(); // ItemAttributesHeader should be already persisted by the accumulator.
					}

					FillLotSerSpecificDetails(itemAttributesHeader, doc, tran);

					if (documentAttributesHeader.InventoryID != null)
					{
						itemAttributesHeader.MfgLotSerialNbr = documentAttributesHeader.MfgLotSerialNbr;
						itemAttributesHeader = inItemLotSerialAttributesHeader.Update(itemAttributesHeader);

						CopyAttributes(documentAttributesHeader, itemAttributesHeader);
					}
					else
					{
						var requiredAttribute = GetRequiredAttributes(split.InventoryID)?.FirstOrDefault();
						if (requiredAttribute != null)
						{
							var item = InventoryItem.PK.Find(Base, split.InventoryID);

							throw new PXException(Messages.LotSerialAttributesAreRequiredForReceipt, split.LotSerialNbr, item?.InventoryCD?.Trim());
						}
					}
				}
			}

			inItemLotSerialAttributesHeader.Cache.Persist(PXDBOperation.Update);
		}

		private void FillLotSerSpecificDetails(INItemLotSerialAttributesHeader itemAttributesHeader, INRegister doc, INTran tran)
		{
			var item = InventoryItem.PK.Find(Base, itemAttributesHeader.InventoryID);
			var lotSerClass = INLotSerClass.PK.Find(Base, item?.LotSerClassID);

			if (lotSerClass?.UseLotSerSpecificDetails != true) return;

			itemAttributesHeader.SalesPrice ??= InventoryItemCurySettings.PK.Find(Base, item.InventoryID, doc.BranchBaseCuryID)?.BasePrice;

			itemAttributesHeader.RecPrice ??= InventoryItemCurySettings.PK.Find(Base, item.InventoryID, doc.BranchBaseCuryID)?.RecPrice;

			itemAttributesHeader.Descr ??= string.IsNullOrWhiteSpace(tran.TranDesc)
				? item.Descr
				: tran.TranDesc;

			itemAttributesHeader = inItemLotSerialAttributesHeader.Update(itemAttributesHeader);
		}
	}
}
