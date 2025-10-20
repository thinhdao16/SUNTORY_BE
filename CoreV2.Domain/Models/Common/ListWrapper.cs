using System;
namespace CoreV2.Domain.Models.Common
{
	public class ListWrapper<T>
    {
        public List<T> Items { get; set; }

        public ListWrapper(List<T> items)
        {
            Items = items;
        }
    }
}

