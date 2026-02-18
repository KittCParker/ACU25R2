using PX.Data;
using PX.Data.BQL;
using PX.Data.BQL.Fluent;
using PX.DbServices.Commands.Data;
using PX.DbServices.Points.DbmsBase;
using PX.DbServices.QueryObjectModel;
using PX.Objects.CS;
using PX.Objects.IN.DAC;
using PX.Objects.PO;
using PX.Objects.AR;
using System;
using System.Collections.Generic;
using System.Linq;

namespace PX.Objects.IN.GraphExtensions.INLotSerClassMaintExt
{
	public class LotSerialAttributesExt : LotSerialAttributeConfigurationBase<INLotSerClassMaint>
	{
		private const string DeletedDatabaseRecordField = "DeletedDatabaseRecord";
		private const string CompanyIDField = "CompanyID";
		private const int ChunkSize = 1000;

		public static bool IsActive() => PXAccess.FeatureInstalled<FeaturesSet.lotSerialAttributes>();

		#region Selects
		public
			SelectFrom<INLotSerClassAttribute>
			.InnerJoin<CSAttribute>.On<INLotSerClassAttribute.FK.Attribute>
			.Where<INLotSerClassAttribute.lotSerClassID.IsEqual<INLotSerClass.lotSerClassID.AsOptional>>
			.OrderBy<INLotSerClassAttribute.sortOrder.Asc>
			.View Attributes;

		public
			SelectFrom<INItemLotSerialAttribute>
			.InnerJoin<InventoryItem>.On<INItemLotSerialAttribute.FK.InventoryItem>
			.Where<InventoryItem.lotSerClassID.IsEqual<INLotSerClass.lotSerClassID.FromCurrent>
				.And<INItemLotSerialAttribute.attributeID.IsEqual<INLotSerClassAttribute.attributeID.FromCurrent>>>
			.View ItemAttributes;

		public
			SelectFrom<INRegisterItemLotSerialAttributesHeader>
			.InnerJoin<InventoryItem>.On<INRegisterItemLotSerialAttributesHeader.FK.InventoryItem>
			.Where<InventoryItem.lotSerClassID.IsEqual<INLotSerClassAttribute.lotSerClassID.FromCurrent>>
			.View InventoryLotSerialAttributeHeader;

		public
			SelectFrom<POReceiptItemLotSerialAttributesHeader>
			.InnerJoin<InventoryItem>.On<POReceiptItemLotSerialAttributesHeader.FK.InventoryItem>
			.Where<InventoryItem.lotSerClassID.IsEqual<INLotSerClassAttribute.lotSerClassID.FromCurrent>>
			.View POReceiptLotSerialAttributeHeader;

		public
			SelectFrom<INLotSerClass>
			.Where<INLotSerClass.lotSerClassID.IsEqual<INLotSerClass.lotSerClassID.FromCurrent>>
			.View CurrentLotSerClass;
		#endregion

		#region Event Handlers
		#region INLotSerClass

		protected virtual void _(Events.RowSelected<INLotSerClass> e)
		{
			Attributes.AllowInsert =
			Attributes.AllowDelete =
			Attributes.AllowUpdate = IsLotSerialAttributesApplicable(e.Row);
		}

		protected virtual void _(Events.FieldVerifying<INLotSerClass, INLotSerClass.lotSerAssign> e)
		{
			if ((string)e.NewValue != INLotSerAssign.WhenReceived && !object.Equals(e.NewValue, e.OldValue))
			{
				if (!ValidateAttributeValues(e.Row))
					e.NewValue = e.OldValue;
			}
		}

		protected virtual void _(Events.FieldVerifying<INLotSerClass, INLotSerClass.lotSerTrack> e)
		{
			if ((string)e.NewValue == INLotSerTrack.NotNumbered && !object.Equals(e.NewValue, e.OldValue))
			{
				if (!ValidateAttributeValues(e.Row))
					e.NewValue = e.OldValue;
			}
		}

		protected virtual void _(Events.RowUpdated<INLotSerClass> e)
		{
			if (!IsLotSerialAttributesApplicable(e.Row))
			{
				DeleteAllLotSerialAttributes(e.Row);
			}
		}

		protected virtual void _(Events.RowPersisting<INLotSerClass> e)
		{
			INLotSerClass cls = (INLotSerClass)e.Row;
			if (cls == null)
				return;

			if (e.Operation == PXDBOperation.Insert || e.Operation == PXDBOperation.Update)
			{
				if (cls.UseLotSerSpecificDetails == true)
				{
					var itemsInSalesPrices = SelectFrom<INLotSerClass>
					.InnerJoin<InventoryItem>.On<InventoryItem.lotSerClassID.IsEqual<INLotSerClass.lotSerClassID>>
					.InnerJoin<ARSalesPrice>.On<ARSalesPrice.inventoryID.IsEqual<InventoryItem.inventoryID>>
					.Where<INLotSerClass.lotSerClassID.IsEqual<@P.AsString>>.View.Select(Base, cls.LotSerClassID).RowCast<InventoryItem>().GroupBy(_ => _.InventoryCD).ToDictionary(group => group.Key, group => group.ToList());

					if (itemsInSalesPrices.Any())
					{
						string itemsWithPrices = string.Join(", ", itemsInSalesPrices.Keys);

						var exception = new PXSetPropertyException(cls, Messages.LotSerialAttributesPriceExist, itemsWithPrices);
						if (e.Cache.RaiseExceptionHandling<INLotSerClass.useLotSerSpecificDetails>(e.Row, false, exception))
						{
							throw exception;
						}
					}
					else
					{
						var itemsInPriceWorksheets = SelectFrom<INLotSerClass>
						.InnerJoin<InventoryItem>.On<InventoryItem.lotSerClassID.IsEqual<INLotSerClass.lotSerClassID>>
						.InnerJoin<ARPriceWorksheetDetail>.On<ARPriceWorksheetDetail.inventoryID.IsEqual<InventoryItem.inventoryID>>
						.InnerJoin<ARPriceWorksheet>.On<ARPriceWorksheet.refNbr.IsEqual<ARPriceWorksheetDetail.refNbr>>
						.Where<INLotSerClass.lotSerClassID.IsEqual<@P.AsString>.And<ARPriceWorksheet.status.IsNotEqual<SPWorksheetStatus.released>>>.View.Select(Base, cls.LotSerClassID).RowCast<InventoryItem>().GroupBy(_ => _.InventoryCD).ToDictionary(group => group.Key, group => group.ToList());

						if (itemsInPriceWorksheets.Any())
						{
							string itemsWithLinesINPriceSheets = string.Join(", ", itemsInPriceWorksheets.Keys);

							var exception = new PXSetPropertyException(cls, Messages.LotSerialAttributesPriceWorksheetExist, itemsWithLinesINPriceSheets);
							if (e.Cache.RaiseExceptionHandling<INLotSerClass.useLotSerSpecificDetails>(e.Row, false, exception))
							{
								throw exception;
							}
						}
					}
				}
			}
		}

		#endregion INLotSerClass
		#region INLotSerClassAttribute

		protected virtual void _(Events.RowSelected<INLotSerClassAttribute> e)
		{
			PXUIFieldAttribute.SetEnabled<INLotSerClassAttribute.attributeID>(e.Cache, e.Row,
				e.Row?.AttributeID == null || e.Cache.GetStatus(e.Row) == PXEntryStatus.Inserted);
		}

		protected virtual void _(Events.RowDeleting<INLotSerClassAttribute> e)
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
				throw new PXException(Messages.ClassLotSerialAttributeValuesExist);

			if (!Base.IsContractBasedAPI && FindUnreleasedAttributeValues(e.Row) && Attributes.Ask(
				Messages.Warning, CR.Messages.AttributeDeleteWarning, MessageButtons.OKCancel) != WebDialogResult.OK)
			{
				e.Cancel = true;
				return;
			}
		}

		protected virtual void _(Events.RowDeleted<INLotSerClassAttribute> e)
		{
			ClearAttributeValues(e.Row);
		}

		protected virtual void _(Events.FieldVerifying<INLotSerClassAttribute, INLotSerClassAttribute.attributeID> e)
		{
			if (e?.NewValue == null) return;

			var attribute = PXSelectorAttribute.Select<INLotSerClassAttribute.attributeID>(e.Cache, e.Row, e.NewValue);

			if (attribute == null)
			{
				throw new PXSetPropertyException<INLotSerClassAttribute.attributeID>(PX.Data.ErrorMessages.ValueDoesntExist, PXUIFieldAttribute.GetDisplayName<INLotSerClassAttribute.attributeID>(e.Cache), e.NewValue);
			}
		}

		#endregion INLotSerClassAttribute
		#endregion Event Handlers
		#region Methods

		protected override bool IsAttributeCacheDirty()
		{
			return Attributes.Cache.IsDirty;
		}

		protected virtual bool IsLotSerialAttributesApplicable(INLotSerClass lotSerClass)
		{
			return lotSerClass?.LotSerAssign == INLotSerAssign.WhenReceived &&
				lotSerClass.LotSerTrack != INLotSerTrack.NotNumbered;
		}

		protected virtual void DeleteAllLotSerialAttributes(INLotSerClass lotSerClass)
		{
			foreach (var attribute in Attributes.View.SelectMultiBound(new[] { lotSerClass }).RowCast<INLotSerClassAttribute>())
			{
				var currentAttribute = attribute;

				if (currentAttribute.IsActive == true)
				{
					currentAttribute.IsActive = false;
					currentAttribute = Attributes.Update(attribute);
				}

				Attributes.Delete(currentAttribute);
			}
		}

		protected virtual bool ValidateAttributeValues(INLotSerClass lotserClass)
		{
			foreach (var attribute in Attributes.View.SelectMultiBound(new[] { lotserClass }).RowCast<INLotSerClassAttribute>())
			{
				if (FindReleasedAttributeValues(attribute))
				{
					throw new PXSetPropertyException(lotserClass, Messages.ClassLotSerialAttributeValuesExist);
				}
			}

			foreach (var attribute in Attributes.View.SelectMultiBound(new[] { lotserClass }).RowCast<INLotSerClassAttribute>())
			{
				if (!Base.IsContractBasedAPI && FindUnreleasedAttributeValues(attribute) && Attributes.Ask(
					Messages.Warning, CR.Messages.AttributeDeleteWarning, MessageButtons.OKCancel) != WebDialogResult.OK)
				{
					return false;
				}
			}

			return true;
		}

		private void ClearAttributeValues(INLotSerClassAttribute lotSerClassAttribute)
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

		private bool FindUnreleasedAttributeValues(INLotSerClassAttribute lotSerClassAttribute)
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
				ref startRow, 1, ref totalRows);

			return totalRows > 0;
		}

		private bool FindReleasedAttributeValues(INLotSerClassAttribute lotSerClassAttribute)
		{
			if (GetKeyValueAttribute(lotSerClassAttribute.AttributeID, true) == null)
				return false; // Items do not have the attribute (there is no configuration for the attribute)

			var releasedValuesView = new
				SelectFrom<INItemLotSerialAttributesHeader>
				.InnerJoin<InventoryItem>.On<INItemLotSerialAttributesHeader.FK.InventoryItem>
				.Where<InventoryItem.lotSerClassID.IsEqual<INLotSerClassAttribute.lotSerClassID.FromCurrent>>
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

		protected override void ExecutePerformPersist(PXGraph.IPersistPerformer persister,
			Action<PXGraph.IPersistPerformer> base_PerformPersist)
		{
			var insertedAttributes = new List<INLotSerClassAttribute>();
			var updatedAttributes = new List<INLotSerClassAttribute>();
			var deletedAttributes = new List<INLotSerClassAttribute>();

			foreach (var attribute in Attributes.Cache.Cached.RowCast<INLotSerClassAttribute>())
			{
				switch (Attributes.Cache.GetStatus(attribute))
				{
					case PXEntryStatus.Inserted:
						insertedAttributes.Add(attribute);
						break;
					case PXEntryStatus.Updated:
						updatedAttributes.Add(attribute);
						break;
					case PXEntryStatus.Deleted:
						deletedAttributes.Add(attribute);
						break;
				}
			}

			INLotSerClass lotSerClass = Base.lotserclass.Cache.Updated.RowCast<INLotSerClass>().SingleOrDefault();

			var point = new Lazy<PointDbmsBase>(() => PXDatabase.Provider.CreateDbServicesPointWithCurrentTransaction());

			base.ExecutePerformPersist(persister, base_PerformPersist);

			if (lotSerClass != null)
			{
				if (insertedAttributes.Count > 0)
					InsertItemAttributes(point.Value, lotSerClass, insertedAttributes);

				if (updatedAttributes.Count > 0)
					UpdateItemAttributes(lotSerClass, updatedAttributes);

				if (deletedAttributes.Count > 0)
					DeleteItemAttributes(point.Value, lotSerClass, deletedAttributes);
			}
		}

		private void InsertItemAttributes(PointDbmsBase point, INLotSerClass lotSerClass, List<INLotSerClassAttribute> attributes)
		{
			for (int attributeIndex = 0; attributeIndex < attributes.Count; attributeIndex += ChunkSize)
			{
				var attributeIDs = attributes.Skip(attributeIndex).Take(ChunkSize).Select(a => a.AttributeID);
				InsertItemAttributes(point, lotSerClass, attributeIDs);
			}
		}

		private void InsertItemAttributes(PointDbmsBase point, INLotSerClass lotSerClass, IEnumerable<string> attributeIDs)
		{
			int companyID = PX.Data.Update.PXInstanceHelper.CurrentCompany;

			var lotClassAttributeTable = point.Schema.GetTable(nameof(INLotSerClassAttribute));
			var itemAttributeTable = point.Schema.GetTable(nameof(INItemLotSerialAttribute));

			CmdInsertSelect cmd = new CmdInsertSelect(itemAttributeTable, lotClassAttributeTable,
				new List<YaqlJoin>()
				{
					Yaql.innerJoin(Yaql.schemaTable(nameof(InventoryItem)),
						Yaql.column(CompanyIDField, nameof(InventoryItem)).eq(companyID).
						and(Yaql.column(DeletedDatabaseRecordField, nameof(InventoryItem)).eq(0)).
						and(Yaql.eq<INLotSerClassAttribute.lotSerClassID, InventoryItem.lotSerClassID>()))
				})
			{
				AssignValues =
				{
					{ nameof(INItemLotSerialAttribute.inventoryID), Yaql.column<InventoryItem.inventoryID>() }
				},

				Condition = Yaql.column(CompanyIDField, nameof(INLotSerClassAttribute)).eq(companyID).
					and(Yaql.column<INLotSerClassAttribute.lotSerClassID>().eq(lotSerClass.LotSerClassID)).
					and(Yaql.column<INLotSerClassAttribute.attributeID>().isIn(attributeIDs)).
					and(Yaql.not(Yaql.exists(Yaql.schemaTable(nameof(INItemLotSerialAttribute)),
						Yaql.column(CompanyIDField).eq(companyID).
						and(Yaql.eq<INItemLotSerialAttribute.inventoryID, InventoryItem.inventoryID>()).
						and(Yaql.eq<INItemLotSerialAttribute.attributeID, INLotSerClassAttribute.attributeID>()))))
			};

			point.executeSingleCommand(cmd, new DbServices.Points.ExecutionContext());
			PXTransactionScope.TableModified(typeof(INItemLotSerialAttribute));
		}

		private void UpdateItemAttributes(INLotSerClass lotSerClass, List<INLotSerClassAttribute> attributes)
		{
			for (int attributeIndex = 0; attributeIndex < attributes.Count; attributeIndex += ChunkSize)
			{
				var attributeIDs = attributes.Skip(attributeIndex).Take(ChunkSize).Select(a => a.AttributeID);
				UpdateItemAttributes(lotSerClass, attributeIDs);
			}
		}

		private void UpdateItemAttributes(INLotSerClass lotSerClass, IEnumerable<string> attributeIDs)
		{
			PXUpdateJoin<
					Set<INItemLotSerialAttribute.isActive, INLotSerClassAttribute.isActive,
					Set<INItemLotSerialAttribute.required, INLotSerClassAttribute.required,
					Set<INItemLotSerialAttribute.sortOrder, INLotSerClassAttribute.sortOrder>>>,
				INItemLotSerialAttribute,
				InnerJoin<INLotSerClassAttribute,
					On<INLotSerClassAttribute.attributeID, Equal<INItemLotSerialAttribute.attributeID>>,
				InnerJoin<InventoryItem,
					On<InventoryItem.inventoryID, Equal<INItemLotSerialAttribute.inventoryID>,
						And<INLotSerClassAttribute.lotSerClassID, Equal<InventoryItem.lotSerClassID>>>>>,
				Where<InventoryItem.lotSerClassID, Equal<Required<INLotSerClass.lotSerClassID>>,
					And<INItemLotSerialAttribute.attributeID, In<Required<INItemLotSerialAttribute.attributeID>>>>>
			.Update(Base, lotSerClass.LotSerClassID, attributeIDs.ToArray());
		}

		private void DeleteItemAttributes(PointDbmsBase point, INLotSerClass lotSerClass, List<INLotSerClassAttribute> attributes)
		{
			for (int attributeIndex = 0; attributeIndex < attributes.Count; attributeIndex += ChunkSize)
			{
				var attributeIDs = attributes.Skip(attributeIndex).Take(ChunkSize).Select(a => a.AttributeID);
				DeleteItemAttributes(point, lotSerClass, attributeIDs);
			}
		}

		private void DeleteItemAttributes(PointDbmsBase point, INLotSerClass lotSerClass, IEnumerable<string> attributeIDs)
		{
			int companyID = PX.Data.Update.PXInstanceHelper.CurrentCompany;

			CmdDelete cmd = new CmdDelete(new YaqlSchemaTable(nameof(INItemLotSerialAttribute)),
				new List<YaqlJoin>()
				{
					Yaql.innerJoin(Yaql.schemaTable(nameof(InventoryItem)),
						Yaql.column(CompanyIDField, nameof(InventoryItem)).eq(companyID).
						and(Yaql.column(DeletedDatabaseRecordField, nameof(InventoryItem)).eq(0)).
						and(Yaql.eq<INItemLotSerialAttribute.inventoryID, InventoryItem.inventoryID>())),
				})
			{
				Condition = Yaql.column(CompanyIDField, nameof(INItemLotSerialAttribute)).eq(companyID).
					and(Yaql.column<InventoryItem.lotSerClassID>().eq(lotSerClass.LotSerClassID)).
					and(Yaql.column<INItemLotSerialAttribute.attributeID>().isIn(attributeIDs))
			};

			point.executeSingleCommand(cmd, new DbServices.Points.ExecutionContext());
			PXTransactionScope.TableModified(typeof(INItemLotSerialAttribute));
		}

		#endregion Methods
	}
}
