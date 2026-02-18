using PX.Data;

namespace PX.Objects.PR
{
	public class PTOAdjustmentType
	{
		public class ListAttribute : PXStringListAttribute
		{
			public ListAttribute()
				: base(
				new string[] { Adjustment, VoidingAdjustment },
				new string[] { Messages.PTOAdjustment, Messages.VoidingPTOAdjustment })
			{ }
		}

		public class adjustment : PX.Data.BQL.BqlString.Constant<adjustment>
		{
			public adjustment() : base(Adjustment) { }
		}

		public class voidingAdjustment : PX.Data.BQL.BqlString.Constant<voidingAdjustment>
		{
			public voidingAdjustment() : base(VoidingAdjustment) { }
		}

		public const string Adjustment = "ADJ";
		public const string VoidingAdjustment = "VAD";
	}
}
