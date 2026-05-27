namespace AsuProduction.Models
{
    public class User
    {
        public int Id { get; set; }
        public string Username { get; set; } = "";
        public string PasswordHash { get; set; } = "";
        public string Role { get; set; } = ""; // Администратор / Начальник / Кладовщик
        public string FullName { get; set; } = "";
    }
}