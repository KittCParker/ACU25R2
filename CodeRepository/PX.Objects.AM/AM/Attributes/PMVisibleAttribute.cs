using PX.Data;
using System;

namespace PX.Objects.AM
{
    [PXUIField(Visibility = PXUIVisibility.Visible)]
    public class PMVisibleAttribute : PXEntityAttribute
    {
        public override void CacheAttached(PXCache sender)
        {
            base.CacheAttached(sender);
            PXGraph graph = sender.Graph;
            if (graph == null)
                throw new ArgumentNullException("graph");
            Visible = ProjectHelper.IsPMVisible(sender.Graph);
        }
    }
}
