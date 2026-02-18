using PX.Common;
using PX.CS;
using PX.Data;
using PX.Objects.IN.DAC.Projections;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Web.Compilation;

namespace PX.Objects.IN.GraphExtensions
{
	public abstract class LotSerialGraphExtBase<TGraph> : PXGraphExtension<TGraph>
		where TGraph : PXGraph
	{
		public class AttributeInformation
		{
			public string AttributeID { get; init; }
			public bool Required { get; init; }
			public bool IsActive { get; init; }
			public short SortOrder { get; init; }
		}

		protected const string LotSerialAttributesMaintenanceScreenID = "IN209600"; // TODO: LotSerialAttributes: get ScreenID from Site Map
		protected const string ValueFieldName = "Value";

		protected Dictionary<string, KeyValueHelper.Attribute> _attributes;

		protected virtual KeyValueHelper.Attribute GetKeyValueAttribute(string attributeID, bool skipException = false)
		{
			if (_attributes == null)
			{
				_attributes = KeyValueHelper.Def.GetAttributes(LotSerialAttributesMaintenanceScreenID)?
					.ToDictionary(a => a.AttributeID, a => a.Attribute, StringComparer.OrdinalIgnoreCase);
			}

			if (_attributes?.TryGetValue(attributeID, out var result) == true)
				return result;

			if (!skipException)
			{
				throw new Common.Exceptions.RowNotFoundException(Base.Caches<CSAttribute>(), attributeID);
			}

			return null;
		}

		protected virtual void FieldSelecting(string attributeID, PXFieldSelectingEventArgs args)
		{
			var attribute = GetKeyValueAttribute(attributeID);

			if (attribute.ControlType == AttributeControlType.GISelector)
			{
				Type cacheType = PXBuildManager.GetType(attribute.SchemaObject, throwOnError: true);
				PXCache cache = Base.Caches[cacheType];

				object fstate = null;
				cache.RaiseFieldSelecting(attribute.SchemaField, null, ref fstate, true);
				var fs = fstate as PXFieldState;

				if (null != fs)
				{
					var newState = PXFieldState.CreateInstance(fs, fs.DataType);
					newState.Required = null;
					var value = args.ReturnValue;
					args.ReturnState = newState;
					newState.Value = value;

					if (!string.IsNullOrEmpty(fs.ValueField))
						newState.ValueField = fs.ValueField;
				}
			}
		}

		protected virtual string ConvertAttributeIDToFieldName(string attributeID)
		{
			return string.Concat(KeyValueHelper.AttributePrefix, attributeID);
		}

		protected virtual string ConvertFieldNameToAttributeID(string fieldName)
		{
			return fieldName.RemoveFromStart(KeyValueHelper.AttributePrefix);
		}

		public virtual object GetValue<TAttributesHeader>(TAttributesHeader attributesHeader, string attributeID, PXCache cache = null)
			where TAttributesHeader : class, IBqlTable, new()
		{
			object returnValue = null;

			(cache ?? Base.Caches<TAttributesHeader>()).RaiseFieldSelecting(
				ConvertAttributeIDToFieldName(attributeID), attributesHeader, ref returnValue, false);

			if (returnValue is PXFieldState state)
				returnValue = state.Value;

			return returnValue;
		}

		public virtual TAttributesHeader SetValue<TAttributesHeader>(
			TAttributesHeader attributesHeader, string attributeID, object value, PXCache<TAttributesHeader> attributesHeaderCache = null)
			where TAttributesHeader : class, IBqlTable, ILotSerialAttributesHeader, new()
		{
			attributesHeaderCache ??= Base.Caches<TAttributesHeader>();

			attributesHeaderCache.SetValueExt(attributesHeader, ConvertAttributeIDToFieldName(attributeID), value);

			return attributesHeaderCache.Update(attributesHeader);
		}

		public virtual TAttributesHeaderDestination CopyAttributes<TAttributesHeaderSource, TAttributesHeaderDestination>(
			TAttributesHeaderSource source,
			TAttributesHeaderDestination destination,
			PXCache<TAttributesHeaderSource> sourceCache = null,
			PXCache<TAttributesHeaderDestination> destinationCache = null)
			where TAttributesHeaderSource : class, IBqlTable, ILotSerialAttributesHeader, new()
			where TAttributesHeaderDestination : class, IBqlTable, ILotSerialAttributesHeader, new()
		{
			foreach (var attribute in GetAttributes(source.InventoryID))
			{
				object attributeValue = GetValue(source, attribute.AttributeID, sourceCache);

				if (attributeValue == null && attribute.Required && attribute.IsActive)
				{
					var item = InventoryItem.PK.Find(Base, source.InventoryID);

					throw new PXException(Messages.LotSerialAttributesAreRequiredForReceipt, source.LotSerialNbr, item?.InventoryCD?.Trim());
				}

				destination = SetValue(destination, attribute.AttributeID, attributeValue, destinationCache);
			}

			return destination;
		}

		protected virtual IEnumerable<AttributeInformation> GetAttributes(int? inventoryID)
		{
			var result = new List<AttributeInformation>();

			if (inventoryID == null)
				return result;

			var itemLotSerialAttributes = InventoryItemLotSerialAttributes.PK.Find(Base, inventoryID);
			if (itemLotSerialAttributes == null)
				return result;

			for (int attributeIndex = 0; attributeIndex < itemLotSerialAttributes.AttributeIdentifiers?.Length; attributeIndex++)
			{
				result.Add(new AttributeInformation
				{
					AttributeID = itemLotSerialAttributes.AttributeIdentifiers[attributeIndex],
					Required = itemLotSerialAttributes.AttributeRequired[attributeIndex],
					IsActive = itemLotSerialAttributes.AttributeIsActive[attributeIndex],
					SortOrder = itemLotSerialAttributes.AttributeSortOrder[attributeIndex]
				});
			}

			return result;
		}

		protected virtual IEnumerable<AttributeInformation> GetRequiredAttributes(int? inventoryID)
		{
			return GetAttributes(inventoryID)
				.Where(a => a.Required && a.IsActive);
		}
	}
}
