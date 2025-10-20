using System;
using System.Collections.Generic;

namespace CoreV2.Domain.Entities;

public partial class Food
{
    public ulong Id { get; set; }

    public ulong HistoryId { get; set; }

    public string ImageUrl { get; set; } = null!;

    public string Name { get; set; } = null!;

    public decimal? Price { get; set; }

    public string? Description { get; set; }

    public decimal? Calories { get; set; }

    public decimal? Fat { get; set; }

    public decimal? Carbohydrates { get; set; }

    public decimal? Fiber { get; set; }

    public decimal? Sugar { get; set; }

    public int? Status { get; set; }

    public DateTime? CreateDate { get; set; }

    public ulong? CreateUser { get; set; }

    public DateTime? UpdateDate { get; set; }

    public ulong? UpdateUser { get; set; }

    public DateTime? DeleteDate { get; set; }

    public ulong? DeleteUser { get; set; }

    public virtual User? CreateUserNavigation { get; set; }

    public virtual User? DeleteUserNavigation { get; set; }

    public virtual ICollection<FoodComponent> FoodComponents { get; set; } = new List<FoodComponent>();

    public virtual MenuTranslationHistory History { get; set; } = null!;

    public virtual User? UpdateUserNavigation { get; set; }
}
