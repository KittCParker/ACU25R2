using PX.Data;
using PX.Data.BQL;
using PX.Data.BQL.Fluent;
using PX.Objects.CS;
using PX.Objects.IN;

namespace PX.Objects.PM
{
	public class UnitOfMeasureMaintExt : PXGraphExtension<UnitOfMeasureMaint>
	{
		public static bool IsActive() => PXAccess.FeatureInstalled<FeaturesSet.projectAccounting>();

		protected virtual void _(Events.RowDeleting<UnitOfMeasure> e)
		{
			UnitOfMeasure row = e.Row;

			if (row == null)
				return;

			PMSetup pMSetup = SelectFrom<PMSetup>.Where<PMSetup.emptyItemUOM.IsEqual<@P.AsString>>.View.ReadOnly.Select(e.Cache.Graph, row.Unit);
			if (pMSetup != null)
			{
				throw new PXSetPropertyException(row, PM.Messages.CannotDeleteEmptyItemUom, PXErrorLevel.Error, row.Unit);
			}
		}
	}
}

