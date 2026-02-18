#nullable enable
using PX.Data;

namespace PX.Objects.AM.Attributes
{
	/// <summary>
	/// Processing actions for Process Cost Roll Results (AM508000) filter <see cref="RollupSettings"/>.
	/// </summary>
	public class CostRollProcessAction
	{
		/// <summary>
		/// Undefined "SELECT" option - no processing mode.
		/// </summary>
		public const string Undefined = "UNDEFIN";

		/// <summary>
		/// Update Pending Cost Action
		/// </summary>
		public const string UpdatePendingCosts = "PENDCST";

		/// <summary>
		/// Update Material Cost Action
		/// </summary>
		public const string UpdateMaterialCosts = "MATLCST";

		/// <summary>
		/// Archive Action
		/// </summary>
		public const string Archive = "ARCHIVE";

		/// <summary>
		/// Update Pending Cost & Archive Action
		/// </summary>
		public const string UpdatePendingCostArchive = "PENDARC";

		public class ListAttribute : PXStringListAttribute
		{
			public ListAttribute()
				: base(new string[] { Undefined, UpdatePendingCosts, UpdateMaterialCosts, Archive, UpdatePendingCostArchive }
				, new string[] { "<SELECT>", Messages.UpdatePendingCosts, Messages.UpdateMaterialCosts, Messages.Archive, Messages.UpdatePendingCostArchive })
			{ }
		}

		/// <inheritdoc cref="UpdatePendingCosts"/>
		public class updatePendingCosts : PX.Data.BQL.BqlString.Constant<updatePendingCosts>
		{
			public updatePendingCosts() : base(UpdatePendingCosts) {; }
		}

		/// <inheritdoc cref="UpdateMaterialCosts"/>
		public class updateMaterialCosts : PX.Data.BQL.BqlString.Constant<updateMaterialCosts>
		{
			public updateMaterialCosts() : base(UpdateMaterialCosts) {; }
		}

		/// <inheritdoc cref="Archive"/>
		public class archive : PX.Data.BQL.BqlString.Constant<archive>
		{
			public archive() : base(Archive) {; }
		}

		/// <inheritdoc cref="UpdatePendingCostArchive"/>
		public class updatePendingCostArchive : PX.Data.BQL.BqlString.Constant<updatePendingCostArchive>
		{
			public updatePendingCostArchive() : base(UpdatePendingCostArchive) {; }
		}

		/// <inheritdoc cref="Undefined"/>
		public class undefined : PX.Data.BQL.BqlString.Constant<undefined>
		{
			public undefined() : base(Undefined) { }
		}
	}
}
