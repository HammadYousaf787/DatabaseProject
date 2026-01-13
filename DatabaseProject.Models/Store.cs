using System;
using System.ComponentModel.DataAnnotations;

namespace DatabaseProject.Models
{
    public class Store
    {
        public long StoreID { get; set; }
        public string Name { get; set; }
        public long OwnerUserID { get; set; }
        public DateTime DateCreated { get; set; }
    }
}
