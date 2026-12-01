using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;

namespace RavenNest.Blazor.Services.Knowledge
{
    /// <summary>
    ///     Turns text into the words a search compares: lowercase, without the words every question
    ///     has, and with plural and verb endings trimmed so "pets", "taming" and "tamed" meet "pet"
    ///     and "tame".
    /// </summary>
    /// <remarks>
    ///     Copied from Codsworth's TextSearch (D:\Git\codsworth, src\Codsworth.Common\TextSearch.cs)
    ///     rather than referenced, because that library drags its own projects along. Changed for
    ///     this game: the ignored words are Ravenfall's, a hyphen splits a word instead of joining
    ///     it ("auto-join" is asked as "auto join"), a possessive loses its ending, and the stemmer
    ///     also drops a final e and a doubled consonant, so "tame" and "taming", "run" and "running"
    ///     come out the same.
    ///
    ///     <para>
    ///     Whole words, which is the point. The search this replaced looked for a question's words
    ///     anywhere inside the text, so "pet" found "competition" and "raid" found "afraid".
    ///     </para>
    /// </remarks>
    public static class FactWords
    {
        private static readonly Regex Token = new Regex(@"[\p{L}\p{N}][\p{L}\p{N}_.']*", RegexOptions.Compiled);

        /// <summary>
        ///     Words that carry no meaning in a question and would otherwise match everything.
        /// </summary>
        /// <remarks>
        ///     Without this, questions match on their own scaffolding. "how do i tame a dragon"
        ///     scored a hit on "How do I join a clan?" purely for the word "how", which is how a
        ///     knowledge base ends up confidently answering a question nobody asked, and how a real
        ///     gap stops being recorded as a miss. Every word here is one a player types in almost
        ///     every question, so matching on it says nothing about relevance.
        ///
        ///     <para>
        ///     "get", "make", "work" and "need" are not here although they are in nearly every
        ///     question too. They are what tells "how do I get a pet" from "what do pets do", the
        ///     facts are titled the way people ask, and BM25 already counts a word for little when
        ///     it is in many facts.
        ///     </para>
        /// </remarks>
        private static readonly HashSet<string> Ignored = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "the", "a", "an", "and", "or", "to", "of", "in", "on", "for", "is", "it", "its", "my", "i", "im", "me", "you",
            "your", "yours", "with", "this", "that", "these", "those", "be", "been", "was", "were", "are", "at", "as", "but",
            "if", "when", "while", "after", "before", "then", "so", "do", "does", "did", "have", "has", "had", "having",
            "not", "no", "can", "could", "would", "should", "will", "shall", "may", "just", "from", "by",
            "any", "some", "there", "here", "what", "how", "why", "where", "who", "which", "anyone", "someone", "know",
            "please", "help", "thanks", "thank", "hi", "hey", "hello", "also", "still", "again", "now", "all", "one",
            "out", "up", "into", "about", "really", "actually", "hell", "tell", "explain", "mean", "means",
            "thing", "things", "stuff", "game", "ravenfall", "we", "they", "he", "she", "them",
            "am", "dont", "doesnt", "cant", "isnt", "whats", "hows", "ive", "want", "way", "much", "many",
        };

        /// <summary>The search words of a text, in order. Duplicates are kept: how often a word appears counts.</summary>
        public static List<string> Tokenize(string text)
        {
            var tokens = new List<string>();
            if (string.IsNullOrWhiteSpace(text)) return tokens;

            foreach (Match match in Token.Matches(text))
            {
                var token = match.Value.ToLowerInvariant();

                // "pet's" is "pet", and "don't" is "dont", which is ignored along with "do".
                if (token.EndsWith("'s", StringComparison.Ordinal)) token = token.Substring(0, token.Length - 2);
                token = token.Replace("'", "").Trim('.', '_');

                if (token.Length < 2 || Ignored.Contains(token)) continue;

                var word = Stem(token);
                if (word.Length < 2 || Ignored.Contains(word)) continue;

                tokens.Add(word);
            }

            return tokens;
        }

        /// <summary>
        ///     A very small English stemmer: enough to match plurals and -ing and -ed forms. A token
        ///     with a digit or a dot in it (a version, a file name) is left exactly as it is.
        /// </summary>
        public static string Stem(string token)
        {
            if (token.Contains('.') || token.Any(char.IsDigit)) return token;

            var word = token;

            if (word.Length > 5 && word.EndsWith("ing", StringComparison.Ordinal)) word = Undouble(word.Substring(0, word.Length - 3));
            else if (word.Length > 4 && word.EndsWith("ied", StringComparison.Ordinal)) word = word.Substring(0, word.Length - 3) + "y";
            else if (word.Length > 4 && word.EndsWith("ed", StringComparison.Ordinal)) word = Undouble(word.Substring(0, word.Length - 2));
            else if (word.Length > 4 && word.EndsWith("ies", StringComparison.Ordinal)) word = word.Substring(0, word.Length - 3) + "y";
            else if (word.Length > 4 && (word.EndsWith("shes", StringComparison.Ordinal) || word.EndsWith("ches", StringComparison.Ordinal) ||
                                         word.EndsWith("xes", StringComparison.Ordinal) || word.EndsWith("sses", StringComparison.Ordinal)))
                word = word.Substring(0, word.Length - 2);
            else if (word.Length > 3 && word.EndsWith("s", StringComparison.Ordinal) && !word.EndsWith("ss", StringComparison.Ordinal))
                word = word.Substring(0, word.Length - 1);

            // "tame" and "taming", "mine" and "mining": the e is gone from one, so it goes from both.
            if (word.Length > 3 && word.EndsWith("e", StringComparison.Ordinal)) word = word.Substring(0, word.Length - 1);

            return word;
        }

        /// <summary>"runn" from "running" is "run". Double l, s and z are how the word is spelled ("kill", "boss").</summary>
        private static string Undouble(string word)
        {
            if (word.Length < 4) return word;

            var last = word[word.Length - 1];
            if (last != word[word.Length - 2]) return word;
            if (last == 'l' || last == 's' || last == 'z') return word;
            if ("aeiou".IndexOf(last) >= 0) return word;

            return word.Substring(0, word.Length - 1);
        }
    }

    /// <summary>
    ///     Ranks documents for a question with BM25, the classic search engine formula: words that
    ///     are rare across all documents count for more, and a long document does not win just by
    ///     being long.
    /// </summary>
    /// <remarks>
    ///     Copied from Codsworth alongside <see cref="FactWords"/>. Scores are scaled to 0 to 1 by
    ///     how much of the question a document covers, so one threshold can say "this is not an
    ///     answer" whatever the question was.
    ///
    ///     <para>
    ///     One addition: a document can name its title, and the more of the question's words are
    ///     in the title, the higher it ranks among the documents that passed. Repeating the title
    ///     in the text is not enough for that, because BM25 deliberately counts the fifth mention
    ///     of a word for little, so a long text that says "pet" twenty times outranked the fact
    ///     titled "How do I get a battle pet?". The score a caller sees is not changed by it.
    ///     </para>
    /// </remarks>
    public sealed class Bm25Index<T>
    {
        private const double K1 = 1.2;
        private const double B = 0.75;

        private readonly List<(T Item, Dictionary<string, int> Terms, int Length, HashSet<string> Title)> docs =
            new List<(T, Dictionary<string, int>, int, HashSet<string>)>();

        private readonly Dictionary<string, int> documentFrequency = new Dictionary<string, int>(StringComparer.Ordinal);
        private readonly double averageLength;

        /// <param name="items">The documents.</param>
        /// <param name="text">
        ///     The searchable text of a document. Repeat a field to weigh it more (the title three
        ///     times, say).
        /// </param>
        /// <param name="title">The document's title, or null when documents have none.</param>
        public Bm25Index(IEnumerable<T> items, Func<T, string> text, Func<T, string> title = null)
        {
            foreach (var item in items)
            {
                var tokens = FactWords.Tokenize(text(item));
                var terms = tokens
                    .GroupBy(x => x, StringComparer.Ordinal)
                    .ToDictionary(x => x.Key, x => x.Count(), StringComparer.Ordinal);

                foreach (var term in terms.Keys)
                {
                    documentFrequency[term] = documentFrequency.GetValueOrDefault(term) + 1;
                }

                var titleTerms = title == null
                    ? new HashSet<string>(StringComparer.Ordinal)
                    : new HashSet<string>(FactWords.Tokenize(title(item)), StringComparer.Ordinal);

                docs.Add((item, terms, tokens.Count, titleTerms));
            }

            averageLength = docs.Count == 0 ? 1 : Math.Max(1, docs.Average(x => (double)x.Length));
        }

        public int Count => docs.Count;

        /// <summary>
        ///     Documents matching the question, best first, with a 0 to 1 score. Nothing below
        ///     <paramref name="minScore"/> comes back.
        /// </summary>
        public List<(T Item, double Score)> Search(string query, double minScore, int max)
        {
            var queryTerms = FactWords.Tokenize(query).Distinct(StringComparer.Ordinal).ToList();
            if (queryTerms.Count == 0 || docs.Count == 0) return new List<(T, double)>();

            // The best a document could score: every question word, each appearing once in a
            // document of average length.
            var maxScore = queryTerms.Sum(Idf);
            if (maxScore <= 0) return new List<(T, double)>();

            var ranked = new List<(T Item, double Score, double Rank)>();

            foreach (var (item, terms, length, titleTerms) in docs)
            {
                double score = 0;
                var matched = 0;
                var inTitle = 0;

                foreach (var term in queryTerms)
                {
                    if (!terms.TryGetValue(term, out var frequency)) continue;

                    matched++;
                    if (titleTerms.Contains(term)) inTitle++;
                    score += Idf(term) * frequency * (K1 + 1) /
                             (frequency + K1 * (1 - B + B * length / averageLength));
                }

                if (matched == 0) continue;

                // Scaled by the best possible score, and in favor of documents that cover more of
                // the question. Ranking uses the unscaled score, so strong matches do not tie at 1.
                var coverage = matched / (double)queryTerms.Count;
                var rank = score * (0.5 + 0.5 * coverage) * (1 + inTitle / (double)queryTerms.Count);
                var normalized = Math.Min(1, score / maxScore) * (0.5 + 0.5 * coverage);

                if (normalized >= minScore) ranked.Add((item, normalized, rank));
            }

            return ranked
                .OrderByDescending(x => x.Rank)
                .Take(max)
                .Select(x => (x.Item, x.Score))
                .ToList();
        }

        private double Idf(string term)
        {
            var df = documentFrequency.GetValueOrDefault(term);
            return Math.Log(1 + (docs.Count - df + 0.5) / (df + 0.5));
        }
    }
}
