using System;

namespace PX.Objects.AM
{
	public class GIMRPHistory : AMGenericInquiry
	{
		/// <summary>
		/// ID of MRPHistory GI AM000016
		/// </summary>
		protected const string GIID = "662e456f-7696-4afc-b550-b5ceeda1b789";

		public GIMRPHistory() : base(new Guid(GIID)) { }
	}
}
