using PX.Data;

namespace PX.Objects.IN.Interfaces
{
	public interface ICopyLotSerialAttributesExt<TAttributesHeader>
		where TAttributesHeader : class, ILotSerialAttributesHeader, IBqlTable, new()
	{
		public PXSelectBase<TAttributesHeader> GetAttributesHeaderView();

		public TAttributesHeaderDestination CopyAttributes<TAttributesHeaderSource, TAttributesHeaderDestination>(
			TAttributesHeaderSource source,
			TAttributesHeaderDestination destination,
			PXCache<TAttributesHeaderSource> sourceCache = null,
			PXCache<TAttributesHeaderDestination> destinationCache = null)
			where TAttributesHeaderSource : class, IBqlTable, ILotSerialAttributesHeader, new()
			where TAttributesHeaderDestination : class, IBqlTable, ILotSerialAttributesHeader, new();
	}
}
