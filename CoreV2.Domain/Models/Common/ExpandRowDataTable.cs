using System;
namespace CoreV2.Domain.Models.Common
{
	public class ExpandRowDataTable
	{
        public List<string> Class { get; set; }
        public string ClassHTML
        {
            get
            {
                return string.Join(" ", this.Class);

            }
        }

        public List<string> Css { get; set; }
        public string CssHTML
        {
            get
            {
                return string.Join("; ", this.Css);
            }
        }

        public ExpandRowDataTable()
        {
            this.Class = new List<string>();
            this.Css = new List<string>();
        }
    }
}

