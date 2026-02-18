using PX.Data;

namespace PX.Objects.IN.DAC.Unbound
{
	/// <exclude/>
	[PXHidden]
	public class InventoryFullTextSearchFilter : PXBqlTable, IBqlTable
	{
		#region ContainsSearchCondition
		public abstract class containsSearchCondition : PX.Data.BQL.BqlString.Field<containsSearchCondition> { }

		[PXString]
		public virtual string ContainsSearchCondition { get; set; }
		#endregion

		#region Top
		public abstract class top : PX.Data.BQL.BqlInt.Field<top> { }
		[PXInt()]
		public virtual int? Top { get; set; }
		#endregion

		#region Word1
		public abstract class word1 : PX.Data.BQL.BqlString.Field<word1> { }

		[PXString]
		public virtual string Word1 { get; set; }
		#endregion

		#region Word2
		public abstract class word2 : PX.Data.BQL.BqlString.Field<word2> { }

		[PXString]
		public virtual string Word2 { get; set; }
		#endregion

		#region Word3
		public abstract class word3 : PX.Data.BQL.BqlString.Field<word3> { }

		[PXString]
		public virtual string Word3 { get; set; }
		#endregion

		#region Word4
		public abstract class word4 : PX.Data.BQL.BqlString.Field<word4> { }

		[PXString]
		public virtual string Word4 { get; set; }
		#endregion

		#region Word5
		public abstract class word5 : PX.Data.BQL.BqlString.Field<word5> { }

		[PXString]
		public virtual string Word5 { get; set; }
		#endregion

		#region Word6
		public abstract class word6 : PX.Data.BQL.BqlString.Field<word6> { }

		[PXString]
		public virtual string Word6 { get; set; }
		#endregion
	}
}
