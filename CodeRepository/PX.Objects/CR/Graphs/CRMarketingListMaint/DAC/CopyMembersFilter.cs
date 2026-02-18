using PX.Data;
using PX.Data.BQL;

namespace PX.Objects.CR.CRMarketingListMaint_Extensions
{
	[PXHidden]
	public class CopyMembersFilter : PXBqlTable, IBqlTable
	{
		#region AddMembersOption

		[PXInt]
		[addMembersOption.List]
		[PXUnboundDefault(addMembersOption.AddToNew)]
		[PXUIField]
		public int? AddMembersOption { get; set; }

		public abstract class addMembersOption : BqlInt.Field<addMembersOption>
		{
			public const int AddToNew = 0;
			public const int AddToExisting = 1;

			public class addToNew : BqlInt.Constant<addToNew>
			{
				public addToNew() : base(AddToNew) {}
			}

			public class addToExisting : BqlInt.Constant<addToExisting>
			{
				public addToExisting() : base(AddToExisting) { }
			}

			public class ListAttribute : PXIntListAttribute
			{
				public ListAttribute() : base(
					(AddToNew, "Add All Members to a New Static List"),
					(AddToExisting, "Add All Members to Existing Static Lists")
				) {}
			} 
		}

		#endregion
	}
}
