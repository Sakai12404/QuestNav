using System;
using System.Runtime.InteropServices;

namespace QuestNav.Native.AprilTag
{
    internal static unsafe class NapaNatives
    {
        // IMPORTANT: Unity strips "lib" and ".so".
        // If your file is "libnapa.so", keep "napa". If it is "libnapa_vision.so", change to "napa_vision".
        private const string LibraryName = "napa";

        [StructLayout(LayoutKind.Sequential)]
        internal struct NapaParams
        {
            public int min_tag_px;       // 8 - 30000
            public int max_hamming;      // 0 - 3
            public int min_contrast;     // 1 - 255
            public int min_border_cells; // 0 - 28
            public int sharpening_x100;  // 0 - 100
            public int split_touching;   // 0 = off (fastest)

            public static NapaParams Default => new NapaParams
            {
                min_tag_px = 16,
                max_hamming = 2,
                min_contrast = 20,
                min_border_cells = 24,
                sharpening_x100 = 25,
                split_touching = 0
            };
        }

        [StructLayout(LayoutKind.Sequential)]
        internal struct NapaDetection
        {
            public int id;
            public int hamming;
            public float decision_margin;
            public fixed double corners[8]; // x0, y0, x1, y1, x2, y2, x3, y3
        }

        [DllImport(LibraryName, CallingConvention = CallingConvention.Cdecl)]
        internal static extern IntPtr napa_create();

        [DllImport(LibraryName, CallingConvention = CallingConvention.Cdecl)]
        internal static extern void napa_destroy(IntPtr det);

        [DllImport(LibraryName, CallingConvention = CallingConvention.Cdecl)]
        internal static extern int napa_detect(
            IntPtr det,
            byte* img,
            int width,
            int height,
            int stride,
            ref NapaParams @params,
            [Out] NapaDetection[] @out,
            int max_out
        );
    }
}
