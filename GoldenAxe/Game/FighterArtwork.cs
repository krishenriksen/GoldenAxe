using System.Collections.Generic;

namespace GoldenAxe;

/// <summary>Source cells for the remastered animation frames. Unlisted frames use the
/// original sprite renderer, including mounts, transformations and spell animations.</summary>
internal readonly record struct FighterArtwork(int Sheet, int Row, int Column)
{
    internal const int Limit = 32;
    private static readonly Dictionary<int, FighterArtwork> s_frames = CreateFrames();

    private static Dictionary<int, FighterArtwork> CreateFrames()
    {
        var frames = new Dictionary<int, FighterArtwork>();
        void Row(int sheet, int row, params int[] ids)
        {
            for (int i = 0; i < ids.Length; i++)
                frames.TryAdd(ids[i], new FighterArtwork(sheet, row, i));
        }
        // Each walking row starts with a guard stance. The enemy rows have two.
        Row(0, 0, 14, 2, 3, 4, 5, 6, 7);
        Row(0, 1, 311, 299, 300, 301, 302, 303, 304);
        Row(0, 2, 884, 872, 873, 874, 875, 876, 877);
        Row(1, 0, 15, 16, 17, 18, 14, 20, 21, 22);
        Row(1, 1, 312, 313, 314, 315, 317, 318, 319, 311);
        Row(1, 2, 885, 886, 887, 884, 890, 891, 892, 893);
        Row(2, 0, 123, 163, 111, 112, 113, 114, 115, 116);
        Row(2, 1, 985, 986, 960, 961, 962, 963, 964, 965);
        Row(2, 2, 124, 125, 126, 127, 1009, 1010, 1011, 1012);
        Row(3, 0, 23, 24, 25, 26, 27, 28, 29, 30, 31);
        Row(3, 1, 320, 321, 322, 323, 324, 325, 341, 340);
        Row(3, 2, 894, 895, 896, 897, 898, 899, 900, 901, 917);
        Row(4, 0, 51, 50, 52, 61, 62, 63, 64, 67, 65);
        Row(4, 1, 345, 344, 346, 355, 356, 357, 358, 361, 359);
        Row(4, 2, 921, 920, 923, 930, 931, 932, 933, 936, 934);
        Row(4, 3, 151, 149, 150, 152, 154, 155, 156, 157, 160);
        Row(4, 4, 996, 997, 994, 1001, 1002, 1003, 1004, 1000, 1005);
        Row(4, 5, 604, 605, 606, 607, 608, 612, 609, 610, 611);
        Row(5, 0, 32, 33, 34, 35, 36, 37, 43, 44, 45);
        Row(5, 1, 326, 327, 328, 329, 330, 331, 337, 338, 339);
        Row(5, 2, 902, 903, 904, 905, 906, 907, 913, 914, 915);
        Row(5, 3, 137, 138, 139, 140, 141, 142);
        Row(5, 4, 978, 979, 980, 981, 982, 983, 989, 990, 991);
        Row(6, 0, 46, 47, 49, 66, 68, 69, 70, 1082, 1083);
        Row(6, 1, 342, 343, 360, 362, 363, 364, 833, 834);
        Row(6, 2, 916, 918, 919, 935, 937, 938, 939, 1084, 1085);
        Row(6, 3, 128, 129, 130, 131, 132, 133, 134, 135, 136);
        Row(6, 4, 1013, 1014, 1015, 1016, 1017, 1018, 1019, 1020, 1021);
        Row(6, 5, 158, 159, 161, 162, 1006, 1007, 998, 999, 1022);
        Row(7, 0, 38, 39, 40, 41, 42, 54, 55, 56, 57, 58, 59, 60);
        Row(7, 1, 332, 333, 334, 335, 336, 348, 349, 350, 351, 352, 353, 354);
        Row(7, 2, 908, 909, 910, 911, 912, 924, 925, 926, 927, 928, 929);
        // The second walking direction uses the corresponding phase of the same stride.
        foreach (var first in new[] { 2, 299, 872, 111, 960 })
            for (int i = 0; i < 6; i++)
                frames[first+i+6] = frames[first+i];
        return frames;
    }

    internal static bool Find(int frame, out FighterArtwork art) => s_frames.TryGetValue(frame, out art);
}

internal readonly record struct DisplayPose(FighterArtwork Art, System.Drawing.Rectangle Bounds, int Facing, byte Opacity, bool Flash, bool Grounded);
