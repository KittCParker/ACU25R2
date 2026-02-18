using System;
using System.Web.UI.WebControls;
using PX.Data;
using PX.Data.BQL.Fluent;
using PX.Objects.CS;

namespace PX.Objects.IN
{
    // Override the primary graph to be able to set the current record in the form.    
    [PXPrimaryGraph(new Type[] { typeof(INUnit) },
                    new Type[] { typeof(Select<UnitOfMeasure,
                                               Where<UnitOfMeasure.unit, Equal<Current<INUnit.fromUnit>>>>)})]
    public class UnitOfMeasureMaint : PXGraph<UnitOfMeasureMaint, UnitOfMeasure>
    {
        public PXSelect<UnitOfMeasure> Unit;

		public SelectFrom<INUnit>.
			Where<INUnit.unitType.IsEqual<INUnitType.global>.
				And<INUnit.fromUnit.IsEqual<UnitOfMeasure.unit.FromCurrent>>.
				And<Not<INUnit.toUnit.IsEqual<UnitOfMeasure.unit.FromCurrent>.And<INUnit.unitRate.IsEqual<decimal1>>>>>.
			View Units;

		public SelectFrom<Standalone.INUnit>.View DetailsUnit;

        #region Event Handlers

		protected virtual void _(Events.RowInserted<UnitOfMeasure> e)
		{
			UnitOfMeasure uom = e.Row;
			if (uom == null || string.IsNullOrEmpty(uom.Unit))
			{
				return;
			}

			Standalone.INUnit unit = PXSelect<Standalone.INUnit,
					Where<INUnit.unitType, Equal<INUnitType.global>,
						And<INUnit.fromUnit, Equal<Required<INUnit.fromUnit>>>>>.Select(this, uom.Unit);
			if (unit == null)
			{
				Standalone.INUnit iNUnit = new Standalone.INUnit();
				iNUnit.UnitType = INUnitType.Global;
				iNUnit.FromUnit = uom.Unit;
				iNUnit.ToUnit = uom.Unit;
				iNUnit.UnitRate = 1m;
				iNUnit.UnitMultDiv = MultDiv.Multiply;

				DetailsUnit.Insert(iNUnit);
			}
		}

        protected virtual void _(Events.RowSelected<UnitOfMeasure> e)
        {
			UnitOfMeasure uom = e.Row;
			if (uom == null)
            {
                return;
            }

            bool enabled = uom.Unit != null;

            PXUIFieldAttribute.SetEnabled(Units.Cache, null, enabled);
            Units.Cache.AllowInsert = enabled;
            Units.Cache.AllowDelete = enabled;
        }

        protected virtual void _(Events.RowDeleted<UnitOfMeasure> e)
        {
            UnitOfMeasure uom = e.Row;
            if (uom == null)
            {
                return;
            }

            PXResultset<INUnit> query = PXSelect<INUnit,
                Where2<Where<INUnit.unitType, Equal<INUnitType.global>>,
                   And<Where<INUnit.fromUnit, Equal<Required<INUnit.fromUnit>>,
                          Or<INUnit.toUnit, Equal<Required<INUnit.toUnit>>>>>>>.Select(this, uom.Unit, uom.Unit);
            foreach (PXResult<INUnit> item in query)
            {
                INUnit unit = (INUnit)item;
                Units.Delete(unit);
            }
        }

        protected virtual void _(Events.FieldUpdated<INUnit, INUnit.toUnit> e)
        {
            UnitOfMeasure uom = Unit.Current;
            if (uom == null)
            {
                return;
            }

            INUnit unit = e.Row;
            if (unit == null)
            {
                return;
            }

            if (unit.FromUnit == null)
            {
                // set the property using the e.Row data record because the FromUnit field 
                // is defined after the ToUnit field in the DAC (T200 - p124).
                unit.FromUnit = uom.Unit;
            }
        }

        protected virtual void _(Events.FieldVerifying<INUnit, INUnit.unitRate> e)
        {
            Decimal? factor = (Decimal?)e.NewValue;
            if (factor == 0m && (string)e.Cache.GetValue<INUnit.unitMultDiv>(e.Row) == MultDiv.Divide)
            {
                throw new PXSetPropertyException(e.Row , PX.Objects.CS.Messages.Entry_NE, "0");
            }
        }

        #endregion

        #region Cache Attached
        // Override the PXSelector of the ToUnit field to restrict the selection to existing units of UnitOfMeasure.
        [PXMergeAttributes(Method = MergeMethod.Merge)]
        [INUnit(IsKey = true, DisplayName = "To Unit", Visibility = PXUIVisibility.Visible),
            PXSelector(typeof(Search<UnitOfMeasure.unit, Where<UnitOfMeasure.unit, NotEqual<Current<UnitOfMeasure.unit>>>>),
                       typeof(UnitOfMeasure.unit))]
        protected virtual void _(Events.CacheAttached<INUnit.toUnit> e)
        {
        }
        #endregion

        #region Public methods
        public void AddNew(string unit)
        {
            if (!string.IsNullOrEmpty(unit))
            {
                UnitOfMeasure uom = PXSelect<UnitOfMeasure,
                    Where<UnitOfMeasure.unit,
                        Equal<Required<UnitOfMeasure.unit>>>>.Select(this, unit);
                if (uom == null)
                {
                    uom = (UnitOfMeasure)Unit.Cache.CreateInstance();
                    uom.Unit = unit;
                    // set the value because the description field cannot be empty.
                    uom.Descr = unit;

                    // then get back the new data record inserted into the cache object (IMPORTANT!!!)
                    uom = Unit.Insert(uom) as UnitOfMeasure;

                    // then set the description again in order to set the value of
                    // the multi-language field in the current locale correctly.
                    Unit.Cache.SetValueExt<UnitOfMeasure.descr>(uom, unit);

                    Actions.PressSave();
                }
            }
        }
        #endregion
    }
}
