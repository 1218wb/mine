#if UNITY_ANDROID || UNITY_IPHONE || UNITY_STANDALONE_OSX || UNITY_TVOS
// WARNING: Do not modify! Generated file.

namespace UnityEngine.Purchasing.Security {
    public class GooglePlayTangle
    {
        private static byte[] data = System.Convert.FromBase64String("c9IS9WmTLyv067Qu/jbCKVkZdWn8VcUygFKmn5OpqQzZMyit0k5wiruaxlc74hEToGspDoYQl+6K66q9N73bcdWCZLlB78khMv/vFTblwxnv+tBuI2S9K2obqEuqA5XEbZGKQPNaKiy1vMKtrjklXOsRUWTMCl1xVkXdwJhinqbC7rpzJlt+wZgZOjvjfsDQfe4/f+rbZlptlhtdoF5bwVnraEtZZG9gQ+8h755kaGhobGlq3pFPo+50cyuYVPp6m5OrpFOUTOnraGZpWetoY2vraGhppsa7muxGtnmmc0piq1wTkE8R8+0IihIDWbcaK3GfNVTqMRFjruVdzldrWJPr3099lV+0ELUrNGNw4mVEzBC80iefTb7dz9Eeo1r/dGtqaGlo");
        private static int[] order = new int[] { 11,5,3,6,4,13,12,9,11,9,13,13,13,13,14 };
        private static int key = 105;

        public static readonly bool IsPopulated = true;

        public static byte[] Data() {
        	if (IsPopulated == false)
        		return null;
            return Obfuscator.DeObfuscate(data, order, key);
        }
    }
}
#endif
