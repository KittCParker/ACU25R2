
using PX.Commerce.Core;
using System;

namespace PX.Commerce.Amazon.API.Rest
{
    public interface IRestOptions
	{
		BCBindingAmazon BindingAmazon { get; }
		BCBinding Binding { get; }
	}
}
