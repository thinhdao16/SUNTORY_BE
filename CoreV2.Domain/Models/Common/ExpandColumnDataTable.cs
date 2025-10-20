using System;
namespace CoreV2.Domain.Models.Common
{
	public class ExpandColumnDataTable
	{
        public string Note { get; set; }
        public string ExpenditureAction { get; set; }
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

        public ExpandColumnDataTable()
        {
            this.Class = new List<string>();
            this.Css = new List<string>();
        }
    }
}

