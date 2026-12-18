using TMPro;

namespace CrabDevKit.Utilities;

internal static class CrabRichText
{
    /// <summary>Text that a rich text label shows as it is, whichever tags it contains, such as a player's name.</summary>
    public static string Escape(string plainText)
        => plainText.Replace("<", "<noparse><</noparse>");

    /// <summary>The text that makes a rich text label show the same as this one.</summary>
    public static string Read(TMP_Text label)
    {
        if (label.richText)
            return label.text;

        return Escape(label.text);
    }
}