using System;
using PX.Data;

namespace PX.Objects.AM.Attributes
{
    public class ClockTranScrapActionDefaultAttribute : PXDefaultAttribute
    {
        public ClockTranScrapActionDefaultAttribute(Type sourceType)
            : base(AM.Attributes.ScrapAction.NoAction, sourceType)
        {
        }

        public override void FieldDefaulting(PXCache sender, PXFieldDefaultingEventArgs e)
        {
            base.FieldDefaulting(sender, e);

            if ((int?)e.NewValue == AM.Attributes.ScrapAction.Quarantine)
            {
                e.NewValue = AM.Attributes.ScrapAction.WriteOff;
            }
        }

        public class ClockTranListAttribute : PXIntListAttribute
        {
            public ClockTranListAttribute()
                : base(
                new int[] { AM.Attributes.ScrapAction.NoAction, AM.Attributes.ScrapAction.WriteOff },
                new string[] { Messages.NoAction, Messages.WriteOff })
            { }
        }


    }
}