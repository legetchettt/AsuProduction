using AsuProduction.Models;

namespace AsuProduction.Services
{
    public static class SessionService
    {
        public static User? CurrentUser { get; private set; }

        public static void Login(User user) => CurrentUser = user;
        public static void Logout() => CurrentUser = null;

        public static bool IsAdmin() => CurrentUser?.Role == "Администратор";
        public static bool IsProduction() => CurrentUser?.Role == "Начальник производства"
                                             || IsAdmin();
        public static bool IsWarehouse() => CurrentUser?.Role == "Кладовщик"
                                             || IsAdmin();
    }
}