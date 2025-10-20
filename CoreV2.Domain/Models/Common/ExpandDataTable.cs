using System;
using System.Data;

namespace CoreV2.Domain.Models.Common
{
	public class ExpandDataTable : DataTable
    {
        public List<ExpandColumnDataTable> ExpandColumns { get; set; }
        public List<ExpandRowDataTable> ExpandRows { get; set; }

        public ExpandDataTable() : base()
        {
            this.ExpandColumns = new List<ExpandColumnDataTable>();
            this.ExpandRows = new List<ExpandRowDataTable>();
        }
    }
}

