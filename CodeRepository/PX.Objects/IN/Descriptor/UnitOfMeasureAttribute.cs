using PX.Data;

namespace PX.Objects.IN
{
	/// <summary>
	/// Attribute used to automatically create parent UnitOfMeasure for newly created INUnits that are created outside of UnitOfMeasureMaint.
	/// </summary>
	public class UnitOfMeasureAttribute : PXEventSubscriberAttribute, IPXRowPersistedSubscriber
	{
		public void RowPersisted(PXCache sender, PXRowPersistedEventArgs e)
		{
			INUnit unit;
			PXEntryStatus status;
			UnitOfMeasureMaint graph;

			if (e.TranStatus == PXTranStatus.Completed)
			{
				unit = e.Row as INUnit;

				if ((unit != null) && ((unit.UnitType == INUnitType.Global) || (unit.UnitType == INUnitType.InventoryItem)))
				{
					status = sender.GetStatus(unit);

					if (status == PXEntryStatus.Inserted || status == PXEntryStatus.Updated)
					{
						// Acuminator disable once PX1045 PXGraphCreateInstanceInEventHandlers Required for graphs that don't contain cache for UOM
						graph = PXGraph.CreateInstance<UnitOfMeasureMaint>();

						// Acuminator disable once PX1043 SavingChangesInEventHandlers Required for graphs that don't contain cache for UOM
						graph.AddNew(unit.FromUnit);

						if (unit.ToUnit != unit.FromUnit)
						{
							// Acuminator disable once PX1043 SavingChangesInEventHandlers Required for graphs that don't contain cache for UOM
							graph.AddNew(unit.ToUnit);
						}
					}
				}
			}
		}
	}
}
