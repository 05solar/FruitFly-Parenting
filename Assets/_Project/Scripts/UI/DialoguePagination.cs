using System.Collections.Generic;
using System.Globalization;
using UnityEngine;
using UnityEngine.UI;

namespace FruitFlyParenting.UI
{
    public static class DialoguePagination
    {
        // Measure the actual CJK font, preserving every text element and explicit newline.
        public static List<string> Split(string text, Text label)
        {
            var pages = new List<string>();
            if (string.IsNullOrEmpty(text)) { pages.Add(""); return pages; }
            var boundaries = StringInfo.ParseCombiningCharacters(text);
            var settings = label.GetGenerationSettings(label.rectTransform.rect.size);
            settings.verticalOverflow = VerticalWrapMode.Overflow;
            var generator = new TextGenerator();
            int start = 0;
            while (start < boundaries.Length)
            {
                int low = start + 1, high = boundaries.Length, best = low;
                while (low <= high)
                {
                    int mid = (low + high) / 2;
                    int end = mid == boundaries.Length ? text.Length : boundaries[mid];
                    string piece = text.Substring(boundaries[start], end - boundaries[start]);
                    float height = generator.GetPreferredHeight(piece, settings) / label.pixelsPerUnit;
                    if (height <= label.rectTransform.rect.height - 4) { best = mid; low = mid + 1; }
                    else high = mid - 1;
                }
                // Prefer a word boundary without throwing away whitespace or punctuation.
                if (best < boundaries.Length)
                    for (int at = best - 1; at > start + (best - start) * .65f; at--)
                        if (char.IsWhiteSpace(text[boundaries[at]])) { best = at + 1; break; }
                int stop = best == boundaries.Length ? text.Length : boundaries[best];
                pages.Add(text.Substring(boundaries[start], stop - boundaries[start]));
                start = best;
            }
            return pages;
        }
    }
}
