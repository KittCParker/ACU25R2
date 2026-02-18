using System;
using System.Collections.Generic;
using PX.Common;
using PX.Data;
using PX.Objects.SO;

namespace PX.Objects.AM.Attributes
{
	[AttributeUsage(AttributeTargets.Property)]
    public class AMListWithLinkableStatusesAttribute : SOOrderStatus.ListAttribute
    {
		public AMListWithLinkableStatusesAttribute() : base()
		{
			this.MultiSelect = true;
		}

		public override void CacheAttached(PXCache sender)
		{
			this.RemoveExcludedSOStatuses(sender);
			base.CacheAttached(sender);
		}

		/// <summary>
		/// Allow only valid statuses in the Linkable SO Statuses dropdown
		/// </summary>
		protected virtual void RemoveExcludedSOStatuses(PXCache cache)
		{
			if(cache == null) return;

			List<string> allowedValues = new List<string>();
			List<string> allowedLabels = new List<string>();
			foreach (var orderStatus in this.ValueLabelDic)
			{
				if (orderStatus.Key.IsNotIn(SOOrderStatus.Expired, SOOrderStatus.Cancelled, SOOrderStatus.Voided, SOOrderStatus.Shipping, SOOrderStatus.Invoiced, SOOrderStatus.Completed))
				{
					allowedValues.Add(orderStatus.Key);
					allowedLabels.Add(orderStatus.Value);
				}
			}
			this._AllowedLabels = allowedLabels.ToArray();
			this._AllowedValues = allowedValues.ToArray();
		}
    }
}
