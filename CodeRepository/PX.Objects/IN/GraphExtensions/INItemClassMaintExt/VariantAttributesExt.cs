using PX.Data;
using PX.Data.BQL;
using PX.Data.BQL.Fluent;
using PX.Objects.CS;
using PX.Objects.IN.Matrix.GraphExtensions;
using PX.Objects.IN.Matrix.Graphs;
using PX.Objects.IN.Matrix.Utility;
using System;
using System.Collections.Generic;
using System.Linq;

namespace PX.Objects.IN.GraphExtensions.INItemClassMaintExt
{
	public class VariantAttributesExt : PXGraphExtension<IN.INItemClassMaint>
	{
		protected Lazy<bool> _hasTemplateWithChild;
		protected Lazy<bool> _childItemClassHasTemplateWithItems;

		public override void Initialize()
		{
			_hasTemplateWithChild = new Lazy<bool>(HasTemplateWithChild);
			base.Initialize();
		}

		public static bool IsActive()
		{
			return PXAccess.FeatureInstalled<FeaturesSet.matrixItem>();
		}
		
		protected virtual void _(Events.RowSelected<CSAttributeGroup> eventArgs)
		{
			if (eventArgs.Row == null)
				return;

			PXUIFieldAttribute.SetEnabled<CSAttributeGroup.attributeCategory>(eventArgs.Cache, eventArgs.Row,
				eventArgs.Row.ControlType == PX.CS.AttributeControlType.Combo);

			PXUIFieldAttribute.SetEnabled<CSAttributeGroup.required>(eventArgs.Cache, eventArgs.Row,
				eventArgs.Row.AttributeCategory != CSAttributeGroup.attributeCategory.Variant);
		}

		protected virtual void _(Events.FieldUpdated<CSAttributeGroup, CSAttributeGroup.attributeID> eventArgs)
		{
			eventArgs.Cache.SetDefaultExt<CSAttributeGroup.attributeCategory>(eventArgs.Row);
		}

		protected virtual void _(Events.FieldUpdated<CSAttributeGroup, CSAttributeGroup.attributeCategory> eventArgs)
		{
			if (eventArgs.Row?.AttributeCategory == CSAttributeGroup.attributeCategory.Variant)
			{
				eventArgs.Row.Required = false;
			}
		}


		protected virtual void _(Events.RowInserted<CSAttributeGroup> eventArgs)
		{
			var row = eventArgs.Row;
			if (row == null)
				return;

			int? itemClassID = eventArgs.Row.EntityClassID != null ? int.Parse(eventArgs.Row.EntityClassID) : null;
			// Acuminator disable once PX1043 SavingChangesInEventHandlers There is no DB update when updateDB parameter is false
			AddInactiveVarianAttributeToChildren(row, _hasTemplateWithChild, itemClassID, false);
		}

		protected virtual void _(Events.RowUpdated<CSAttributeGroup> eventArgs)
		{
			var row = eventArgs.Row;
			if (row == null)
				return;

			int? itemClassID = eventArgs.Row.EntityClassID != null ? int.Parse(eventArgs.Row.EntityClassID) : null;
			// Acuminator disable once PX1043 SavingChangesInEventHandlers There is no DB update when updateDB parameter is false
			UpdateChildVariantsIfNeeded(eventArgs.Row, eventArgs.OldRow, _hasTemplateWithChild, itemClassID, false);
		}

		private void UpdateChildVariantsIfNeeded(CSAttributeGroup row, CSAttributeGroup oldRow, Lazy<bool> hasTemplateWithChild, int? entityClassID, bool updateDB)
		{
			if (row.IsActive != oldRow.IsActive || row.AttributeCategory != oldRow.AttributeCategory)
			{
				AddInactiveVarianAttributeToChildren(row, hasTemplateWithChild, entityClassID, updateDB);
			}

			if (row.AttributeCategory == CSAttributeGroup.attributeCategory.Variant && row.IsActive == false && row.IsActive != oldRow.IsActive
				|| row.AttributeCategory == CSAttributeGroup.attributeCategory.Attribute && row.AttributeCategory != oldRow.AttributeCategory)
			{
				DeleteAttributeFromTemplates(row, entityClassID, updateDB);
			}
		}

		private void AddInactiveVarianAttributeToChildren(CSAttributeGroup row, Lazy<bool> hasTemplateWithChild, int? entityClassID, bool updateDB)
		{
			// when an active Variant added (or updated so to be an active Variant) we should add inactive variants to all related templates with matrix items
			// otherwise it would appear in templates as if it were active and cause confuse
			if (row.AttributeCategory != CSAttributeGroup.attributeCategory.Variant || row.IsActive == false || !hasTemplateWithChild.Value) return;

			var templates = SelectFrom<InventoryItem>
				.InnerJoin<TemplateChildInventoryItem>.On<InventoryItem.inventoryID.IsEqual<TemplateChildInventoryItem.templateItemID>>
				.Where<
					TemplateChildInventoryItem.itemClassID.IsEqual<@P.AsInt>
					.And<TemplateChildInventoryItem.isTemplate.IsEqual<boolFalse>>
					.And<TemplateChildInventoryItem.templateItemID.IsNotNull>>
			.AggregateTo<GroupBy<InventoryItem.noteID>>
			.View.Select(Base, entityClassID);

			foreach (InventoryItem template in templates)
			{
				var newAttribute = new CSAnswers()
				{
					AttributeID = row.AttributeID,
					RefNoteID = template.NoteID,
					IsActive = false
				};

				if (updateDB)
				{
					if (!PXDatabase.Update<CSAnswers>(
						new PXDataFieldRestrict<CSAnswers.attributeID>(newAttribute.AttributeID),
						new PXDataFieldRestrict<CSAnswers.refNoteID>(newAttribute.RefNoteID),
						new PXDataFieldAssign<CSAnswers.isActive>(newAttribute.IsActive)))
					{
						PXDatabase.Insert<CSAnswers>(
						new PXDataFieldAssign<CSAnswers.attributeID>(newAttribute.AttributeID),
						new PXDataFieldAssign<CSAnswers.refNoteID>(newAttribute.RefNoteID),
						new PXDataFieldAssign<CSAnswers.isActive>(newAttribute.IsActive),
						new PXDataFieldAssign("NoteID", PXDbType.UniqueIdentifier, Guid.NewGuid()));
					}
				}
				else
				{
					newAttribute = Base.Caches<CSAnswers>().Update(newAttribute);
				}
			}
		}

		private void DeleteAttributeFromTemplates(CSAttributeGroup row, int? entityClassID, bool updateDB)
		{
			var childAttributesToDelete = SelectFrom<CSAnswers>
				.InnerJoin<InventoryItem>.On<CSAnswers.refNoteID.IsEqual<InventoryItem.noteID>>
				.Where<
					InventoryItem.itemClassID.IsEqual<@P.AsInt>
					.And<InventoryItem.isTemplate.IsEqual<boolTrue>>
					.And<CSAnswers.attributeID.IsEqual<@P.AsString>>>
				.View.Select(Base, entityClassID, row.AttributeID);

			foreach (var record in childAttributesToDelete)
			{
				var attributeToDelete = (CSAnswers)record;

				if (updateDB)
				{
					PXDatabase.Delete<CSAnswers>(
						new PXDataFieldRestrict<CSAnswers.attributeID>(attributeToDelete.AttributeID),
						new PXDataFieldRestrict<CSAnswers.refNoteID>(attributeToDelete.RefNoteID));
				}
				else
				{
					Base.Caches<CSAnswers>().Delete(attributeToDelete);
				}
			}
		}

		protected virtual void _(Events.RowPersisting<CSAttributeGroup> eventArgs)
		{
			var row = eventArgs.Row;
			if (row == null)
				return;

			var command = eventArgs.Operation & PXDBOperation.Command;

			switch(command)
			{
				case PXDBOperation.Insert:
					ValidateInsert(eventArgs.Cache, _hasTemplateWithChild, row);
					break;
				case PXDBOperation.Update:
					ValidateUpdate(eventArgs.Cache, _hasTemplateWithChild, row);
					break;
				case PXDBOperation.Delete:
					ValidateDelete(eventArgs.Cache, _hasTemplateWithChild, row, true);
					break;
			}
		}

		protected virtual void ValidateInsert(PXCache cache, Lazy<bool> hasTemplateWithChild, CSAttributeGroup row, bool throwException = false)
		{
		}

		protected virtual void ValidateUpdate(PXCache cache, Lazy<bool> hasTemplateWithChild, CSAttributeGroup row, bool throwException = false, CSAttributeGroup oldRow = null)
		{
			if (oldRow == null)
				oldRow = CSAttributeGroup.PK.Find(Base, row.AttributeID, row.EntityClassID, row.EntityType);

			ValidateActiveAttributeCategoryUpdate(cache, hasTemplateWithChild, row, throwException, oldRow);
			ValidateVariantAttributeIsActiveUpdate(cache, hasTemplateWithChild, row, throwException, oldRow);
		}

		private void ValidateActiveAttributeCategoryUpdate(PXCache cache, Lazy<bool> hasTemplateWithChild, CSAttributeGroup row, bool throwException, CSAttributeGroup oldRow)
		{
			var isAttributeDefaultRowColumnAttribute = IsAttributeDefaultRowColumnAttribute(oldRow, out string templateIDs);

			if (oldRow != null && oldRow.AttributeCategory != row.AttributeCategory &&
				row.IsActive == true && (hasTemplateWithChild.Value || isAttributeDefaultRowColumnAttribute))
			{
				// changing the attribute category from "Attribute" to "Variant" must be allowed
				if (row.AttributeCategory == CSAttributeGroup.attributeCategory.Variant)
				{
					return;
				}

				// changing the attribute category from "Variant" to "Attribute" must be allowed if all related Template Items with existing Matrix Items have that variant attribute as Inactive
				if (row.AttributeCategory == CSAttributeGroup.attributeCategory.Attribute && !isAttributeDefaultRowColumnAttribute
					&& hasTemplateWithChild.Value && VariantCanBeDeactivated(oldRow.EntityClassID, oldRow.AttributeID))
				{
					return;
				}

				var exception = isAttributeDefaultRowColumnAttribute ?
					new PXSetPropertyException<CSAttributeGroup.attributeCategory>(Messages.CantChangeAttributeCategoryForMatrixTemplate, templateIDs) :
					new PXSetPropertyException<CSAttributeGroup.attributeCategory>(Messages.CantChangeAttributeCategoryForMatrixItem);

				if (!throwException)
					cache.RaiseExceptionHandling<CSAttributeGroup.attributeCategory>(row, row.AttributeCategory, exception);
				else
					throw exception;
			}
		}

		private void ValidateVariantAttributeIsActiveUpdate(PXCache cache, Lazy<bool> hasTemplateWithChild, CSAttributeGroup row, bool throwException, CSAttributeGroup oldRow)
		{
			var isAttributeDefaultRowColumnAttribute = IsAttributeDefaultRowColumnAttribute(oldRow, out string templateIDs);

			if (oldRow?.AttributeCategory == CSAttributeGroup.attributeCategory.Variant &&
				oldRow.IsActive != row.IsActive && (hasTemplateWithChild.Value || isAttributeDefaultRowColumnAttribute))
			{
				// it must be possible to make an inactive variant attribute active. It doesn't have an impact on any existing templates
				if (row.IsActive == true) return;

				//	making an active variant attribute inactive should be allowed if all related Template Items with existing Matrix Items have that variant attribute as Inactive
				if (!isAttributeDefaultRowColumnAttribute && hasTemplateWithChild.Value
					&& VariantCanBeDeactivated(oldRow.EntityClassID, oldRow.AttributeID))
				{
					return;
				}

				var exception = isAttributeDefaultRowColumnAttribute ?
					new PXSetPropertyException<CSAttributeGroup.isActive>(Messages.CantChangeAttributeIsActiveFlagForMatrixTemplate, templateIDs) :
					new PXSetPropertyException<CSAttributeGroup.isActive>(Messages.CantChangeAttributeIsActiveFlagForMatrixItem);

				if (!throwException)
					cache.RaiseExceptionHandling<CSAttributeGroup.isActive>(row, row.IsActive, exception);
				else
					throw exception;
			}
		}

		protected virtual void ValidateDelete(PXCache cache, Lazy<bool> hasTemplateWithChild, CSAttributeGroup row, bool throwException = false)
		{
			string templateIDs = string.Empty;

			var oldRow = CSAttributeGroup.PK.Find(Base, row.AttributeID, row.EntityClassID, row.EntityType);

			if (oldRow?.AttributeCategory == CSAttributeGroup.attributeCategory.Variant && oldRow.IsActive == true &&
				(hasTemplateWithChild.Value || IsAttributeDefaultRowColumnAttribute(oldRow, out templateIDs)))
			{
				if (hasTemplateWithChild.Value && VariantCanBeDeactivated(oldRow.EntityClassID, oldRow.AttributeID)) return;

				var exception = hasTemplateWithChild.Value ?
					new PXSetPropertyException<CSAttributeGroup.attributeCategory>(Messages.CantDeleteVariantAttributeForMatrixItem, row.AttributeID) :
					new PXSetPropertyException<CSAttributeGroup.attributeCategory>(Messages.CantDeleteVariantAttributeForMatrixTemplate, row.AttributeID, templateIDs);

				if (!throwException)
					cache.RaiseExceptionHandling<CSAttributeGroup.attributeCategory>(row, row.AttributeCategory, exception);
				else
					throw exception;
			}
		}

		private bool VariantCanBeDeactivated(string classID, string attributeID)
		{
			InventoryItem childWithActiveAttribute = SelectFrom<InventoryItem>
			.InnerJoin<CSAnswers>.On<CSAnswers.refNoteID.IsEqual<InventoryItem.noteID>>
			.Where<
				InventoryItem.itemClassID.IsEqual<@P.AsInt>
				.And<InventoryItem.isTemplate.IsEqual<boolFalse>>
				.And<InventoryItem.templateItemID.IsNotNull>
				.And<CSAnswers.attributeID.IsEqual<@P.AsString>>
				.And<CSAnswers.isActive.IsEqual<boolTrue>>>
			.View.ReadOnly.SelectSingleBound(Base, null, classID, attributeID);

			// we can delete (or deactivate) a variant from a class when all related matrix items have the variant deactivated (or there are no templates with matrix items)
			return childWithActiveAttribute == null;
		}

		protected virtual bool IsAttributeDefaultRowColumnAttribute(CSAttributeGroup attributeGroup, out string templateIDs)
		{
			const int MaxTemplates = 10;
			const string Separator = ", ";

			if (attributeGroup?.EntityType != typeof(InventoryItem).FullName)
			{
				templateIDs = null;
				return false;
			}

			PXResultset<InventoryItem> template = PXSelect<InventoryItem,
				Where<InventoryItem.isTemplate, Equal<True>, And<InventoryItem.itemClassID, Equal<Required<CSAttributeGroup.entityClassID>>,
				And<Where<InventoryItem.defaultColumnMatrixAttributeID, Equal<Required<CSAttributeGroup.attributeID>>,
					Or<InventoryItem.defaultRowMatrixAttributeID, Equal<Required<CSAttributeGroup.attributeID>>>>>>>>
				.SelectWindowed(Base, 0, MaxTemplates, attributeGroup.EntityClassID, attributeGroup.AttributeID, attributeGroup.AttributeID);

			if (template.Count == 0)
			{
				templateIDs = null;
				return false;
			}

			templateIDs = string.Join(Separator, template.RowCast<InventoryItem>().Select(s => s.InventoryCD));

			return true;
		}

		protected virtual void _(Events.RowDeleting<CSAttributeGroup> eventArgs)
		{
			var row = eventArgs.Row;
			if (row == null)
				return;

			var oldRow = CSAttributeGroup.PK.Find(Base, row.AttributeID, row.EntityClassID, row.EntityType);
			if (oldRow?.AttributeCategory == CSAttributeGroup.attributeCategory.Variant)
			{
				var isAttributeDefaultRowColumnAttribute = IsAttributeDefaultRowColumnAttribute(oldRow, out string templateIDs);

				if (!isAttributeDefaultRowColumnAttribute && _hasTemplateWithChild.Value
					&& VariantCanBeDeactivated(oldRow.EntityClassID, oldRow.AttributeID)) return;

				if (isAttributeDefaultRowColumnAttribute)
					throw new PXSetPropertyException<CSAttributeGroup.attributeCategory>(Messages.CantDeleteVariantAttributeForMatrixTemplate, row.AttributeID, templateIDs);

				if (_hasTemplateWithChild.Value)
					throw new PXSetPropertyException<CSAttributeGroup.attributeCategory>(Messages.CantDeleteVariantAttributeForMatrixItem, row.AttributeID);
			}
		}

		protected virtual bool HasTemplateWithChild(int? itemClassID, bool clearQueryCache)
		{
			var childItemSelect = new PXSelectReadonly<InventoryItem,
				Where<InventoryItem.itemClassID, Equal<Required<IN.InventoryItem.itemClassID>>,
					And<InventoryItem.isTemplate, Equal<False>,
					And<InventoryItem.templateItemID, IsNotNull>>>>(Base);

			if (clearQueryCache)
				childItemSelect.Cache.ClearQueryCache();

			InventoryItem childItem = childItemSelect.SelectSingle(itemClassID);

			return childItem != null;
		}

		protected virtual bool HasTemplateWithChild()
			=> HasTemplateWithChild(Base.itemclass.Current.ItemClassID, true);

		/// Overrides <seealso cref="INItemClassMaint.MergeAttributes(INItemClass, IEnumerable{CSAttributeGroup})"/>
		[PXOverride]
		public void MergeAttributes(INItemClass child, IEnumerable<CSAttributeGroup> attributesTemplate,
			Action<INItemClass, IEnumerable<CSAttributeGroup>> base_MergeAttributes)
		{
			int? childItemClassID = child.ItemClassID;
			_childItemClassHasTemplateWithItems = new Lazy<bool>(() => HasTemplateWithChild(childItemClassID, false));

			base_MergeAttributes(child, attributesTemplate);
		}

		/// Overrides <seealso cref="INItemClassMaint.MergeAttribute(INItemClass, CSAttributeGroup, CSAttributeGroup)"/>
		[PXOverride]
		public void MergeAttribute(INItemClass child, CSAttributeGroup existingAttribute, CSAttributeGroup attr,
			Action<INItemClass, CSAttributeGroup, CSAttributeGroup> base_MergeAttribute)
		{
			if (existingAttribute == null)
			{
				ValidateInsert(Base.Mapping.Cache, _childItemClassHasTemplateWithItems, attr, true);
				AddInactiveVarianAttributeToChildren(attr, _childItemClassHasTemplateWithItems, child.ItemClassID, true);
			}
			else
			{
				ValidateUpdate(Base.Mapping.Cache, _childItemClassHasTemplateWithItems, attr, true, existingAttribute);
				UpdateChildVariantsIfNeeded(attr, existingAttribute, _childItemClassHasTemplateWithItems, child.ItemClassID, true);
			}

			base_MergeAttribute(child, existingAttribute, attr);
		}

		/// Overrides <seealso cref="INItemClassMaint.Persist()"/>
		[PXOverride]
		public void Persist(
			Action base_Persist)
		{
			PXCache groupCache = Base.Mapping.Cache;

			bool orderOfVariantsChanged = groupCache.Updated.RowCast<CSAttributeGroup>().Any(g =>
				g.AttributeCategory == CSAttributeGroup.attributeCategory.Variant &&
				g.SortOrder != (short?)groupCache.GetValueOriginal<CSAttributeGroup.sortOrder>(g));

			base_Persist();

			if (orderOfVariantsChanged && _hasTemplateWithChild.Value)
				RecalcAttributeDescriptionGroup(Base.itemclass.Current.ItemClassID);
		}

		public virtual void RecalcAttributeDescriptionGroup(int? itemClassID)
		{
			PXLongOperation.StartOperation(Base, delegate ()
			{
				bool hasErrors = false;

				var newGraph = PXGraph.CreateInstance<TemplateInventoryItemMaint>();
				var varianAttributesExt = newGraph.FindImplementation<CreateMatrixItemsTabExt>();
				var attributeGroupHelper = varianAttributesExt.GetAttributeGroupHelper(newGraph);

				var templates = SelectFrom<InventoryItem>
					.Where<InventoryItem.isTemplate.IsEqual<True>.And<InventoryItem.itemClassID.IsEqual<@P.AsInt>>>
					.View.ReadOnly.Select(newGraph, itemClassID);

				foreach (InventoryItem template in templates)
				{
					try
					{
						newGraph.Clear();
						attributeGroupHelper.Recalculate(template);
						newGraph.Save.Press();
					}
					catch(Exception e)
					{
						hasErrors = true;
						PXTrace.WriteError(Messages.TemplateCouldNotUpdateAttributeDescriptionGroup, template.InventoryCD.Trim());
						PXTrace.WriteError(e);
					}
				}

				if (hasErrors)
					throw new PXException(Messages.ItemClassCouldNotUpdateAttributeDescriptionGroup);
			});
		}
	}
}
