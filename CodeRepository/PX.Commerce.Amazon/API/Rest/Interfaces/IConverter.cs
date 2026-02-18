using PX.Commerce.Core;

namespace PX.Commerce.Amazon.API.Rest.Interfaces
{
	public interface IConverter<in TSource, out TObject>
		where TSource : IExternEntity
	{
		TObject Convert(TSource source);
	}
}
