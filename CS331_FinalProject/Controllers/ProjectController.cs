using Microsoft.AspNetCore.Mvc;
using System.Windows;

namespace CS331_FinalProject.Controllers
{
    [ApiController]
    [Route("[controller]")]
    public class ProjectController : ControllerBase
    {
        private readonly DatabaseConnection _dbConnection;

        public ProjectController(DatabaseConnection dbConnection)
        {
            _dbConnection = dbConnection;
        }

        [HttpPost(Name = "CreateUser")]
        public ActionResult CreateUser([FromBody] UserInfo user)
        {
            var userExists = _dbConnection.Find<UserInfo>(user.Username.Trim().ToLower()) != null;
            var emailIsUsed = _dbConnection.Find<UserInfo>(user.Email.Trim().ToLower()) != null;
            if (userExists || emailIsUsed) //Ensures username is unique
            {
                var responseError = userExists ? "username" : "email address";
                return Conflict($"A user with this {responseError} already exists.");
            }
            var cleansedUser = new UserInfo(user.Username.Trim().ToLower(), user.Password, user.Email.Trim().ToLower(), user.SecurityQuestionAnswer.Trim(), 0);
            _dbConnection.Add(cleansedUser);
            _dbConnection.SaveChanges();
            return NoContent();
        }

        [HttpPost(Name = "Login")]
        public ActionResult<int> Login([FromBody] string username, [FromBody] string password)
        {
            var user = _dbConnection.Users.FirstOrDefault(u => u.Username == username);
            if (user == null || !BCrypt.Net.BCrypt.Verify(password, user.Password))
            {
                return Unauthorized();
            }
            return Ok(user.CookieCount);
        }

        [HttpPost(Name = "ResetPassword")]
        public ActionResult ResetPassword([FromBody] string username, [FromBody] string securityAnswer, [FromBody] string password)
        {
            var dbEntry = _dbConnection.Find<UserInfo>(username.Trim().ToLower());
            if (dbEntry != null && dbEntry.SecurityQuestionAnswer.Equals(securityAnswer.Trim().ToLower()))
            {
                var encryptedPassword = BCrypt.Net.BCrypt.HashPassword(password);
                _dbConnection.Remove(dbEntry);
                _dbConnection.Add(new UserInfo(dbEntry.Username, encryptedPassword, dbEntry.Email, dbEntry.SecurityQuestionAnswer, dbEntry.CookieCount));
                _dbConnection.SaveChanges();
                return Ok();
            }
            return Unauthorized("Username or security question answer was incorrect.");
        }

        [HttpPost(Name = "DeleteAccount")]
        public ActionResult DeleteAccount([FromBody] string username)
        {
            var dbEntry = _dbConnection.Find<UserInfo>(username.Trim().ToLower());
            if (dbEntry != null) // If account doesn't exist it's already 'deleted'
            {
                _dbConnection.Remove(dbEntry);
                _dbConnection.SaveChanges();
            }
            return Ok();
        }
    }
}
