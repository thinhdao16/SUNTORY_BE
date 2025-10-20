using System;
using AutoMapper;
using AutoMapper.QueryableExtensions;
using CoreV2.Domain.Models.Common;

namespace CoreV2.Application.Helpers
{
	public static class PagedHelper
	{
        public static Paged<T> CreatePagedReponse<T>(T pagedData, PagedFilter filter, int totalRecords)
        {
            var respose = new Paged<T>(pagedData, filter.PageNumber, filter.PageSize);
            var totalPages = totalRecords == 0 ? 0 : ((double)totalRecords / (double)filter.PageSize);
            ulong roundedTotalPages = Convert.ToUInt64(Math.Ceiling(totalPages));

            respose.FirstPage = 0;
            respose.LastPage = roundedTotalPages == 0 ? 0 : (roundedTotalPages - 1);

            respose.NextPage = filter.PageNumber < respose.LastPage;
            respose.PreviousPage = filter.PageNumber != 0;

            respose.TotalPages = roundedTotalPages;
            respose.TotalRecords = Convert.ToUInt64(totalRecords);

            return respose;
        }

        public static Paged<IQueryable<TDestination>> ProjectTo<TSource, TDestination>(
            this Paged<IQueryable<TSource>> source,
            IConfigurationProvider configuration) where TDestination : class
        {
            return new Paged<IQueryable<TDestination>>(
                source.Data.ProjectTo<TDestination>(configuration),
                source.PageNumber,
                source.PageSize,
                source.TotalRecords);
        }

        public static Paged<List<TDestination>> ProjectToList<TSource, TDestination>(
            this Paged<IQueryable<TSource>> source,
            IConfigurationProvider configuration) where TDestination : class
        {
            return new Paged<List<TDestination>>(
                source.Data.ProjectTo<TDestination>(configuration).ToList(),
                source.PageNumber,
                source.PageSize,
                source.TotalRecords);
        }
    }
}

