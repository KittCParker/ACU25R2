using PX.Commerce.Core;
using PX.Data;
using PX.Data.BQL;
using PX.Data.BQL.Fluent;
using PX.Objects.Common;
using PX.Objects.CS;
using PX.Objects.IN;
using System.Collections.Generic;
using System.Linq;

namespace PX.Commerce.Objects
{
	public abstract class MatrixImportBase<TGraph> : PXGraphExtension<TGraph>
		where TGraph : InventoryItemMaintBase, new()
	{
		protected virtual void _(Events.RowSelected<InventoryItem> e)
		{
			if (!(e.Row is InventoryItem item) || item.IsTemplate == true) return;

			PXUIFieldAttribute.SetEnabled<InventoryItem.templateItemID>(e.Cache, item, Base.IsImport);

			if (item.TemplateItemID != null)
			{
				PXUIFieldAttribute.SetEnabled<InventoryItem.kitItem>(e.Cache, item, true);
				PXUIFieldAttribute.SetEnabled<InventoryItem.nonStockShip>(e.Cache, item, true);
			}
		}

		protected void _(Events.FieldSelecting<CSAnswers, CSAnswers.value> e, PXFieldSelecting baseMethod)
		{
			// only call base method when one exists
			baseMethod?.Invoke(e.Cache, e.Args);

			if (!(e.Row is CSAnswers row)) return;
			if (!(e.ReturnState is PXFieldState state)) return;
			if (!(Base.Caches[typeof(InventoryItem)].Current is InventoryItem item) || item.TemplateItemID == null || item.IsTemplate == true)
				return;

			string category = (string)(e.Cache.GetValueExt<CSAnswers.attributeCategory>(row) as PXFieldState)?.Value;
			if (category == CSAttributeGroup.attributeCategory.Variant && Base.IsImport)
			{
				var inactiveAttribute = SelectFrom<CSAnswers>.InnerJoin<InventoryItem>.On<CSAnswers.refNoteID.IsEqual<InventoryItem.noteID>>
					.Where<InventoryItem.inventoryID.IsEqual<@P.AsInt>
					.And<CSAnswers.isActive.IsEqual<False>
					.And<CSAnswers.attributeID.IsEqual<@P.AsString>>>>
					.View.Select(Base, item.TemplateItemID, row.AttributeID).RowCast<CSAnswers>().FirstOrDefault();

				state.Enabled = inactiveAttribute == null;
			}
		}

		protected virtual void _(Events.FieldVerifying<InventoryItem.templateItemID> e)
		{
			if (!(e.Row is InventoryItem currentItem)) return;
			if (currentItem.IsTemplate == true || currentItem.ItemClassID == null || e.NewValue == null || (int)e.NewValue == 0) return;

			InventoryItem templateItem = SelectFrom<InventoryItem>.
					Where<InventoryItem.inventoryID.IsEqual<@P.AsInt>>.View.Select(Base, e.NewValue).FirstOrDefault();

			if (templateItem == null) return;
			// there should not be any template item with a different item class to be selected here
			if (templateItem.ItemClassID == null || templateItem.ItemClassID != currentItem.ItemClassID) return;

			List<string> fieldsWithDifferentValues = new List<string>();

			if (!e.Cache.ObjectsEqual<InventoryItem.baseUnit>(currentItem, templateItem))
				fieldsWithDifferentValues.Add(PXUIFieldAttribute.GetDisplayName<InventoryItem.baseUnit>(e.Cache));

			if (!e.Cache.ObjectsEqual<InventoryItem.salesUnit>(currentItem, templateItem))
				fieldsWithDifferentValues.Add(PXUIFieldAttribute.GetDisplayName<InventoryItem.salesUnit>(e.Cache));

			if (!e.Cache.ObjectsEqual<InventoryItem.purchaseUnit>(currentItem, templateItem))
				fieldsWithDifferentValues.Add(PXUIFieldAttribute.GetDisplayName<InventoryItem.purchaseUnit>(e.Cache));

			if (!e.Cache.ObjectsEqual<InventoryItem.valMethod>(currentItem, templateItem))
				fieldsWithDifferentValues.Add(PXUIFieldAttribute.GetDisplayName<InventoryItem.valMethod>(e.Cache));

			if (!e.Cache.ObjectsEqual<InventoryItem.taxCategoryID>(currentItem, templateItem))
				fieldsWithDifferentValues.Add(PXUIFieldAttribute.GetDisplayName<InventoryItem.taxCategoryID>(e.Cache));

			if (!e.Cache.ObjectsEqual<InventoryItem.itemType>(currentItem, templateItem))
				fieldsWithDifferentValues.Add(PXUIFieldAttribute.GetDisplayName<InventoryItem.itemType>(e.Cache));

			if (fieldsWithDifferentValues.Count > 0)
			{
				if (Base.Item.Ask(BCObjectsMessages.AskAllowOverwritingFieldsHeader,
					PXMessages.LocalizeFormat(BCObjectsMessages.AskAllowOverwritingFieldsContent, currentItem.InventoryCD?.Trim(), templateItem.InventoryCD?.Trim(), string.Join(", ", fieldsWithDifferentValues)),
					MessageButtons.OKCancel) != WebDialogResult.OK)
				{
					e.Cancel = true;
					return;
				}
			}
		}

		protected virtual void _(Events.FieldUpdated<InventoryItem.templateItemID> e)
		{
			if (!(e.Row is InventoryItem currentItem)) return;
			if (currentItem.IsTemplate == true || e.NewValue == null || (int)e.NewValue == 0) return;

			InventoryItem templateItem = SelectFrom<InventoryItem>.
					Where<InventoryItem.inventoryID.IsEqual<@P.AsInt>>.View.Select(Base, e.NewValue).FirstOrDefault();

			currentItem.ItemType = templateItem.ItemType;
			currentItem.BaseUnit = templateItem.BaseUnit;
			currentItem.DecimalBaseUnit = templateItem.DecimalBaseUnit;
			currentItem.SalesUnit = templateItem.SalesUnit;
			currentItem.DecimalSalesUnit = templateItem.DecimalSalesUnit;
			currentItem.PurchaseUnit = templateItem.PurchaseUnit;
			currentItem.DecimalPurchaseUnit = templateItem.DecimalPurchaseUnit;
			currentItem.ValMethod = templateItem.ValMethod;
			currentItem.TaxCategoryID = templateItem.TaxCategoryID;
			currentItem.Visibility = templateItem.Visibility;
			currentItem.Availability = templateItem.Availability;
		}

		protected virtual void _(Events.RowPersisting<InventoryItem> e)
		{
			if (!(e.Row is InventoryItem item) || item.TemplateItemID == null || item.IsTemplate == true) return;
			bool isDeleted = e.Cache.GetStatus(e.Row) == PXEntryStatus.Deleted;
			if (isDeleted) return;

			var answerCaches = Base.Caches[typeof(CSAnswers)];
			Dictionary<string, CSAnswers> currentAnswersByID = Base.Answers
				.Select()
				.RowCast<CSAnswers>()?
				.ToDictionary(item => item.AttributeID) ?? [];

			// retrieve the list of inactive attributes of template item to exclude from validations
			var inactiveAttributes = SelectFrom<CSAnswers>.InnerJoin<InventoryItem>.On<CSAnswers.refNoteID.IsEqual<InventoryItem.noteID>>
				.Where<InventoryItem.inventoryID.IsEqual<@P.AsInt>
				.And<CSAnswers.isActive.IsEqual<False>>>
				.View.Select(Base, item.TemplateItemID).RowCast<CSAnswers>().ToList();

			foreach (CSAttributeGroup ag in SelectFrom<CSAttributeGroup>
				.InnerJoin<CSAttribute>.On<CSAttributeGroup.attributeID.IsEqual<CSAttribute.attributeID>>
				.Where<CSAttributeGroup.attributeCategory.IsEqual<@P.AsString>
				.And<CSAttributeGroup.entityClassID.IsEqual<@P.AsString>>>.View
				.Select(Base, CSAttributeGroup.attributeCategory.Variant, item.ItemClassID.ToString()))
			{
				currentAnswersByID.TryGetValue(ag.AttributeID, out CSAnswers an);

				// skip validation if attribute is inactive in template item
				if (an?.AttributeID != null && inactiveAttributes.Any(x => x.AttributeID == an.AttributeID))
					continue;

				var attributeValues = SelectFrom<CSAttributeDetail>
						.Where<CSAttributeDetail.attributeID.IsEqual<@P.AsString>>
						.View.Select(Base, ag.AttributeID).RowCast<CSAttributeDetail>();

				// if the attribute was created with no values defined in it
				if (attributeValues.Count() == 0)
					throw new PXException(BCObjectsMessages.AttributeHasNoDefinedValues, ag?.AttributeID);

				// if the attribute value field is empty
				if (an != null && string.IsNullOrWhiteSpace(an?.Value))
				{
					answerCaches.RaiseExceptionHandling<CSAnswers.value>(an, an?.Value, new PXSetPropertyException(e.Row, BCObjectsMessages.AttributeValueCannotBeEmpty, ag?.AttributeID));
					throw new PXException(BCObjectsMessages.AttributeValueCannotBeEmpty, ag?.AttributeID);
				}
			}

			var fetchedItemsWithAttributesGroups = GetInventoryItemWithAttributes(item)
				.GroupBy(x => x.GetItem<InventoryItem>().InventoryCD);

			foreach (var inventoryItemGroup in fetchedItemsWithAttributesGroups)
			{
				bool sameAttrValues = true;
				foreach (var result in inventoryItemGroup)
				{
					CSAnswers csa = result;
					if (!currentAnswersByID.TryGetValue(csa.AttributeID, out CSAnswers matchingCSAnswer))
						continue;

					if (csa.Value != matchingCSAnswer.Value)
					{
						sameAttrValues = false;
						break;
					}
				}

				if (sameAttrValues)
					throw new PXException(BCObjectsMessages.InvItemHasSameAttrValues, item.InventoryCD.Trim(), inventoryItemGroup.Key.Trim());
			}
		}

		/// <summary>
		/// Retrieves a list of inventory items and their associated attributes.
		/// </summary>
		/// <param name="item">The inventory item for which to retrieve associated attributes.</param>
		/// <returns>
		/// A list of <see cref="PXResult{InventoryItem, CSAnswers}"/> objects, where each result contains an inventory item
		/// and its associated attribute values.
		/// </returns>
		protected virtual List<PXResult<InventoryItem, CSAnswers>> GetInventoryItemWithAttributes(InventoryItem item)
		{
			var select = new PXSelectJoin<
				InventoryItem,
				InnerJoin<CSAnswers,
					On<CSAnswers.refNoteID, Equal<InventoryItem.noteID>>,
				InnerJoin<CSAttributeGroup,
					On<CSAttributeGroup.attributeID, Equal<CSAnswers.attributeID>,
					And<CSAttributeGroup.entityClassID, Equal<InventoryItem.itemClassID>,
					And<CSAttributeGroup.entityType, Equal<Constants.DACName<InventoryItem>>,
					And<CSAttributeGroup.attributeCategory, Equal<CSAttributeGroup.attributeCategory.variant>>>>>>>,
				Where<InventoryItem.isTemplate, Equal<False>,
					And<InventoryItem.itemStatus, NotEqual<InventoryItemStatus.unknown>,
					And<InventoryItem.templateItemID, Equal<Required<InventoryItem.templateItemID>>,
					And<InventoryItem.inventoryID, NotEqual<Required<InventoryItem.inventoryID>>,
					And<Match<Current<AccessInfo.userName>>>>>>>>(Base);

			return select.Select(item.TemplateItemID, item.InventoryID)
				.Cast<PXResult<InventoryItem, CSAnswers>>()
				.ToList();
		}

		protected virtual void _(Events.RowSelected<INItemXRef> e)
		{
			var row = e.Row;
			if (row == null) return;

			if (row.AlternateType == INAlternateType.ExternalSKu)
			{
				PXUIFieldAttribute.SetEnabled(Base.Caches[typeof(INItemXRef)], row, false);
			}
		}
	}	

	public class InventoryItemMatrixImport : MatrixImportBase<InventoryItemMaint>
	{
		public static bool IsActive() { return CommerceFeaturesHelper.CommerceEdition; }
	}

	public class NonStockItemMatrixImport : MatrixImportBase<NonStockItemMaint>
	{
		public static bool IsActive() { return CommerceFeaturesHelper.CommerceEdition; }
	}
}
