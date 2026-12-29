using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;

namespace RavenNest.BusinessLogic.Game
{
    /// <summary>
    /// Keeps swearing and slurs out of names a player makes up for their boat or pet: they are painted on the hull and said
    /// in the streamer's chat. Meant to stop the obvious, not to win against somebody determined; a name that is fine must
    /// not be refused, so most words only count as a word of their own (Scunthorpe, Peacock, Shiitake and Maine Coon pass).
    /// The words are written in rot13, only so that this file is not a page of slurs to read.
    /// </summary>
    public static class NameFilter
    {
        // anywhere, also across the spaces between words
        private const string Joined = "shpx avttre avttn snttbg zbgureshpx";
        // anywhere inside one word
        private const string Inside = "phag cravf qvyqb wvmm cbea uvgyre nffubyr ohyyfuvg fuvgurnq ovgpu juber intvan qvpxurnq pbpxfhpx uherafbua nefpuybpu jvpufre cnrqbcuvy crqbcuvy";
        // only as a word of its own, with the usual endings
        private const string Whole = "fuvg fuvggl nff nefr pbpx phz gvgf chffl fyhg gjng jnax encr encvfg ergneq snt xvxr fcvp puvax pbba tbbx cnxv genaal anmv xxx crqb obaxre obaref shx sphx spx fuvgr chgn chgb xhejn cvmqn sbgmr svggn xhx";

        // fine, though a word in them is on a list
        private static readonly string[] Fine = { "scunthorpe", "maine coon", "pussy cat", "pussy willow", "cum laude", "chink in the armor", "chink in the armour" };

        private static readonly Regex JoinedRx = Build(Joined, "", "");
        private static readonly Regex InsideRx = Build(Inside, "", "");
        private static readonly Regex WholeRx = Build(Whole, "^", "(s|z|es|ed|er|ers|ing)?$");

        /// <summary>Whether the name can be shown and said in chat. An empty one can.</summary>
        public static bool IsFine(string name)
        {
            if (string.IsNullOrWhiteSpace(name)) return true;
            var text = Plain(name);
            foreach (var fine in Fine) text = Regex.Replace(text, @"\b" + fine + @"\b", " ");

            var words = Words(text);
            if (JoinedRx.IsMatch(string.Concat(words))) return false;
            return !words.Any(w => InsideRx.IsMatch(w) || WholeRx.IsMatch(w));
        }

        // lower case, without accents, and the signs people put in for letters
        private static string Plain(string name)
        {
            var text = new StringBuilder(name.Length);
            foreach (var c in name.ToLowerInvariant().Normalize(NormalizationForm.FormKD))
            {
                if (CharUnicodeInfo.GetUnicodeCategory(c) == UnicodeCategory.NonSpacingMark) continue;
                text.Append(c switch { '@' => 'a', '$' => 's', '!' => 'i', '\u20ac' => 'e', '_' => ' ', '-' => ' ', _ => c });
            }
            return text.ToString();
        }

        // the words, letters standing alone ("f u n") taken together as one; other signs are dropped, as the name's cleaning does
        private static List<string> Words(string text)
        {
            var words = new List<string>();
            var single = new StringBuilder();
            foreach (var part in text.Split(' '))
            {
                var word = new string(part.Where(char.IsLetterOrDigit).ToArray());
                if (word.Length == 0) continue;
                if (word.Length == 1) { single.Append(word); continue; }
                if (single.Length > 0) { words.Add(single.ToString()); single.Clear(); }
                words.Add(word);
            }
            if (single.Length > 0) words.Add(single.ToString());
            return words;
        }

        // each letter may be drawn out (a double one stays at least double) or be the digit that looks like it
        private static Regex Build(string list, string before, string after)
        {
            var words = list.Split(' ').Select(Rot13).Select(word =>
            {
                var pattern = new StringBuilder();
                for (var i = 0; i < word.Length;)
                {
                    var run = 1;
                    while (i + run < word.Length && word[i + run] == word[i]) run++;
                    pattern.Append(Letter(word[i])).Append('{').Append(run).Append(",}");
                    i += run;
                }
                return pattern.ToString();
            });
            return new Regex(before + "(" + string.Join("|", words) + ")" + after, RegexOptions.Compiled | RegexOptions.CultureInvariant);
        }

        private static string Letter(char c) => c switch
        {
            'a' => "[a4]", 'e' => "[e3]", 'i' => "[i1]", 'o' => "[o0]", 's' => "[s5]", 't' => "[t7]", 'g' => "[g9]", 'u' => "[uv]", _ => c.ToString()
        };

        private static string Rot13(string word) => new string(word.Select(c => c >= 'a' && c <= 'z' ? (char)('a' + (c - 'a' + 13) % 26) : c).ToArray());
    }
}
