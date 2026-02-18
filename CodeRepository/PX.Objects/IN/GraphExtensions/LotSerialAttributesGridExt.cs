using PX.Common;
using PX.CS;
using PX.Data;
using PX.Objects.Common;
using System;
using System.Collections.Generic;
using System.Linq;

namespace PX.Objects.IN.GraphExtensions
{
	public abstract class LotSerialAttributesGridExt<TGraph, TAttributesHeader> : LotSerialGraphExtBase<TGraph>
		where TGraph : PXGraph
		where TAttributesHeader: class, ILotSerialAttributesHeader, IBqlTable, new()
	{
		#region Initialize

		public override void Initialize()
		{
			base.Initialize();

			PXUIFieldAttribute.SetEnabled(Base.Caches<INItemLotSerialAttribute>(), null, false);

			Base.Caches<INItemLotSerialAttribute>().AllowInsert =
			Base.Caches<INItemLotSerialAttribute>().AllowDelete = false;

			if (Base.Views.Caches.Contains(typeof(INItemLotSerialAttribute)))
				Base.Views.Caches.Remove(typeof(INItemLotSerialAttribute));

			AddValueColumn();
		}

		protected virtual void AddValueColumn()
		{
			var cache = Base.Caches<INItemLotSerialAttribute>();

			if (!cache.Fields.Contains(ValueFieldName))
			{
				cache.Fields.Add(ValueFieldName);

				Base.FieldSelecting.AddHandler(
					cache.GetItemType(),
					ValueFieldName,
					(s, e) => AttributeValueFieldSelecting(ValueFieldName, e));

				Base.FieldUpdating.AddHandler(
					cache.GetItemType(),
					ValueFieldName,
					(s, e) => AttributeValueFieldUpdating(ValueFieldName, e));
			}
		}

		#endregion Initialize

		#region Event Handlers

		protected virtual void AttributeValueFieldSelecting(string fieldName, PXFieldSelectingEventArgs e)
		{
			e.ReturnState = PXFieldState.CreateInstance(null, typeof(string), displayName: Messages.LotSerialAttributeValue);

			var attribute = (INItemLotSerialAttribute)e.Row;
			if (attribute != null)
			{
				object returnState = GetAttributesHeaderView().Cache.GetStateExt(
					GetAttributesHeader(attribute.InventoryID, attribute.LotSerialNbr, false),
					ConvertAttributeIDToFieldName(attribute.AttributeID));

				if (returnState is PXFieldState state)
				{
					state.SetFieldName(fieldName);
					state.Enabled = GetAttributeEnabled(attribute);
					e.ReturnState = state;
					e.ReturnValue = state.Value;
				}

				base.FieldSelecting(attribute.AttributeID, e);
			}
		}

		protected virtual void AttributeValueFieldUpdating(string fieldName, PXFieldUpdatingEventArgs e)
		{
			var attribute = (INItemLotSerialAttribute)e.Row;

			if (attribute != null)
			{
				TAttributesHeader attributesHeader = GetAttributesHeader(attribute.InventoryID, attribute.LotSerialNbr, true);

				var requiredAttributes = GetAttributes(attributesHeader.InventoryID)
					.Where(a => a.Required && a.IsActive)
					.Select(a => a.AttributeID);

				if (e.NewValue == null && !AllowEmptyRequiredAttribute() &&
					requiredAttributes?.Contains(attribute.AttributeID, StringComparer.OrdinalIgnoreCase) == true)
				{
					if (GetAttributesHeaderView().Cache.RaiseExceptionHandling(
							ConvertAttributeIDToFieldName(attribute.AttributeID), attributesHeader, null,
							new PXSetPropertyException(attributesHeader, ErrorMessages.FieldIsEmpty, PXErrorLevel.RowError)))
					{
						var inventory = InventoryItem.PK.Find(Base, attribute.InventoryID);

						throw new PXSetPropertyException(attribute,
							Messages.LotSerialAttributesAreRequiredForReceipt, attributesHeader.LotSerialNbr, inventory?.InventoryCD?.Trim());
					}
				}
				else
				{
					SetValue(attributesHeader, attribute.AttributeID, e.NewValue);
				}
			}
		}
		#endregion Event Handlers

		#region Methods

		#region Abstract

		public abstract PXSelectBase<TAttributesHeader> GetAttributesHeaderView();

		protected abstract TAttributesHeader GetAttributesHeader(int? inventoryID, string lotSerialNbr, bool insert);

		#endregion Abstract

		protected virtual void VerifyRequiredAttributes(TAttributesHeader header)
		{
			var requiredAttributes = GetRequiredAttributes(header.InventoryID).Select(a => a.AttributeID);

			foreach (string requiredAttributeID in requiredAttributes)
			{
				if (GetValue(header, requiredAttributeID) != null)
					continue;

				var attribute = GetKeyValueAttribute(requiredAttributeID);

				if (attribute.ControlType == AttributeControlType.CheckBox) // Empty checkbox attributes should have 'false' value by default. Otherwise, we cannot find them (it should not be possible to delete the attribute if related released value exists)
				{
					SetValue(header, requiredAttributeID, false);
					continue;
				}

				if (AllowEmptyRequiredAttribute())
					continue;

				var attributesHeaderCache = GetAttributesHeaderView().Cache;

				if (!ShowErrorOnAttributeField() ||
					attributesHeaderCache.RaiseExceptionHandling(ConvertAttributeIDToFieldName(requiredAttributeID), header, null,
						new PXSetPropertyException(header, ErrorMessages.FieldIsEmpty, PXErrorLevel.RowError)))
				{
					var inventory = InventoryItem.PK.Find(Base, header.InventoryID);

					throw new PXRowPersistingException(ValueFieldName, null,
						Messages.LotSerialAttributesAreRequiredForReceipt, header.LotSerialNbr, inventory?.InventoryCD?.Trim());
				}
			}
		}

		protected virtual bool AllowEmptyRequiredAttribute()
		{
			return false;
		}

		protected virtual bool ShowErrorOnAttributeField()
		{
			return true;
		}

		protected virtual bool GetAttributeEnabled(INItemLotSerialAttribute attribute)
		{
			return true;
		}

		#endregion Methods
	}
}
