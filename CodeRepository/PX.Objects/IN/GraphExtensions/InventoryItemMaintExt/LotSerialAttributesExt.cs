using PX.Common;
using PX.Data;
using PX.Data.BQL;
using PX.Data.BQL.Fluent;
using PX.Objects.CS;
using PX.Objects.IN.DAC;
using PX.Objects.PO;
using System;
using System.Linq;

namespace PX.Objects.IN.GraphExtensions.InventoryItemMaintExt
{
	public class LotSerialAttributesExt : LotSerialAttributeConfigurationBase<InventoryItemMaint>
	{
		public static bool IsActive() => PXAccess.FeatureInstalled<FeaturesSet.lotSerialAttributes>();

		#region Selects
		public
			SelectFrom<INItemLotSerialAttribute>
			.InnerJoin<CS.CSAttribute>.On<INItemLotSerialAttribute.FK.Attribute>
			.Where<INItemLotSerialAttribute.inventoryID.IsEqual<InventoryItem.inventoryID.FromCurrent>>
			.OrderBy<INItemLotSerialAttribute.sortOrder.Asc>
			.View LotSerialAttributes;

		public
			SelectFrom<INRegisterItemLotSerialAttributesHeader>
			.Where<INRegisterItemLotSerialAttributesHeader.inventoryID.IsEqual<INItemLotSerialAttribute.inventoryID.FromCurrent>>
			.View InventoryLotSerialAttributeHeader;

		public
			SelectFrom<POReceiptItemLotSerialAttributesHeader>
			.Where<POReceiptItemLotSerialAttributesHeader.inventoryID.IsEqual<INItemLotSerialAttribute.inventoryID.FromCurrent>>
			.View POReceiptLotSerialAttributeHeader;
		#endregion

		#region Event Handlers
		#region InventoryItem

		protected virtual void _(Events.RowSelected<InventoryItem> e)
		{
			if (e.Row == null) return;

			LotSerialAttributes.AllowSelect =
			LotSerialAttributes.AllowInsert =
			LotSerialAttributes.AllowDelete =
			LotSerialAttributes.AllowUpdate = IsLotSerialAttributesApplicable(e.Row.LotSerClassID);
		}

		protected virtual void _(Events.FieldVerifying<InventoryItem, InventoryItem.lotSerClassID> e)
		{
			if (e.Row == null || e.OldValue == e.NewValue || e.NewValue == null)
				return;

			// Acuminator disable once PX1044 ChangesInPXCacheInEventHandlers The second parameter of a method below says there won't be any cache changing
			if (!InitLotSerialAttributesFromClass(e.Row, true, e.NewValue as string))
				e.NewValue = e.OldValue;
		}

		protected virtual void _(Events.FieldUpdated<InventoryItem, InventoryItem.lotSerClassID> e)
		{
			if (e.Row == null || e.OldValue == e.NewValue || e.NewValue == null)
				return;

			InitLotSerialAttributesFromClass(e.Row, false);
		}

		#endregion InventoryItem
		#region INItemLotSerialAttribute

		protected virtual void _(Events.RowSelected<INItemLotSerialAttribute> e)
		{
			PXUIFieldAttribute.SetEnabled<INItemLotSerialAttribute.attributeID>(e.Cache, e.Row,
				e.Row?.AttributeID == null || e.Cache.GetStatus(e.Row) == PXEntryStatus.Inserted);
		}

		protected virtual void _(Events.RowDeleting<INItemLotSerialAttribute> e)
		{
			if (e.Row == null
				|| e.Cache.GetStatus(e.Row) == PXEntryStatus.Inserted
				|| Base.lotserclass.Current == null
				|| Base.lotserclass.Cache.GetStatus(Base.lotserclass.Current) == PXEntryStatus.Deleted)
				return;

			if (e.Row.IsActive == true)
				throw new PXException(CR.Messages.AttributeCannotDeleteActive);

			bool releasedValuesExist = FindReleasedAttributeValues(e.Row);

			if (releasedValuesExist)
				throw new PXException(Messages.ItemLotSerialAttributeValuesExist);

			if (!Base.IsContractBasedAPI && FindUnreleasedAttributeValues(e.Row) && LotSerialAttributes.Ask(
				Messages.Warning, Messages.LotSerialAttributeDeleteWarning, MessageButtons.YesNo) != WebDialogResult.Yes)
			{
				e.Cancel = true;
				return;
			}
		}

		protected virtual void _(Events.RowDeleted<INItemLotSerialAttribute> e)
		{
			ClearAttributeValues(e.Row);
		}
		#endregion INItemLotSerialAttribute
		#endregion Event Handlers

		protected virtual bool IsLotSerialAttributesApplicable(string lotSerClassID)
		{
			if (lotSerClassID == null)
				return false;

			var lotSerClass = INLotSerClass.PK.Find(Base, lotSerClassID);

			return lotSerClass?.LotSerAssign == INLotSerAssign.WhenReceived &&
				lotSerClass.LotSerTrack != INLotSerTrack.NotNumbered;
		}

		protected virtual bool InitLotSerialAttributesFromClass(InventoryItem item, bool onlyVerify, string newClassID = null)
		{
			using (new ReadOnlyScope(LotSerialAttributes.Cache))
			{
				var itemAttributes =
					SelectFrom<INItemLotSerialAttribute>
					.Where<INItemLotSerialAttribute.inventoryID.IsEqual<@P.AsInt>>
					.View.Select(Base, item.InventoryID)
					.RowCast<INItemLotSerialAttribute>()
					.ToDictionary(x => x.AttributeID, StringComparer.OrdinalIgnoreCase);

				var classAttributes = SelectFrom<INLotSerClassAttribute>
					.Where<INLotSerClassAttribute.lotSerClassID.IsEqual<@P.AsString>>
					.View.Select(Base, newClassID ?? item.LotSerClassID)
					.RowCast<INLotSerClassAttribute>()
					.ToDictionary(a => a.AttributeID, StringComparer.OrdinalIgnoreCase);

				if (onlyVerify)
				{
					foreach (var itemAttribute in itemAttributes)
					{
						if (classAttributes.ContainsKey(itemAttribute.Key))
							continue;

						if (FindReleasedAttributeValues(itemAttribute.Value))
						{
							throw new PXException(Messages.ItemLotSerialAttributeValuesExist);
						}
					}

					foreach (var itemAttribute in itemAttributes)
					{
						if (classAttributes.ContainsKey(itemAttribute.Key))
							continue;

						if (FindUnreleasedAttributeValues(itemAttribute.Value))
						{
							if (LotSerialAttributes.Ask(
								Messages.Warning, Messages.LotSerialAttributeDeleteWarning, MessageButtons.YesNo) != WebDialogResult.Yes)
							{
								return false;
							}
						}
					}

					return true;
				}

				// delete all lot\serial attributes except for intersected with lot\serial attributes of new item class
				foreach (var itemAttribute in itemAttributes)
				{
					if (classAttributes.ContainsKey(itemAttribute.Key))
						continue;

					itemAttribute.Value.IsActive = false;
					var updatedAttribute = LotSerialAttributes.Update(itemAttribute.Value);

					LotSerialAttributes.Delete(updatedAttribute);
				}

				// add missing lot\serial attributes from new item class
				foreach (var classAttribute in classAttributes)
				{
					if (itemAttributes.TryGetValue(classAttribute.Key, out INItemLotSerialAttribute itemAttribute))
					{
						itemAttribute.IsActive = classAttribute.Value.IsActive;
						itemAttribute.Required = classAttribute.Value.Required;
						itemAttribute.SortOrder = classAttribute.Value.SortOrder;
						LotSerialAttributes.Insert(itemAttribute);
					}
					else
					{
						var itemAttr = new INItemLotSerialAttribute
						{
							AttributeID = classAttribute.Value.AttributeID,
							InventoryID = item.InventoryID,
							IsActive = classAttribute.Value.IsActive,
							Required = classAttribute.Value.Required,
							SortOrder = classAttribute.Value.SortOrder
						};

						LotSerialAttributes.Insert(itemAttr);
					}
				}
			}

			return true;
		}

		private void ClearAttributeValues(INItemLotSerialAttribute lotSerClassAttribute)
		{
			string attributeID = lotSerClassAttribute.AttributeID;

			if (GetKeyValueAttribute(attributeID, true) == null)
				return; // Items do not have the attribute (there is no configuration for the attribute)

			int startRow = 0;
			int totalRows = 0;

			var inventoryAttributeHeaders = InventoryLotSerialAttributeHeader.View.Select(new object[] { lotSerClassAttribute },
				Array.Empty<object>(), Array.Empty<object>(), Array.Empty<string>(), Array.Empty<bool>(),
				new PXFilterRow[] { new PXFilterRow(ConvertAttributeIDToFieldName(attributeID), PXCondition.ISNOTNULL) },
				ref startRow, -1, ref totalRows);

			foreach (var inventoryAttributeHeader in inventoryAttributeHeaders.RowCast<INRegisterItemLotSerialAttributesHeader>())
			{
				SetValue(inventoryAttributeHeader, attributeID, null);
			}

			startRow = 0;
			totalRows = 0;

			var poreceiptAttributeHeaders = POReceiptLotSerialAttributeHeader.View.Select(new object[] { lotSerClassAttribute },
				Array.Empty<object>(), Array.Empty<object>(), Array.Empty<string>(), Array.Empty<bool>(),
				new PXFilterRow[] { new PXFilterRow(ConvertAttributeIDToFieldName(attributeID), PXCondition.ISNOTNULL) },
				ref startRow, -1, ref totalRows);

			foreach (var poreceiptAttributeHeader in poreceiptAttributeHeaders.RowCast<POReceiptItemLotSerialAttributesHeader>())
			{
				SetValue(poreceiptAttributeHeader, attributeID, null);
			}
		}

		private bool FindUnreleasedAttributeValues(INItemLotSerialAttribute lotSerClassAttribute)
		{
			string attributeID = lotSerClassAttribute.AttributeID;

			if (GetKeyValueAttribute(attributeID, true) == null)
				return false; // Items do not have the attribute (there is no configuration for the attribute)

			int startRow = 0;
			int totalRows = 0;

			var inventoryAttributeHeaders = InventoryLotSerialAttributeHeader.View.Select(new object[] { lotSerClassAttribute },
				Array.Empty<object>(), Array.Empty<object>(), Array.Empty<string>(), Array.Empty<bool>(),
				new PXFilterRow[] { new PXFilterRow(ConvertAttributeIDToFieldName(attributeID), PXCondition.ISNOTNULL) },
				ref startRow, 1, ref totalRows);

			if (totalRows > 0)
			{
				return true;
			}

			startRow = 0;
			totalRows = 0;

			var poreceiptAttributeHeaders = POReceiptLotSerialAttributeHeader.View.Select(new object[] { lotSerClassAttribute },
				Array.Empty<object>(), Array.Empty<object>(), Array.Empty<string>(), Array.Empty<bool>(),
				new PXFilterRow[] { new PXFilterRow(ConvertAttributeIDToFieldName(attributeID), PXCondition.ISNOTNULL) },
				ref startRow, -1, ref totalRows);

			return totalRows > 0;
		}

		private bool FindReleasedAttributeValues(INItemLotSerialAttribute lotSerClassAttribute)
		{
			if (GetKeyValueAttribute(lotSerClassAttribute.AttributeID, true) == null)
				return false; // Items do not have the attribute (there is no configuration for the attribute)

			var releasedValuesView = new
				SelectFrom<INItemLotSerialAttributesHeader>
				.Where<INItemLotSerialAttributesHeader.inventoryID.IsEqual<INItemLotSerialAttribute.inventoryID.FromCurrent>>
				.View.ReadOnly(Base);

			int startRow = 0;
			int totalRows = 0;

			releasedValuesView.View.Select(new object[] { lotSerClassAttribute }, Array.Empty<object>(),
				Array.Empty<object>(), Array.Empty<string>(), Array.Empty<bool>(),
				new PXFilterRow[] { new PXFilterRow(ConvertAttributeIDToFieldName(lotSerClassAttribute.AttributeID), PXCondition.ISNOTNULL) },
				ref startRow, 1, ref totalRows);

			bool releasedValuesExist = totalRows > 0;

			return releasedValuesExist;
		}

		protected override bool IsAttributeCacheDirty()
		{
			return LotSerialAttributes.Cache.IsDirty || LotSerialAttributes.Cache.Inserted.Any_();
		}
	}
}



