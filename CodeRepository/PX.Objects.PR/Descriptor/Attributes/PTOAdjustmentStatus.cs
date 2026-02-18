using PX.Data;

namespace PX.Objects.PR
{
	public class PTOAdjustmentStatus
	{
		public class ListAttribute : PXStringListAttribute
		{
			public ListAttribute()
				: base(
				new string[] { New, Released, Voided },
				new string[] { Messages.PTOAdjustmentNew, Messages.PTOAdjustmentReleased, Messages.PTOAdjustmentVoided })
			{ }
		}

		public class newStatus: PX.Data.BQL.BqlString.Constant<newStatus>
		{
			public newStatus() : base(New)
			{
			}
		}

		public class released : PX.Data.BQL.BqlString.Constant<released>
		{
			public released() : base(Released)
			{
			}
		}

		public class voided : PX.Data.BQL.BqlString.Constant<voided>
		{
			public voided() : base(Voided)
			{
			}
		}

		public const string New = "NEW";
		public const string Released = "REL";
		public const string Voided = "VDD";
	}
}
