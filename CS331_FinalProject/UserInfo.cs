using System.ComponentModel.DataAnnotations;

namespace CS331_FinalProject
{
    public class UserInfo
    {
        [Key]
        public string Username { get; set; }
        public string Password { get; set; }
        public string Email { get; set; }
        public string SecurityQuestionAnswer { get; set; }
        public int CookieCount { get; set; } = 0;

        public UserInfo(string username, string password, string email, string securityQuestionAnswer, int cookieCount)
        {
            Username = username;
            Password = password;
            Email = email;
            SecurityQuestionAnswer = securityQuestionAnswer;
            CookieCount = cookieCount;
        }
    }
}
