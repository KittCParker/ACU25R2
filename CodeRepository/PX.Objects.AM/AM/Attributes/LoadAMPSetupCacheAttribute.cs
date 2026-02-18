using PX.Data;

namespace PX.Objects.AM.Attributes
{
	/// <summary>
	/// Load <see cref="AMPSetup"/> into cache, if it's not already.
	/// </summary>
	public class LoadAMPSetupCacheAttribute : PXEventSubscriberAttribute
	{
		public LoadAMPSetupCacheAttribute()
		{ }

		public override void CacheAttached(PXCache sender)
		{
			base.CacheAttached(sender);

			var graph = sender.Graph;
			var caches = graph.Caches;

			if (!caches.ContainsKey(typeof(AMPSetup)))
			{
				// this call registers AMPSetup in the graph.Caches
				new PXSetup<AMPSetup>(graph);
			}
		}
	}
}
