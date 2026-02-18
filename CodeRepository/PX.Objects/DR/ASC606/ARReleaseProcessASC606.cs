using PX.Data;
using PX.Objects.AR;
using PX.Objects.CS;

namespace PX.Objects.DR
{
	public class ARReleaseProcessASC606 : PXGraphExtension<ARReleaseProcess>
	{
		public static bool IsActive()
		{
			return PXAccess.FeatureInstalled<FeaturesSet.aSC606>();
		}

		public delegate DRProcess CreateDRProcessDelegate();
		/// Overrides <seealso cref="ARReleaseProcess.CreateDRProcess"/>
		[PXOverride]
		public DRProcess CreateDRProcess(
			CreateDRProcessDelegate base_CreateDRProcess) // TODO: use generic delegate instead (Action<...> or Func<...>)
		{
			return PXGraph.CreateInstance<DRSingleProcess>();
		}
	}
}
