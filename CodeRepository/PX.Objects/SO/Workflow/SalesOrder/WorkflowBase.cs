using PX.Data;
using PX.Data.WorkflowAPI;
using PX.Objects.CR;

namespace PX.Objects.SO.Workflow.SalesOrder
{
	using static SOOrder;
	using static BoundedTo<SOOrderEntry, SOOrder>;

	public abstract class WorkflowBase : PXGraphExtension<ScreenConfiguration, SOOrderEntry>
	{
		public class Conditions : Condition.Pack
		{
			public Condition IsOnHold => GetOrCreate(b => b.FromBql<
				hold.IsEqual<True>
			>());

			public Condition IsCompleted => GetOrCreate(b => b.FromBql<
				completed.IsEqual<True>
			>());

			public Condition IsCancelled => GetOrCreate(b => b.FromBql<
				cancelled.IsEqual<True>
			>());

			public Condition IsOnCreditHold => GetOrCreate(b => b.FromBql<
				creditHold.IsEqual<True>
			>());

			public Condition IsHoldEntryOrLSEntryEnabled => GetOrCreate(b => b.FromBql<
				Where<SOOrderType.holdEntry.FromCurrent, Equal<True>,
				   Or<SOOrderType.requireLocation.FromCurrent, Equal<True>,
				   Or<SOOrderType.requireLotSerial.FromCurrent, Equal<True>>>>
			>());
		}

		public static void DisableWholeScreen(FieldState.IContainerFillerFields states)
		{
			states.AddTable<SOOrder>(state => state.IsDisabled());
			states.AddTable<SOLine>(state => state.IsDisabled());
			states.AddTable<SOTaxTran>(state => state.IsDisabled());
			states.AddTable<SOBillingAddress>(state => state.IsDisabled());
			states.AddTable<SOBillingContact>(state => state.IsDisabled());
			states.AddTable<SOShippingAddress>(state => state.IsDisabled());
			states.AddTable<SOShippingContact>(state => state.IsDisabled());
			states.AddTable<SOLineSplit>(state => state.IsDisabled());
			states.AddTable<CRRelation>(state => state.IsDisabled());
		}
	}
}
