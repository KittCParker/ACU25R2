using PX.Api;
using PX.Api.Models;
using PX.Data;
using PX.Data.BQL;
using PX.Data.BQL.Fluent;
using PX.Objects.CS;
using System;
using System.Collections.Generic;
using System.Linq;

namespace PX.Objects.IN.GraphExtensions.INItemClassMaintExt
{
	// Acuminator disable once PX1016 ExtensionDoesNotDeclareIsActiveMethod extension should be constantly active
	public class UnitsOfMeasure :
		INUnitLotSerClassBase<
			INItemClassMaint,
			INUnit.itemClassID,
			INUnitType.itemClass,
			INItemClass,
			INItemClass.itemClassID,
			INItemClass.baseUnit,
			INItemClass.salesUnit,
			INItemClass.purchaseUnit,
			INItemClass.lotSerClassID>
	{
		[PXDependToCache(typeof(INItemClass))]
		public
			SelectFrom<INUnit>
			.Where<INUnit.itemClassID.IsEqual<INItemClass.itemClassID.AsOptional>
				.And<INUnit.toUnit.IsEqual<INItemClass.baseUnit.AsOptional>>
				.And<INUnit.fromUnit.IsNotEqual<INItemClass.baseUnit.AsOptional>>>
			.View
			classunits;

		public override void Initialize()
		{
			base.Initialize();
			classunits.AllowSelect = PXAccess.FeatureInstalled<FeaturesSet.multipleUnitMeasure>();
		}

		#region Configuration

		protected override IEnumerable<INUnit> SelectOwnConversions(string baseUnit) =>
			classunits.SelectMain(ParentCurrent.ItemClassID, baseUnit, baseUnit);

		protected override IEnumerable<INUnit> SelectParentConversions(string baseUnit) =>
			SelectFrom<INUnit>
			.Where<INUnit.unitType.IsEqual<INUnitType.global>
				.And<INUnit.toUnit.IsEqual<@P.AsString>>
				.And<INUnit.fromUnit.IsNotEqual<@P.AsString>>>
			.View
			.Select(Base, baseUnit, baseUnit)
			.RowCast<INUnit>();

		protected override INUnit GetBaseUnit(int? parentID, string baseUnit) =>
			ResolveConversion(INUnitType.ItemClass, baseUnit, baseUnit, 0, parentID);

		protected override INUnit CreateUnitCopy(int? parentID, INUnit unit)
		{
			INUnit classunit = PXCache<INUnit>.CreateCopy(unit);
			classunit.ItemClassID = null;
			classunit.UnitType = null;
			classunit.RecordID = null;
			return classunit;
		}

		protected override void InitBaseUnit(int? parentID, string newValue) => InsertConversion(parentID, newValue, newValue);

		private void InsertConversion(int? parentID, string fromUnit, string toUnit)
		{
			if (string.IsNullOrEmpty(fromUnit))
				return;

			if (INUnit.UK.ByItemClass.FindDirty(Base, parentID, fromUnit) == null && !Base.IsCopyPasteContext)
			{
				var conv = ResolveConversion(INUnitType.ItemClass, fromUnit, toUnit, 0, parentID);

				UnitCache.Insert(conv);
			}
		}

		protected override void ValidateUnitConversions(INItemClass validatedItem)
		{
			if (validatedItem == null)
				return;

			using (PXDataRecord record = PXDatabase.SelectSingle<INUnit>(
				new PXDataField<INUnit.toUnit>(),
				new PXDataFieldValue<INUnit.unitType>(INUnitType.ItemClass),
				new PXDataFieldValue<INUnit.itemClassID>(validatedItem.ItemClassID),
				new PXDataFieldValue<INUnit.toUnit>(PXDbType.NVarChar, 6, validatedItem.BaseUnit, PXComp.NE)))
			{
				if (record != null)
					throw new PXException(Messages.WrongItemClassToUnitValue, record.GetString(0), validatedItem.ItemClassCD, validatedItem.BaseUnit);
			}
		}
		#endregion

		#region DAC Overrides

		[PXMergeAttributes(Method = MergeMethod.Append)]
		[PXRemoveBaseAttribute(typeof(PXDefaultAttribute))]
		[PXDBDefault(typeof(INItemClass.itemClassID))]
		protected virtual void _(Events.CacheAttached<INUnit.itemClassID> eventArgs) { }

		#endregion

		#region Event Handlers

		protected virtual void _(Events.FieldUpdated<INItemClass, INItemClass.salesUnit> e) =>
			InsertConversion(
				e.Row.ItemClassID,
				e.Row.SalesUnit,
				e.Row.BaseUnit);

		protected virtual void _(Events.FieldUpdated<INItemClass, INItemClass.purchaseUnit> e) =>
			InsertConversion(
				e.Row.ItemClassID,
				e.Row.PurchaseUnit,
				e.Row.BaseUnit);
		#endregion

		public delegate void CopyPasteGetScriptDelegate(bool isImportSimple, List<Command> script, List<Container> containers);

		/// Overrides <seealso cref="PXGraph.CopyPasteGetScript(bool, List{Command}, List{Container})"/>
		[PXOverride]
		public void CopyPasteGetScript(bool isImportSimple, List<Command> script, List<Container> containers,
			CopyPasteGetScriptDelegate base_CopyPasteGetScript) // TODO: use generic delegate instead (Action<...> or Func<...>)
		{
			base_CopyPasteGetScript(isImportSimple, script, containers);

			var unitItemClassCommand = script
				.FirstOrDefault(c => c.ObjectName.Equals(nameof(classunits), StringComparison.OrdinalIgnoreCase) &&
									 c.FieldName.Equals(nameof(INUnit.ItemClassID), StringComparison.OrdinalIgnoreCase));

			if (unitItemClassCommand != null)
			{
				var commandIndex = script.IndexOf(unitItemClassCommand);

				script.Remove(unitItemClassCommand);
				containers.RemoveAt(commandIndex);
			}
		}
	}
}
