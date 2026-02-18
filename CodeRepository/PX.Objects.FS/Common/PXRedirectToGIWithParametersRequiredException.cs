using PX.Common;
using PX.Data;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.Serialization;
using System.Text;
using JetBrains.Annotations;

namespace PX.Objects.FS
{
    public class PXRedirectToGIWithParametersRequiredException : PXRedirectToUrlException
    {
        public PXRedirectToGIWithParametersRequiredException(SerializationInfo info, StreamingContext context)
            : base(info, context)
        {
            PXReflectionSerializer.RestoreObjectProps(this, info);
        }

        public override void GetObjectData(SerializationInfo info, StreamingContext context)
        {
            PXReflectionSerializer.GetObjectData(this, info);
            base.GetObjectData(info, context);
        }

        public PXRedirectToGIWithParametersRequiredException(string gIName, Dictionary<string, string> parameters, WindowMode windowMode = WindowMode.Same, bool supressFrameset = false)
            : base(BuildUrl(gIName, parameters), windowMode, supressFrameset, String.Empty)
        {
        }

        public PXRedirectToGIWithParametersRequiredException(Guid designId, Dictionary<string, string> parameters, WindowMode windowMode = WindowMode.Same, bool supressFrameset = false)
            : base(BuildUrl(designId, parameters), windowMode, supressFrameset, String.Empty)
        {
        }

        private static void AppendParameters(Dictionary<string, string> parameters, ref StringBuilder url)
        {
            foreach (KeyValuePair<string, string> parameter in parameters)
            {
                url.Append("&");
                url.Append(parameter.Key);
                url.Append("=");
                url.Append(parameter.Value.Trim());
            }
        }

        public static string BuildUrl(Guid designId, Dictionary<string, string> parameters)
        {
            var url = new StringBuilder(BuildGenericInquiryUrlById(designId));
            if (parameters != null)
	            AppendParameters(parameters, ref url);

            return url.ToString();
        }

        private static string BuildUrl(string baseUrl, string paramName, string paramValue)
	        => baseUrl + '?' + paramName + '=' + paramValue;

        internal static string BuildGenericInquiryUrlById(Guid designId)
        {
	        var possibleUrls = new[]
	        {
		        BuildUrl(PXGenericInqGrph.INQUIRY_URL, "id", designId.ToString()),
		        BuildUrl("~" + PX.Data.GenericInquiry.UrlConstants.Path.NewUiGenericInquiry, "id", designId.ToString()),
		     };

	        var node = possibleUrls
		        .Select(x => PXSiteMap.Provider.FindSiteMapNodeUnsecure(x))
		        .FirstOrDefault(x => x != null);

	        if (node == null)
	        {
		        if (SitePolicy.DefaultUI == PXUIType.LegacyUI)
			        return BuildUrl(PXGenericInqGrph.INQUIRY_URL, "id", designId.ToString());
		        return BuildUrl("~" + PX.Data.GenericInquiry.UrlConstants.Path.NewUiGenericInquiry, "id", designId.ToString());
	        }

	        return node.Url;
        }

        internal static string BuildGenericInquiryUrlByName(string giName)
        {
	        var possibleUrls = new[]
	        {
		        BuildUrl(PXGenericInqGrph.INQUIRY_URL, "name", giName),
		        BuildUrl("~" + PX.Data.GenericInquiry.UrlConstants.Path.NewUiGenericInquiry, "name", giName)
	        };

	        var node = possibleUrls
		        .Select(x => PXSiteMap.Provider.FindSiteMapNodeUnsecure(x))
		        .FirstOrDefault(x => x != null);

	        if (node == null)
	        {
		        if (SitePolicy.DefaultUI == PXUIType.LegacyUI)
			        return BuildUrl(PXGenericInqGrph.INQUIRY_URL, "name", giName);
		        return BuildUrl("~" + PX.Data.GenericInquiry.UrlConstants.Path.NewUiGenericInquiry, "name", giName);
	        }

	        return node.Url;
        }

        private static string BuildUrl(string giName, Dictionary<string, string> parameters)
        {
	        var url = new StringBuilder(BuildGenericInquiryUrlByName(giName));
            if (parameters != null)
            {
                foreach (KeyValuePair<string, string> parameter in parameters)
                {
                    AppendParameters(parameters, ref url);
                }
            }

            return url.ToString();
        }
    }
}
