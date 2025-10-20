using AutoMapper;
using CoreV2.Application.Helpers;
using System;
using System.Linq.Expressions;

namespace CoreV2.Application.Extensions
{
    public static class AutoMapperExtensions
    {
        /// <summary>
        /// Extension method để map DateTime property về Local time
        /// </summary>
        /// <typeparam name="TSource">Source type</typeparam>
        /// <typeparam name="TDestination">Destination type</typeparam>
        /// <param name="mappingExpression">AutoMapper mapping expression</param>
        /// <param name="destinationMember">Destination property expression</param>
        /// <param name="sourceMember">Source property expression</param>
        /// <returns>Mapping expression</returns>
        public static IMappingExpression<TSource, TDestination> MapDateTimeToLocal<TSource, TDestination>(
            this IMappingExpression<TSource, TDestination> mappingExpression,
            Expression<Func<TDestination, DateTime?>> destinationMember,
            Expression<Func<TSource, DateTime?>> sourceMember)
        {
            return mappingExpression.ForMember(destinationMember, opt => 
                opt.MapFrom(src => DateTimeHelper.ToLocalTime(sourceMember.Compile()(src))));
        }

        /// <summary>
        /// Extension method để map DateTime property về Local time (non-nullable)
        /// </summary>
        /// <typeparam name="TSource">Source type</typeparam>
        /// <typeparam name="TDestination">Destination type</typeparam>
        /// <param name="mappingExpression">AutoMapper mapping expression</param>
        /// <param name="destinationMember">Destination property expression</param>
        /// <param name="sourceMember">Source property expression</param>
        /// <returns>Mapping expression</returns>
        public static IMappingExpression<TSource, TDestination> MapDateTimeToLocal<TSource, TDestination>(
            this IMappingExpression<TSource, TDestination> mappingExpression,
            Expression<Func<TDestination, DateTime>> destinationMember,
            Expression<Func<TSource, DateTime>> sourceMember)
        {
            return mappingExpression.ForMember(destinationMember, opt => 
                opt.MapFrom(src => DateTimeHelper.ToLocalTime(sourceMember.Compile()(src))));
        }
    }
} 