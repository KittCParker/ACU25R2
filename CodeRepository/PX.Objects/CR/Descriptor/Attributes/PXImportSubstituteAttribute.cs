using System;
using PX.Common;
using PX.Data;

namespace PX.Objects.CR
{
	/// <exclude/>
	[PXInternalUseOnly]
	public class PXImportSubstituteAttribute : PXImportAttribute
	{
		#region Ctors

		private readonly Type _itemsCacheType = null;

		/// <exclude/>
		public PXImportSubstituteAttribute(Type substituteCacheType)
			: this(null, substituteCacheType)
		{
		}

		/// <exclude/>
		public PXImportSubstituteAttribute(Type primaryTable, Type substituteCacheType)
			: base(primaryTable)
		{
			_table = primaryTable;
			_itemsCacheType = substituteCacheType;
		}

		/// <exclude/>
		public PXImportSubstituteAttribute(Type primaryTable, Type substituteCacheType, IPXImportWizard importer)
			: this(primaryTable, substituteCacheType)
		{
			_importer = importer;
		}

		/// <exclude/>
		public override void ViewCreated(PXGraph graph, string viewName)
		{
			_itemsCache = graph.Caches[_itemsCacheType];

			base.ViewCreated(graph, viewName);

			if (_importer != null)
			{
				var importerType = BqlCommand.Compose(typeof(PXImporter<>), _itemsCache.GetItemType());
				importerType.GetField("_suppressLongRun", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)?.SetValue(_importer, true);
			}
		}

		#endregion
	}
}
