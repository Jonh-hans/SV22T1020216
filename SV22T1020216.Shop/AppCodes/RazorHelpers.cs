namespace SV22T1020216.Shop
{
    /// <summary>Các extension method tiện ích cho Razor Views</summary>
    public static class RazorHelpers
    {
        /// <summary>
        /// Chuyển string thành Microsoft.AspNetCore.Html.HtmlString 
        /// để Razor không encode HTML tags.
        /// </summary>
        public static Microsoft.AspNetCore.Html.HtmlString ToHtmlString(this string s)
            => new Microsoft.AspNetCore.Html.HtmlString(s);
    }
}
