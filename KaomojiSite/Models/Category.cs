namespace KaomojiSite.Models
{
    public class Category
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public string Slug { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public int SortOrder { get; set; }

        //list of the kaomojis

        public List<Kaomoji> Kaomojis { get; set; } = new();
    }
}
