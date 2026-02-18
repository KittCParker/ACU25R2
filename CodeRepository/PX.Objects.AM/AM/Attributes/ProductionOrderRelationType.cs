using PX.Data;

namespace PX.Objects.AM.Attributes
{
    /// <summary>
	/// Type of production order relations
	/// </summary>
	public class ProductionOrderRelationType
	{
		/// <summary>
		/// Parent = P
		/// </summary>
		public const string Parent = "P";
 
		/// <summary>
		/// Child = C
		/// </summary>
		public const string Child = "C";
 
		/// <summary>
		/// Description/labels for identifiers
		/// </summary>
		public static class Desc
		{
			public static string Parent => Messages.GetLocal(Messages.Parent);
			public static string Child => Messages.GetLocal(Messages.Child);
		}
 
		/// <summary>
		/// List attribute
		/// </summary>
		public class ListAttribute : PXStringListAttribute
		{
			public ListAttribute()
				: base(
					new string[] {
						Parent,
						Child},
					new string[] {
						Messages.Parent,
						Messages.Child})
			{ }
		}

		/// <inheritdoc cref="Parent"/>
		public class parent : PX.Data.BQL.BqlString.Constant<parent>
		{
			/// <inheritdoc cref="Parent"/>
			public parent() : base(Parent) { }
		}

		/// <inheritdoc cref="Child"/>
		public class child : PX.Data.BQL.BqlString.Constant<child>
		{
			/// <inheritdoc cref="Child"/>
			public child() : base(Child) { }
		}
	}
}
