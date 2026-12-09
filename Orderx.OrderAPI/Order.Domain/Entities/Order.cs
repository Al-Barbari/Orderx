namespace Order.Domain.Entities
{
    public class Order
    {
        public int Id { get; set; }
        public int FoodItemId { get; set; }
        public int ClientId { get; set; }
        public int PurchaseQuantity { get; set; }
        public decimal UnitPrice { get; set; }
        public decimal TotalPrice { get; set; }
        public string Status { get; set; } = "Pending";
        public DateTime OrderedDate { get; set; } = DateTime.UtcNow;
    }
}
