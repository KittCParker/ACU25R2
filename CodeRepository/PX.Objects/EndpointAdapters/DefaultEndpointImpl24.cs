using PX.Api;
using PX.Api.ContractBased;
using PX.Api.ContractBased.Models;
using PX.Data;
using PX.Objects.IN;
using System.Linq;
using System;
using PX.Common;
using PX.Objects.AP;
using PX.Objects.PO;
using System.Collections.Generic;
using System.Collections.Specialized;

namespace PX.Objects.EndpointAdapters
{
	[PXInternalUseOnly]
	[PXVersion("24.200.001", "Default")]
	public class DefaultEndpointImpl24 : DefaultEndpointImpl23
	{
		[FieldsProcessed(new string[0])]
		protected virtual void InventoryReceiptDetail_Insert(PXGraph graph, EntityImpl entity, EntityImpl targetEntity)
		{
			var receiptEntry = (INReceiptEntry)graph;
			if (receiptEntry.receipt.Current != null)
			{
				var detailsCache = receiptEntry.transactions.Cache;
				detailsCache.Current = detailsCache.Insert();
				var detailCurrent = detailsCache.Current as INTran;

				if (detailsCache.Current == null)
					throw new InvalidOperationException("Cannot insert Inventory Receipt detail.");

				var allocations = (targetEntity.Fields.SingleOrDefault(f => string.Equals(f.Name, "Allocations")) as EntityListField)?.Value ?? new EntityImpl[0];
				bool hasAllocations = allocations.Any(a => a.Fields != null && a.Fields.Length > 0);

				if (hasAllocations)
				{
					var InventoryIDField = targetEntity.Fields.SingleOrDefault(f => f.Name == "InventoryID") as EntityValueField;
					var SiteField = targetEntity.Fields.SingleOrDefault(f => f.Name == "WarehouseID") as EntityValueField;
					var LocationField = targetEntity.Fields.SingleOrDefault(f => f.Name == "Location") as EntityValueField;
					var SubItemField = targetEntity.Fields.FirstOrDefault(f => f.Name == "Subitem") as EntityValueField;

					if (InventoryIDField != null)
						receiptEntry.transactions.Cache.SetValueExt(detailCurrent, "InventoryID", InventoryIDField.Value);
					if (SiteField != null)
						receiptEntry.transactions.Cache.SetValueExt(detailCurrent, "SiteID", SiteField.Value);
					if (LocationField != null)
						receiptEntry.transactions.Cache.SetValueExt(detailCurrent, "LocationID", LocationField.Value);
					if (SubItemField != null)
						receiptEntry.transactions.Cache.SetValueExt(detailCurrent, "SubItemID", SubItemField.Value);

					var QtyField = targetEntity.Fields.FirstOrDefault(f => f.Name == "Qty") as EntityValueField;
					if (QtyField != null)
					{
						detailCurrent.Qty = decimal.Parse(QtyField.Value);
						detailCurrent = receiptEntry.transactions.Update(detailCurrent);
					}

					//All splits created automatically will be deleted. New splits will be inserted later.
					if (detailsCache.Current != null)
					{
						var inserted = receiptEntry.splits.Cache.Inserted;
						foreach (INTranSplit split in inserted)
						{
							if (split.LineNbr == (detailsCache.Current as INTran).LineNbr)
								receiptEntry.splits.Delete(split);
						}
					}
				}
			}
		}

		/// <summary>
		/// Handles creation of document details in the Bills and Adjustments (AP301000) screen
		/// for cases when landed cost entities are specified
		/// using the <see cref="PO.GraphExtensions.APInvoiceSmartPanel.AddLandedCostExtension.addLandedCost">Add LC action</see>
		/// </summary>
		[FieldsProcessed(new[] {
			"LCType",
			"LCNbr",
			"LCLineNbr"
		})]
		protected override void BillDetail_Insert(PXGraph graph, EntityImpl entity, EntityImpl targetEntity)
		{
			var invoiceEntry = (AP.APInvoiceEntry)graph;

			EntityValueField lCType = targetEntity.Fields.SingleOrDefault(f => f.Name == "LCType") as EntityValueField;
			EntityValueField lCNbr = targetEntity.Fields.SingleOrDefault(f => f.Name == "LCNbr") as EntityValueField;
			EntityValueField lCLineNbr = targetEntity.Fields.SingleOrDefault(f => f.Name == "LCLineNbr") as EntityValueField;

			if (lCType != null && lCNbr != null)
			{
				AddLCOrderToBill(invoiceEntry, lCType, lCNbr, lCLineNbr);
			}
			else if (lCType != null || lCNbr != null)
			{
				// Acuminator disable once PX1051 NonLocalizableString as we do not translate messages in API responses
				throw new PXException(NonLocalizableMessages.MissingLCNbrReference);
			}
			else
			{
				base.BillDetail_Insert(graph, entity, targetEntity);
			}
		}

		private static void AddLCOrderToBill(APInvoiceEntry invoiceEntry, EntityValueField lCType, EntityValueField lCNbr, EntityValueField lCLineNbr)
		{
			var lcExtension = invoiceEntry.GetExtension<PO.GraphExtensions.APInvoiceSmartPanel.AddLandedCostExtension>();

			var state = invoiceEntry.Transactions.Cache.GetStateExt<APTran.lCDocType>(new APTran { }) as PXStringState;
			if (state != null && state.AllowedLabels.Contains(lCType.Value))
			{
				lCType.Value = state.ValueLabelDic.Single(p => p.Value == lCType.Value).Key;
			}

			var lines = lcExtension.LandedCostDetailsAdd.Select()
				.Where(x =>
					((POLandedCostDetailS)x).DocType == lCType.Value &&
					((POLandedCostDetailS)x).RefNbr == lCNbr.Value).ToList();

			if (lCLineNbr?.Value != null)
			{
				lines = lines.Where(x => ((POLandedCostDetailS)x).LineNbr == int.Parse(lCLineNbr.Value)).ToList();

				if (!lines.Any())
					// Acuminator disable once PX1051 NonLocalizableString as we do not translate messages in API responses
					throw new PXException(NonLocalizableMessages.LandedCostLineNotFound, lCNbr.Value, lCLineNbr.Value);
			}

			if (!lines.Any())
			{
				// Acuminator disable once PX1051 NonLocalizableString as we do not translate messages in API responses
				throw new PXException(NonLocalizableMessages.LandedCostNotFound, lCNbr.Value);
			}
			else
			{
				foreach (POLandedCostDetailS line in lines)
				{
					line.Selected = true;
					lcExtension.LandedCostDetailsAdd.Update(line);
				}

				lcExtension.addLandedCost2.Press();
			}
		}

		[FieldsProcessed(new[] {
			"VendorOrCustomer",
			"AlternateID"
		})]
		protected void InventoryItemCrossReference_Update(PXGraph graph, EntityImpl entity, EntityImpl targetEntity)
		{
			var maint = (InventoryItemMaint)graph;

			if (targetEntity?.ID != null)
			{
				INItemXRef crossReferenceToUpdate = maint.itemxrefrecords.Select().FirstOrDefault(x => ((INItemXRef)x).NoteID == targetEntity.ID);

				if (crossReferenceToUpdate != null)
				{
					OrderedDictionary origKeys = new OrderedDictionary(StringComparer.OrdinalIgnoreCase);
					foreach (string item in maint.itemxrefrecords.Cache.Keys)
					{
						origKeys.Add(item, maint.itemxrefrecords.Cache.GetValue(crossReferenceToUpdate, item));
					}

					OrderedDictionary newKeys = new OrderedDictionary(StringComparer.OrdinalIgnoreCase);

					if (crossReferenceToUpdate.AlternateType.IsIn(INAlternateType.VPN, INAlternateType.CPN))
					{
						var vendorCustomer = targetEntity.Fields.SingleOrDefault(f => f.Name.Equals("VendorOrCustomer", StringComparison.OrdinalIgnoreCase)) as EntityValueField;
						if (vendorCustomer != null && !string.IsNullOrEmpty(vendorCustomer.Value))
						{
							newKeys.Add(typeof(INItemXRef.bAccountID).Name, vendorCustomer.Value);
						}
					}

					var alternateID = targetEntity.Fields.SingleOrDefault(f => f.Name.Equals("AlternateID", StringComparison.OrdinalIgnoreCase)) as EntityValueField;
					if (alternateID != null && !string.IsNullOrEmpty(alternateID.Value))
					{
						newKeys.Add(typeof(INItemXRef.alternateID).Name, alternateID.Value);
					}

					if (newKeys.Any_())
						maint.itemxrefrecords.Cache.Update(origKeys, newKeys);
				}
			}
		}
	}
}

