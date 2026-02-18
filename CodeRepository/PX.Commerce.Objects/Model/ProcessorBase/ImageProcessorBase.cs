using PX.Commerce.Core;
using PX.Commerce.Core.API;
using PX.Data;
using System;
using System.Collections.Generic;
using System.Linq;

namespace PX.Commerce.Objects
{
	public abstract class ImageProcessorBase<TGraph, TEntityBucket, TPrimaryMapped> : BCProcessorBulkBase<TGraph, TEntityBucket, TPrimaryMapped>
		where TGraph : PXGraph
		where TEntityBucket : class, IEntityBucket, new()
		where TPrimaryMapped : class, IMappedEntity, new()
	{

		public virtual void SetSyncTime(ItemImageDetails image)
		{
			image.SyncTime = new DateTime?[] { image.LastModifiedDateTime?.Value, image.InventoryLastModifiedDateTime?.Value }.Where(d => d != null).Max(d => d.Value);
		}

		public virtual List<ItemImageDetails> FilterImages(List<ItemImageDetails> itemImageDetails)
		{
			List<ItemImageDetails> results = [.. itemImageDetails.Where(x =>string.IsNullOrEmpty(x.TemplateItemID?.Value))];
			var variant = itemImageDetails.Where(x => x.TemplateItemID?.Value != null)?.GroupBy(x => x.InventoryID?.Value)?.ToDictionary(d => d.Key, d => d.ToList());

			foreach (var item in variant)
			{
				results.Add(item.Value?.FirstOrDefault(x => x.IsDefault?.Value == true) ?? item.Value?.FirstOrDefault());

			}

			return results;
		}

	}
}
