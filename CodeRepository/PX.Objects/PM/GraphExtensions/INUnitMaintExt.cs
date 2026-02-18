using PX.Data;
using PX.Data.BQL;
using PX.Data.BQL.Fluent;
using PX.Objects.CS;
using PX.Objects.IN;

namespace PX.Objects.PM
{
	public class INUnitMaintExt : PXGraphExtension<INUnitMaint>
	{
		public static bool IsActive() => PXAccess.FeatureInstalled<FeaturesSet.projectAccounting>();

		protected virtual void _(Events.RowDeleting<INUnit> e)
		{
			INUnit row = e.Row;

			ValidateUnitOfMeasue(row, e.Cache.Graph);
		}

		protected virtual void _(Events.FieldVerifying<INUnit.fromUnit> e)
		{
			INUnit row = e.Row as INUnit;
			if (row == null || e.NewValue == null)
				return;

			// check if old FromUnit was in use
			ValidateUnitOfMeasue(row, e.Cache.Graph);
		}

		private void ValidateUnitOfMeasue(INUnit inUnit, PXGraph graph)
		{
			if (inUnit == null)
				return;

			if (inUnit.FromUnit == inUnit.ToUnit && inUnit.UnitRate == 1)
			{
				PMSetup pMSetup = SelectFrom<PMSetup>.Where<PMSetup.emptyItemUOM.IsEqual<@P.AsString>>.View.ReadOnly.Select(graph, inUnit.FromUnit);
				if (pMSetup != null)
				{
					throw new PXSetPropertyException(inUnit, PM.Messages.CannotDeleteEmptyItemUom, PXErrorLevel.Error, inUnit.FromUnit);
				}
			}
		}
	}
}
