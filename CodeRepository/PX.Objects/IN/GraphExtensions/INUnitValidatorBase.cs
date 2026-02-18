using PX.Common;
using PX.Data;

namespace PX.Objects.IN.GraphExtensions
{
	public abstract class INUnitValidatorBase<TGraph, TUnitID, TUnitType, TParent, TParentID, TParentBaseUnit, TParentSalesUnit, TParentPurchaseUnit>
		: UnitsOfMeasureBase<TGraph, TUnitID, TUnitType, TParent, TParentID, TParentBaseUnit, TParentSalesUnit, TParentPurchaseUnit>
		where TGraph : PXGraph
		where TUnitID : class, IBqlField
		where TUnitType : class, IConstant, new()
		where TParent : class, IBqlTable, new()
		where TParentID : class, IBqlField
		where TParentBaseUnit : class, IBqlField
		where TParentSalesUnit : class, IBqlField
		where TParentPurchaseUnit : class, IBqlField
	{
		public override void Initialize()
		{
			base.Initialize();
			Base.OnBeforeCommit += graph => graph.Apply(g => ValidateUnitConversions(ParentCurrent));
		}

		protected abstract void ValidateUnitConversions(TParent validatedItem);

		protected virtual void _(Events.RowPersisted<INUnit> e)
		{
			if (e.TranStatus == PXTranStatus.Open && (e.Operation & PXDBOperation.Command).IsIn(PXDBOperation.Insert, PXDBOperation.Update))
			{
				int? value = (int?)UnitCache.GetValue<TUnitID>(e.Row);
				if (!value.HasValue || value < 0)
				{
					throw new PXRowPersistedException(typeof(TUnitID).Name, value, CS.Messages.FieldShouldNotBeNegative, PXUIFieldAttribute.GetDisplayName<TUnitID>(e.Cache));
				}
			}
		}
	}
}
