using Microsoft.AspNetCore.Identity;
namespace DAL.Data
{
    public class Role : IdentityRole<int>, IBaseEntity
    {
        public DateTime CreateDateTime { get; set; }
        public DateTime ModifyDateTime { get; set; }
        public DateTime? DeleteDateTime { get; set; }
    }
}
