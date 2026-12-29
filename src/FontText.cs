namespace YiGuMuster
{
    // Neither bundled Chinese atlas contains IDEOGRAPHIC SPACE. Apply this
    // after parsing: older biographies, annals and incident notes use the
    // original character as a key or field separator. Never rewrite the book.
    internal static class FontText
    {
        internal static string Visible(string value)
        {
            if(string.IsNullOrEmpty(value))return "";
            return value.IndexOf('\u3000')<0?value:value.Replace("\u3000","  ");
        }
    }
}
