using System;

namespace PX.Objects.AM.Attributes
{
	public class WorkbenchTreeIcons
	{
		[Obsolete]
		public const string BOM = "svg:manufacturing@billofmaterial";
		public const string ProdOrder = "svg:manufacturing@prodorder";

		public class Operation
		{
			/// <summary>
			/// Outside / external operation
			/// </summary>
			public const string OutsideProcess = "svg:manufacturing@opexternal";
			/// <summary>
			/// Normal / Internal operation
			/// </summary>
			public const string Standard = "svg:manufacturing@opinternal";
		}

		public class Material
		{
			/// <summary>
			/// Non-stock Item – Phantom
			/// </summary>
			public const string NonStockPhantom = "svg:manufacturing@matlnonstockphantom";

			/// <summary>
			/// Non-stock Item – Regular
			/// </summary>
			public const string NonStockRegular = "svg:manufacturing@matlnonstockregular";

			/// <summary>
			/// Non-stock Item – Subcontract
			/// </summary>
			public const string NonStockSubcontract = "svg:manufacturing@matlnonstocksubcontract";

			/// <summary>
			/// Stock Item – Has BOM – Phantom
			/// </summary>
			public const string StockPhantomBOM = "svg:manufacturing@matlstockbomphantom";

			/// <summary>
			/// Stock Item – Has BOM – Regular
			/// </summary>
			public const string StockRegularBOM = "svg:manufacturing@matlstockbomregular";

			/// <summary>
			/// Stock Item – Has BOM – Subcontract
			/// </summary>
			public const string StockSubcontractBOM = "svg:manufacturing@matlstockbomsubcontract";

			/// <summary>
			/// Stock Item – No BOM – Phantom
			/// </summary>
			public const string StockPhantomNoBOM = "svg:manufacturing@matlstockphantom";

			/// <summary>
			/// Stock Item – No BOM – Regular
			/// </summary>
			public const string StockRegularNoBOM = "svg:manufacturing@matlstockregular";

			/// <summary>
			/// Stock Item – No BOM – Subcontract
			/// </summary>
			public const string StockSubcontractNoBOM = "svg:manufacturing@matlstocksubcontract";
		}
	}
}
