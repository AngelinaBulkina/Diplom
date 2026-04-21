namespace PetShop.Models.Catalog
{
  
    /// Статистика продаж по категории для круговой диаграммы 
    public class CategorySalesStat
    {
        public string CategoryName { get; set; }  
        public decimal Revenue { get; set; }      
        public decimal Percentage { get; set; }   
        public string Color { get; set; }         
    }
}