
using PX.Commerce.Core;
using System;

namespace PX.Commerce.Amazon.API.Rest
{
    public class  RestOptions : IRestOptions
	{
		public BCBindingAmazon BindingAmazon { get; }
		public BCBinding Binding { get;}

		public RestOptions(BCBindingAmazon bindingAmazon, BCBinding binding)
		{
			this.BindingAmazon = bindingAmazon;
			this.Binding = binding;
        }
	}
}
