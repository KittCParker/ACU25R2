#nullable enable

namespace PX.Objects.AM.GraphExtensions
{
	/// <summary>
	/// Graph extension applying <see cref="ProductionOrderBase{TGraph}"/> to <see cref="ProdMaint"/>.
	/// </summary>
	public class ProductionOrderBaseProdMaintExt : ProductionOrderBase<ProdMaint>
	{
		public static bool IsActive() => true;
	}

	/// <summary>
	/// Graph extension applying <see cref="ProductionOrderBase{TGraph}"/> to <see cref="ProdDetail"/>.
	/// </summary>
	public class ProductionOrderBaseProdDetailExt : ProductionOrderBase<ProdDetail>
	{
		public static bool IsActive() => true;
	}
}
