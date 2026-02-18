using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Web;
using System.Web.SessionState;
using PX.Common;
using PX.Data;

namespace PX.Objects.CR.Handlers
{
	[PXInternalUseOnly]
	[Obsolete]
	public abstract class FileOutlookGetterBase : IHttpHandler, IRequiresSessionState
	{
		[Obsolete]
		protected abstract string ResourceAddinManifest { get; }
		[Obsolete]
		protected virtual string OutputFileName => "OutlookAddinManifest.xml";
		[Obsolete]
		public bool IsReusable => true;

		[Obsolete]
		protected virtual bool IsSecureConnection()
		{
			return
				HttpContext.Current.Request.IsSecureConnection
			 || string.Equals(HttpContext.Current.Request.Headers["X-Forwarded-Proto"],
							  "https",
							  StringComparison.InvariantCultureIgnoreCase);
		}

		[Obsolete]
		public void ProcessRequest(HttpContext context)
		{
#pragma warning disable CS0618 // Type or member is obsolete
			if (!IsSecureConnection())
				throw new PXSetPropertyException(Messages.OutlookPluginHttps);
			if (!PXAccess.FeatureInstalled<PX.Objects.CS.FeaturesSet.outlookIntegration>())
				throw new PXSetPropertyException(Messages.OutlookFeatureNotInstalled);
#pragma warning restore CS0618 // Type or member is obsolete
			context.Response.Clear();
			context.Response.Cache.SetCacheability(HttpCacheability.Private);
			context.Response.Cache.SetValidUntilExpires(true);
			context.Response.AddHeader("Connection", "Keep-Alive");
			context.Response.BufferOutput = false;
			foreach (string ck in context.Request.Cookies.AllKeys)
				context.Response.Cookies.Add(context.Request.Cookies[ck]!);
			context.Response.AddHeader("content-type", "application/octet-stream");
			context.Response.AddHeader("Accept-Ranges", "bytes");

			string text = AdjustManifest(ReadManifest(), context.Request);

			byte[] buffer = Encoding.UTF8.GetBytes(text);
			context.Response.AddHeader("Content-Disposition", "attachment; filename=" + OutputFileName);
			context.Response.ContentType = "application/xml";
			context.Response.BinaryWrite(buffer);
		}

		protected virtual string GetSiteBaseUrl(HttpRequest request)
		{
			return $"{GetScheme(request)}://{GetHost(request)}/{GetPath(request)}";
		}

		[Obsolete]
		protected virtual string GetHost(HttpRequest request) => request.Headers["X-Host"] ?? request.Headers["X-Forwarded-Host"] ?? request.Headers["Host"];

		[Obsolete]
		protected virtual string GetScheme(HttpRequest request) => "https";

		// todo: it was that but always replaced with https, so maybe it should be removed
		//protected virtual string GetScheme(HttpRequest request) => request.Headers["X-Scheme"] ?? request.Headers["X-Forwarded-Proto"] ?? request.Url.Scheme;
		[Obsolete]
		protected virtual string GetPath(HttpRequest request)
		{
			var path = string.Join("", request.Url.Segments.Take(request.Url.Segments.Length - 1)).Trim('/');
			if (string.IsNullOrEmpty(path))
				return string.Empty;
			return path + "/";
		}

		[Obsolete]
		protected virtual string ReadManifest()
		{
			using (var fs = Assembly.GetExecutingAssembly().GetManifestResourceStream(ResourceAddinManifest))
			{
				using (var sR = new StreamReader(fs!))
				{
					return sR.ReadToEnd();
				}
			}
		}

		[Obsolete]
		protected virtual string AdjustManifest(string manifest, HttpRequest request)
		{
			string address = GetSiteBaseUrl(request);
			return manifest.Replace("{domain}", address);
		}
	}
}