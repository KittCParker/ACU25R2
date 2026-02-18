#nullable enable

using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace PX.Commerce.Amazon.API.Rest
{
	public interface IFeedData
	{
		public string SellerId { get; set; }

		public string FeedType { get; set; }

		public string Marketplace { get; set; }

	}

	public class JsonFeedData : IFeedData
	{
		public string SellerId { get; set; }

		public string FeedType { get; set; }

		public string Marketplace { get; set; }

	}

	public class XMLFeedData : IFeedData
	{
		public string SellerId { get; set; }

		public string MessageType { get; set; }

		public string FeedType { get ; set; }

		public string Marketplace { get; set; }

	}
}
