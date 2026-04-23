namespace PetShop.Models
{
    public class EmailRequest
    {
        public List<string> Emails { get; set; } = new();
        public List<string> Names { get; set; } = new();
    }
}