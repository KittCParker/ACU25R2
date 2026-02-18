using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace PX.Objects.PM
{
	public interface IProjectTaskAccountsSource : IProjectAccountsSource
	{
		int? TaskID { get; set; }
	}
}
