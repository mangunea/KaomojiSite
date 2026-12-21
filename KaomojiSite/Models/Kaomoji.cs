namespace KaomojiSite.Models
{
    public class Kaomoji
    {
        public int Id { get; set; }
        public string Text { get; set; } = string.Empty;

        //tags for category sorting
        public string Tags { get; set; } = string.Empty;

        //status of the kaomoji
        public KaomojiStatus Status { get; set; } = KaomojiStatus.Pending;

        //categories
        public int CategoryId { get; set; }
        public Category? Category { get; set; }
    }
}
