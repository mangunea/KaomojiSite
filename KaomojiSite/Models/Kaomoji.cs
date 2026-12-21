namespace KaomojiSite.Models
{
    public class Kaomoji
    {
        public int Id { get; set; }
        public string Text { get; set; } = string.Empty;

        //tags for category sorting so that a face doesnt have to be only in one category   
        public string Tags { get; set; } = string.Empty;

        //status of the kaomoji
        public KaomojiStatus Status { get; set; } = KaomojiStatus.Pending;

        //categories
        public int CategoryId { get; set; }
        public Category? Category { get; set; }
    }
}
