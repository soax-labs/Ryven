using Bloxstrap.Models.APIs.Library;

namespace Bloxstrap.Utility;

internal static class CursorPicks
{
    private static LibraryCursor Site(long image, string name, string creator) => new()
    {
        Id = $"dev-{image}", Name = name, Author = $"{creator} · cursors.dev",
        Preview = $"https://cursors.dev/cursor-image/{image}.png"
    };

    private static LibraryCursor Bundled(string slug, string name) => new()
    {
        Id = $"orbit-{slug}", Name = name, Author = "Orbit collection",
        Preview = $"pack://application:,,,/Ryven;component/Resources/CursorPicks/{slug}.png"
    };

    internal static readonly List<LibraryCursor> All =
    [
        Bundled("pizza", "Pizza Cross"),
        Bundled("ghost", "Pixel Gengar"),
        Bundled("kitty", "Hello Kitty Cross"),
        Bundled("heart", "Glow Heart"),
        Site(134065268441247, "Gothic Black Heart", "mariavsxc"),
        Site(106074194063137, "Gothic Cross", "ilovecookiesoso"),
        Site(12691587888, "Gothic Skull", "AngelXZA"),
        Site(124224324028941, "Gothic Tiny Heart", "mariavsxc"),
        Site(114047492291547, "Gothic Winged Eye", "axerlxs"),
        Site(84971486641472, "Gothic Winged Heart", "mariavsxc"),
        Site(117643788460471, "Gothic Winged Skull", "aydendesu"),
        Site(11754490323, "Amethyst Heart Cross", "crossurplu"),
        Site(5537582966, "Black Cross · Red Dot", "x4FKx"),
        Site(80449044768057, "Blue Fire", "cashmoney234571"),
        Site(6756497411, "Candy Cross", "Studsworth"),
        Site(139778805154173, "Crown Cross", "abstammen"),
        Site(139520902985861, "Cupid Wings", "Ayyxx23"),
        Site(75161498443968, "Diamond Cross", "Demarcius"),
        Site(12484986871, "Emerald Cross", "c4spian"),
        Site(114680270414449, "Glacier Cross", "Shotokin"),
        Site(107427073542609, "Glow Diamond", "nurseterm"),
        Site(78007155938858, "Glow Dot · Blue", "Renatopontes10"),
        Site(10891594349, "Glow Dot · Cyan", "dastemykilledyou"),
        Site(107263907443810, "Glow Dot · Gold", "Renatopontes10"),
        Site(71664614615450, "Glow Dot · Lime", "Renatopontes10"),
        Site(74684363810982, "Glow Dot · Pink", "Renatopontes10"),
        Site(12107347888, "Glow Dot · Violet", "robinpatriknyt"),
        Site(123771138482715, "Gold Ring", "ghostlywhiff"),
        Site(10928806245, "Halo", "entity0101"),
        Site(15745874060, "Heart Ring", "fanta5009"),
        Site(11240089295, "Ice Cross", "Sctrx"),
        Site(114434623427644, "Inverse Cross", "VT_Gray"),
        Site(113011771006089, "Lime Cross", "c4spian"),
        Site(133327056329798, "Micro Cross", "pxdrxb"),
        Site(110929983011583, "Micro Dot", "LeyseLaL0880"),
        Site(85223671597314, "Monochrome Cross", "MissaelX_0"),
        Site(118020702250868, "Open Cross", "ORLA_22GODz"),
        Site(116903865063359, "Outline Cat", "nurseterm"),
        Site(11754054107, "Pink Star", "walkingthroughkyoto"),
        Site(137084984159598, "Pixel Cross", "dynofe1"),
        Site(12436450930, "Prism Cross", "joardivinc"),
        Site(8440411092, "Rose Cross", "ogzro"),
        Site(125252985190882, "Rose Wings", "Ayyxx23"),
        Site(129494480727273, "Ruby Cross", "Shotokin"),
        Site(71668155988331, "Ruby Ring", "nurseterm"),
        Site(973823018, "Scarlet ST Cross", "outflash"),
        Site(3521125020, "Scope Cross", "WiryReally"),
        Site(91728886650771, "Snow Cross", "NowDoItLikeThis"),
        Site(88631233470135, "Star Sigil", "apo1lyn"),
        Site(13763954041, "Sweetheart Cross", "Meloverosehe"),
        Site(117647050798531, "Violet Cross", "NowDoItLikeThis"),
        Site(124844711342729, "White Star", "gl9sses"),
    ];
}
