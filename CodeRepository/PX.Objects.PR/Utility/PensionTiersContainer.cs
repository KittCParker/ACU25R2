namespace PX.Objects.PR
{
	public class PensionTiersContainer
	{
		public PensionTiers CppTiers { get; private set; }
		public PensionTiers QppTiers { get; private set; }

		public PensionTiersContainer(PensionTiers cppTiers, PensionTiers qppTiers)
		{
			CppTiers = cppTiers;
			QppTiers = qppTiers;
		}
	}
}
