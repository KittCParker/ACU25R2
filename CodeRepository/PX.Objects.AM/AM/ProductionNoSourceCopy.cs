namespace PX.Objects.AM
{
	/// <summary>
	/// Graph for building production details based on nothing
	/// </summary>
	public class ProductionNoSourceCopy : ProductionBomCopy
	{
		public override void CreateProductionDetails(AMProdItem amProdItem)
		{
			CopyOrderTypeAttributes(CurrentProdItem);
		}
	}
}
