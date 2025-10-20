namespace CoreV2.Domain.Models.Food
{
    public class FoodModel
    {
        public ulong Id { get; set; }
        public string? Name { get; set; }
        public string? ImageUrl { get; set; }
        public decimal? Price { get; set; }
        public decimal? Calories { get; set; }
        public decimal? Carbohydrates { get; set; }
        public decimal? Fat { get; set; }
        public decimal? Sugar { get; set; }
        public decimal? Fiber { get; set; }
        public string? Description { get; set; }
        public int? Status { get; set; }
        public DateTime? CreateDate { get; set; }
    }
}