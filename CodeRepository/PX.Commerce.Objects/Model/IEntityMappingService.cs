using System.Threading;
using System.Threading.Tasks;
using PX.Commerce.Core;

namespace PX.Commerce.Objects
{
	/// <summary>
	/// Provides functionality for instantiating new instances of <see cref="IEntityMappingService{TLocal,TExtern}"/>
	/// </summary>
	public interface IEntityMappingServiceFactory<TSource, TTarget> where TSource : ILocalEntity where TTarget : IExternEntity
	{
		/// <summary>
		/// Instantiates a new instance of <see cref="IEntityMappingService{TLocal,TExtern}"/>
		/// </summary>
		public Task<IEntityMappingService<TSource, TTarget>> GetService(IProcessor processor);
	}

	/// <summary>
	/// Provides functionality for mapping an <typeparamref name="TSource"/> to a  <typeparamref name="TTarget"/>
	/// </summary>
	public interface IEntityMappingService<in TSource, TTarget>
	{

		/// <summary>
		/// Takes an instance of <typeparamref name="TSource"/> and maps it to a new instance of <typeparamref name="TTarget"/>.
		/// </summary>
		public TTarget Map(TSource external, TTarget existing = default);
	}
}
