using PX.Data.BQL;

namespace PX.Objects.Common.Bql
{
	/// <summary>
	/// The class that is used to return <see cref="System.Type.FullName"/> of the type passed as <typeparamref name="TType"/>.
	/// </summary>
	/// <typeparam name="TType">The type</typeparam>
	public class TypeNameOf<TType> : BqlString.Constant<TypeNameOf<TType>>
	{
		/// <exclude/>
		public TypeNameOf() : base(typeof(TType).FullName)
		{
		}
	}
}
