namespace DuckTrace
{
    internal sealed class GitCommit
    {
        public string ID { get; }
        public string Date { get; }
        public string Author { get; }
        public string Subject { get; }
        public string ShortID
        {
            get
            {
                return ID.Substring(0, Math.Min(8, ID.Length));
            }
        }

        public GitCommit(string id, string date, string author, string subject)
        {
            ID = id;
            Date = date;
            Author = author;
            Subject = subject;
        }
    }
}
