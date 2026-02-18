using PX.Data;
using PX.Objects.CS;
using PX.Objects.GL;

namespace PX.Objects.PR
{
	public class PRxJournalEntry : PXGraphExtension<JournalEntry>
	{
		public static bool IsActive()
		{
			return PXAccess.FeatureInstalled<FeaturesSet.payrollModule>();
		}

		public delegate IDocGraphCreator GetGraphCreatorDelegate(string tranModule, string batchType);
		/// Overrides <seealso cref="JournalEntry.GetGraphCreator(string, string)"/>
		[PXOverride]
		public IDocGraphCreator GetGraphCreator(string tranModule, string batchType,
			GetGraphCreatorDelegate base_GetGraphCreator) // TODO: use generic delegate instead (Action<...> or Func<...>)
		{
			if (tranModule == BatchModule.PR)
			{
				return new PRDocGraphCreator();
			}

			return base_GetGraphCreator(tranModule, batchType);
		}
	}
}
