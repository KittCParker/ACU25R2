using System.Collections;
using PX.Data;
using PX.Objects.CA.BankFeed;

namespace PX.Objects.CA
{
	public class CABankFeedFileAttribute : PXCustomSelectorAttribute
	{
		public CABankFeedFileAttribute() : base(typeof(Search<BankFeedFile.fileName>),
			typeof(BankFeedFile.fileName), typeof(BankFeedFile.uploadDate))
		{
			
		}

		protected virtual IEnumerable GetRecords()
		{
			var graph = this._Graph;
			PXCache cache = null;

			if (graph != null)
			{
				cache = _Graph.GetPrimaryCache();
			}

			if (cache == null)
			{
				yield break;
			}

			foreach (BankFeedFile item in graph.Caches[typeof(BankFeedFile)].Cached)
			{
				yield return item;
			}			
		}
	}
}
