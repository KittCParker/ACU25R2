using PX.Data;

namespace PX.Objects.IN.InventoryRelease.Accumulators.Statistics.ItemCustomer
{
	public abstract class INItemCustSalesStatsAccumAttribute : PXAccumulatorAttribute
	{
		public INItemCustSalesStatsAccumAttribute()
		{
			SingleRecord = true;
		}

		protected override bool PrepareInsert(PXCache sender, object row, PXAccumulatorCollection columns)
		{
			if (!base.PrepareInsert(sender, row, columns))
				return false;

			PrepareInsertImpl((INItemCustSalesStats)row, columns);

			return true;
		}

		protected abstract void PrepareInsertImpl(INItemCustSalesStats stats, PXAccumulatorCollection columns);

		public override bool PersistInserted(PXCache sender, object row)
		{
			try
			{
				return base.PersistInserted(sender, row);
			}
			catch (PXLockViolationException)
			{
				return false;
			}
		}
	}
}
