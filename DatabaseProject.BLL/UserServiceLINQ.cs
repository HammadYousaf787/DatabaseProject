using DatabaseProject.Models;
using DatabaseProject.DAL;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Cryptography;
using System.Text;

namespace DatabaseProject.BLL
{
    public class UserServiceLINQ : IUserService
    {
        private readonly AppDbContext _context;
        
        public UserServiceLINQ(AppDbContext context)
        {
            _context = context;
        }
        
        public User Authenticate(string campusId, string password)
        {
            if (string.IsNullOrEmpty(campusId) || string.IsNullOrEmpty(password))
                return null;
            
            var user = _context.Users.FirstOrDefault(u => u.CampusID == campusId);
            
            if (user == null)
                return null;
            
            var inputPasswordHash = HashPassword(password);
            if (!VerifyPasswordHash(inputPasswordHash, user.PasswordHash))
                return null;
            
            return user;
        }
        
        public User CreateUser(string campusId, string username, string password, string email, string fullName, string role)
        {

            if (role != "Student" && role != "Teacher" && role != "Admin")
                throw new ArgumentException("Role must be Student, Teacher, or Admin");
            
            var passwordHash = HashPassword(password);
            
            var user = new User
            {
                CampusID = campusId,
                Username = username,
                Email = email,
                FullName = fullName,
                Role = role,
                PasswordHash = passwordHash,
                CreatedAt = DateTime.UtcNow
            };
            
            _context.Users.Add(user);
            _context.SaveChanges();
            
            return user;
        }
        
        public User GetUserById(int id)
        {
            return _context.Users.Find((long)id);
        }
        
        public User GetUserByCampusId(string campusId)
        {
            return _context.Users.FirstOrDefault(u => u.CampusID == campusId);
        }
        
        public User GetUserByUsername(string username)
        {
            return _context.Users.FirstOrDefault(u => u.Username == username);
        }
        
        public IEnumerable<User> GetAllUsers()
        {
            return _context.Users.ToList();
        }
        
        public IEnumerable<User> GetLatestUsers(int count)
        {
            return _context.Users
                .OrderByDescending(u => u.UserID)
                .Take(count)
                .ToList();
        }
        
        public bool CampusIdExists(string campusId)
        {
            return _context.Users.Any(u => u.CampusID == campusId);
        }
        
        public bool UserExists(string username)
        {
            return _context.Users.Any(u => u.Username == username);
        }
        
        public bool EmailExists(string email)
        {
            return _context.Users.Any(u => u.Email == email);
        }
        
        public int GetTotalUsersCount()
        {
            return _context.Users.Count();
        }
        
        public int GetTotalStoresCount()
        {
            return _context.Stores.Count();
        }
        
        public int GetTotalItemsCount()
        {
            return _context.Items.Count();
        }
        
        public int GetTotalOrdersCount()
        {
            return _context.Orders.Count();
        }
        
        public int GetTotalCategoriesCount()
        {
            return _context.Categories.Count();
        }
        
        public int GetTotalMessagesCount()
        {
            return _context.Messages.Count();
        }
        
        public int GetTotalBankDetailsCount()
        {
            return _context.BankDetails.Count();
        }
        

        private byte[] HashPassword(string password)
        {
            using (var sha256 = SHA256.Create())
            {
                return sha256.ComputeHash(Encoding.UTF8.GetBytes(password));
            }
        }
        
        private bool VerifyPasswordHash(byte[] inputHash, byte[] storedHash)
        {
            if (inputHash.Length != storedHash.Length)
                return false;
            
            for (int i = 0; i < inputHash.Length; i++)
            {
                if (inputHash[i] != storedHash[i])
                    return false;
            }
            
            return true;
        }

        public bool UpdatePassword(string campusId, string oldPassword, string newPassword)
        {
            var user = _context.Users.FirstOrDefault(u => u.CampusID == campusId);
            if (user == null)
                return false;


            var oldPasswordHash = HashPassword(oldPassword);
            if (!VerifyPasswordHash(oldPasswordHash, user.PasswordHash))
                return false;


            var newPasswordHash = HashPassword(newPassword);
            user.PasswordHash = newPasswordHash;

            _context.SaveChanges();
            return true;
        }

        public bool UpdateUsername(string campusId, string newUsername)
        {

            if (_context.Users.Any(u => u.Username == newUsername))
                return false;

            var user = _context.Users.FirstOrDefault(u => u.CampusID == campusId);
            if (user == null)
                return false;

            user.Username = newUsername;
            _context.SaveChanges();
            return true;
        }

        public bool UpdateEmail(string campusId, string newEmail)
        {


            if (_context.Users.Any(u => u.Email == newEmail))
                return false;

            var user = _context.Users.FirstOrDefault(u => u.CampusID == campusId);
            if (user == null)
                return false;

            user.Email = newEmail;
            _context.SaveChanges();
            return true;
        }

        public bool UpdateProfile(string campusId, string newFullName, string newRole)
        {
            var user = _context.Users.FirstOrDefault(u => u.CampusID == campusId);
            if (user == null)
                return false;

            user.FullName = newFullName;
            user.Role = newRole;

            _context.SaveChanges();
            return true;
        }


        


    }
}