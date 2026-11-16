using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc;

namespace CS331_FinalProject.Controllers
{
    [ApiController]
    [Route("api/users")]
    public class ProjectController : ControllerBase
    {
        private readonly DatabaseConnection _dbConnection;

        public ProjectController(DatabaseConnection dbConnection)
        {
            _dbConnection = dbConnection;
        }

        [HttpPost]
        public ActionResult CreateUser([FromBody] CreateUserRequest request)
        {
            var username = request.Username.Trim().ToLowerInvariant();
            var email = request.Email.Trim().ToLowerInvariant();
            var securityAnswer = request.SecurityQuestionAnswer.Trim().ToLowerInvariant();
            var userExists = _dbConnection.Users.Any(user => user.Username == username);
            var emailIsUsed = _dbConnection.Users.Any(user => user.Email == email);

            if (userExists || emailIsUsed)
            {
                var duplicateField = userExists ? "username" : "email address";
                return Conflict($"A user with this {duplicateField} already exists.");
            }

            var hashedPassword = BCrypt.Net.BCrypt.HashPassword(request.Password);
            _dbConnection.Users.Add(new UserInfo(
                username,
                hashedPassword,
                email,
                securityAnswer,
                0));
            _dbConnection.SaveChanges();

            return NoContent();
        }

        [HttpPost("login")]
        public ActionResult<int> Login([FromBody] LoginRequest request)
        {
            var username = request.Username.Trim().ToLowerInvariant();
            var user = _dbConnection.Users.Find(username);
            if (user == null || !BCrypt.Net.BCrypt.Verify(request.Password, user.Password))
            {
                return Unauthorized("Incorrect username or password.");
            }

            return Ok(user.CookieCount);
        }

        [HttpPost("password-reset")]
        public ActionResult ResetPassword([FromBody] PasswordResetRequest request)
        {
            var username = request.Username.Trim().ToLowerInvariant();
            var securityAnswer = request.SecurityQuestionAnswer.Trim().ToLowerInvariant();
            var user = _dbConnection.Users.Find(username);

            if (user == null || user.SecurityQuestionAnswer != securityAnswer)
            {
                return Unauthorized("Username or security question answer was incorrect.");
            }

            user.Password = BCrypt.Net.BCrypt.HashPassword(request.Password);
            _dbConnection.SaveChanges();

            return Ok();
        }

        [HttpDelete("{username}")]
        public ActionResult DeleteAccount(string username)
        {
            var user = _dbConnection.Users.Find(username.Trim().ToLowerInvariant());
            if (user != null)
            {
                _dbConnection.Users.Remove(user);
                _dbConnection.SaveChanges();
            }

            return Ok();
        }
    }

    public sealed class CreateUserRequest
    {
        [Required]
        public string Username { get; set; } = string.Empty;

        [Required]
        public string Password { get; set; } = string.Empty;

        [Required, EmailAddress]
        public string Email { get; set; } = string.Empty;

        [Required]
        public string SecurityQuestionAnswer { get; set; } = string.Empty;
    }

    public sealed class LoginRequest
    {
        [Required]
        public string Username { get; set; } = string.Empty;

        [Required]
        public string Password { get; set; } = string.Empty;
    }

    public sealed class PasswordResetRequest
    {
        [Required]
        public string Username { get; set; } = string.Empty;

        [Required]
        public string SecurityQuestionAnswer { get; set; } = string.Empty;

        [Required]
        public string Password { get; set; } = string.Empty;
    }
}
