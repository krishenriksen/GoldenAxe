using System.Collections.Generic;

namespace GoldenAxe;

/// <summary>Source cells for the remastered animation frames. Unlisted frames use the
/// original sprite renderer, including rare transition poses.</summary>
internal readonly record struct FighterArtwork(int Sheet, int Row, int Column)
{
    internal const int Limit = 128;
    private static readonly Dictionary<int, FighterArtwork> s_frames = CreateFrames();

    private static Dictionary<int, FighterArtwork> CreateFrames()
    {
        var frames = new Dictionary<int, FighterArtwork>();
        void Row(int sheet, int row, params int[] ids)
        {
            for (int i = 0; i < ids.Length; i++)
                if (ids[i] >= 0) frames.TryAdd(ids[i], new FighterArtwork(sheet, row, i));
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
        // Chicken mount. Dragons use sheets 22, 24 and 25.
        Row(8, 4, -1, 181, 182, 183, 184, 185);
        Row(8, 5, 186, 187, 188, 189, 190, 191);
        Row(8, 6, 192, 193, 194, 195, 196, 197);
        Row(8, 7, 198, 199, 200, 201, 202, 203);
        // Saddles. Ax's poses now use sheet 23 across all three mounts.
        Row(9, 1, 388, 389, 390, 391, 392, 393);
        Row(9, 2, 942, 943, 944, 945, 946, 947, -1, 297);
        Row(9, 3, 289, 290, 291, 292, 293, 294, 295, 296);
        Row(9, 4, 743, 744, 745, 746, 747, 748, 298, 294);
        Row(9, 5, 972, 973, 974, 975, 976, 977, 975, 972);
        // amazon
        Row(10, 0, 700, 701, 702, 703, 704, 705, 706, 707);
        Row(10, 1, 708, 709, 710, 711, 712, 713, 714, 715);
        Row(10, 2, 716, 717, 718, 719, 720, 721, 722, 723);
        Row(10, 3, 724, 725, 726, 727, 739, 740, 741, 742);
        Row(10, 4, 749, 750, 751, 752, 753, 754, 755, 756);
        Row(10, 5, 757, 758, 759, 760, 761, 762, 763, 764);
        // giants
        Row(11, 0, 225, 226, 227, 228, 229, 230, 231, 232, 233);
        Row(11, 1, 234, 235, 236, 237, 238, 239, 240, 241, 242);
        Row(11, 2, 243, 244, 245, 246, 247, 248, 249, 250, 251);
        Row(11, 3, 252, 253, 254, 255, 256, 257, 258, 259, 260);
        Row(11, 4, 261, 262, 263, 264, 265, 266, 267, 268, 269);
        Row(11, 5, 270, 271);
        // bones
        Row(12, 0, 774, 775, 776, 777, 778, 779, 780, 781);
        Row(12, 1, 782, 783, 784, 785, 786, 787, 788, 791);
        Row(12, 2, 792, 793, 794, 795, 796, 797, 798, 799);
        Row(12, 3, 800, 801, 802, 803, 804, 805, 806, 807);
        Row(12, 4, 808, 809, 810, 811, 812, 813, 814, 816);
        Row(12, 5, 817, 818, 819, -1, 821, 822, 823, 824);
        Row(12, 6, 825, 826, 827, 828, 829, 842, 843, 844);
        Row(12, 7, 845, 846, 847, 848, 849, 850, 851, 852);
        // armor
        Row(13, 0, 1086, 1087, 1088, 1089, 1090, 1091, 1092);
        Row(13, 1, 1093, 1094, 1095, 1096, 1097, 1098, 1099);
        Row(13, 2, 1100, 1101, 1102, 1103, 1104, 1105, 1106);
        Row(13, 3, 1107, 1108, 1109, 1110, 1111, 1112, 1113);
        Row(13, 4, 1114, 1115, 1116, 1117, 1118, 1119, 1120);
        // warlord
        Row(14, 0, 403, 404, 405, 406, 407, 408, 409, 410);
        Row(14, 1, 411, 412, 413, 414, 415, 416, 417, 418);
        Row(14, 2, 419, 420, 421, 422, 423, 424, 425, 426);
        Row(14, 3, 427, 428, 429, 430, 431, 432, 433, 434);
        Row(14, 4, 435, 436, 437, 438, 439, 440, 441, 442);
        Row(14, 5, 695, 696, 697, 698, 699);
        // town
        Row(15, 0, 489, 490, 491, 492, 493, 494, 495, 496);
        Row(15, 1, 497, 498, 499, 500, 501, 502, 503, 504);
        Row(15, 2, 505, 506, 507, 508, 509, 510, 511, 512);
        Row(15, 3, 513, 514, 515, 516, 517, 509, 510, 513);
        Row(15, 4, 477, 478, 479, 480, 481, 484, 485, 477);
        Row(15, 5, 728, 729, 730, 731, 732, 737, 738, 728);
        // others
        Row(16, 0, 19, 48, 53, 71, 72, 347, 365, 366);
        Row(16, 1, 143, 144, 145, 146, 147, 148, 153, 164);
        Row(16, 2, 394, 395, 396, 397, 398, 165, 1043, 984);
        Row(16, 3, 667, 668, 669, 670, 671, 992, 993, 995);
        Row(16, 4, 888, 889, 922, 940, 941, 830, 831, 832);
        // Fire, impacts, smoke, and the assembled dragon summon.
        Row(17, 0, 94, 95, 96, 97, 221, 222, 223, 224);
        Row(17, 1, 643, 644, 645, 659, 660, 661, 662, 378);
        Row(17, 2, 379, 380, 381, 382, 383, 384, 385, 386);
        Row(17, 3, 387, 105, 106, 107, 108, 109, 110, 522);
        Row(17, 4, 523, 524, 638, 639, 640, 641, 642, 272);
        Row(17, 5, 273, 274, 275, 276, 277, 447, 448, 449);
        Row(18, 0, 680, 692);
        Row(18, 1, 685, 689);
        // Castle rescue and boss entrance. -1 marks an empty source frame.
        Row(19, 0, 525, 526, 527, 528, 529, 530, 531);
        Row(19, 1, 532, 533, 534, 535, 536, 537, 538);
        Row(19, 2, 1128, 1129, 1130, 1131, 1132, 1133, 1134);
        Row(19, 3, 1135, 1136, -1, 1138, 1139, 1140, 1141);
        Row(19, 4, 1142, 1143, 1144, 1145, 1146, 1147, 1148);
        Row(19, 5, 1149, -1, 1151, 1152, -1, 1154, 1155);
        Row(19, 6, 1156, 1157, 1158, 1159, -1, 1161, 1162);
        Row(19, 7, -1, 1164, 1165, 1166, 1167, 1168, 1169);
        // Wide resting poses get a full row each. Sheets 20 and 21 are expansion enemies.
        Row(22, 0, 820);
        Row(22, 1, 637);
        Row(23, 0, 278, 279, 280, 281);
        Row(23, 1, 282, 283, 284, 285);
        Row(23, 2, 286, 287, 288);
        Row(24, 0, 613, 614, 615);
        Row(24, 1, 616, 617, 618);
        Row(24, 2, 619, 620, 621);
        Row(24, 3, 622, 623, 624);
        Row(25, 0, 625, 626, 627);
        Row(25, 1, 628, 629, 630);
        Row(25, 2, 631, 632, 633);
        Row(25, 3, 634, 635, 636);
        // The second walking direction uses the corresponding phase of the same stride.
        foreach (var first in new[] { 2, 299, 872, 111, 960 })
            for (int i = 0; i < 6; i++)
                frames[first+i+6] = frames[first+i];
        return frames;
    }

    internal static bool Find(int frame, out FighterArtwork art) => s_frames.TryGetValue(frame, out art);
}

internal readonly record struct DisplayPose(FighterArtwork Art, System.Drawing.Rectangle Bounds, int Facing, byte Opacity, bool Flash, bool Grounded,
    byte Stone = 0, bool Struck = false, int Palette = 0, byte[] Effect = null, bool FlipY = false, bool Prone = false,
    byte Breath = 0, EnemyBar Bar = default);

// Both lengths use the same 0..255 scale. Zero health hides the bar.
internal readonly record struct EnemyBar(byte Health, byte Trail)
{
    internal static EnemyBar For(Fighter actor, int tick)
    {
        // Named expansion bosses already have a dedicated meter in the HUD.
        if (actor.SpawnHealth <= 0 || actor.Health <= 0 || actor.BossHealthLimit > 0 ||
            actor.IsGone || actor.State is FighterState.Sleeping or FighterState.Dying or FighterState.Emerging)
            return default;

        byte Scale(int hp) => (byte)System.Math.Clamp(hp * 255 / actor.SpawnHealth, 1, 255);
        byte health = Scale(actor.Health);
        // Hold the old edge briefly, then drain it over a quarter of a second.
        int remaining = System.Math.Clamp(21 - (tick - actor.LastDamageTick), 0, 15);
        if (remaining == 0 || actor.HealthBeforeHit <= actor.Health) return new(health, health);
        return new(health, (byte)(health + (Scale(actor.HealthBeforeHit) - health) * remaining / 15));
    }
}

internal readonly record struct DisplaySurf(int Age, int Top, int Scroll, int Opacity);
