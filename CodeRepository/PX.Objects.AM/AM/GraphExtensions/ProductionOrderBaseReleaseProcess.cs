#nullable enable

namespace PX.Objects.AM.GraphExtensions
{
	/// <summary>
	/// Graph extension applying <see cref="ProductionOrderBase{TGraph}"/> to <see cref="AMReleaseProcess"/>.
	/// </summary>
	public class ProductionOrderBaseReleaseProcess : ProductionOrderBase<AMReleaseProcess>
	{
		public static bool IsActive() => true;
	}
}
