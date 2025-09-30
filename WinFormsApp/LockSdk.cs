using System;
using System.Runtime.InteropServices;
using System.Text;

namespace WinFormsApp
{
    /// <summary>
    /// Managed P/Invoke wrappers for LockSDK.dll based on LockSDK.h
    /// Note: these use __stdcall and ANSI strings. For buffer outputs, pass a StringBuilder with sufficient capacity.
    /// </summary>
    internal static class LockSdk
    {
        // ERROR_TYPE values from LockSDK.h
        internal enum ERROR_TYPE
        {
            OPR_OK = 1,
            NO_CARD = -1,
            NO_RW_MACHINE = -2,
            INVALID_CARD = -3,
            CARD_TYPE_ERROR = -4,
            RDWR_ERROR = -5,
            PORT_NOT_OPEN = -6,
            END_OF_DATA_CARD = -7,
            INVALID_PARAMETER = -8,
            INVALID_OPR = -9,
            OTHER_ERROR = -10,
            PORT_IN_USED = -11,
            COMM_ERROR = -12,
            ERR_CLIENT = -20,
            ERR_NOT_REGISTERED = -29,
            ERR_NO_CLIENT_DATA = -30,
            ERR_ROOMS_CNT_OVER = -31,
        }

        private const string DllName = "LockSDK.dll";

        [DllImport(DllName, CallingConvention = CallingConvention.StdCall, CharSet = CharSet.Ansi)]
        public static extern int TP_Configuration(int lock_type);

        // card_snr is an output buffer (suggest capacity >= 64)
        [DllImport(DllName, CallingConvention = CallingConvention.StdCall, CharSet = CharSet.Ansi)]
        public static extern int TP_MakeGuestCardEx2(StringBuilder card_snr, string room_no, string checkin_time, string checkout_time, int iflags, int waitMs);

        [DllImport(DllName, CallingConvention = CallingConvention.StdCall, CharSet = CharSet.Ansi)]
        public static extern int TP_ReadGuestCardEx2(StringBuilder card_snr, StringBuilder room_no, StringBuilder checkin_time, StringBuilder checkout_time, out int iFlags, int waitMs);

        [DllImport(DllName, CallingConvention = CallingConvention.StdCall, CharSet = CharSet.Ansi)]
        public static extern int TP_CancelCardEx2(string card_snr, int waitMs);

        [DllImport(DllName, CallingConvention = CallingConvention.StdCall, CharSet = CharSet.Ansi)]
        public static extern int TP_GetCardSnr(StringBuilder card_snr);

        [DllImport(DllName, CallingConvention = CallingConvention.StdCall, CharSet = CharSet.Ansi)]
        public static extern int TP_M1Active(StringBuilder card_snr);

        [DllImport(DllName, CallingConvention = CallingConvention.StdCall, CharSet = CharSet.Ansi)]
        public static extern int TP_M1AuthKey(string keyA, uint sector_no);

        [DllImport(DllName, CallingConvention = CallingConvention.StdCall, CharSet = CharSet.Ansi)]
        public static extern int TP_M1SetKeyA(string newKeyA, uint sector_no);

        // data: 16 bytes expressed as an ANSI string or a 16-byte buffer. Use string for convenience here.
        [DllImport(DllName, CallingConvention = CallingConvention.StdCall, CharSet = CharSet.Ansi)]
        public static extern int TP_M1WriteBlock(uint block_no, string data);

        [DllImport(DllName, CallingConvention = CallingConvention.StdCall, CharSet = CharSet.Ansi)]
        public static extern int TP_M1ReadBlock(uint block_no, StringBuilder data);
    }
}
