using DatabaseProject.Models;
using System.Collections.Generic;

namespace DatabaseProject.BLL
{
    public interface IUserService
    {
        // Authentication using CampusID
        User Authenticate(string campusId, string password);
        
        // User operations
        User CreateUser(string campusId, string username, string password, string email, string fullName, string role);
        User GetUserById(int id);
        User GetUserByCampusId(string campusId);
        User GetUserByUsername(string username);
        IEnumerable<User> GetAllUsers();
        IEnumerable<User> GetLatestUsers(int count);
        bool CampusIdExists(string campusId);
        bool UserExists(string username);
        bool EmailExists(string email);

        bool UpdatePassword(string campusId, string oldPassword, string newPassword);
        bool UpdateUsername(string campusId, string newUsername);
        bool UpdateEmail(string campusId, string newEmail);
        bool UpdateProfile(string campusId, string newFullName, string newRole);

        
        // Statistics
        int GetTotalUsersCount();
        int GetTotalStoresCount();
        int GetTotalItemsCount();
        int GetTotalOrdersCount();
        int GetTotalCategoriesCount();
        int GetTotalMessagesCount();
        int GetTotalBankDetailsCount();

        
    }
}