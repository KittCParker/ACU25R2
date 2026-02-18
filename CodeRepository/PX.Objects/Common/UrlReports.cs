using System;

namespace PX.Objects.Common
{
    public class urlReports : PX.Data.BQL.BqlString.Constant<urlReports>
	{
        public urlReports() : base("~/Frames/ReportLauncher%") {; }
    }

    public class urlReportsInNewUi : PX.Data.BQL.BqlString.Constant<urlReportsInNewUi>
    {
	    public urlReportsInNewUi() : base("~/Scripts/Screens/ReportScreen.html%") { }
    }
}
namespace PX.Objects.CA
{
    [Obsolete("Obsolete. Will be removed in Acumatica ERP 2019R1. Please use PX.Objects.Common.urlReports instead.")]
    public class urlReports : PX.Objects.Common.urlReports {  }
}
